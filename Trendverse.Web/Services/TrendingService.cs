using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Trendverse.Web.Models;

namespace Trendverse.Web.Services;

/// <summary>
/// Aggregates every live source (Google Trends + RSS feeds + optional GDELT) into a
/// single cached snapshot. Falls back to the bundled sample dataset when no live
/// source responds, and always reports which sources succeeded.
/// </summary>
public sealed class TrendingService : ITrendingService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    private readonly IRssFeedService _rss;
    private readonly IGoogleTrendsService _trends;
    private readonly IGdeltService _gdelt;
    private readonly ISampleDataProvider _samples;
    private readonly ICategoryCountProvider _categoryCounts;
    private readonly IMemoryCache _cache;
    private readonly ILogger<TrendingService> _logger;

    private const string CacheKey = "trendverse:snapshot";

    public TrendingService(
        IRssFeedService rss,
        IGoogleTrendsService trends,
        IGdeltService gdelt,
        ISampleDataProvider samples,
        ICategoryCountProvider categoryCounts,
        IMemoryCache cache,
        ILogger<TrendingService> logger)
    {
        _rss = rss;
        _trends = trends;
        _gdelt = gdelt;
        _samples = samples;
        _categoryCounts = categoryCounts;
        _cache = cache;
        _logger = logger;
    }

    public async Task<TrendingSnapshot> GetSnapshotAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(CacheKey, out TrendingSnapshot? cached) && cached is not null)
            return cached;

        var liveTopics = new List<TrendingTopic>();
        var liveArticles = new List<NewsArticle>();
        var liveSources = new List<string>();
        var failedSources = new List<string>();

        // --- Google Trends (real search trends + real traffic figures) ---
        try
        {
            var entries = await _trends.GetTrendingAsync("IN", ct).ConfigureAwait(false);
            if (entries.Count > 0)
            {
                liveSources.Add("Google Trends");
                foreach (var entry in entries)
                {
                    var categorySlug = CategoryCatalog.GuessCategory(entry.Term, entry.RelatedNewsSource);
                    var description = entry.RelatedNewsTitle;
                    var url = entry.RelatedNewsUrl ?? "https://trends.google.com/trending";
                    var source = string.IsNullOrWhiteSpace(entry.RelatedNewsSource) ? "Google Trends" : entry.RelatedNewsSource!;

                    liveTopics.Add(new TrendingTopic
                    {
                        Id = BuildId("gt", entry.Term),
                        Title = entry.Term,
                        Description = description,
                        Source = source,
                        Url = url,
                        Category = CategoryCatalog.NameFor(categorySlug),
                        CategorySlug = categorySlug,
                        PublishedAt = entry.PublishedAt,
                        ImageUrl = entry.ImageUrl,
                        Traffic = entry.Traffic,
                        Rank = entry.Rank,
                        Origin = "Google Trends",
                        IsLive = true
                    });
                }
            }
            else
            {
                failedSources.Add("Google Trends");
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Google Trends source unavailable.");
            failedSources.Add("Google Trends");
        }

        // --- RSS feeds (all categories in parallel) ---
        var feedTasks = FeedSources.All.Select(async source =>
        {
            try
            {
                var items = await _rss.FetchAsync(source, ct).ConfigureAwait(false);
                return (Source: source, Items: items, Error: (Exception?)null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Xml.XmlException)
            {
                _logger.LogWarning(ex, "Feed {Feed} unavailable.", source.Name);
                return (Source: source, Items: (IReadOnlyList<FeedItem>)Array.Empty<FeedItem>(), Error: (Exception?)ex);            }
        }).ToList();

        var feedResults = await Task.WhenAll(feedTasks).ConfigureAwait(false);

        foreach (var (source, items, error) in feedResults)
        {
            if (error is not null)
            {
                failedSources.Add(source.Name);
                continue;
            }

            if (items.Count == 0)
            {
                // The feed answered but published nothing usable - it is neither live nor failed.
                continue;
            }

            liveSources.Add(source.Name);

            foreach (var item in items)
            {
                var topic = new TrendingTopic
                {
                    Id = BuildId("rss", item.Link),
                    Title = item.Title,
                    Description = item.Description,
                    Source = item.Source,
                    Url = item.Link,
                    Category = CategoryCatalog.NameFor(source.CategorySlug),
                    CategorySlug = source.CategorySlug,
                    PublishedAt = item.PublishedAt,
                    ImageUrl = item.ImageUrl,
                    Origin = "RSS",
                    IsLive = true
                };

                liveTopics.Add(topic);
                liveArticles.Add(new NewsArticle
                {
                    Id = topic.Id,
                    Title = topic.Title,
                    Description = topic.Description,
                    Source = topic.Source,
                    Url = topic.Url,
                    Category = topic.Category,
                    CategorySlug = topic.CategorySlug,
                    PublishedAt = topic.PublishedAt,
                    ImageUrl = topic.ImageUrl,
                    IsLive = true
                });
            }
        }

        // --- GDELT (optional secondary source; free public API but aggressively rate limited) ---
        try
        {
            var trendTerms = liveTopics
                .Where(t => t.Origin == "Google Trends")
                .Select(t => t.Title)
                .Take(5)
                .ToList();

            if (trendTerms.Count > 0)
            {
                var query = "(" + string.Join(" OR ", trendTerms.Select(t => $"\"{t}\"")) + ")";
                var gdeltArticles = await _gdelt.SearchAsync(query, 25, ct).ConfigureAwait(false);

                if (gdeltArticles.Count > 0)
                {
                    liveSources.Add("GDELT");

                    foreach (var article in gdeltArticles)
                    {
                        var categorySlug = CategoryCatalog.GuessCategory(article.Title, article.Domain);

                        var topic = new TrendingTopic
                        {
                            Id = BuildId("gdelt", article.Url),
                            Title = article.Title,
                            Description = null,
                            Source = article.Domain,
                            Url = article.Url,
                            Category = CategoryCatalog.NameFor(categorySlug),
                            CategorySlug = categorySlug,
                            PublishedAt = article.PublishedAt,
                            ImageUrl = article.ImageUrl,
                            // GDELT publishes no popularity figures, so no rank or traffic is attached.
                            Origin = "GDELT",
                            IsLive = true
                        };

                        liveTopics.Add(topic);
                        liveArticles.Add(new NewsArticle
                        {
                            Id = topic.Id,
                            Title = topic.Title,
                            Description = topic.Description,
                            Source = topic.Source,
                            Url = topic.Url,
                            Category = topic.Category,
                            CategorySlug = topic.CategorySlug,
                            PublishedAt = topic.PublishedAt,
                            ImageUrl = topic.ImageUrl,
                            IsLive = true
                        });
                    }
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            _logger.LogWarning(ex, "GDELT source unavailable.");
            failedSources.Add("GDELT");
        }

        var isLive = liveTopics.Count > 0;
        if (!isLive)
        {
            _logger.LogWarning("All live sources failed. Falling back to the bundled sample dataset.");
            var sampleTopics = await _samples.GetTopicsAsync(ct).ConfigureAwait(false);
            liveTopics = sampleTopics.ToList();
            liveArticles = (await _samples.GetArticlesAsync(ct).ConfigureAwait(false)).ToList();
        }

        // De-duplicate by normalised title, keeping the most recent occurrence.
        var deduped = liveTopics
            .GroupBy(t => Normalize(t.Title))
            .Select(g => g.OrderByDescending(t => t.PublishedAt).First())
            .OrderByDescending(t => t.PublishedAt)
            .ToList();

        var articles = liveArticles
            .GroupBy(a => Normalize(a.Title))
            .Select(g => g.OrderByDescending(a => a.PublishedAt).First())
            .OrderByDescending(a => a.PublishedAt)
            .ToList();

        var snapshot = new TrendingSnapshot
        {
            Topics = deduped,
            Articles = articles,
            GeneratedAt = DateTimeOffset.UtcNow,
            IsLive = isLive,
            LiveSources = liveSources.Distinct().ToList(),
            FailedSources = failedSources.Distinct().ToList(),
            Message = isLive
                ? null
                : "Live sources are currently unreachable, so TRENDVERSE is showing the bundled sample dataset. No live figures are implied."
        };

        _cache.Set(CacheKey, snapshot, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = CacheDuration,
            Size = 1
        });

        await _categoryCounts.RefreshAsync(snapshot, ct).ConfigureAwait(false);

        return snapshot;
    }

    public async Task<IReadOnlyList<TrendingTopic>> GetTopAsync(int count = 10, CancellationToken ct = default)
    {
        var snapshot = await GetSnapshotAsync(ct).ConfigureAwait(false);

        // Topics that carry a real ranking signal come first (ordered by the source rank),
        // everything else follows by recency. No synthetic scores are ever applied.
        return snapshot.Topics
            .OrderBy(t => t.Rank.HasValue ? 0 : 1)
            .ThenBy(t => t.Rank ?? int.MaxValue)
            .ThenByDescending(t => t.PublishedAt)
            .Take(Math.Clamp(count, 1, 50))
            .ToList();
    }

    public async Task<IReadOnlyList<TrendingTopic>> GetPopularAsync(int count = 10, CancellationToken ct = default)
    {
        var snapshot = await GetSnapshotAsync(ct).ConfigureAwait(false);
        // Only rank by popularity when the source actually published a popularity signal.
        return snapshot.Topics
            .Where(t => t.HasPopularitySignal)
            .OrderBy(t => t.Rank ?? int.MaxValue)
            .ThenByDescending(t => t.PublishedAt)
            .Take(Math.Clamp(count, 1, 50))
            .ToList();
    }

    public async Task<IReadOnlyList<TrendingTopic>> GetByCategoryAsync(string categorySlug, CancellationToken ct = default)
    {
        var snapshot = await GetSnapshotAsync(ct).ConfigureAwait(false);
        return snapshot.Topics
            .Where(t => string.Equals(t.CategorySlug, categorySlug, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(t => t.PublishedAt)
            .ToList();
    }

    public async Task<SearchResult> SearchAsync(string? query, string? categorySlug, string? sort, CancellationToken ct = default)
    {
        var snapshot = await GetSnapshotAsync(ct).ConfigureAwait(false);
        IEnumerable<TrendingTopic> results = snapshot.Topics;

        if (!string.IsNullOrWhiteSpace(query))
        {
            var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            results = results.Where(t =>
            {
                var haystack = $"{t.Title} {t.Description} {t.Source} {t.Category}".ToLowerInvariant();
                return terms.All(term => haystack.Contains(term, StringComparison.OrdinalIgnoreCase));
            });
        }

        if (!string.IsNullOrWhiteSpace(categorySlug) &&
            !string.Equals(categorySlug, "all", StringComparison.OrdinalIgnoreCase))
        {
            results = results.Where(t => string.Equals(t.CategorySlug, categorySlug, StringComparison.OrdinalIgnoreCase));
        }

        var list = results.ToList();

        list = (sort ?? "latest").ToLowerInvariant() switch
        {
            // Popularity is only applied when the source supplied a real signal.
            "popularity" => list.OrderByDescending(t => t.HasPopularitySignal)
                               .ThenBy(t => t.Rank ?? int.MaxValue)
                               .ThenByDescending(t => t.PublishedAt)
                               .ToList(),
            _ => list.OrderByDescending(t => t.PublishedAt).ToList()
        };

        return new SearchResult(list, list.Count, snapshot.IsLive, snapshot.GeneratedAt);
    }

    public async Task<TrendingTopic?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        var snapshot = await GetSnapshotAsync(ct).ConfigureAwait(false);
        var topic = snapshot.Topics.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
        if (topic is not null)
            return topic;

        var sample = await _samples.GetTopicsAsync(ct).ConfigureAwait(false);
        return sample.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyList<TrendingTopic>> GetRelatedAsync(TrendingTopic topic, int count = 6, CancellationToken ct = default)
    {
        var snapshot = await GetSnapshotAsync(ct).ConfigureAwait(false);

        var sameCategory = snapshot.Topics
            .Where(t => t.Id != topic.Id && string.Equals(t.CategorySlug, topic.CategorySlug, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var keywords = Tokenize(topic.Title);
        var scored = sameCategory
            .Select(t => new
            {
                Topic = t,
                Score = keywords.Count(k => t.Title.Contains(k, StringComparison.OrdinalIgnoreCase))
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Topic.PublishedAt)
            .Select(x => x.Topic)
            .ToList();

        if (scored.Count < count)
        {
            var others = snapshot.Topics
                .Where(t => t.Id != topic.Id && !scored.Any(s => s.Id == t.Id))
                .OrderByDescending(t => t.PublishedAt)
                .Take(count - scored.Count);
            scored.AddRange(others);
        }

        return scored.Take(count).ToList();
    }

    private static string[] Tokenize(string text) =>
        text.Split(new[] { ' ', ',', '.', ':', ';', '-', '–', '(', ')', '"', '\'', '/' },
                   StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(w => w.Length > 3)
            .Take(8)
            .ToArray();

    internal static string Normalize(string title) =>
        new string(title.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray())
            .Trim();

    internal static string BuildId(string prefix, string seed)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
        return $"{prefix}-{Convert.ToHexString(bytes)[..16].ToLowerInvariant()}";
    }
}

/// <summary>Tracks how many topics each category currently holds.</summary>
public interface ICategoryCountProvider
{
    IReadOnlyList<CategoryInfo> GetCategories();
    Task RefreshAsync(TrendingSnapshot snapshot, CancellationToken ct = default);
}

public sealed class CategoryCountProvider : ICategoryCountProvider
{
    private readonly ILogger<CategoryCountProvider> _logger;
    private int[] _counts = new int[CategoryCatalog.All.Count];

    public CategoryCountProvider(ILogger<CategoryCountProvider> logger) => _logger = logger;

    public IReadOnlyList<CategoryInfo> GetCategories()
    {
        var result = new List<CategoryInfo>(CategoryCatalog.All.Count);
        for (var i = 0; i < CategoryCatalog.All.Count; i++)
        {
            var source = CategoryCatalog.All[i];
            result.Add(new CategoryInfo
            {
                Slug = source.Slug,
                Name = source.Name,
                Description = source.Description,
                Icon = source.Icon,
                Gradient = source.Gradient,
                Accent = source.Accent,
                Glyph = source.Glyph,
                TopicCount = _counts[i]
            });
        }

        return result;
    }

    public Task RefreshAsync(TrendingSnapshot snapshot, CancellationToken ct = default)
    {
        _counts = CategoryCatalog.All
            .Select(c => snapshot.Topics.Count(t => string.Equals(t.CategorySlug, c.Slug, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        _logger.LogDebug("Category counts refreshed.");
        return Task.CompletedTask;
    }
}
