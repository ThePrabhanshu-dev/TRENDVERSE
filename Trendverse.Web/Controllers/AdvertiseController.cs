using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trendverse.Web.Services.Core;

namespace Trendverse.Web.Controllers;

/// <summary>
/// Renders the Advertise page: the labelled sponsor placements available on TRENDVERSE and
/// the direct contact details for booking one. Every payment detail is read from the
/// "Contact" configuration section, like the Support page. No prices are listed because
/// each placement is agreed in writing before payment.
/// </summary>
public sealed class AdvertiseController : Controller
{
    private readonly ContactOptions _contact;

    public AdvertiseController(IOptions<ContactOptions> options)
    {
        _contact = options.Value;
    }

    [HttpGet]
    [Route("/advertise")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Advertise on TRENDVERSE";
        ViewData["MetaDescription"] =
            "Sponsor TRENDVERSE with a clearly labelled placement: sponsor strip, display ad slot, category sponsor or newsletter sponsor. Rankings never change.";

        return View(_contact);
    }
}
