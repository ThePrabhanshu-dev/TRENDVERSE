using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services;

namespace Trendverse.Web.Controllers;

public sealed class SearchController : Controller
{
    private const int MaxResults = 120;

    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;

    public SearchController(ITrendingService trending, ICategoryCountProvider categories)
    {
        _trending = trending;
        _categories = categories;
    }

    [HttpGet]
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
