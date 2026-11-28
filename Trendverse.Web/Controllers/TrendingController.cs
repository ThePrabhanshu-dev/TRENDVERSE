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

    public TrendingController(ITrendingService trending, ICategoryCountProvider categories, ISeoService seo)
    {
        _trending = trending;
        _categories = categories;
        _seo = seo;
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

    [HttpGet]
    [Route("/topic/{id}")]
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
        ViewData["OgType"] = "article";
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
            IsLive = snapshot.IsLive
        });
    }
}
