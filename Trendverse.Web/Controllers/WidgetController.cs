using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

/// <summary>
/// An embeddable "trending right now" widget plus the page that hands out the embed code.
/// <para>
/// The widget is a real data surface, not a link farm: it shows the live topics and their
/// category, and every link back to TRENDVERSE carries <c>rel="nofollow"</c> so an embed
/// can never be mistaken for a paid or manipulative link.
/// </para>
/// </summary>
public sealed class WidgetController : Controller
{
    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;
    private readonly ISeoService _seo;

    public WidgetController(ITrendingService trending, ICategoryCountProvider categories, ISeoService seo)
    {
        _trending = trending;
        _categories = categories;
        _seo = seo;
    }

    /// <summary>The page that explains the widget and hands out the embed snippet.</summary>
    [HttpGet]
    [Route("/widget")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct);

        ViewData["Title"] = "Embed the TRENDVERSE Widget";
        ViewData["MetaDescription"] =
            "Put live trending topics on your own site with a two-line embed. Free, no API key, no tracking and every link is marked nofollow.";
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.CollectionPage(
                _seo.SiteUrl,
                "TRENDVERSE embeddable widget",
                "A free embeddable widget showing live trending topics.",
                "/widget"),
            StructuredDataBuilder.BreadcrumbList(_seo.SiteUrl, ("Widget", "/widget"))
        };

        return View(new WidgetViewModel
        {
            Categories = _categories.GetCategories(),
            SiteUrl = _seo.SiteUrl,
            IsLive = snapshot.IsLive,
            GeneratedAt = snapshot.GeneratedAt
        });
    }

    /// <summary>
    /// The iframe target. Rendered with the bare widget layout so it drops into any page.
    /// </summary>
    [HttpGet]
    [Route("/embed/trending")]
    public async Task<IActionResult> Embed(string? category, int? count, CancellationToken ct)
    {
        var slug = string.IsNullOrWhiteSpace(category) ? null : category.Trim().ToLowerInvariant();
        if (slug is not null && CategoryCatalog.Find(slug) is null)
            slug = null;

        var snapshot = await _trending.GetSnapshotAsync(ct);

        var topics = snapshot.Topics
            .Where(t => slug is null || string.Equals(t.CategorySlug, slug, StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.Rank.HasValue ? 0 : 1)
            .ThenBy(t => t.Rank ?? int.MaxValue)
            .ThenByDescending(t => t.PublishedAt)
            .Take(Math.Clamp(count ?? 5, 1, 10))
            .ToList();

        // An embed must never be indexed: the same content already lives on the site.
        Response.Headers.CacheControl = "public, max-age=300";
        ViewData["Robots"] = "noindex, nofollow";

        return View(new WidgetEmbedViewModel
        {
            Topics = topics,
            CategorySlug = slug,
            CategoryName = slug is null ? "All categories" : CategoryCatalog.NameFor(slug),
            IsLive = snapshot.IsLive,
            GeneratedAt = snapshot.GeneratedAt
        });
    }
}
