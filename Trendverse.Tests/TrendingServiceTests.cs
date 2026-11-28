using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Tests;

public class TrendingServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// RSS topics inherit the category of the feed they came from; only Google Trends
    /// entries are categorised by content. The fake therefore maps items per feed.
    /// </summary>
    private static TrendingService CreateService(
        IReadOnlyDictionary<string, IReadOnlyList<FeedItem>> rssItemsByCategory,
        IReadOnlyList<TrendEntry> trendEntries,
        IReadOnlyList<TrendingTopic> sampleTopics,
        bool rssThrows = false,
        IReadOnlyList<GdeltArticle>? gdeltArticles = null,
        bool gdeltThrows = false)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        return new TrendingService(
            new FakeRssFeedService(rssItemsByCategory, rssThrows),
            new FakeGoogleTrendsService(trendEntries),
            new FakeGdeltService(gdeltArticles ?? Array.Empty<GdeltArticle>(), gdeltThrows),
            new FakeSampleDataProvider(sampleTopics),
            new FakeCategoryCountProvider(),
            cache,
            NullLogger<TrendingService>.Instance);
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<FeedItem>> ByCategory(params (string Category, FeedItem[] Items)[] groups) =>
        groups.ToDictionary(
            g => g.Category,
            g => (IReadOnlyList<FeedItem>)g.Items);

    [Fact]
    public async Task GetSnapshot_AggregatesRssAndGoogleTrendsTopics()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(
                ("technology", new[] { new FeedItem("Rss story", "https://example.com/a", "Rss description", Now.AddMinutes(-5), "Example", null) })),
            trendEntries:
            [
                new TrendEntry("Trending term", "2000+", 1, Now, "Related title", "https://example.com/b", "Example", null)
            ],
            sampleTopics: []);

        var snapshot = await service.GetSnapshotAsync();

        Assert.True(snapshot.IsLive);
        Assert.Equal(2, snapshot.Topics.Count);
        Assert.Contains("Google Trends", snapshot.LiveSources);
        Assert.Contains("Example", snapshot.Topics.Select(t => t.Source));
        Assert.Null(snapshot.Message);
        Assert.Empty(snapshot.FailedSources);
    }

    [Fact]
    public async Task GetSnapshot_DeduplicatesTopicsWithTheSameTitle()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(
                ("india-news", new[] { new FeedItem("Same story", "https://example.com/a", null, Now.AddMinutes(-10), "Example", null) }),
                ("world-news", new[] { new FeedItem("Same story", "https://example.com/b", null, Now.AddMinutes(-1), "Other", null) })),
            trendEntries: [],
            sampleTopics: []);

        var snapshot = await service.GetSnapshotAsync();

        Assert.Single(snapshot.Topics);
        // The most recent occurrence wins.
        Assert.Equal("Other", snapshot.Topics[0].Source);
    }

    [Fact]
    public async Task GetSnapshot_RecordsFailedSourcesAndFallsBackToSamples()
    {
        var sample = new TrendingTopic
        {
            Id = "sample-1",
            Title = "Sample entry",
            Source = "TRENDVERSE",
            Category = "World News",
            CategorySlug = "world-news",
            PublishedAt = Now,
            Url = "https://example.com/sample",
            Origin = "Sample",
            IsLive = false
        };

        var service = CreateService(rssItemsByCategory: ByCategory(), trendEntries: [], sampleTopics: [sample], rssThrows: true);

        var snapshot = await service.GetSnapshotAsync();

        Assert.False(snapshot.IsLive);
        Assert.Single(snapshot.Topics);
        Assert.False(snapshot.Topics[0].IsLive);
        Assert.NotNull(snapshot.Message);
        Assert.NotEmpty(snapshot.FailedSources);
    }

    [Fact]
    public async Task GetTop_PutsRealRankSignalsFirst()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(
                ("technology", new[] { new FeedItem("Recent rss story", "https://example.com/a", null, Now, "Example", null) })),
            trendEntries:
            [
                new TrendEntry("Ranked term", "500+", 3, Now.AddMinutes(-60), null, null, "Example", null)
            ],
            sampleTopics: []);

        var top = await service.GetTopAsync(10);

        Assert.Equal(2, top.Count);
        Assert.Equal("Ranked term", top[0].Title);
        Assert.Equal(3, top[0].Rank);
    }

    [Fact]
    public async Task GetPopular_OnlyReturnsTopicsWithAPopularitySignal()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(
                ("technology", new[] { new FeedItem("No signal story", "https://example.com/a", null, Now, "Example", null) })),
            trendEntries:
            [
                new TrendEntry("Signal term", "500+", 2, Now, null, null, "Example", null)
            ],
            sampleTopics: []);

        var popular = await service.GetPopularAsync(10);

        Assert.Single(popular);
        Assert.Equal("Signal term", popular[0].Title);
        Assert.True(popular[0].HasPopularitySignal);
    }

    [Fact]
    public async Task Search_MatchesAllTermsAndFiltersByCategory()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(
                ("india-news", new[] { new FeedItem("India wins the world cup", "https://example.com/a", "Cricket final", Now, "Example", null) }),
                ("technology", new[] { new FeedItem("Google unveils new AI model", "https://example.com/b", "Machine learning", Now.AddMinutes(-1), "Example", null) }),
                ("business-finance", new[] { new FeedItem("Sensex market rally today", "https://example.com/c", "Business finance", Now.AddMinutes(-2), "Example", null) })),
            trendEntries: [],
            sampleTopics: []);

        var result = await service.SearchAsync("india", null, "latest");
        Assert.Single(result.Results);

        var multi = await service.SearchAsync("india world", null, "latest");
        Assert.Single(multi.Results);

        var none = await service.SearchAsync("zzzqqq", null, "latest");
        Assert.Empty(none.Results);
        Assert.Equal(0, none.TotalCount);

        var byCategory = await service.SearchAsync(null, "business-finance", "latest");
        Assert.Single(byCategory.Results);
        Assert.Equal("Sensex market rally today", byCategory.Results[0].Title);
    }

    [Fact]
    public async Task Search_SortByPopularity_PrioritisesTopicsWithRealSignals()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(
                ("technology", new[] { new FeedItem("Plain newest story", "https://example.com/a", null, Now, "Example", null) })),
            trendEntries:
            [
                new TrendEntry("Older but ranked term", "900+", 1, Now.AddHours(-5), null, null, "Example", null)
            ],
            sampleTopics: []);

        var result = await service.SearchAsync(null, null, "popularity");

        Assert.Equal(2, result.Results.Count);
        Assert.Equal("Older but ranked term", result.Results[0].Title);
    }

    [Fact]
    public async Task GetByCategory_ReturnsOnlyThatCategory()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(
                ("cricket", new[] { new FeedItem("Cricket match", "https://example.com/a", null, Now, "Example", null) })),
            trendEntries:
            [
                new TrendEntry("AI model release", "100+", 4, Now, null, null, "Example", null)
            ],
            sampleTopics: []);

        var cricket = await service.GetByCategoryAsync("cricket");
        Assert.NotEmpty(cricket);
        Assert.All(cricket, t => Assert.Equal("cricket", t.CategorySlug));

        var ai = await service.GetByCategoryAsync("artificial-intelligence");
        Assert.NotEmpty(ai);
        Assert.All(ai, t => Assert.Equal("artificial-intelligence", t.CategorySlug));
    }

    [Fact]
    public async Task GetSnapshot_IncludesGdeltArticlesWithoutPopularitySignals()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(),
            trendEntries:
            [
                new TrendEntry("Trending term", "200+", 1, Now, null, null, "Example", null)
            ],
            sampleTopics: [],
            gdeltArticles:
            [
                new GdeltArticle("Global wire story", "https://wire.example.com/a", "wire.example.com", Now, "English", null)
            ]);

        var snapshot = await service.GetSnapshotAsync();

        Assert.Contains("GDELT", snapshot.LiveSources);
        var gdeltTopic = Assert.Single(snapshot.Topics, t => t.Origin == "GDELT");
        Assert.Equal("Global wire story", gdeltTopic.Title);
        Assert.Equal("wire.example.com", gdeltTopic.Source);
        // GDELT publishes no popularity figures, so none may be invented.
        Assert.False(gdeltTopic.HasPopularitySignal);
        Assert.Null(gdeltTopic.Traffic);
        Assert.Null(gdeltTopic.Rank);
    }

    [Fact]
    public async Task GetSnapshot_RecordsGdeltFailureWithoutBreakingOtherSources()
    {
        var service = CreateService(
            rssItemsByCategory: ByCategory(
                ("technology", new[] { new FeedItem("Rss story", "https://example.com/a", null, Now, "Example", null) })),
            trendEntries:
            [
                new TrendEntry("Trending term", "200+", 1, Now, null, null, "Example", null)
            ],
            sampleTopics: [],
            gdeltThrows: true);

        var snapshot = await service.GetSnapshotAsync();

        Assert.True(snapshot.IsLive);
        Assert.Contains("GDELT", snapshot.FailedSources);
        Assert.Contains("Google Trends", snapshot.LiveSources);
        Assert.Equal(2, snapshot.Topics.Count);
    }

    [Fact]
    public async Task GetById_ReturnsNullForUnknownIds()
    {
        var service = CreateService(rssItemsByCategory: ByCategory(), trendEntries: [], sampleTopics: []);

        Assert.Null(await service.GetByIdAsync("does-not-exist"));
    }

    private sealed class FakeRssFeedService : IRssFeedService
    {
        private readonly IReadOnlyDictionary<string, IReadOnlyList<FeedItem>> _itemsByCategory;
        private readonly bool _throws;

        public FakeRssFeedService(IReadOnlyDictionary<string, IReadOnlyList<FeedItem>> itemsByCategory, bool throws)
        {
            _itemsByCategory = itemsByCategory;
            _throws = throws;
        }

        public Task<IReadOnlyList<FeedItem>> FetchAsync(FeedSource source, CancellationToken ct = default)
        {
            if (_throws) throw new HttpRequestException("feed unavailable");

            return Task.FromResult(_itemsByCategory.TryGetValue(source.CategorySlug, out var items)
                ? items
                : Array.Empty<FeedItem>());
        }
    }

    private sealed class FakeGoogleTrendsService : IGoogleTrendsService
    {
        private readonly IReadOnlyList<TrendEntry> _entries;

        public FakeGoogleTrendsService(IReadOnlyList<TrendEntry> entries) => _entries = entries;

        public Task<IReadOnlyList<TrendEntry>> GetTrendingAsync(string geo = "IN", CancellationToken ct = default)
            => Task.FromResult(_entries);
    }

    private sealed class FakeGdeltService : IGdeltService
    {
        private readonly IReadOnlyList<GdeltArticle> _articles;
        private readonly bool _throws;

        public FakeGdeltService(IReadOnlyList<GdeltArticle> articles, bool throws)
        {
            _articles = articles;
            _throws = throws;
        }

        public Task<IReadOnlyList<GdeltArticle>> SearchAsync(string query, int maxRecords = 20, CancellationToken ct = default)
        {
            if (_throws) throw new HttpRequestException("gdelt unavailable");

            return Task.FromResult(_articles);
        }
    }

    private sealed class FakeSampleDataProvider : ISampleDataProvider
    {
        private readonly IReadOnlyList<TrendingTopic> _topics;

        public FakeSampleDataProvider(IReadOnlyList<TrendingTopic> topics) => _topics = topics;

        public Task<IReadOnlyList<TrendingTopic>> GetTopicsAsync(CancellationToken ct = default)
            => Task.FromResult(_topics);

        public Task<IReadOnlyList<NewsArticle>> GetArticlesAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<NewsArticle>>(Array.Empty<NewsArticle>());
    }

    private sealed class FakeCategoryCountProvider : ICategoryCountProvider
    {
        public IReadOnlyList<CategoryInfo> GetCategories() => CategoryCatalog.All;

        public Task RefreshAsync(TrendingSnapshot snapshot, CancellationToken ct = default) => Task.CompletedTask;
    }
}
