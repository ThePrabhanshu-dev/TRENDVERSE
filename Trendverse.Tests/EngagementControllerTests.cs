using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Trendverse.Web.Controllers;
using Trendverse.Web.Models;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

/// <summary>
/// Covers the three new controllers: the movers page, the poll page and the anonymous
/// engagement endpoints. Nothing here may invent data - an unknown option, an unknown
/// reaction or a throttled visitor must all be refused rather than counted.
/// </summary>
public class EngagementControllerTests
{
    private sealed class AlwaysThrottle : ISignupThrottle
    {
        public bool TryAcquire(string? key) => false;
    }

    private sealed class NeverThrottle : ISignupThrottle
    {
        public bool TryAcquire(string? key) => true;
    }

    private static EngagementController Create(
        StubDailyPollService? polls = null,
        StubReactionService? reactions = null,
        ISignupThrottle? throttle = null)
    {
        var trending = new StubTrendingService();
        var categories = new CategoryCountProvider(NullLogger<CategoryCountProvider>.Instance);

        return new EngagementController(
                polls ?? new StubDailyPollService(),
                reactions ?? new StubReactionService(),
                throttle ?? new NeverThrottle(),
                categories,
                TestSeo.Create(trending),
                NullLogger<EngagementController>.Instance)
            .WithHttpContext();
    }

    private static DailyPoll SamplePoll() => new(
        "2026-03-01",
        "Which of these will still be trending tomorrow?",
        new[]
        {
            new PollOption("opt1", "Alpha", "a", 0),
            new PollOption("opt2", "Beta", "b", 0)
        },
        DateTimeOffset.UtcNow);

    // ---------------------------------------------------------------- poll page

    [Fact]
    public async Task PollPage_RendersTheQuestionAndOptions()
    {
        var controller = Create(new StubDailyPollService { Poll = SamplePoll() });

        var result = await controller.Poll(CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<PollViewModel>(result!.Model);
        Assert.NotNull(model.Poll);
        Assert.Equal(2, model.Poll!.Options.Length);
        Assert.Equal("Today's Trending Poll", controller.ViewData["Title"]);
    }

    [Fact]
    public async Task PollPage_RendersWithNoPollWhenLiveDataIsUnavailable()
    {
        var controller = Create(new StubDailyPollService { Poll = null });

        var result = await controller.Poll(CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<PollViewModel>(result!.Model);
        Assert.Null(model.Poll);
    }

    [Fact]
    public async Task PollJson_ReportsWhenNoPollIsAvailable()
    {
        var controller = Create(new StubDailyPollService { Poll = null });

        var result = await controller.GetPoll(CancellationToken.None) as OkObjectResult;

        Assert.NotNull(result);
        Assert.Contains("false", System.Text.Json.JsonSerializer.Serialize(result!.Value), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PollJson_IncludesTheShareOfEveryOption()
    {
        var poll = SamplePoll() with
        {
            Options = new[]
            {
                new PollOption("opt1", "Alpha", "a", 3),
                new PollOption("opt2", "Beta", "b", 1)
            }
        };

        var controller = Create(new StubDailyPollService { Poll = poll });

        var result = await controller.GetPoll(CancellationToken.None) as OkObjectResult;

        Assert.NotNull(result);
        var json = System.Text.Json.JsonSerializer.Serialize(result!.Value);
        Assert.Contains("\"share\":75", json, StringComparison.Ordinal);
        Assert.Contains("\"share\":25", json, StringComparison.Ordinal);
        Assert.Contains("\"totalVotes\":4", json, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- poll vote

    [Fact]
    public async Task Vote_CountsAValidOption()
    {
        var polls = new StubDailyPollService { Poll = SamplePoll() };
        var controller = Create(polls);

        var result = await controller.Vote("opt1", CancellationToken.None) as OkObjectResult;

        Assert.NotNull(result);
        Assert.Equal("opt1", Assert.Single(polls.Votes));
        Assert.Contains("\"ok\":true", System.Text.Json.JsonSerializer.Serialize(result!.Value), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Vote_WithoutAnOptionIsRejected(string? optionId)
    {
        var controller = Create(new StubDailyPollService { Poll = SamplePoll() });

        var result = await controller.Vote(optionId, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Vote_ForAnUnknownOptionIsRejected()
    {
        var controller = Create(new StubDailyPollService { Poll = SamplePoll() });

        var result = await controller.Vote("nope", CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Vote_IsRefusedWhenTheVisitorIsThrottled()
    {
        var polls = new StubDailyPollService { Poll = SamplePoll() };
        var controller = Create(polls, throttle: new AlwaysThrottle());

        var result = await controller.Vote("opt1", CancellationToken.None);

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status429TooManyRequests, status.StatusCode);
        Assert.Empty(polls.Votes);
    }

    // ---------------------------------------------------------------- reactions

    [Fact]
    public void ReactionsJson_AlwaysReturnsEveryReactionKey()
    {
        var controller = Create();

        var result = controller.GetReactions("topic-1") as OkObjectResult;

        Assert.NotNull(result);
        var json = System.Text.Json.JsonSerializer.Serialize(result!.Value);
        foreach (var kind in ReactionKinds.All)
            Assert.Contains($"\"{kind}\":0", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task React_CountsAValidReaction()
    {
        var reactions = new StubReactionService();
        var controller = Create(reactions: reactions);

        var result = await controller.React("topic-1", ReactionKinds.Fire, CancellationToken.None) as OkObjectResult;

        Assert.NotNull(result);
        Assert.Equal(1, reactions.Votes[ReactionKinds.Fire]);
    }

    [Fact]
    public async Task React_WithoutATopicIsRejected()
    {
        var controller = Create();

        var result = await controller.React("  ", ReactionKinds.Fire, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("")]
    [InlineData(null)]
    public async Task React_WithAnUnknownReactionIsRejected(string? kind)
    {
        var reactions = new StubReactionService();
        var controller = Create(reactions: reactions);

        var result = await controller.React("topic-1", kind, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(reactions.Votes);
    }

    [Fact]
    public async Task React_IsRefusedWhenTheVisitorIsThrottled()
    {
        var reactions = new StubReactionService();
        var controller = Create(reactions: reactions, throttle: new AlwaysThrottle());

        var result = await controller.React("topic-1", ReactionKinds.Fire, CancellationToken.None);

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status429TooManyRequests, status.StatusCode);
        Assert.Empty(reactions.Votes);
    }

    [Fact]
    public void Token_IsNeverCached()
    {
        // The anti-forgery token must never be stored by a proxy, so the response is marked no-store.
        var action = typeof(EngagementController).GetMethod(nameof(EngagementController.Token));

        Assert.NotNull(action);
        var attribute = Assert.Single(action!.GetCustomAttributes(typeof(ResponseCacheAttribute), inherit: false));
        var cache = Assert.IsType<ResponseCacheAttribute>(attribute);
        Assert.True(cache.NoStore);
        Assert.Equal(ResponseCacheLocation.None, cache.Location);
    }
}

public class MoversControllerTests
{
    private sealed class SeededVelocityService : ITrendVelocityService
    {
        private readonly List<TrendMover> _movers = new();

        public int SnapshotCount { get; set; }

        public DateTimeOffset? LastRecordedAt { get; set; }

        public Task RecordAsync(TrendingSnapshot snapshot, CancellationToken ct = default) => Task.CompletedTask;

        public void Add(TrendMover mover) => _movers.Add(mover);

        public IReadOnlyList<TrendMover> GetMovers(int count = 12) => _movers.Take(count).ToList();

        public IReadOnlyList<TrendMover> GetNewcomers(int count = 12) => _movers.OrderByDescending(m => m.FirstSeen).Take(count).ToList();

        public IReadOnlyList<TrendMover> GetCrossSource(int count = 12) =>
            _movers.OrderByDescending(m => m.SourceCount).Take(count).ToList();

        public IReadOnlyList<TrendMover> GetAll(int count = 200) => _movers;

        public TrendMover? Find(string? topicId) =>
            _movers.FirstOrDefault(m => string.Equals(m.TopicId, topicId, StringComparison.OrdinalIgnoreCase));
    }

    private static TrendMover Mover(string id, int? rankDelta = null, int sources = 1) => new()
    {
        TopicId = id,
        Title = $"Topic {id}",
        Category = "Technology",
        CategorySlug = "technology",
        RankDelta = rankDelta,
        SourceCount = sources,
        FirstSeen = DateTimeOffset.UtcNow.AddHours(-1),
        LastSeen = DateTimeOffset.UtcNow,
        Observations = Array.Empty<TrendObservation>()
    };

    private static MoversController Create(ITrendVelocityService velocity, StubTrendingService? trending = null)
    {
        trending ??= new StubTrendingService();

        return new MoversController(
                velocity,
                trending,
                new CategoryCountProvider(NullLogger<CategoryCountProvider>.Instance),
                TestSeo.Create(trending))
            .WithHttpContext();
    }

    [Fact]
    public void Index_ReportsTheTrackingStatsItWasGiven()
    {
        var velocity = new SeededVelocityService { SnapshotCount = 7, LastRecordedAt = DateTimeOffset.UtcNow };
        velocity.Add(Mover("a", rankDelta: 4));

        var controller = Create(velocity);

        var result = controller.Index(CancellationToken.None).Result as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<MoversViewModel>(result!.Model);
        Assert.Equal(7, model.SnapshotCount);
        Assert.Equal(1, model.TrackedCount);
        Assert.Single(model.Rising);
        Assert.Equal("Trending Movers - What Is Climbing Right Now", controller.ViewData["Title"]);
    }

    [Fact]
    public void Index_StillRendersWhenNothingHasBeenTrackedYet()
    {
        var result = Create(new SeededVelocityService()).Index(CancellationToken.None).Result as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<MoversViewModel>(result!.Model);
        Assert.Empty(model.Rising);
        Assert.Empty(model.Newcomers);
        Assert.Empty(model.CrossSource);
        Assert.Equal(0, model.SnapshotCount);
    }

    [Fact]
    public void Index_SplitsRisingNewcomersAndCrossSource()
    {
        var velocity = new SeededVelocityService();
        velocity.Add(Mover("a", rankDelta: 3, sources: 1));
        velocity.Add(Mover("b", rankDelta: -1, sources: 5));

        var result = Create(velocity).Index(CancellationToken.None).Result as ViewResult;
        var model = Assert.IsType<MoversViewModel>(result!.Model);

        Assert.Equal("a", model.Rising[0].TopicId);
        Assert.Equal("b", model.CrossSource[0].TopicId);
    }

    [Fact]
    public void Index_EmitsItemListBreadcrumbAndDatasetStructuredData()
    {
        var controller = Create(new SeededVelocityService());

        controller.Index(CancellationToken.None).Wait();

        var jsonLd = Assert.IsType<string[]>(controller.ViewData["JsonLd"]);
        Assert.Equal(3, jsonLd.Length);
        Assert.Contains("\"ItemList\"", jsonLd[0], StringComparison.Ordinal);
        Assert.Contains("\"BreadcrumbList\"", jsonLd[1], StringComparison.Ordinal);
        Assert.Contains("\"Dataset\"", jsonLd[2], StringComparison.Ordinal);
    }
}

public class WidgetControllerTests
{
    private static WidgetController Create(StubTrendingService? trending = null)
    {
        trending ??= new StubTrendingService();

        return new WidgetController(
                trending,
                new CategoryCountProvider(NullLogger<CategoryCountProvider>.Instance),
                TestSeo.Create(trending))
            .WithHttpContext();
    }

    private static TrendingTopic Topic(string id, string slug, int? rank = null) => new()
    {
        Id = id,
        Title = $"Topic {id}",
        Source = "Example",
        Url = $"https://example.com/{id}",
        Category = slug == "cricket" ? "Cricket" : "Technology",
        CategorySlug = slug,
        Rank = rank,
        PublishedAt = DateTimeOffset.UtcNow,
        Origin = "RSS"
    };

    [Fact]
    public async Task Index_HandsOutAnAbsoluteEmbedUrl()
    {
        var controller = Create();

        var result = await controller.Index(CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<WidgetViewModel>(result!.Model);
        Assert.Equal("https://trendverse.app", model.SiteUrl);
        Assert.NotEmpty(model.Categories);
    }

    [Fact]
    public async Task Embed_FiltersByCategoryAndSortsBySourceRank()
    {
        var trending = new StubTrendingService
        {
            Topics = new[]
            {
                Topic("a", "technology", rank: 5),
                Topic("b", "cricket", rank: 2),
                Topic("c", "cricket", rank: 9)
            }
        };

        var result = await Create(trending).Embed("cricket", null, CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<WidgetEmbedViewModel>(result!.Model);
        Assert.Equal(2, model.Topics.Count);
        Assert.Equal("b", model.Topics[0].Id);
        Assert.Equal("Cricket", model.CategoryName);
    }

    [Fact]
    public async Task Embed_FallsBackToEveryCategoryForAnUnknownSlug()
    {
        var trending = new StubTrendingService
        {
            Topics = new[] { Topic("a", "technology"), Topic("b", "cricket") }
        };

        var result = await Create(trending).Embed("not-a-category", null, CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<WidgetEmbedViewModel>(result!.Model);
        Assert.Equal(2, model.Topics.Count);
        Assert.Null(model.CategorySlug);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-4, 1)]
    [InlineData(500, 10)]
    public async Task Embed_ClampsTheNumberOfTopics(int requested, int expected)
    {
        var trending = new StubTrendingService
        {
            Topics = Enumerable.Range(1, 30).Select(i => Topic($"t{i}", "technology", rank: i)).ToList()
        };

        var result = await Create(trending).Embed(null, requested, CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        Assert.Equal(expected, Assert.IsType<WidgetEmbedViewModel>(result!.Model).Topics.Count);
    }

    [Fact]
    public async Task Embed_IsNeverIndexable()
    {
        var controller = Create();

        await controller.Embed(null, null, CancellationToken.None);

        // An embed duplicates content that already lives on the site, so it must stay out of the index.
        Assert.Equal("noindex, nofollow", controller.ViewData["Robots"]);
    }
}
