using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trendverse.Web.Services.Core;

namespace Trendverse.Web.Controllers;

/// <summary>
/// Renders the Support page, which explains how visitors can tip the project over UPI.
/// Every payment detail is read from the "Contact" configuration section, so the UPI
/// address can be changed without touching the view.
/// </summary>
public sealed class SupportController : Controller
{
    private readonly ContactOptions _contact;

    public SupportController(IOptions<ContactOptions> options)
    {
        _contact = options.Value;
    }

    [HttpGet]
    [Route("/support")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Support TRENDVERSE";
        ViewData["MetaDescription"] =
            "TRENDVERSE is free and independent. If it is useful to you, you can support it with a voluntary UPI tip in a few seconds.";

        return View(_contact);
    }
}
