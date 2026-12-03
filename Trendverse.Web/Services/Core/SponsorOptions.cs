namespace Trendverse.Web.Services.Core;

/// <summary>
/// Configuration for the optional category sponsorship. Bound from the "Sponsor" section
/// of <c>appsettings.json</c>. A sponsored category shows a small, clearly labelled
/// "presented by" strip - the standard way a publisher sells a section without dressing
/// the placement up as editorial content.
/// </summary>
public sealed class SponsorOptions
{
    /// <summary>Master switch for the sponsor strip.</summary>
    public bool Enabled { get; set; }

    /// <summary>Name of the sponsor.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Link to the sponsor's site.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>One line describing what the sponsor does.</summary>
    public string Tagline { get; set; } = string.Empty;

    /// <summary>
    /// Category slugs the sponsor covers. An empty list means every category, which is
    /// only sensible for a site-wide sponsor.
    /// </summary>
    public string[] CategorySlugs { get; set; } = Array.Empty<string>();

    /// <summary>Whether a sponsor is configured for the given category.</summary>
    public bool Covers(string? slug)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(Name))
            return false;

        if (CategorySlugs.Length == 0)
            return true;

        return CategorySlugs.Any(s => string.Equals(s, slug, StringComparison.OrdinalIgnoreCase));
    }
}
