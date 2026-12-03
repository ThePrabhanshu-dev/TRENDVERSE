using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

/// <summary>
/// The "Hire me" page. A visible entry point for freelance work, which converts far
/// better than a hidden contact link.
/// </summary>
public sealed class HireController : Controller
{
    private readonly ContactOptions _contact;
    private readonly ISeoService _seo;

    public HireController(IOptions<ContactOptions> contact, ISeoService seo)
    {
        _contact = contact.Value;
        _seo = seo;
    }

    [HttpGet]
    [Route("/hire")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Hire me";
        ViewData["MetaDescription"] =
            "Available for freelance full-stack and DevOps work: web apps, APIs, cloud setup, CI/CD and dashboards.";

        var sameAs = !string.IsNullOrWhiteSpace(_contact.GitHubProfileUrl)
            ? _contact.GitHubProfileUrl
            : _contact.LinkedInUrl;

        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.Person(
                _seo.SiteUrl,
                _contact.OwnerName,
                _contact.Role,
                _contact.Email,
                _contact.Phone,
                sameAs)
        };

        return View(_contact);
    }

    /// <summary>The service catalogue shown on the page.</summary>
    public static IReadOnlyList<(string Title, string Detail)> ServiceCatalogue { get; } = new[]
    {
        ("Full-stack web apps", "ASP.NET Core MVC and Web API, or Node and React, end to end - design, database, API and deployment."),
        ("Cloud and DevOps", "AWS, Azure or DigitalOcean, Docker images, CI/CD pipelines, HTTPS, monitoring and backups."),
        ("Dashboards and data UIs", "Live data views with filters, charts and refresh - the kind of interface this site is built on."),
        ("APIs and integrations", "REST APIs, webhooks, rate limiting, caching and the documentation that makes them usable."),
        ("Performance work", "Core Web Vitals, caching layers, CDN setup and asset pipelines for sites that feel slow."),
        ("Maintenance and support", "Bug fixes, dependency updates, monitoring and small monthly retainers.")
    };
}
