using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

/// <summary>
/// The poll of the day and the engagement endpoints behind the reactions and the poll.
/// Every endpoint is anonymous and returns JSON; nothing here stores personal data.
/// </summary>
public sealed class EngagementController : Controller
{
    private readonly IDailyPollService _polls;
    private readonly IReactionService _reactions;
    private readonly ISignupThrottle _throttle;
    private readonly ICategoryCountProvider _categories;
    private readonly ISeoService _seo;
    private readonly ILogger<EngagementController> _logger;

    public EngagementController(
        IDailyPollService polls,
        IReactionService reactions,
        ISignupThrottle throttle,
        ICategoryCountProvider categories,
        ISeoService seo,
        ILogger<EngagementController> logger)
    {
        _polls = polls;
        _reactions = reactions;
        _throttle = throttle;
        _categories = categories;
        _seo = seo;
        _logger = logger;
    }

    [HttpGet]
    [Route("/poll")]
    public async Task<IActionResult> Poll(CancellationToken ct)
    {
        var poll = await _polls.GetTodayAsync(ct);

        ViewData["Title"] = "Today's Trending Poll";
        ViewData["MetaDescription"] =
            "One question a day about what is trending. Vote, see the live split and come back tomorrow for a new one - no login, no account.";
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.CollectionPage(
                _seo.SiteUrl,
                "Today's trending poll",
                "One daily question about the topics that are trending right now.",
                "/poll"),
            StructuredDataBuilder.BreadcrumbList(_seo.SiteUrl, ("Poll", "/poll"))
        };

        return View(new PollViewModel
        {
            Poll = poll,
            Categories = _categories.GetCategories()
        });
    }

    /// <summary>The poll of the day as JSON, so the homepage can render it inline.</summary>
    [HttpGet("/api/poll")]
    public async Task<IActionResult> GetPoll(CancellationToken ct)
    {
        var poll = await _polls.GetTodayAsync(ct);
        if (poll is null)
            return Ok(new { available = false });

        return Ok(new
        {
            available = true,
            day = poll.Day,
            question = poll.Question,
            totalVotes = poll.TotalVotes,
            options = poll.Options.Select(o => new
            {
                id = o.Id,
                title = o.Title,
                topicId = o.TopicId,
                votes = o.Votes,
                share = poll.TotalVotes == 0 ? 0 : Math.Round(o.Votes * 100.0 / poll.TotalVotes, 1)
            })
        });
    }

    /// <summary>Records one poll vote. One vote per address per day is enforced by the throttle.</summary>
    [HttpPost("/api/poll/vote")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Vote([FromForm] string? optionId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(optionId))
            return BadRequest(new { ok = false, message = "Pick an option first." });

        if (!_throttle.TryAcquire("poll:" + ClientAddress()))
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { ok = false, message = "You have already voted today - come back tomorrow." });

        var poll = await _polls.VoteAsync(optionId, ct);
        if (poll is null)
            return BadRequest(new { ok = false, message = "That option is no longer available." });

        return Ok(new
        {
            ok = true,
            day = poll.Day,
            totalVotes = poll.TotalVotes,
            options = poll.Options.Select(o => new
            {
                id = o.Id,
                votes = o.Votes,
                share = poll.TotalVotes == 0 ? 0 : Math.Round(o.Votes * 100.0 / poll.TotalVotes, 1)
            })
        });
    }

    /// <summary>The reaction tallies of one topic.</summary>
    [HttpGet("/api/reactions/{topicId}")]
    public IActionResult GetReactions(string topicId)
    {
        var reactions = _reactions.Get(topicId);
        return Ok(new
        {
            topicId = reactions.TopicId,
            total = reactions.Total,
            counts = reactions.Counts
        });
    }

    /// <summary>Adds one reaction to a topic.</summary>
    [HttpPost("/api/reactions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> React([FromForm] string? topicId, [FromForm] string? kind, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(topicId))
            return BadRequest(new { ok = false, message = "Missing topic." });

        if (!ReactionKinds.IsValid(kind))
            return BadRequest(new { ok = false, message = "Unknown reaction." });

        if (!_throttle.TryAcquire("react:" + ClientAddress()))
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { ok = false, message = "Easy there - a few more reactions in a moment." });

        var reactions = await _reactions.VoteAsync(topicId, kind, ct);
        if (reactions is null)
            return BadRequest(new { ok = false, message = "Unknown reaction." });

        return Ok(new
        {
            ok = true,
            topicId = reactions.TopicId,
            total = reactions.Total,
            counts = reactions.Counts
        });
    }

    /// <summary>
    /// A same-origin endpoint that hands out the anti-forgery token for the anonymous
    /// engagement forms. The token is bound to the session cookie ASP.NET Core issues for
    /// anonymous visitors, so it costs no personal data and stops cross-site vote stuffing.
    /// </summary>
    [HttpGet("/api/engagement/token")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Token([FromServices] Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { token = tokens.RequestToken });
    }

    private string? ClientAddress()
    {
        var forwarded = Request.Headers["X-Forwarded-For"].ToString();
        var address = VisitorIdentity.ResolveAddress(forwarded, HttpContext.Connection.RemoteIpAddress?.ToString());

        // Only the opaque hash ever leaves this method, so the throttle key cannot leak an address.
        return address is null ? null : VisitorIdentity.Compute(address, Request.Headers.UserAgent.ToString());
    }
}
