using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Tests;

public class NewsServiceTests
{
    private static NewsArticle Article(string id, string slug) => new()
    {
        Id = id,
        Title = $"Article {id}",
        Source = "Example",
        Url = $"https://example.com/{id}",
        Category = slug,
        CategorySlug = slug,
        PublishedAt = DateTimeOffset.UtcNow
    };

    private static StubTrendingService Stub(params NewsArticle[] articles) => new() { Articles = articles };

    [Fact]
    public async Task GetLatestAsync_ClampsTheCountToAtLeastOne()
    {
        var news = new NewsService(Stub(Article("a", "cricket")));

        var result = await news.GetLatestAsync(0);

        Assert.Single(result);
    }

    [Fact]
    public async Task GetLatestAsync_ClampsTheCountToAtMostOneHundred()
    {
        var articles = Enumerable.Range(1, 150).Select(i => Article($"a{i}", "cricket")).ToArray();
        var news = new NewsService(Stub(articles));

        var result = await news.GetLatestAsync(500);

        Assert.Equal(100, result.Count);
    }

    [Fact]
    public async Task GetLatestAsync_ReturnsTheArticlesInSnapshotOrder()
    {
        var news = new NewsService(Stub(Article("a1", "cricket"), Article("a2", "technology")));

        var result = await news.GetLatestAsync(20);

        Assert.Equal(new[] { "a1", "a2" }, result.Select(a => a.Id));
    }

    [Fact]
    public async Task GetByCategoryAsync_MatchesTheSlugCaseInsensitively()
    {
        var news = new NewsService(Stub(
            Article("a1", "cricket"),
            Article("a2", "technology")));

        var result = await news.GetByCategoryAsync("Cricket", 20);

        Assert.Equal("a1", Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetByCategoryAsync_ReturnsNothingForAnUnknownCategory()
    {
        var news = new NewsService(Stub(Article("a1", "cricket")));

        var result = await news.GetByCategoryAsync("gaming", 20);

        Assert.Empty(result);
    }
}

public class CategoryCountProviderTests
{
    private static TrendingTopic Topic(string id, string slug) => new()
    {
        Id = id,
        Title = $"Topic {id}",
        Source = "Example",
        Url = $"https://example.com/{id}",
        Category = slug,
        CategorySlug = slug,
        PublishedAt = DateTimeOffset.UtcNow,
        Origin = "RSS"
    };

    private static CategoryCountProvider Create() =>
        new(NullLogger<CategoryCountProvider>.Instance);

    [Fact]
    public void GetCategories_ReturnsEveryCatalogCategory()
    {
        var categories = Create().GetCategories();

        Assert.Equal(18, categories.Count);
        Assert.All(categories, c => Assert.NotEmpty(c.Slug));
    }

    [Fact]
    public async Task RefreshAsync_CountsTheTopicsPerCategory()
    {
        var provider = Create();

        await provider.RefreshAsync(new TrendingSnapshot
        {
            Topics = new[]
            {
                Topic("t1", "cricket"),
                Topic("t2", "cricket"),
                Topic("t3", "technology")
            },
            Articles = Array.Empty<NewsArticle>(),
            GeneratedAt = DateTimeOffset.UtcNow,
            IsLive = true,
            LiveSources = Array.Empty<string>()
        });

        var categories = provider.GetCategories();

        Assert.Equal(2, categories.Single(c => c.Slug == "cricket").TopicCount);
        Assert.Equal(1, categories.Single(c => c.Slug == "technology").TopicCount);
        Assert.Equal(0, categories.Single(c => c.Slug == "gaming").TopicCount);
    }

    [Fact]
    public async Task RefreshAsync_IgnoresTheCaseOfTheCategorySlug()
    {
        var provider = Create();

        await provider.RefreshAsync(new TrendingSnapshot
        {
            Topics = new[] { Topic("t1", "Cricket") },
            Articles = Array.Empty<NewsArticle>(),
            GeneratedAt = DateTimeOffset.UtcNow,
            IsLive = true,
            LiveSources = Array.Empty<string>()
        });

        Assert.Equal(1, provider.GetCategories().Single(c => c.Slug == "cricket").TopicCount);
    }
}

public class SampleDataProviderTests
{
    private static SampleDataProvider Create(string contentRoot) =>
        new(new FakeWebHostEnvironment { ContentRootPath = contentRoot },
            NullLogger<SampleDataProvider>.Instance);

    /// <summary>Locates the web project so the bundled dataset can be exercised for real.</summary>
    private static string BundledContentRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "Trendverse.Web");
            if (Directory.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the Trendverse.Web project directory.");
    }

    [Fact]
    public async Task GetTopicsAsync_LoadsTheBundledSampleDataset()
    {
        var provider = Create(BundledContentRoot());

        var topics = await provider.GetTopicsAsync();

        Assert.NotEmpty(topics);
    }

    [Fact]
    public async Task GetTopicsAsync_MarksEveryTopicAsSampleContent()
    {
        var provider = Create(BundledContentRoot());

        var topics = await provider.GetTopicsAsync();

        Assert.All(topics, t =>
        {
            Assert.Equal("Sample", t.Origin);
            Assert.False(t.IsLive);
        });
    }

    [Fact]
    public async Task GetTopicsAsync_ReturnsNothingWhenTheDatasetIsMissing()
    {
        var provider = Create(Path.Combine(Path.GetTempPath(), "trendverse-missing-" + Guid.NewGuid().ToString("N")));

        var topics = await provider.GetTopicsAsync();

        Assert.Empty(topics);
    }

    [Fact]
    public async Task GetTopicsAsync_CachesTheLoadedDataset()
    {
        var provider = Create(BundledContentRoot());

        var first = await provider.GetTopicsAsync();
        var second = await provider.GetTopicsAsync();

        Assert.Same(first, second);
    }

    [Fact]
    public async Task GetArticlesAsync_MirrorsTheTopicsAsOfflineArticles()
    {
        var provider = Create(BundledContentRoot());

        var topics = await provider.GetTopicsAsync();
        var articles = await provider.GetArticlesAsync();

        Assert.Equal(topics.Count, articles.Count);
        Assert.Equal(topics.Select(t => t.Id), articles.Select(a => a.Id));
        Assert.All(articles, a => Assert.False(a.IsLive));
    }

    private sealed class FakeWebHostEnvironment : Microsoft.AspNetCore.Hosting.IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string WebRootPath { get; set; } = string.Empty;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "Trendverse.Tests";
    }
}

public class TrendingRefreshServiceTests
{
    private static TrendingRefreshService Create(
        CountingTrendingService trending,
        StubWeeklyRoundupService? roundup = null,
        StubTrendVelocityService? velocity = null,
        StubIndexNowService? indexNow = null) =>
        new(
            trending,
            roundup ?? new StubWeeklyRoundupService(),
            velocity ?? new StubTrendVelocityService(),
            TestSeo.Create(),
            indexNow ?? new StubIndexNowService(),
            NullLogger<TrendingRefreshService>.Instance);

    private static async Task WaitForCallsAsync(CountingTrendingService trending, int atLeast)
    {
        for (var i = 0; i < 200 && trending.SnapshotCalls < atLeast; i++)
            await Task.Delay(25);
    }

    [Fact]
    public async Task StartAsync_PollsTheTrendingService()
    {
        var trending = new CountingTrendingService();
        var service = Create(trending);

        await service.StartAsync(CancellationToken.None);
        try
        {
            await WaitForCallsAsync(trending, 1);
            Assert.True(trending.SnapshotCalls >= 1);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task StartAsync_FoldsEverySnapshotIntoTheVelocityHistory()
    {
        var trending = new CountingTrendingService();
        var velocity = new StubTrendVelocityService();
        var service = Create(trending, velocity: velocity);

        await service.StartAsync(CancellationToken.None);
        try
        {
            await WaitForCallsAsync(trending, 1);
            Assert.NotEmpty(velocity.Recorded);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task StartAsync_DoesNotPingIndexNowWhileTheFeatureIsOff()
    {
        var trending = new CountingTrendingService();
        var indexNow = new StubIndexNowService { IsEnabled = false };
        var service = Create(trending, indexNow: indexNow);

        await service.StartAsync(CancellationToken.None);
        try
        {
            await WaitForCallsAsync(trending, 1);
            Assert.Empty(indexNow.SubmittedUrls);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task StartAsync_PingsIndexNowWithIndexableUrlsOnceTheFeatureIsOn()
    {
        var trending = new CountingTrendingService();
        var indexNow = new StubIndexNowService { IsEnabled = true };
        var service = Create(trending, indexNow: indexNow);

        await service.StartAsync(CancellationToken.None);
        try
        {
            for (var i = 0; i < 200 && indexNow.SubmittedUrls.Count == 0; i++)
                await Task.Delay(25);

            Assert.Contains(indexNow.SubmittedUrls, u => u.EndsWith("/movers", StringComparison.Ordinal));
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task StartAsync_SwallowsSourceFailuresInsteadOfCrashing()
    {
        var trending = new CountingTrendingService { ThrowOnSnapshot = true };
        var service = Create(trending);

        await service.StartAsync(CancellationToken.None);
        try
        {
            await WaitForCallsAsync(trending, 1);
            Assert.True(trending.SnapshotCalls >= 1);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task StopAsync_CancelsThePollingLoopCleanly()
    {
        var trending = new CountingTrendingService();
        var service = Create(trending);

        await service.StartAsync(CancellationToken.None);
        await WaitForCallsAsync(trending, 1);

        await service.StopAsync(CancellationToken.None);

        var callsAfterStop = trending.SnapshotCalls;
        await Task.Delay(100);
        Assert.Equal(callsAfterStop, trending.SnapshotCalls);
    }
}
