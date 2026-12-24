using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trendverse.Web.Models;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly ITrendingService _trending;
    private readonly ICategoryCountProvider _categories;
    private readonly ISeoService _seo;
    private readonly ITrendVelocityService _velocity;
    private readonly IDailyPollService _polls;
    private readonly ContactOptions _contact;

    public HomeController(
        ITrendingService trending,
        ICategoryCountProvider categories,
        ISeoService seo,
        ITrendVelocityService velocity,
        IDailyPollService polls,
        IOptions<ContactOptions> contact)
    {
        _trending = trending;
        _categories = categories;
        _seo = seo;
        _velocity = velocity;
        _polls = polls;
        _contact = contact.Value;
    }

    [HttpGet]
    [Route("/")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct);
        var categories = _categories.GetCategories();

        var viewModel = new HomeViewModel
        {
            TrendingNow = snapshot.Topics.Take(12).ToList(),
            TopTen = await _trending.GetTopAsync(10, ct),
            MostPopular = await _trending.GetPopularAsync(10, ct),
            LatestStories = snapshot.Articles.Take(12).ToList(),
            Categories = categories,
            GeneratedAt = snapshot.GeneratedAt,
            IsLive = snapshot.IsLive,
            LiveSources = snapshot.LiveSources,
            // The original-value rails. Both are empty until the site has recorded at least
            // one live snapshot, and the views render their empty states rather than filler.
            Movers = _velocity.GetMovers(6),
            Poll = await _polls.GetTodayAsync(ct)
        };

        if (!snapshot.IsLive && snapshot.Message is not null)
        {
            ViewData["StatusMessage"] = snapshot.Message;
        }

        ViewData["Title"] = "TRENDVERSE — What's Trending Right Now";
        ViewData["MetaDescription"] =
            "TRENDVERSE discovers what's trending around you — live topics, stories and categories aggregated from free public sources.";
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.ItemList(
                _seo.SiteUrl,
                "Trending topics on TRENDVERSE",
                viewModel.TrendingNow.Select(t => (t.Title, $"/topic/{t.Id}", (string?)null)))
        };

        return View(viewModel);
    }

    [HttpGet]
    [Route("/about")]
    public IActionResult About()
    {
        ViewData["Title"] = "About TRENDVERSE";
        ViewData["MetaDescription"] =
            "TRENDVERSE is a 3D trending topics discovery experience built on ASP.NET Core MVC and Web API on .NET 10, aggregating free public live sources.";

        // E-E-A-T: name the person behind the site, not just the project, and link the
        // public profiles (GitHub and LinkedIn) so search engines can confirm the same person.
        var sameAs = new[] { _contact.GitHubProfileUrl, _contact.LinkedInUrl };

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

    [HttpGet]
    [Route("/privacy")]
    public IActionResult Privacy()
    {
        ViewData["Title"] = "Privacy Policy";
        ViewData["MetaDescription"] =
            "How TRENDVERSE handles data: no accounts, no tracking cookies, and a plain-English account of " +
            "every optional thing you can choose to give us - the newsletter address, the supporters wall name, and ads.";

        return View();
    }

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? statusCode = null)
    {
        var code = statusCode ?? 500;

        var model = new ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier,
            StatusCode = code,
            Title = code switch
            {
                404 => "We could not find that page",
                403 => "Access denied",
                _ => "Something went wrong"
            },
            Message = code switch
            {
                404 => "The page you are looking for has drifted out of orbit.",
                403 => "You do not have permission to view this page.",
                _ => "An unexpected error occurred while loading TRENDVERSE. Please try again."
            }
        };

        if (code == 404)
        {
            Response.StatusCode = 404;
        }

        ViewData["Title"] = model.Title;
        return View("Error", model);
    }

    [HttpGet]
    [Route("/404")]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = 404;
        ViewData["Title"] = "Page not found";
        return View("Error", new ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier,
            StatusCode = 404,
            Title = "We could not find that page",
            Message = "The page you are looking for has drifted out of orbit. Head back home to explore what is trending right now."
        });
    }
}
