using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services;

namespace Trendverse.Web.Controllers;

public sealed class CategoryController : Controller
{
    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;

    public CategoryController(ITrendingService trending, ICategoryCountProvider categories)
    {
        _trending = trending;
        _categories = categories;
    }

    [HttpGet]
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

        ViewData["Title"] = category.Name;
        ViewData["MetaDescription"] = category.Description;

        return View(new CategoryViewModel
        {
            Category = category,
            Topics = topics,
            Categories = _categories.GetCategories(),
            IsLive = snapshot.IsLive,
            GeneratedAt = snapshot.GeneratedAt
        });
    }
}
