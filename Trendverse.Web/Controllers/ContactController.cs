using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Controllers;

/// <summary>
/// Renders the Contact Us page. Every detail is read from configuration so the page
/// can be updated without a code change.
/// </summary>
public sealed class ContactController : Controller
{
    private readonly ContactOptions _contact;
    private readonly ISeoService _seo;

    public ContactController(IOptions<ContactOptions> options, ISeoService seo)
    {
        _contact = options.Value;
        _seo = seo;
    }

    [HttpGet]
    [Route("/contact")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Contact";
        ViewData["MetaDescription"] =
            "Get in touch with the creator of TRENDVERSE - phone, e-mail, GitHub and LinkedIn details, plus the full source code of the project.";

        ViewData["JsonLd"] = new[]
        {
            StructuredDataBuilder.Person(
                _seo.SiteUrl,
                _contact.OwnerName,
                _contact.Role,
                _contact.Email,
                _contact.Phone,
                new[] { _contact.GitHubProfileUrl, _contact.LinkedInUrl })
        };

        return View(_contact);
    }
}
