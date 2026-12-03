using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

/// <summary>
/// The public API page. It documents every endpoint the site exposes so developers can
/// copy a URL instead of guessing, and it is where the developer-facing affiliate
/// placements live.
/// </summary>
public sealed class DeveloperController : Controller
{
    private readonly ISeoService _seo;

    public DeveloperController(ISeoService seo)
    {
        _seo = seo;
    }

    [HttpGet]
    [Route("/api")]
    public IActionResult Index()
    {
        ViewData["Title"] = "API";
        ViewData["MetaDescription"] =
            "The free TRENDVERSE JSON API - trending topics, categories, search, latest news and visitor stats. No key required.";

        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.CollectionPage(
                _seo.SiteUrl,
                "TRENDVERSE API",
                "Free JSON API for trending topics, categories, search and news.",
                "/api")
        };

        return View();
    }
}
