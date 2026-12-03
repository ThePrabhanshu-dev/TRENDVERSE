using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

public sealed class CategoryController : Controller
{
    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;
    private readonly ISeoService _seo;

    public CategoryController(ITrendingService trending, ICategoryCountProvider categories, ISeoService seo)
    {
        _trending = trending;
        _categories = categories;
        _seo = seo;
    }

    [HttpGet]
    [Route("/categories")]
    public IActionResult All()
    {
        ViewData["Title"] = "Trending Categories";
        ViewData["MetaDescription"] =
            "Browse all TRENDVERSE trending categories — AI, technology, India news, world news, business, entertainment, sports, cricket, gaming, education, science, health, automobile, startups, government and jobs, and social media.";
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.CollectionPage(
                _seo.SiteUrl,
                "Trending Categories",
                "Every trending category tracked by TRENDVERSE.",
                "/categories"),
            StructuredDataBuilder.BreadcrumbList(_seo.SiteUrl, ("Categories", "/categories"))
        };

        return View("All", _categories.GetCategories().ToList());
    }

    [HttpGet]
    [Route("/category/{slug?}")]
    public async Task<IActionResult> Index(string? slug, CancellationToken ct)
    {
        var category = CategoryCatalog.Find(slug);

        if (category is null && string.IsNullOrWhiteSpace(slug))
        {
            ViewData["Title"] = "Trending Categories";
            ViewData["MetaDescription"] =
                "Browse all TRENDVERSE trending categories — AI, technology, India news, world news, business, entertainment, sports, cricket, gaming, education, science, health, automobile, startups, government and jobs, and social media.";
            return View("All", _categories.GetCategories().ToList());
        }

        if (category is null)
        {
            Response.StatusCode = 404;
            ViewData["Title"] = "Category not found";
            return View("Error", new ErrorViewModel
            {
                RequestId = HttpContext.TraceIdentifier,
                StatusCode = 404,
                Title = "Category not found",
                Message = "That trending category does not exist. Explore the full category list to find what you are after."
            });
        }

        var topics = await _trending.GetByCategoryAsync(category.Slug, ct);
        var snapshot = await _trending.GetSnapshotAsync(ct);

        // The static catalog holds only metadata; the enriched copy (editorial intro,
        // live topic count) comes from the count provider.
        var all = _categories.GetCategories();
        var enriched = all.FirstOrDefault(c => string.Equals(c.Slug, category.Slug, StringComparison.OrdinalIgnoreCase));
        if (enriched is not null) category = enriched;

        ViewData["Title"] = category.Name;
        ViewData["MetaDescription"] = category.Description;
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.CollectionPage(
                _seo.SiteUrl,
                category.Name,
                category.Description,
                $"/category/{category.Slug}"),
            StructuredDataBuilder.ItemList(
                _seo.SiteUrl,
                $"Trending in {category.Name}",
                topics.Select(t => (t.Title, $"/topic/{t.Id}", (string?)null))),
            StructuredDataBuilder.BreadcrumbList(
                _seo.SiteUrl,
                ("Categories", "/categories"),
                (category.Name, $"/category/{category.Slug}"))
        };

        return View(new CategoryViewModel
        {
            Category = category,
            Topics = topics,
            Categories = all,
            IsLive = snapshot.IsLive,
            GeneratedAt = snapshot.GeneratedAt
        });
    }
}
