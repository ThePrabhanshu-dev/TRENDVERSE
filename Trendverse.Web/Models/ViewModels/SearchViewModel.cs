using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model backing the search results page.</summary>
public sealed class SearchViewModel
{
    public string Query { get; init; } = string.Empty;
    public string? Category { get; init; }
    public string Sort { get; init; } = "latest";
    public IReadOnlyList<TrendingTopic> Results { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
    public int TotalCount { get; init; }
    public bool IsLive { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
}
