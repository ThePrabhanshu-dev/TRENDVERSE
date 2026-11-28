namespace Trendverse.Web.Models;

/// <summary>
/// A trending category (AI, Cricket, Bollywood, ...) shown on the homepage grid.
/// </summary>
public sealed class CategoryInfo
{
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Icon { get; init; }
    public required string Gradient { get; init; }
    public required string Accent { get; init; }
    public required string Glyph { get; init; }
    public int TopicCount { get; set; }
}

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

/// <summary>
/// A raw news article, used by the "Latest Trending Stories" section and the news API.
/// </summary>
public sealed class NewsArticle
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
    public bool IsLive { get; init; } = true;
}

/// <summary>
/// Lightweight status envelope returned by the public API endpoints.
/// </summary>
public sealed class TrendingSnapshot
{
    public required IReadOnlyList<TrendingTopic> Topics { get; init; }
    public required IReadOnlyList<NewsArticle> Articles { get; init; }
    public required DateTimeOffset GeneratedAt { get; init; }
    public required bool IsLive { get; init; }
    public required IReadOnlyList<string> LiveSources { get; init; }
    public IReadOnlyList<string> FailedSources { get; init; } = Array.Empty<string>();
    public string? Message { get; init; }
}
