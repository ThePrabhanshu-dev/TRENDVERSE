using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Tests;

/// <summary>
/// Covers the parts of the aggregator that the topic-level tests in
/// <see cref="TrendingServiceTests"/> leave untouched: related-topic scoring,
/// lookup by id (including the sample fallback) and snapshot caching.
/// </summary>
public class TrendingServiceRelatedTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);

    private static TrendingService Create(
        IReadOnlyDictionary<string, IReadOnlyList<FeedItem>> rssItemsByFeed,
        IReadOnlyList<TrendingTopic>? sampleTopics = null,
        IMemoryCache? cache = null)
    {
        return new TrendingService(
            new StubRss(rssItemsByFeed),
            new StubTrends(),
            new StubGdelt(),
            new StubSamples(sampleTopics ?? Array.Empty<TrendingTopic>()),
            new StubCategoryCounts(),
            cache ?? new MemoryCache(new MemoryCacheOptions()),
            NullLogger<TrendingService>.Instance);
    }

    private static FeedItem Item(string title, string url, int minutesAgo = 0) =>
        new(title, url, null, Now.AddMinutes(-minutesAgo), "BBC Cricket", null);

    private static IReadOnlyDictionary<string, IReadOnlyList<FeedItem>> Feeds(params (string Feed, FeedItem[] Items)[] groups) =>
        groups.ToDictionary(g => g.Feed, g => (IReadOnlyList<FeedItem>)g.Items);

    [Fact]
    public async Task GetRelatedAsync_ExcludesTheTopicItselfAndPrefersTheSameCategory()
    {
        var service = Create(Feeds(
            ("BBC Cricket", new[]
            {
                Item("Cricket match highlights", "https://example.com/1", 3),
                Item("Cricket cricket cricket", "https://example.com/2", 2)
            }),
            ("BBC Sport", new[]
            {
                Item("Gaming console launch", "https://example.com/3", 1)
            })));

        var snapshot = await service.GetSnapshotAsync();
        var subject = snapshot.Topics.First(t => t.Title == "Cricket match highlights");

        var related = await service.GetRelatedAsync(subject, 2);

        Assert.DoesNotContain(related, t => t.Id == subject.Id);
        Assert.Equal("Cricket cricket cricket", related[0].Title);
    }

    [Fact]
    public async Task GetRelatedAsync_FillsUpWithOtherCategoriesWhenTheCategoryHasTooFewTopics()
    {
        var service = Create(Feeds(
            ("BBC Cricket", new[]
            {
                Item("Cricket match highlights", "https://example.com/1", 3)
            }),
            ("BBC Sport", new[]
            {
                Item("Gaming console launch", "https://example.com/2", 2),
                Item("Sports season preview", "https://example.com/3", 1)
            })));

        var snapshot = await service.GetSnapshotAsync();
        var subject = snapshot.Topics.First(t => t.Title == "Cricket match highlights");

        var related = await service.GetRelatedAsync(subject, 6);

        // Neither topic shares the cricket category, so both are used as fillers.
        Assert.Equal(2, related.Count);
        Assert.DoesNotContain(related, t => t.Id == subject.Id);
        Assert.Equal("Sports season preview", related[0].Title);
    }

    [Fact]
    public async Task GetRelatedAsync_ReturnsNothingWhenTheTopicIsTheOnlyOne()
    {
        var service = Create(Feeds(("BBC Cricket", new[] { Item("Cricket match highlights", "https://example.com/1") })));

        var snapshot = await service.GetSnapshotAsync();

        Assert.Empty(await service.GetRelatedAsync(snapshot.Topics[0], 6));
    }

    [Fact]
    public async Task GetByIdAsync_FindsALiveTopicByItsId()
    {
        var service = Create(Feeds(("BBC Cricket", new[] { Item("Cricket match highlights", "https://example.com/1") })));

        var snapshot = await service.GetSnapshotAsync();

        var found = await service.GetByIdAsync(snapshot.Topics[0].Id);

        Assert.NotNull(found);
        Assert.Equal("Cricket match highlights", found!.Title);
    }

    [Fact]
    public async Task GetByIdAsync_FallsBackToTheSampleDatasetForAnUnknownLiveId()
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

        var service = Create(Feeds(), new[] { sample });

        var found = await service.GetByIdAsync("sample-1");

        Assert.NotNull(found);
        Assert.Equal("Sample entry", found!.Title);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullForABlankOrUnknownId()
    {
        var service = Create(Feeds());

        Assert.Null(await service.GetByIdAsync("   "));
        Assert.Null(await service.GetByIdAsync("does-not-exist"));
    }

    [Fact]
    public async Task GetSnapshotAsync_CachesTheSnapshotSoSourcesAreOnlyPolledOnce()
    {
        var rss = new StubRss(Feeds(("BBC Cricket", new[] { Item("Cricket match highlights", "https://example.com/1") })));

        var service = new TrendingService(
            rss,
            new StubTrends(),
            new StubGdelt(),
            new StubSamples(Array.Empty<TrendingTopic>()),
            new StubCategoryCounts(),
            new MemoryCache(new MemoryCacheOptions()),
            NullLogger<TrendingService>.Instance);

        var first = await service.GetSnapshotAsync();
        var second = await service.GetSnapshotAsync();

        Assert.Same(first, second);
        Assert.Equal(FeedSources.All.Count, rss.CallCount);
    }

    [Theory]
    [InlineData("  Cricket World Cup!  ", "cricket world cup")]
    [InlineData("AI & ML", "ai  ml")]
    [InlineData("Sprint-3 results", "sprint3 results")]
    public void Normalize_KeepsOnlyLettersDigitsAndSpaces(string title, string expected)
    {
        Assert.Equal(expected, TrendingService.Normalize(title));
    }

    [Fact]
    public void BuildId_IsPrefixedDeterministicAndUniquePerSeed()
    {
        var id = TrendingService.BuildId("rss", "https://example.com/a");

        Assert.StartsWith("rss-", id);
        Assert.Equal(id, TrendingService.BuildId("rss", "https://example.com/a"));
        Assert.NotEqual(id, TrendingService.BuildId("rss", "https://example.com/b"));
    }

    private sealed class StubRss : IRssFeedService
    {
        private readonly IReadOnlyDictionary<string, IReadOnlyList<FeedItem>> _itemsByFeed;

        public StubRss(IReadOnlyDictionary<string, IReadOnlyList<FeedItem>> itemsByFeed) => _itemsByFeed = itemsByFeed;

        public int CallCount { get; private set; }

        public Task<IReadOnlyList<FeedItem>> FetchAsync(FeedSource source, CancellationToken ct = default)
        {
            CallCount++;

            // Only the configured feeds publish, so every other source stays quiet.
            return Task.FromResult(_itemsByFeed.TryGetValue(source.Name, out var items)
                ? items
                : (IReadOnlyList<FeedItem>)Array.Empty<FeedItem>());
        }
    }

    private sealed class StubTrends : IGoogleTrendsService
    {
        public Task<IReadOnlyList<TrendEntry>> GetTrendingAsync(string geo = "IN", CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TrendEntry>>(Array.Empty<TrendEntry>());
    }

    private sealed class StubGdelt : IGdeltService
    {
        public Task<IReadOnlyList<GdeltArticle>> SearchAsync(string query, int maxRecords = 20, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GdeltArticle>>(Array.Empty<GdeltArticle>());
    }

    private sealed class StubSamples : ISampleDataProvider
    {
        private readonly IReadOnlyList<TrendingTopic> _topics;

        public StubSamples(IReadOnlyList<TrendingTopic> topics) => _topics = topics;

        public Task<IReadOnlyList<TrendingTopic>> GetTopicsAsync(CancellationToken ct = default) => Task.FromResult(_topics);

        public Task<IReadOnlyList<NewsArticle>> GetArticlesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<NewsArticle>>(Array.Empty<NewsArticle>());
    }

    private sealed class StubCategoryCounts : ICategoryCountProvider
    {
        public IReadOnlyList<CategoryInfo> GetCategories() => CategoryCatalog.All;

        public Task RefreshAsync(TrendingSnapshot snapshot, CancellationToken ct = default) => Task.CompletedTask;
    }
}
