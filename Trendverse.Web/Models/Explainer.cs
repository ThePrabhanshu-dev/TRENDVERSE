namespace Trendverse.Web.Models;

/// <summary>
/// One evergreen explainer article: a section list, a summary and the metadata used for
/// the page title, the social card and the structured data block.
/// </summary>
public sealed class Explainer
{
    /// <summary>URL slug, e.g. <c>how-google-trends-works</c>.</summary>
    public required string Slug { get; init; }

    /// <summary>Headline shown on the page and in the social card.</summary>
    public required string Title { get; init; }

    /// <summary>One-line teaser used on the index page.</summary>
    public required string Summary { get; init; }

    /// <summary>Search-result description. Kept short and specific.</summary>
    public required string MetaDescription { get; init; }

    /// <summary>Topic label, e.g. "Methodology" or "Payments".</summary>
    public required string Topic { get; init; }

    /// <summary>Read time in minutes, computed from the body length.</summary>
    public required int ReadingMinutes { get; init; }

    /// <summary>Last editorial review date.</summary>
    public DateTimeOffset Updated { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>The body of the article, split into titled sections.</summary>
    public IReadOnlyList<ExplainerSection> Sections { get; init; } = Array.Empty<ExplainerSection>();

    /// <summary>Short bullet points shown at the end of the article.</summary>
    public IReadOnlyList<string> KeyTakeaways { get; init; } = Array.Empty<string>();

    /// <summary>Optional related TRENDVERSE category slug.</summary>
    public string? RelatedCategorySlug { get; init; }
}

/// <summary>A titled block inside an <see cref="Explainer"/>.</summary>
public sealed class ExplainerSection
{
    /// <summary>Section heading.</summary>
    public required string Heading { get; init; }

    /// <summary>The paragraphs of the section, in reading order.</summary>
    public IReadOnlyList<string> Paragraphs { get; init; } = Array.Empty<string>();
}
