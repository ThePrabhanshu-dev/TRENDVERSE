using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

/// <summary>
/// The movers page: what is climbing, what just appeared and how many publishers carry
/// each story.
/// <para>
/// This is the one listing on the site that no upstream source can produce. Google Trends
/// publishes a moment; a single RSS feed publishes its own stories. Only TRENDVERSE sees
/// all of them at once, so only TRENDVERSE can say "this climbed four places and eleven
/// publishers are now carrying it".
/// </para>
/// </summary>
public sealed class MoversController : Controller
{
    private readonly ITrendVelocityService _velocity;
    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;
    private readonly ISeoService _seo;

    public MoversController(
        ITrendVelocityService velocity,
        ITrendingService trending,
        ICategoryCountProvider categories,
        ISeoService seo)
    {
        _velocity = velocity;
        _trending = trending;
        _categories = categories;
        _seo = seo;
    }

    [HttpGet]
    [Route("/movers")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct);

        var rising = _velocity.GetMovers(18);
        var newcomers = _velocity.GetNewcomers(12);
        var crossSource = _velocity.GetCrossSource(12);

        ViewData["Title"] = "Trending Movers - What Is Climbing Right Now";
        ViewData["MetaDescription"] =
            "See which trending stories are climbing fastest, which ones just appeared and how many publishers are carrying each one - counted by TRENDVERSE from its own live snapshots.";
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.ItemList(
                _seo.SiteUrl,
                "Fastest climbing trending topics",
                rising.Select(m => (m.Title, $"/topic/{m.TopicId}", (string?)null))),
            StructuredDataBuilder.BreadcrumbList(_seo.SiteUrl, ("Movers", "/movers")),
            StructuredDataBuilder.Dataset(
                _seo.SiteUrl,
                "TRENDVERSE trend velocity dataset",
                "Rank movement, first-seen time and cross-source counts for trending topics, observed by TRENDVERSE from its own snapshots.")
        };

        return View(new MoversViewModel
        {
            Rising = rising,
            Newcomers = newcomers,
            CrossSource = crossSource,
            Categories = _categories.GetCategories(),
            IsLive = snapshot.IsLive,
            GeneratedAt = snapshot.GeneratedAt,
            SnapshotCount = _velocity.SnapshotCount,
            LastRecordedAt = _velocity.LastRecordedAt,
            TrackedCount = _velocity.GetAll(2000).Count
        });
    }
}
