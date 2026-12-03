namespace Trendverse.Web.Services.Core;

/// <summary>One affiliate placement.</summary>
/// <param name="Name">Label shown on the card.</param>
/// <param name="Title">Headline of the card.</param>
/// <param name="Description">One line explaining what the reader gets.</param>
/// <param name="Url">The affiliate link.</param>
/// <param name="Cta">Button label.</param>
/// <param name="Icon">Bootstrap Icons class for the card.</param>
/// <param name="CategorySlugs">
/// Category pages the block may appear on. Empty means the block is hidden on category
/// pages and only used where it is placed explicitly.
/// </param>
/// <param name="Pages">
/// Standalone pages the block may appear on, by route key ("about", "api"). Empty means
/// the block is only shown on the pages it is placed in explicitly.
/// </param>
public sealed record AffiliateSlot(
    string Name,
    string Title,
    string Description,
    string Url,
    string Cta = "Check it out",
    string Icon = "bi-bag",
    string[]? CategorySlugs = null,
    string[]? Pages = null);

/// <summary>
/// Configuration for the affiliate placements. Bound from the "Affiliate" section of
/// <c>appsettings.json</c>. Everything is off by default, so the site never shows a link
/// the owner has not explicitly configured.
/// </summary>
public sealed class AffiliateOptions
{
    /// <summary>Master switch for affiliate placements.</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Disclosure text shown with every affiliate block. Undisclosed affiliate links break
    /// Indian consumer-protection rules and the AdSense policy, so this is never optional.
    /// </summary>
    public string DisclosureText { get; set; } =
        "Some links below are affiliate links. If you buy through them, TRENDVERSE may earn a " +
        "small commission at no extra cost to you.";

    /// <summary>The configured placements.</summary>
    public AffiliateSlot[] Slots { get; set; } = Array.Empty<AffiliateSlot>();

    /// <summary>
    /// Returns the slots that may be shown on a category page. An empty
    /// <see cref="AffiliateSlot.CategorySlugs"/> means "no category page".
    /// </summary>
    public IEnumerable<AffiliateSlot> ForCategory(string? slug)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(slug))
            yield break;

        foreach (var slot in Slots)
        {
            var slugs = slot.CategorySlugs ?? Array.Empty<string>();
            if (slugs.Any(s => string.Equals(s, slug, StringComparison.OrdinalIgnoreCase)))
                yield return slot;
        }
    }

    /// <summary>
    /// Returns the slots configured for a standalone page ("about", "api"). These are the
    /// placements a developer audience is most likely to act on.
    /// </summary>
    public IEnumerable<AffiliateSlot> ForPage(string? page)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(page))
            yield break;

        foreach (var slot in Slots)
        {
            var pages = slot.Pages ?? Array.Empty<string>();
            if (pages.Any(p => string.Equals(p, page, StringComparison.OrdinalIgnoreCase)))
                yield return slot;
        }
    }
}
