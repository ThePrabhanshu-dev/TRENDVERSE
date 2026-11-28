namespace Trendverse.Web.Models;

/// <summary>
/// A single trending topic / story. Can originate from a live RSS feed, Google Trends
/// or the bundled sample dataset (in which case <see cref="IsLive"/> is false).
/// </summary>
public sealed class TrendingTopic
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required string Source { get; init; }
    public required string Url { get; init; }
    public required string Category { get; init; }
    public required string CategorySlug { get; init; }
    public DateTimeOffset PublishedAt { get; init; }
    public string? ImageUrl { get; init; }

    /// <summary>Traffic bucket published by Google Trends (e.g. "2000+"). Null when the source has no such figure.</summary>
    public string? Traffic { get; init; }

    /// <summary>Numeric trend position (1 = hottest) when the source ranks items. Null otherwise.</summary>
    public int? Rank { get; init; }

    /// <summary>"Google Trends", "RSS" or "Sample".</summary>
    public required string Origin { get; init; }

    /// <summary>False only for the bundled fallback dataset.</summary>
    public bool IsLive { get; init; } = true;

    /// <summary>True when a reliable popularity figure exists for this topic.</summary>
    public bool HasPopularitySignal => !string.IsNullOrWhiteSpace(Traffic) || Rank.HasValue;
}
