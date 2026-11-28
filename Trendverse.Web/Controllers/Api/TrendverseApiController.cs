using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Web.Controllers.Api;

/// <summary>
/// Attribute-routed Web API surface for TRENDVERSE. These endpoints mirror the
/// minimal API routes declared in Program.cs so both styles are available.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public sealed class TrendverseApiController : ControllerBase
{
    private readonly ITrendingService _trending;
    private readonly INewsService _news;
    private readonly ICategoryCountProvider _categories;

    public TrendverseApiController(
        ITrendingService trending,
        INewsService news,
        ICategoryCountProvider categories)
    {
        _trending = trending;
        _news = news;
        _categories = categories;
    }

    /// <summary>All trending topics currently in the snapshot.</summary>
    [HttpGet("trending")]
    public async Task<IActionResult> GetTrending(CancellationToken ct)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct);
        return Ok(new
        {
            generatedAt = snapshot.GeneratedAt,
            isLive = snapshot.IsLive,
            count = snapshot.Topics.Count,
            liveSources = snapshot.LiveSources,
            failedSources = snapshot.FailedSources,
            message = snapshot.Message,
            topics = snapshot.Topics
        });
    }

    /// <summary>Top trending topics.</summary>
    [HttpGet("trending/top")]
    public async Task<IActionResult> GetTop([FromQuery] int count = 10, CancellationToken ct = default)
    {
        return Ok(await _trending.GetTopAsync(count, ct));
    }

    /// <summary>Trending topics belonging to one category.</summary>
    [HttpGet("trending/category/{category}")]
    public async Task<IActionResult> GetByCategory(string category, CancellationToken ct)
    {
        var slug = category.Trim().ToLowerInvariant();
        if (CategoryCatalog.Find(slug) is null)
        {
            return NotFound(new { message = $"Unknown category '{category}'." });
        }

        return Ok(await _trending.GetByCategoryAsync(slug, ct));
    }

    /// <summary>Keyword search across every category.</summary>
    [HttpGet("trending/search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? query,
        [FromQuery] string? category,
        [FromQuery] string? sort,
        CancellationToken ct = default)
    {
        var result = await _trending.SearchAsync(query, category, sort, ct);
        return Ok(new
        {
            query,
            category,
            sort = sort ?? "latest",
            totalCount = result.TotalCount,
            isLive = result.IsLive,
            generatedAt = result.GeneratedAt,
            results = result.Results
        });
    }

    /// <summary>The 18 TRENDVERSE categories with their live topic counts.</summary>
    [HttpGet("categories")]
    public IActionResult GetCategories() => Ok(_categories.GetCategories());

    /// <summary>Latest trending stories.</summary>
    [HttpGet("news/latest")]
    public async Task<IActionResult> GetLatestNews([FromQuery] int count = 20, CancellationToken ct = default)
    {
        return Ok(await _news.GetLatestAsync(count, ct));
    }
}
