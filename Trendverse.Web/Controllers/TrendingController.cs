using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

public sealed class TrendingController : Controller
{
    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;
    private readonly ISeoService _seo;
    private readonly IWeeklyRoundupService _roundup;
    private readonly ITrendVelocityService _velocity;
    private readonly IReactionService _reactions;

    public TrendingController(
        ITrendingService trending,
        ICategoryCountProvider categories,
        ISeoService seo,
        IWeeklyRoundupService roundup,
        ITrendVelocityService velocity,
        IReactionService reactions)
    {
        _trending = trending;
        _categories = categories;
        _seo = seo;
        _roundup = roundup;
        _velocity = velocity;
        _reactions = reactions;
    }

    [HttpGet]
    [Route("/trending")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct);

        ViewData["Title"] = "Trending Now";
        ViewData["MetaDescription"] =
            "Live trending topics aggregated from public news feeds and Google Trends, refreshed every few minutes.";

        var topics = snapshot.Topics.Take(60).ToList();

        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.ItemList(
                _seo.SiteUrl,
                "Trending topics",
                topics.Select(t => (t.Title, $"/topic/{t.Id}", (string?)null))),
            StructuredDataBuilder.BreadcrumbList(_seo.SiteUrl, ("Trending", "/trending"))
        };

        return View(new SearchViewModel
        {
            Results = topics,
            Categories = _categories.GetCategories(),
            TotalCount = snapshot.Topics.Count,
            IsLive = snapshot.IsLive,
            GeneratedAt = snapshot.GeneratedAt,
            Sort = "latest"
        });
    }

    /// <summary>
    /// Dated "Trending in India Today" hub. One stable URL with a dated heading is what
    /// search engines and readers can cite repeatedly, unlike a feed that changes every
    /// minute, and it targets the highest-intent query in this niche.
    /// </summary>
    [HttpGet]
    [Route("/trending/today")]
    public async Task<IActionResult> Today(CancellationToken ct)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct);

        // IST is the audience timezone, so the "today" label matches the reader's calendar.
        var ist = snapshot.GeneratedAt.ToOffset(TimeSpan.FromHours(5.5));

        var ranked = snapshot.Topics
            .OrderByDescending(t => t.Rank.HasValue)
            .ThenBy(t => t.Rank ?? int.MaxValue)
            .ThenByDescending(t => t.PublishedAt)
            .Take(25)
            .ToList();

        var dateLabel = ist.ToString("dddd, d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);

        ViewData["Title"] = $"Trending in India Today ({ist:dd MMMM yyyy})";
        ViewData["MetaDescription"] =
            $"The topics India is searching right now on {ist:dd MMMM yyyy} - the top {ranked.Count} live trends with the rank and search volume published by the source, refreshed every few minutes.";
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.ItemList(
                _seo.SiteUrl,
                $"Trending in India Today - {ist:dd MMMM yyyy}",
                ranked.Select(t => (t.Title, $"/topic/{t.Id}", (string?)null))),
            StructuredDataBuilder.BreadcrumbList(
                _seo.SiteUrl,
                ("Trending", "/trending"),
                ("Today", "/trending/today"))
        };

        return View(new TodayTrendingViewModel
        {
            DateLabel = dateLabel,
            DateIso = ist.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            Topics = ranked,
            SignalCount = ranked.Count(t => t.HasPopularitySignal),
            Categories = _categories.GetCategories(),
            TotalCount = snapshot.Topics.Count,
            IsLive = snapshot.IsLive,
            GeneratedAt = snapshot.GeneratedAt
        });
    }

    /// <summary>
    /// The weekly roundup: what TRENDVERSE itself observed over the last seven days.
    /// <para>
    /// Unlike every other list on the site, the day counts and publisher counts here are the
    /// site's own record, because the site recorded them while it was running. Source-published
    /// ranks and search volumes are carried through unchanged and stay labelled as such.
    /// </para>
    /// </summary>
    [HttpGet]
    [Route("/trending/week")]
    public IActionResult Week()
    {
        var roundup = _roundup.Build(7);

        ViewData["Title"] = "Weekly Roundup - What TRENDVERSE Saw";
        ViewData["MetaDescription"] = roundup.HasData
            ? $"The topics TRENDVERSE recorded most often between {roundup.StartDay} and {roundup.EndDay}, counted from the site's own live snapshots."
            : "TRENDVERSE's weekly roundup: the topics this site observed most often, counted from its own live snapshots.";

        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.ItemList(
                _seo.SiteUrl,
                $"Weekly roundup {roundup.StartDay} to {roundup.EndDay}",
                roundup.Entries.Select(e => (e.Title, $"/topic/{e.Slug}", (string?)null))),
            StructuredDataBuilder.BreadcrumbList(
                _seo.SiteUrl,
                ("Trending", "/trending"),
                ("Weekly roundup", "/trending/week"))
        };

        return View(new WeeklyRoundupViewModel
        {
            Roundup = roundup,
            Categories = _categories.GetCategories()
        });
    }

    [HttpGet]
    [Route("/topic/{id}")]    public async Task<IActionResult> Details(string id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(id))
            return RedirectToAction(nameof(Index));

        var topic = await _trending.GetByIdAsync(id, ct);
        if (topic is null)
        {
            Response.StatusCode = 404;
            ViewData["Title"] = "Topic not found";
            return View("Error", new ErrorViewModel
            {
                RequestId = HttpContext.TraceIdentifier,
                StatusCode = 404,
                Title = "Topic not found",
                Message = "This trending topic is no longer in the current snapshot. Browse the latest topics instead."
            });
        }

        var related = await _trending.GetRelatedAsync(topic, 6, ct);
        var snapshot = await _trending.GetSnapshotAsync(ct);
        var relatedStories = snapshot.Articles
            .Where(a => a.Id != topic.Id &&
                        (string.Equals(a.CategorySlug, topic.CategorySlug, StringComparison.OrdinalIgnoreCase) ||
                         a.Title.Contains(topic.Title.Split(' ').FirstOrDefault() ?? "___", StringComparison.OrdinalIgnoreCase)))
            .Take(6)
            .ToList();

        ViewData["Title"] = topic.Title;
        ViewData["MetaDescription"] = topic.Description ?? $"Trending topic in {topic.Category} on TRENDVERSE.";
        ViewData["OgType"] = "article";

        // A real thumbnail makes the page far more clickable in social cards and Google
        // Discover. Only absolute HTTPS images are used - anything else would be blocked
        // by the image policy and produce a broken card.
        if (!string.IsNullOrWhiteSpace(topic.ImageUrl)
            && Uri.TryCreate(topic.ImageUrl, UriKind.Absolute, out var imageUri)
            && imageUri.Scheme == Uri.UriSchemeHttps)
        {
            ViewData["OgImage"] = imageUri.ToString();
            ViewData["OgImageAlt"] = topic.Title;
        }
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.NewsArticle(
                _seo.SiteUrl,
                topic.Title,
                topic.Description ?? $"Trending topic in {topic.Category} on TRENDVERSE.",
                topic.Source,
                $"/topic/{topic.Id}",
                topic.PublishedAt),
            StructuredDataBuilder.BreadcrumbList(
                _seo.SiteUrl,
                ("Trending", "/trending"),
                (topic.Category, $"/category/{topic.CategorySlug}"),
                (topic.Title, $"/topic/{topic.Id}"))
        };

        return View(new TopicDetailsViewModel
        {
            Topic = topic,
            RelatedTopics = related,
            RelatedStories = relatedStories,
            Categories = _categories.GetCategories(),
            IsLive = snapshot.IsLive,
            // The site's own record of this story, and the anonymous reaction tallies.
            Mover = _velocity.Find(topic.Id),
            Reactions = _reactions.Get(topic.Id),
            GeneratedAt = snapshot.GeneratedAt
        });
    }
}
