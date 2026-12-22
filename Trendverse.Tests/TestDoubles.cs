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

/// <summary>
/// Records what the refresh worker folded into the velocity history, so the tests can
/// assert that the original-value layer is fed on every cycle.
/// </summary>
internal sealed class StubTrendVelocityService : ITrendVelocityService
{
    private readonly List<TrendingSnapshot> _recorded = new();

    public IReadOnlyList<TrendingSnapshot> Recorded => _recorded;

    public int SnapshotCount { get; set; }

    public DateTimeOffset? LastRecordedAt { get; set; }

    public Task RecordAsync(TrendingSnapshot snapshot, CancellationToken ct = default)
    {
        _recorded.Add(snapshot);
        return Task.CompletedTask;
    }

    public IReadOnlyList<TrendMover> GetMovers(int count = 12) => Array.Empty<TrendMover>();

    public IReadOnlyList<TrendMover> GetNewcomers(int count = 12) => Array.Empty<TrendMover>();

    public IReadOnlyList<TrendMover> GetCrossSource(int count = 12) => Array.Empty<TrendMover>();

    public IReadOnlyList<TrendMover> GetAll(int count = 200) => Array.Empty<TrendMover>();

    public TrendMover? Find(string? topicId) => null;
}

/// <summary>
/// An IndexNow client that never leaves the process. It records what it was asked to send
/// so tests can assert the refresh worker only pings when the feature is switched on.
/// </summary>
internal sealed class StubIndexNowService : IIndexNowService
{
    public bool IsEnabled { get; set; }

    public List<string> SubmittedUrls { get; } = new();

    public Task<int> NotifyAsync(IEnumerable<string> absoluteUrls, CancellationToken ct = default)
    {
        if (!IsEnabled)
            return Task.FromResult(0);

        SubmittedUrls.AddRange(absoluteUrls);
        return Task.FromResult(SubmittedUrls.Count);
    }
}

/// <summary>
/// An in-memory reaction tally, so controller tests do not touch the file system.
/// </summary>
internal sealed class StubReactionService : IReactionService
{
    public Dictionary<string, int> Votes { get; } = new(StringComparer.OrdinalIgnoreCase);

    public TopicReactions Get(string? topicId)
    {
        var counts = ReactionKinds.All.ToDictionary(k => k, _ => 0, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in Votes)
            counts[key] = value;

        return new TopicReactions(topicId ?? string.Empty, counts, DateTimeOffset.UnixEpoch);
    }

    public Task<TopicReactions?> VoteAsync(string? topicId, string? kind, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(topicId) || ReactionKinds.Normalize(kind) is null)
            return Task.FromResult<TopicReactions?>(null);

        var key = kind!.Trim().ToLowerInvariant();
        Votes[key] = (Votes.TryGetValue(key, out var current) ? current : 0) + 1;
        return Task.FromResult<TopicReactions?>(Get(topicId));
    }
}

/// <summary>
/// A poll that always returns the same question, so the homepage and poll page can be
/// rendered in tests without live data.
/// </summary>
internal sealed class StubDailyPollService : IDailyPollService
{
    public DailyPoll? Poll { get; set; }

    public List<string> Votes { get; } = new();

    public Task<DailyPoll?> GetTodayAsync(CancellationToken ct = default) => Task.FromResult(Poll);

    public Task<DailyPoll?> VoteAsync(string? optionId, CancellationToken ct = default)
    {
        if (Poll is null || string.IsNullOrWhiteSpace(optionId))
            return Task.FromResult<DailyPoll?>(null);

        var index = Array.FindIndex(Poll.Options, o => string.Equals(o.Id, optionId, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            return Task.FromResult<DailyPoll?>(null);

        Votes.Add(optionId!);

        var options = Poll.Options.ToArray();
        options[index] = options[index] with { Votes = options[index].Votes + 1 };
        Poll = Poll with { Options = options };

        return Task.FromResult<DailyPoll?>(Poll);
    }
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
