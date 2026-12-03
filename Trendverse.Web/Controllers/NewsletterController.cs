using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Seo;


namespace Trendverse.Web.Controllers;

/// <summary>
/// The real newsletter. Signups are stored on disk and - when a provider is configured -
/// forwarded to Buttondown or Brevo so the weekly email can be sent from there.
/// </summary>
public sealed class NewsletterController : Controller
{
    private readonly INewsletterService _newsletter;
    private readonly NewsletterOptions _options;
    private readonly ISeoService _seo;
    private readonly ISignupThrottle _throttle;

    public NewsletterController(
        INewsletterService newsletter,
        IOptions<NewsletterOptions> options,
        ISeoService seo,
        ISignupThrottle throttle)
    {
        _newsletter = newsletter;
        _options = options.Value;
        _seo = seo;
        _throttle = throttle;
    }

    [HttpGet]
    [Route("/newsletter")]
    public IActionResult Index(string? status, string? error)
    {
        ViewData["Title"] = "The Weekly Briefing";
        ViewData["MetaDescription"] =
            "One e-mail a week with the topics, signals and stories that actually moved the conversation on TRENDVERSE. Free, one click to leave.";
        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.CollectionPage(
                _seo.SiteUrl,
                "The Weekly Briefing",
                "One e-mail a week with the topics, signals and stories that moved the conversation on TRENDVERSE.",
                "/newsletter"),
            StructuredDataBuilder.BreadcrumbList(_seo.SiteUrl, ("Newsletter", "/newsletter"))
        };

        return View(new NewsletterViewModel
        {
            Enabled = _newsletter.IsEnabled,
            Frequency = _options.Frequency,
            SenderName = _options.SenderName,
            SubscriberCount = _newsletter.SubscriberCount,
            Status = status,
            StatusIsError = !string.IsNullOrWhiteSpace(error)
        });
    }

    [HttpPost]
    [Route("/newsletter/subscribe")]
    public async Task<IActionResult> Subscribe([FromForm] string? email, [FromForm] string? source, [FromForm] string? website)
    {
        // Honeypot: a hidden field only a bot would fill in.
        if (!string.IsNullOrWhiteSpace(website))
            return Json(new { ok = true, message = "Thanks for subscribing." });

        if (!_throttle.TryAcquire(HttpContext.Connection.RemoteIpAddress?.ToString()))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new { ok = false, message = "Too many attempts from this address. Please try again in a few minutes." });
        }

        var result = await _newsletter.SubscribeAsync(email, source ?? Request.Path, HttpContext.RequestAborted);

        return Json(new { ok = result.Succeeded, message = result.Message });
    }

    [HttpPost]
    [Route("/newsletter/unsubscribe")]
    public async Task<IActionResult> Unsubscribe([FromForm] string? email)
    {
        if (!_throttle.TryAcquire(HttpContext.Connection.RemoteIpAddress?.ToString()))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new { ok = false, message = "Too many attempts from this address. Please try again in a few minutes." });
        }

        var result = await _newsletter.UnsubscribeAsync(email, HttpContext.RequestAborted);

        return Json(new { ok = result.Succeeded, message = result.Message });
    }
}
