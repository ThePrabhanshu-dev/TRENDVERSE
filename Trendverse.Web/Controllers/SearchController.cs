using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

public sealed class SearchController : Controller
{
    private const int MaxResults = 120;

    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;
    private readonly ISeoService _seo;

    public SearchController(ITrendingService trending, ICategoryCountProvider categories, ISeoService seo)
    {
        _trending = trending;
        _categories = categories;
        _seo = seo;
    }

    [HttpGet]
    [Route("/search")]
    public async Task<IActionResult> Index(string? query, string? category, string? sort, CancellationToken ct)
    {
        var normalizedQuery = (query ?? string.Empty).Trim();
        var normalizedCategory = string.IsNullOrWhiteSpace(category) ? null : category.Trim().ToLowerInvariant();
        var normalizedSort = string.IsNullOrWhiteSpace(sort) ? "latest" : sort.Trim().ToLowerInvariant();

        if (normalizedSort is not ("latest" or "popularity"))
            normalizedSort = "latest";

        var result = await _trending.SearchAsync(normalizedQuery, normalizedCategory, normalizedSort, ct);

        ViewData["Title"] = string.IsNullOrEmpty(normalizedQuery)
            ? "Search trending topics"
            : $"Search results for \"{normalizedQuery}\"";

        ViewData["MetaDescription"] = "Search live trending topics across every TRENDVERSE category.";

        // Result pages are thin, query-specific and can explode combinatorially
        // (/search?query=x&category=y&sort=z). Keep them crawlable so the engines can
        // see the noindex directive, but do not let them compete in the index.
        ViewData["Robots"] = SeoMetadata.NoIndexFollow;
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.CollectionPage(
                _seo.SiteUrl,
                string.IsNullOrEmpty(normalizedQuery) ? "Search trending topics" : $"Search results for \"{normalizedQuery}\"",
                "Search live trending topics across every TRENDVERSE category.",
                "/search")
        };

        return View(new SearchViewModel
        {
            Query = normalizedQuery,
            Category = normalizedCategory,
            Sort = normalizedSort,
            Results = result.Results.Take(MaxResults).ToList(),
            Categories = _categories.GetCategories(),
            TotalCount = result.TotalCount,
            IsLive = result.IsLive,
            GeneratedAt = result.GeneratedAt
        });
    }
}
