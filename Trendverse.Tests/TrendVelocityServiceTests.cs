using Microsoft.Extensions.Logging.Abstractions;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

/// <summary>
/// Covers the layer that is original to TRENDVERSE: what the site itself observed between
/// snapshots. The sample dataset must never be recorded, movement must be derived from
/// consecutive ranks, and cross-source counts must come from distinct publishers.
/// </summary>
public class TrendVelocityServiceTests
{
    private sealed class MemoryVelocityStore : ITrendVelocityStore
    {
        public TrendVelocityState State { get; private set; } = new();

        public int SaveCount { get; private set; }

        public TrendVelocityState Load() => State;

        public bool Save(TrendVelocityState state)
        {
            State = state;
            SaveCount++;
            return true;
        }
    }

    private static TrendVelocityService Create(MemoryVelocityStore store, DateTimeOffset? now = null) =>
        new(store, new FixedTimeProvider(now ?? new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero)),
            NullLogger<TrendVelocityService>.Instance);

    private static TrendingTopic Topic(
        string id,
        string title,
        string source,
        int? rank = null,
        string? traffic = null,
        DateTimeOffset? publishedAt = null) => new()
    {
        Id = id,
        Title = title,
        Source = source,
        Url = $"https://example.com/{id}",
        Category = "Technology",
        CategorySlug = "technology",
        Rank = rank,
        Traffic = traffic,
        PublishedAt = publishedAt ?? new DateTimeOffset(2026, 3, 1, 11, 0, 0, TimeSpan.Zero),
        Origin = "RSS"
    };

    private static TrendingSnapshot Snapshot(DateTimeOffset at, params TrendingTopic[] topics) => Snapshot(at, true, topics);

    private static TrendingSnapshot Snapshot(DateTimeOffset at, bool isLive, params TrendingTopic[] topics) => new()
    {
        Topics = topics,
        Articles = Array.Empty<NewsArticle>(),
        GeneratedAt = at,
        IsLive = isLive,
        LiveSources = new[] { "Example" }
    };

    [Fact]
    public async Task SampleSnapshots_AreNeverRecorded()
    {
        var store = new MemoryVelocityStore();
        var service = Create(store);

        var sample = Snapshot(
            new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero),
            isLive: false,
            Topic("a", "Alpha", "Example", rank: 3));

        await service.RecordAsync(sample);

        Assert.Empty(service.GetAll());
        Assert.Equal(0, service.SnapshotCount);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task FirstSnapshot_RecordsTheStartingPositionWithNoMovement()
    {
        var service = Create(new MemoryVelocityStore());

        await service.RecordAsync(Snapshot(
            new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero),
            Topic("a", "Alpha", "Example", rank: 5)));

        var mover = Assert.Single(service.GetAll());

        Assert.Equal("a", mover.TopicId);
        Assert.Equal(5, mover.Rank);
        Assert.Null(mover.PreviousRank);
        Assert.Null(mover.RankDelta);
        Assert.Equal(1, mover.ObservationCount);
    }

    [Fact]
    public async Task ClimbingIsAPositiveDelta_WhenTheRankNumberGetsSmaller()
    {
        var service = Create(new MemoryVelocityStore());
        var at = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

        await service.RecordAsync(Snapshot(at, Topic("a", "Alpha", "Example", rank: 9)));
        await service.RecordAsync(Snapshot(at.AddMinutes(5), Topic("a", "Alpha", "Example", rank: 4)));

        var mover = service.Find("a");

        Assert.NotNull(mover);
        Assert.Equal(4, mover!.Rank);
        Assert.Equal(9, mover.PreviousRank);
        Assert.Equal(5, mover.RankDelta);
        Assert.True(mover.IsRising);
        Assert.Equal(2, mover.ObservationCount);
    }

    [Fact]
    public async Task FallingIsANegativeDelta_WhenTheRankNumberGetsLarger()
    {
        var service = Create(new MemoryVelocityStore());
        var at = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

        await service.RecordAsync(Snapshot(at, Topic("a", "Alpha", "Example", rank: 2)));
        await service.RecordAsync(Snapshot(at.AddMinutes(5), Topic("a", "Alpha", "Example", rank: 7)));

        var mover = service.Find("a");

        Assert.NotNull(mover);
        Assert.Equal(-5, mover!.RankDelta);
        Assert.False(mover.IsRising);
    }

    [Fact]
    public async Task RankMovementIgnoresSnapshotsWhereTheSourcePublishedNoRank()
    {
        var service = Create(new MemoryVelocityStore());
        var at = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

        await service.RecordAsync(Snapshot(at, Topic("a", "Alpha", "Example", rank: 8)));
        await service.RecordAsync(Snapshot(at.AddMinutes(5), Topic("a", "Alpha", "Example", rank: null)));
        await service.RecordAsync(Snapshot(at.AddMinutes(10), Topic("a", "Alpha", "Example", rank: 6)));

        var mover = service.Find("a");

        Assert.NotNull(mover);
        Assert.Equal(8, mover!.PreviousRank);
        Assert.Equal(2, mover.RankDelta);
    }

    [Fact]
    public async Task TheSameHeadlineFromSeveralPublishersIsOneStoryWithACrossSourceCount()
    {
        var service = Create(new MemoryVelocityStore());

        await service.RecordAsync(Snapshot(
            new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero),
            Topic("a", "Alpha launches new phone", "Publisher One", rank: 3),
            Topic("b", "Alpha launches new phone", "Publisher Two", rank: 4),
            Topic("c", "Alpha launches new phone", "Publisher Three", rank: 6)));

        // The ids differ but the headline is identical, so this is one story carried by three publishers.
        Assert.Single(service.GetAll());

        var mover = service.GetAll()[0];

        Assert.Equal(3, mover.SourceCount);
        Assert.Equal(1, mover.ObservationCount);
        Assert.Contains("Publisher One", mover.Observations[0].Source);
    }

    [Fact]
    public async Task CrossSourceIsOrderedByPublisherCount()
    {
        var service = Create(new MemoryVelocityStore());

        await service.RecordAsync(Snapshot(
            new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero),
            Topic("a", "Alpha", "One"),
            Topic("b", "Beta", "One"),
            Topic("b2", "Beta", "Two"),
            Topic("b3", "Beta", "Three")));

        var widest = service.GetCrossSource(5).First();

        Assert.Equal("Beta", widest.Title);
        Assert.Equal(3, widest.SourceCount);
    }

    [Fact]
    public async Task NewcomersAreOrderedByFirstSeenDescending()
    {
        var service = Create(new MemoryVelocityStore());
        var at = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

        await service.RecordAsync(Snapshot(at, Topic("a", "Alpha", "One")));
        await service.RecordAsync(Snapshot(at.AddMinutes(5), Topic("b", "Beta", "One")));

        var newcomers = service.GetNewcomers(10);

        Assert.Equal("Beta", newcomers[0].Title);
        Assert.Equal("Alpha", newcomers[1].Title);
    }

    [Fact]
    public async Task MoversPutTheBiggestClimbFirst()
    {
        var service = Create(new MemoryVelocityStore());
        var at = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

        await service.RecordAsync(Snapshot(
            at,
            Topic("a", "Alpha", "One", rank: 10),
            Topic("b", "Beta", "One", rank: 10)));
        await service.RecordAsync(Snapshot(
            at.AddMinutes(5),
            Topic("a", "Alpha", "One", rank: 9),
            Topic("b", "Beta", "One", rank: 2)));

        var movers = service.GetMovers(10);

        Assert.Equal("Beta", movers[0].Title);
        Assert.Equal(8, movers[0].RankDelta);
    }

    [Fact]
    public async Task StoriesOlderThanTheRetentionWindowAreDropped()
    {
        var store = new MemoryVelocityStore();
        var start = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

        var first = Create(store, start);
        await first.RecordAsync(Snapshot(start, Topic("a", "Alpha", "One")));

        // A fresh service reading the same file four days later must have forgotten the story.
        var later = Create(store, start.AddDays(4));
        await later.RecordAsync(Snapshot(start.AddDays(4), Topic("b", "Beta", "One")));

        var tracked = later.GetAll();

        Assert.Single(tracked);
        Assert.Equal("Beta", tracked[0].Title);
    }

    [Fact]
    public async Task ObservationsPerStoryAreBounded()
    {
        var service = Create(new MemoryVelocityStore());
        var at = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

        for (var i = 0; i < TrendVelocityService.MaxObservationsPerTrack + 10; i++)
        {
            await service.RecordAsync(Snapshot(at.AddMinutes(i), Topic("a", "Alpha", "One", rank: 5)));
        }

        var mover = service.Find("a");

        Assert.NotNull(mover);
        Assert.Equal(TrendVelocityService.MaxObservationsPerTrack, mover!.ObservationCount);
    }

    [Fact]
    public async Task HistorySurvivesARestartBecauseItIsReadFromTheStore()
    {
        var store = new MemoryVelocityStore();
        var at = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

        await Create(store).RecordAsync(Snapshot(at, Topic("a", "Alpha", "One", rank: 4)));

        // A brand new instance, as after a process restart, must serve the saved history.
        var restarted = Create(store);

        var mover = restarted.Find("a");

        Assert.NotNull(mover);
        Assert.Equal(4, mover!.Rank);
    }

    [Fact]
    public void FindReturnsNull_ForAnUnknownOrEmptyId()
    {
        var service = Create(new MemoryVelocityStore());

        Assert.Null(service.Find("nope"));
        Assert.Null(service.Find(null));
        Assert.Null(service.Find("   "));
    }

    [Fact]
    public async Task CountsAreClampedToSaneBounds()
    {
        var service = Create(new MemoryVelocityStore());

        await service.RecordAsync(Snapshot(
            new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero),
            Topic("a", "Alpha", "Example", rank: 4)));

        Assert.Single(service.GetMovers(0));
        Assert.Single(service.GetMovers(-5));
        Assert.Single(service.GetAll(1_000_000));
    }
}

/// <summary>A clock that does not move, so retention and "first seen" assertions are exact.</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
}
