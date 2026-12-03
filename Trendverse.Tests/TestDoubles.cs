using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Tests;

/// <summary>
/// Builds the real <see cref="SeoService"/> on top of a stub trending service so controller
/// tests exercise the production canonical/URL logic instead of a hand-written fake.
/// </summary>
internal static class TestSeo
{
    public static SeoService Create(
        StubTrendingService? trending = null,
        string siteUrl = "https://trendverse.app")
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "http";
        httpContext.Request.Host = new HostString("localhost:5268");

        return new SeoService(
            Options.Create(new SeoOptions { SiteUrl = siteUrl }),
            new HttpContextAccessor { HttpContext = httpContext },
            trending ?? new StubTrendingService(),
            NullLogger<SeoService>.Instance);
    }
}

/// <summary>
/// Records the snapshots handed to it, so tests can assert that the refresh worker folds
/// what it observed into the weekly roundup history.
/// </summary>
internal sealed class StubWeeklyRoundupService : IWeeklyRoundupService
{
    private readonly List<TrendingSnapshot> _recorded = new();

    public IReadOnlyList<TrendingSnapshot> Recorded => _recorded;

    public WeeklyRoundup Roundup { get; set; } = new()
    {
        StartDay = "2026-01-01",
        EndDay = "2026-01-07",
        DaysWithData = 0,
        SnapshotCount = 0,
        TopicCount = 0
    };

    public Task RecordAsync(TrendingSnapshot snapshot, CancellationToken ct = default)
    {
        _recorded.Add(snapshot);
        return Task.CompletedTask;
    }

    public WeeklyRoundup Build(int days = 7) => Roundup;
}

/// <summary>Counts how often the background refresh worker polled for a snapshot.</summary>
internal sealed class CountingTrendingService : ITrendingService
{
    private int _snapshotCalls;

    public bool ThrowOnSnapshot { get; set; }

    public int SnapshotCalls => Volatile.Read(ref _snapshotCalls);

    public Task<TrendingSnapshot> GetSnapshotAsync(CancellationToken ct = default)
    {
        Interlocked.Increment(ref _snapshotCalls);

        if (ThrowOnSnapshot)
            throw new HttpRequestException("source unavailable");

        return Task.FromResult(new TrendingSnapshot
        {
            Topics = Array.Empty<TrendingTopic>(),
            Articles = Array.Empty<NewsArticle>(),
            GeneratedAt = DateTimeOffset.UtcNow,
            IsLive = true,
            LiveSources = Array.Empty<string>()
        });
    }

    public Task<IReadOnlyList<TrendingTopic>> GetTopAsync(int count = 10, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TrendingTopic>>(Array.Empty<TrendingTopic>());

    public Task<IReadOnlyList<TrendingTopic>> GetByCategoryAsync(string categorySlug, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TrendingTopic>>(Array.Empty<TrendingTopic>());

    public Task<IReadOnlyList<TrendingTopic>> GetPopularAsync(int count = 10, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TrendingTopic>>(Array.Empty<TrendingTopic>());

    public Task<SearchResult> SearchAsync(string? query, string? categorySlug, string? sort, CancellationToken ct = default) =>
        Task.FromResult(new SearchResult(Array.Empty<TrendingTopic>(), 0, true, DateTimeOffset.UtcNow));

    public Task<TrendingTopic?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult<TrendingTopic?>(null);

    public Task<IReadOnlyList<TrendingTopic>> GetRelatedAsync(TrendingTopic topic, int count = 6, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TrendingTopic>>(Array.Empty<TrendingTopic>());
}
