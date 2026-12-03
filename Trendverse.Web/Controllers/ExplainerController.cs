using Microsoft.AspNetCore.Mvc;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Content;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

/// <summary>
/// Serves the evergreen explainer library.
/// <para>
/// Trending pages are rebuilt every few minutes, so they are a poor long-term landing
/// page. Explainers answer questions that do not change weekly, which is what earns
/// durable search traffic and backlinks.
/// </para>
/// </summary>
public sealed class ExplainerController : Controller
{
    private readonly ISeoService _seo;
    private readonly ICategoryCountProvider _categories;

    public ExplainerController(ISeoService seo, ICategoryCountProvider categories)
    {
        _seo = seo;
        _categories = categories;
    }

    [HttpGet]
    [Route("/explainer")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Explainer";
        ViewData["MetaDescription"] =
            "Evergreen explainers from TRENDVERSE: how trending topics are picked and ranked, how Google Trends works, what UPI is, and how to read a trending topic without being misled.";
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.CollectionPage(
                _seo.SiteUrl,
                "TRENDVERSE Explainer",
                "Evergreen guides and explainers from TRENDVERSE.",
                "/explainer"),
            StructuredDataBuilder.ItemList(
                _seo.SiteUrl,
                "Explainer articles",
                ExplainerCatalog.All.Select(e => (e.Title, $"/explainer/{e.Slug}", (string?)null))),
            StructuredDataBuilder.BreadcrumbList(_seo.SiteUrl, ("Explainer", "/explainer"))
        };

        return View(new ExplainerIndexViewModel
        {
            Explainers = ExplainerCatalog.All,
            Categories = _categories.GetCategories()
        });
    }

    [HttpGet]
    [Route("/explainer/{slug}")]
    public IActionResult Show(string slug)
    {
        var explainer = ExplainerCatalog.Find(slug);

        if (explainer is null)
        {
            Response.StatusCode = 404;
            ViewData["Title"] = "Explainer not found";
            return View("Error", new ErrorViewModel
            {
                RequestId = HttpContext.TraceIdentifier,
                StatusCode = 404,
                Title = "Explainer not found",
                Message = "That explainer does not exist. Browse the full library to find what you are after."
            });
        }

        ViewData["Title"] = explainer.Title;
        ViewData["MetaDescription"] = explainer.MetaDescription;
        ViewData["OgType"] = "article";

        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.Article(
                _seo.SiteUrl,
                explainer.Title,
                explainer.MetaDescription,
                $"/explainer/{explainer.Slug}",
                explainer.Updated,
                explainer.Updated,
                author: "TRENDVERSE Editorial",
                section: explainer.Topic,
                keywords: new[] { explainer.Topic, "trending topics", "TRENDVERSE" }),
            StructuredDataBuilder.BreadcrumbList(
                _seo.SiteUrl,
                ("Explainer", "/explainer"),
                (explainer.Title, $"/explainer/{explainer.Slug}"))
        };

        return View(new ExplainerShowViewModel
        {
            Explainer = explainer,
            Related = ExplainerCatalog.All
                .Where(e => !string.Equals(e.Slug, explainer.Slug, StringComparison.OrdinalIgnoreCase))
                .Take(3)
                .ToList(),
            Categories = _categories.GetCategories()
        });
    }
}
