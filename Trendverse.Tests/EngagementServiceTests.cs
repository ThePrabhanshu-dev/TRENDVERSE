using Microsoft.Extensions.Logging.Abstractions;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

/// <summary>
/// Reactions and the daily poll are the two things a visitor can change on the site. Both
/// must stay anonymous and must never invent data: no vote without a valid option, no poll
/// without live stories to ask about.
/// </summary>
public class EngagementServiceTests
{
    private sealed class MemoryReactionStore : IReactionStore
    {
        public ReactionState State { get; private set; } = new();

        public int SaveCount { get; private set; }

        public ReactionState Load() => State;

        public bool Save(ReactionState state)
        {
            State = state;
            SaveCount++;
            return true;
        }
    }

    private sealed class MemoryPollStore : IPollStore
    {
        public PollState State { get; set; } = new();

        public PollState Load() => State;

        public bool Save(PollState state)
        {
            State = state;
            return true;
        }
    }

    private sealed class StubTrending : Trendverse.Web.Services.Core.ITrendingService
    {
        public TrendingSnapshot Snapshot { get; set; } = new()
        {
            Topics = Array.Empty<Trendverse.Web.Models.TrendingTopic>(),
            Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
            GeneratedAt = DateTimeOffset.UtcNow,
            IsLive = false,
            LiveSources = Array.Empty<string>()
        };

        public Task<TrendingSnapshot> GetSnapshotAsync(CancellationToken ct = default) => Task.FromResult(Snapshot);

        public Task<IReadOnlyList<Trendverse.Web.Models.TrendingTopic>> GetTopAsync(int count = 10, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Trendverse.Web.Models.TrendingTopic>>(Array.Empty<Trendverse.Web.Models.TrendingTopic>());

        public Task<IReadOnlyList<Trendverse.Web.Models.TrendingTopic>> GetByCategoryAsync(string categorySlug, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Trendverse.Web.Models.TrendingTopic>>(Array.Empty<Trendverse.Web.Models.TrendingTopic>());

        public Task<IReadOnlyList<Trendverse.Web.Models.TrendingTopic>> GetPopularAsync(int count = 10, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Trendverse.Web.Models.TrendingTopic>>(Array.Empty<Trendverse.Web.Models.TrendingTopic>());

        public Task<SearchResult> SearchAsync(string? query, string? categorySlug, string? sort, CancellationToken ct = default) =>
            Task.FromResult(new SearchResult(Array.Empty<Trendverse.Web.Models.TrendingTopic>(), 0, false, DateTimeOffset.UtcNow));

        public Task<Trendverse.Web.Models.TrendingTopic?> GetByIdAsync(string id, CancellationToken ct = default) =>
            Task.FromResult<Trendverse.Web.Models.TrendingTopic?>(null);

        public Task<IReadOnlyList<Trendverse.Web.Models.TrendingTopic>> GetRelatedAsync(Trendverse.Web.Models.TrendingTopic topic, int count = 6, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Trendverse.Web.Models.TrendingTopic>>(Array.Empty<Trendverse.Web.Models.TrendingTopic>());
    }

    private static ReactionService CreateReactions(MemoryReactionStore store) =>
        new(store, TimeProvider.System, NullLogger<ReactionService>.Instance);

    private static DailyPollService CreatePolls(MemoryPollStore store, StubTrending trending, DateTimeOffset? now = null) =>
        new(store, trending, new FixedTimeProvider(now ?? new DateTimeOffset(2026, 3, 1, 6, 0, 0, TimeSpan.Zero)),
            NullLogger<DailyPollService>.Instance);

    private static Trendverse.Web.Models.TrendingTopic Topic(string id, string title, int? rank = null) => new()
    {
        Id = id,
        Title = title,
        Source = "Example",
        Url = $"https://example.com/{id}",
        Category = "Technology",
        CategorySlug = "technology",
        Rank = rank,
        PublishedAt = new DateTimeOffset(2026, 3, 1, 5, 0, 0, TimeSpan.Zero),
        Origin = "RSS"
    };

    // ---------------------------------------------------------------- reactions

    [Fact]
    public void EverySupportedReactionIsPresentEvenAtZero()
    {
        var reactions = CreateReactions(new MemoryReactionStore()).Get("topic-1");

        foreach (var kind in ReactionKinds.All)
            Assert.Equal(0, reactions.Counts[kind]);

        Assert.Equal(0, reactions.Total);
    }

    [Fact]
    public async Task AValidVoteIncrementsExactlyOneReaction()
    {
        var service = CreateReactions(new MemoryReactionStore());

        var updated = await service.VoteAsync("topic-1", ReactionKinds.Fire);

        Assert.NotNull(updated);
        Assert.Equal(1, updated!.Counts[ReactionKinds.Fire]);
        Assert.Equal(0, updated.Counts[ReactionKinds.Mind]);
        Assert.Equal(1, updated.Total);
    }

    [Fact]
    public async Task ReactionKeysAreCaseInsensitiveAndNormalised()
    {
        var service = CreateReactions(new MemoryReactionStore());

        var updated = await service.VoteAsync("topic-1", "  FIRE  ");

        Assert.NotNull(updated);
        Assert.Equal(1, updated!.Counts[ReactionKinds.Fire]);
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task AnUnknownReactionIsRejected(string? kind)
    {
        var store = new MemoryReactionStore();
        var service = CreateReactions(store);

        Assert.Null(await service.VoteAsync("topic-1", kind));
        Assert.Equal(0, store.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task AReactionWithoutATopicIsRejected(string? topicId)
    {
        var service = CreateReactions(new MemoryReactionStore());

        Assert.Null(await service.VoteAsync(topicId, ReactionKinds.Fire));
    }

    [Fact]
    public async Task TopicsAreIsolatedFromEachOther()
    {
        var service = CreateReactions(new MemoryReactionStore());

        await service.VoteAsync("topic-1", ReactionKinds.Fire);
        await service.VoteAsync("topic-2", ReactionKinds.Fire);
        await service.VoteAsync("topic-2", ReactionKinds.Fire);

        Assert.Equal(1, service.Get("topic-1").Total);
        Assert.Equal(2, service.Get("topic-2").Total);
    }

    [Fact]
    public async Task TalliesSurviveARestartBecauseTheyArePersisted()
    {
        var store = new MemoryReactionStore();
        await CreateReactions(store).VoteAsync("topic-1", ReactionKinds.Mind);

        var restarted = CreateReactions(store);

        Assert.Equal(1, restarted.Get("topic-1").Counts[ReactionKinds.Mind]);
    }

    [Fact]
    public async Task OnlyTheMostRecentlyVotedTopicsAreKept()
    {
        var store = new MemoryReactionStore();
        var service = CreateReactions(store);

        for (var i = 0; i < ReactionService.MaxTopics + 25; i++)
            await service.VoteAsync($"topic-{i}", ReactionKinds.Fire);

        Assert.Equal(ReactionService.MaxTopics, store.State.Topics.Length);
    }

    // ---------------------------------------------------------------- daily poll

    [Fact]
    public async Task NoPollIsGeneratedWithoutLiveStories()
    {
        var trending = new StubTrending();
        var service = CreatePolls(new MemoryPollStore(), trending);

        Assert.Null(await service.GetTodayAsync());
    }

    [Fact]
    public async Task APollIsBuiltFromTheLiveSnapshot()
    {
        var trending = new StubTrending
        {
            Snapshot = new TrendingSnapshot
            {
                Topics = new[]
                {
                    Topic("a", "Alpha", rank: 1),
                    Topic("b", "Beta", rank: 2),
                    Topic("c", "Gamma", rank: 3),
                    Topic("d", "Delta", rank: 4),
                    Topic("e", "Epsilon", rank: 5)
                },
                Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
                GeneratedAt = new DateTimeOffset(2026, 3, 1, 5, 0, 0, TimeSpan.Zero),
                IsLive = true,
                LiveSources = new[] { "Example" }
            }
        };

        var poll = await CreatePolls(new MemoryPollStore(), trending).GetTodayAsync();

        Assert.NotNull(poll);
        Assert.Equal(DailyPollService.OptionCount, poll!.Options.Length);
        Assert.All(poll.Options, o => Assert.False(string.IsNullOrWhiteSpace(o.Title)));
        Assert.Equal(0, poll.TotalVotes);
    }

    [Fact]
    public async Task OptionsNeverRepeatTheSameHeadline()
    {
        var trending = new StubTrending
        {
            Snapshot = new TrendingSnapshot
            {
                Topics = new[]
                {
                    Topic("a", "Alpha launches a phone", rank: 1),
                    Topic("b", "Alpha launches a phone", rank: 2),
                    Topic("c", "Alpha launches a phone", rank: 3),
                    Topic("d", "Beta", rank: 4),
                    Topic("e", "Gamma", rank: 5)
                },
                Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
                GeneratedAt = new DateTimeOffset(2026, 3, 1, 5, 0, 0, TimeSpan.Zero),
                IsLive = true,
                LiveSources = new[] { "Example" }
            }
        };

        var poll = await CreatePolls(new MemoryPollStore(), trending).GetTodayAsync();

        Assert.NotNull(poll);
        var titles = poll!.Options.Select(o => o.Title).ToList();
        Assert.Equal(titles.Count, titles.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public async Task VeryLongHeadlinesAreNeverPollOptions()
    {
        var trending = new StubTrending
        {
            Snapshot = new TrendingSnapshot
            {
                Topics = new[]
                {
                    Topic("a", new string('x', 400), rank: 1),
                    Topic("b", "Beta", rank: 2),
                    Topic("c", "Gamma", rank: 3)
                },
                Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
                GeneratedAt = new DateTimeOffset(2026, 3, 1, 5, 0, 0, TimeSpan.Zero),
                IsLive = true,
                LiveSources = new[] { "Example" }
            }
        };

        var poll = await CreatePolls(new MemoryPollStore(), trending).GetTodayAsync();

        Assert.NotNull(poll);
        Assert.DoesNotContain(poll!.Options, o => o.Title.Length > 120);
    }

    [Fact]
    public async Task TheQuestionIsStableWithinOneIstDay()
    {
        var trending = new StubTrending
        {
            Snapshot = new TrendingSnapshot
            {
                Topics = new[] { Topic("a", "Alpha", 1), Topic("b", "Beta", 2), Topic("c", "Gamma", 3) },
                Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
                GeneratedAt = new DateTimeOffset(2026, 3, 1, 5, 0, 0, TimeSpan.Zero),
                IsLive = true,
                LiveSources = new[] { "Example" }
            }
        };

        var store = new MemoryPollStore();
        var service = CreatePolls(store, trending);

        var first = await service.GetTodayAsync();
        var second = await service.GetTodayAsync();

        Assert.Equal(first!.Question, second!.Question);
        Assert.Equal(first.Day, second.Day);
    }

    [Fact]
    public async Task ThePollRollsOverAtMidnightIst()
    {
        var trending = new StubTrending
        {
            Snapshot = new TrendingSnapshot
            {
                Topics = new[] { Topic("a", "Alpha", 1), Topic("b", "Beta", 2), Topic("c", "Gamma", 3) },
                Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
                GeneratedAt = new DateTimeOffset(2026, 3, 1, 5, 0, 0, TimeSpan.Zero),
                IsLive = true,
                LiveSources = new[] { "Example" }
            }
        };

        // 17:00 UTC is 22:30 IST on 1 March; 19:00 UTC is 00:30 IST on 2 March.
        var store = new MemoryPollStore();
        var dayOne = await CreatePolls(store, trending, new DateTimeOffset(2026, 3, 1, 17, 0, 0, TimeSpan.Zero)).GetTodayAsync();
        var dayTwo = await CreatePolls(store, trending, new DateTimeOffset(2026, 3, 1, 19, 0, 0, TimeSpan.Zero)).GetTodayAsync();

        Assert.Equal("2026-03-01", dayOne!.Day);
        Assert.Equal("2026-03-02", dayTwo!.Day);
        Assert.Equal(2, store.State.Polls.Length);
    }

    [Fact]
    public async Task AValidVoteIncrementsExactlyOneOption()
    {
        var trending = new StubTrending
        {
            Snapshot = new TrendingSnapshot
            {
                Topics = new[] { Topic("a", "Alpha", 1), Topic("b", "Beta", 2), Topic("c", "Gamma", 3) },
                Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
                GeneratedAt = new DateTimeOffset(2026, 3, 1, 5, 0, 0, TimeSpan.Zero),
                IsLive = true,
                LiveSources = new[] { "Example" }
            }
        };

        var service = CreatePolls(new MemoryPollStore(), trending);
        var poll = await service.GetTodayAsync();

        var updated = await service.VoteAsync(poll!.Options[1].Id);

        Assert.NotNull(updated);
        Assert.Equal(1, updated!.TotalVotes);
        Assert.Equal(1, updated.Options[1].Votes);
        Assert.Equal(0, updated.Options[0].Votes);
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task AVoteForAnUnknownOptionIsRejected(string? optionId)
    {
        var trending = new StubTrending
        {
            Snapshot = new TrendingSnapshot
            {
                Topics = new[] { Topic("a", "Alpha", 1), Topic("b", "Beta", 2), Topic("c", "Gamma", 3) },
                Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
                GeneratedAt = new DateTimeOffset(2026, 3, 1, 5, 0, 0, TimeSpan.Zero),
                IsLive = true,
                LiveSources = new[] { "Example" }
            }
        };

        var service = CreatePolls(new MemoryPollStore(), trending);

        Assert.Null(await service.VoteAsync(optionId));
    }

    [Fact]
    public async Task OnlyTheMostRecentDaysOfPollHistoryAreKept()
    {
        var store = new MemoryPollStore();
        var polls = Enumerable.Range(0, DailyPollService.RetainedDays + 10)
            .Select(i => new DailyPoll(
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddDays(i).ToString("yyyy-MM-dd"),
                "Question",
                new[] { new PollOption("opt1", "Alpha", "a", 0), new PollOption("opt2", "Beta", "b", 0) },
                DateTimeOffset.UtcNow))
            .ToList();

        // A vote on a day that already has history is what triggers the pruning.
        store.State = new PollState { Polls = polls.ToArray() };

        var trending = new StubTrending
        {
            Snapshot = new TrendingSnapshot
            {
                Topics = new[] { Topic("a", "Alpha", 1), Topic("b", "Beta", 2) },
                Articles = Array.Empty<Trendverse.Web.Models.NewsArticle>(),
                GeneratedAt = DateTimeOffset.UtcNow,
                IsLive = true,
                LiveSources = new[] { "Example" }
            }
        };

        var service = CreatePolls(store, trending, new DateTimeOffset(2026, 6, 1, 6, 0, 0, TimeSpan.Zero));
        await service.GetTodayAsync();

        Assert.True(store.State.Polls.Length <= DailyPollService.RetainedDays);
    }
}

/// <summary>The helpers that turn raw observations into reader-facing markup.</summary>
public class PresentationHelperTests
{
    [Fact]
    public void SparklineNeedsAtLeastTwoObservations()
    {
        Assert.Equal(string.Empty, SparklineBuilder.Build(null));
        Assert.Equal(string.Empty, SparklineBuilder.Build(Array.Empty<TrendObservation>()));
        Assert.Equal(string.Empty, SparklineBuilder.Build(new[]
        {
            new TrendObservation(DateTimeOffset.UtcNow, 1, null, 1, "Example")
        }));
    }

    [Fact]
    public void SparklineIsSafeToEmitRaw()
    {
        var observations = new[]
        {
            new TrendObservation(DateTimeOffset.UtcNow.AddMinutes(-10), 9, null, 1, "Example"),
            new TrendObservation(DateTimeOffset.UtcNow.AddMinutes(-5), 4, null, 2, "Example"),
            new TrendObservation(DateTimeOffset.UtcNow, 1, null, 3, "Example")
        };

        var svg = SparklineBuilder.Build(observations);

        Assert.Contains("<svg", svg, StringComparison.Ordinal);
        Assert.Contains("class=\"tv-spark\"", svg, StringComparison.Ordinal);
        Assert.Contains("polyline", svg, StringComparison.Ordinal);
        // Numbers only - a title from the feed can never leak into the markup.
        Assert.DoesNotContain("Example", svg, StringComparison.Ordinal);
    }

    [Fact]
    public void SparklineUsesTheMostRecentObservationsOnly()
    {
        var observations = Enumerable.Range(0, SparklineBuilder.MaxPoints + 20)
            .Select(i => new TrendObservation(DateTimeOffset.UtcNow.AddMinutes(i), i + 1, null, 1, "Example"))
            .ToList();

        var svg = SparklineBuilder.Build(observations);

        Assert.Contains($"viewBox=\"0 0 120 32\"", svg, StringComparison.Ordinal);
        Assert.Equal(2 * SparklineBuilder.MaxPoints, CountPoints(svg));
    }

    [Fact]
    public void SparklineFallsBackToPublisherCountsWhenNoSourceRanks()
    {
        var observations = new[]
        {
            new TrendObservation(DateTimeOffset.UtcNow.AddMinutes(-5), null, null, 1, "One"),
            new TrendObservation(DateTimeOffset.UtcNow, null, null, 4, "Two")
        };

        Assert.NotEqual(string.Empty, SparklineBuilder.Build(observations));
    }

    private static int CountPoints(string svg)
    {
        var match = System.Text.RegularExpressions.Regex.Match(svg, "points=\"([^\"]+)\"");
        return match.Success ? match.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length : 0;
    }

    [Theory]
    [InlineData(0, "just now")]
    [InlineData(45, "just now")]
    [InlineData(120, "2 mins ago")]
    [InlineData(3600, "1 hour ago")]
    [InlineData(7200, "2 hours ago")]
    [InlineData(86400 * 2, "2 days ago")]
    public void RelativeTimeReadsLikeASentence(int secondsAgo, string expected)
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(expected, RelativeTime.Ago(now.AddSeconds(-secondsAgo), now));
    }

    [Fact]
    public void RelativeTimeNeverShowsTheFutureAsNegative()
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal("just now", RelativeTime.Ago(now.AddHours(2), now));
    }

    [Fact]
    public void RelativeTimeFallsBackToADateBeyondAWeek()
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal("31 Dec 2025", RelativeTime.Ago(now.AddDays(-60), now));
    }

    [Theory]
    [InlineData(0.5, "under a minute")]
    [InlineData(1, "1 min")]
    [InlineData(45, "45 mins")]
    [InlineData(60, "1 hour")]
    [InlineData(60 * 24, "1 day")]
    public void DurationIsFormattedForReaders(double minutes, string expected)
    {
        Assert.Equal(expected, RelativeTime.For(minutes));
    }
}
