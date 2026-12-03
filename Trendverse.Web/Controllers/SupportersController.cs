using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;

namespace Trendverse.Web.Controllers;

/// <summary>
/// The supporters wall. A visitor types the name they want shown, ticks the opt-in box and
/// the name appears on the public wall. No address, no amount and no payment id is stored.
/// </summary>
public sealed class SupportersController : Controller
{
    /// <summary>Field name of the hidden honeypot input.</summary>
    private const string HoneypotField = "website";

    private readonly ISupportersService _supporters;
    private readonly SupportersOptions _options;

    public SupportersController(
        ISupportersService supporters,
        IOptions<SupportersOptions> options)
    {
        _supporters = supporters;
        _options = options.Value;
    }

    [HttpGet]
    [Route("/supporters")]
    public IActionResult Index()
    {
        if (!_options.Enabled)
            return NotFound();

        ViewData["Title"] = "Supporters";
        ViewData["MetaDescription"] =
            "The people who keep TRENDVERSE free. Names only - no amounts, no addresses, no tracking.";

        return View(new SupportersViewModel
        {
            Supporters = _supporters.GetWall(),
            Note = _options.Note
        });
    }

    /// <summary>
    /// Adds a name to the wall. Answers with the same small JSON contract the newsletter
    /// form uses, so both forms share one code path in <c>site.js</c>.
    /// </summary>
    [HttpPost]
    [Route("/supporters/join")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Join(
        [FromForm] string? name,
        [FromForm] string? message,
        [FromForm] string? website,
        [FromForm] bool consent,
        CancellationToken ct)
    {
        if (!_options.Enabled)
            return StatusCode(StatusCodes.Status404NotFound, new { ok = false, message = "The wall is closed." });

        // Honeypot: a real visitor never sees this field, so anything in it is a bot.
        if (!string.IsNullOrWhiteSpace(website))
            return Json(new { ok = true, message = "Thank you - your name is on the wall." });

        if (!consent)
            return Json(new { ok = false, message = "Please tick the box to allow your name to be shown." });

        var result = await _supporters.AddAsync(name, message, ct);
        return Json(new { ok = result.Succeeded, message = result.Message });
    }

    /// <summary>The JSON form of the wall, for the small widget and for tests.</summary>
    [HttpGet]
    [Route("/api/supporters")]
    public IActionResult Wall()
    {
        if (!_options.Enabled)
            return NotFound(new { message = "The supporters wall is not available." });

        var supporters = _supporters.GetWall();
        return Ok(new
        {
            count = supporters.Count,
            supporters = supporters.Select(s => new
            {
                name = s.Name,
                message = s.Message,
                createdAt = s.CreatedAtUtc
            }),
            generatedAt = DateTimeOffset.UtcNow
        });
    }
}
