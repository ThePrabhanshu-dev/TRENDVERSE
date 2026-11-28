namespace Trendverse.Web.Services.Seo;

/// <summary>
/// Builds search-engine friendly titles, meta descriptions and robots directives.
/// Google truncates titles around 60 characters and descriptions around 155-160,
/// so values are clamped to those limits without cutting words in half.
/// </summary>
public static class SeoMetadata
{
    public const string SiteName = "TRENDVERSE";
    public const int MaxTitleLength = 65;
    public const int MaxDescriptionLength = 158;

    /// <summary>Builds a page title clamped to <see cref="MaxTitleLength"/>.</summary>
    public static string BuildTitle(string? pageTitle, string siteName = SiteName)
    {
        var title = (pageTitle ?? string.Empty).Trim();

        if (title.Length == 0)
            return siteName;

        // If the page title already carries the brand (e.g. "About TRENDVERSE") do not
        // repeat it - "About TRENDVERSE | TRENDVERSE" reads badly and wastes pixels.
        var combined = title.Contains(siteName, StringComparison.OrdinalIgnoreCase)
            ? title
            : $"{title} | {siteName}";

        return Truncate(combined, MaxTitleLength);
    }

    /// <summary>Builds a meta description, clamped to <see cref="MaxDescriptionLength"/> characters.</summary>
    public static string BuildDescription(string? description, string? fallback = null)
    {
        var text = (description ?? string.Empty).Trim();

        if (text.Length == 0)
            text = (fallback ?? string.Empty).Trim();

        if (text.Length == 0)
            return $"Discover what's trending right now on {SiteName} - live topics, stories and categories from free public sources.";

        return Truncate(text, MaxDescriptionLength);
    }

    /// <summary>Truncates a value on a word boundary and appends an ellipsis when it was cut.</summary>
    public static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length <= maxLength)
            return value ?? string.Empty;

        if (maxLength <= 3)
            return value[..Math.Max(0, maxLength)];

        var hard = value[..maxLength];
        var lastSpace = hard.LastIndexOf(' ');

        var cut = lastSpace > maxLength / 2 ? hard[..lastSpace] : hard;
        cut = cut.TrimEnd(' ', '-', '|', ',', ':', ';');

        // The ellipsis is part of the budget, so the final value never exceeds maxLength.
        if (cut.Length + 3 > maxLength)
            cut = cut[..(maxLength - 3)].TrimEnd(' ', '-', '|', ',', ':', ';');

        return cut + "...";
    }

    /// <summary>Builds a robots meta directive.</summary>
    public static string Robots(bool index, bool follow) =>
        $"{(index ? "index" : "noindex")}, {(follow ? "follow" : "nofollow")}";

    /// <summary>Robots directive for pages that should be crawled but not indexed.</summary>
    public const string NoIndexFollow = "noindex, follow";
}