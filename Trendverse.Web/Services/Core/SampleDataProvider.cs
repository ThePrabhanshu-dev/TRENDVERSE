using System.Text.Json;
using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Loads the bundled offline dataset used only when every live source is unreachable.
/// Items loaded here are always flagged <c>IsLive = false</c> so the UI can label them
/// clearly as sample content rather than real trends.
/// </summary>
public interface ISampleDataProvider
{
    Task<IReadOnlyList<TrendingTopic>> GetTopicsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<NewsArticle>> GetArticlesAsync(CancellationToken ct = default);
}

public sealed class SampleDataProvider : ISampleDataProvider
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SampleDataProvider> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IReadOnlyList<TrendingTopic>? _topics;
    private IReadOnlyList<NewsArticle>? _articles;

    public SampleDataProvider(IWebHostEnvironment environment, ILogger<SampleDataProvider> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async Task<IReadOnlyList<TrendingTopic>> GetTopicsAsync(CancellationToken ct = default)
    {
        if (_topics is not null)
            return _topics;

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_topics is not null)
                return _topics;

            var path = Path.Combine(_environment.ContentRootPath, "Data", "sample-topics.json");
            if (!File.Exists(path))
            {
                _logger.LogWarning("Sample dataset not found at {Path}.", path);
                _topics = Array.Empty<TrendingTopic>();
                return _topics;
            }

            await using var stream = File.OpenRead(path);
            var items = await JsonSerializer.DeserializeAsync<List<SampleTopic>>(stream, JsonOptions, ct).ConfigureAwait(false)
                        ?? new List<SampleTopic>();

            _topics = items.Select(ToTopic).ToList();
            return _topics;
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            _logger.LogError(ex, "Unable to read the sample dataset.");
            _topics = Array.Empty<TrendingTopic>();
            return _topics;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<NewsArticle>> GetArticlesAsync(CancellationToken ct = default)
    {
        if (_articles is not null)
            return _articles;

        var topics = await GetTopicsAsync(ct).ConfigureAwait(false);
        _articles = topics.Select(t => new NewsArticle
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            Source = t.Source,
            Url = t.Url,
            Category = t.Category,
            CategorySlug = t.CategorySlug,
            PublishedAt = t.PublishedAt,
            ImageUrl = ImageUrlPolicy.Normalize(t.ImageUrl),
            IsLive = false
        }).ToList();

        return _articles;
    }

    private static TrendingTopic ToTopic(SampleTopic t) => new()
    {
        Id = t.Id,
        Title = t.Title,
        Description = t.Description,
        Source = t.Source,
        Url = t.Url,
        Category = t.Category,
        CategorySlug = t.CategorySlug,
        PublishedAt = t.PublishedAt,
        ImageUrl = ImageUrlPolicy.Normalize(t.ImageUrl),
        Traffic = t.Traffic,
        Rank = t.Rank,
        Origin = "Sample",
        IsLive = false
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class SampleTopic
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Source { get; set; } = "TRENDVERSE Sample";
        public string Url { get; set; } = "#";
        public string Category { get; set; } = "World News";
        public string CategorySlug { get; set; } = "world-news";
        public DateTimeOffset PublishedAt { get; set; } = DateTimeOffset.UtcNow;
        public string? ImageUrl { get; set; }
        public string? Traffic { get; set; }
        public int? Rank { get; set; }
    }
}
