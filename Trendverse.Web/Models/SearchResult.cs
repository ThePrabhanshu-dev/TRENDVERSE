namespace Trendverse.Web.Models;

/// <summary>Result of a keyword / category search.</summary>
public sealed record SearchResult(
    IReadOnlyList<TrendingTopic> Results,
    int TotalCount,
    bool IsLive,
    DateTimeOffset GeneratedAt);
