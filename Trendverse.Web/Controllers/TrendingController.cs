using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services;

namespace Trendverse.Web.Controllers;

public sealed class TrendingController : Controller
{
    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;

    public TrendingController(ITrendingService trending, ICategoryCountProvider categories)
    {
        _trending = trending;
        _categories = categories;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct);

        ViewData["Title"] = "Trending Now";
        ViewData["MetaDescription"] =
            "Live trending topics aggregated from public news feeds and Google Trends, refreshed every few minutes.";

        return View(new SearchViewModel
        {
            Results = snapshot.Topics.Take(60).ToList(),
            Categories = _categories.GetCategories(),
            TotalCount = snapshot.Topics.Count,
            IsLive = snapshot.IsLive,
            GeneratedAt = snapshot.GeneratedAt,
            Sort = "latest"
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken ct)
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

        return View(new TopicDetailsViewModel
        {
            Topic = topic,
            RelatedTopics = related,
            RelatedStories = relatedStories,
            Categories = _categories.GetCategories(),
            IsLive = snapshot.IsLive
        });
    }
}
