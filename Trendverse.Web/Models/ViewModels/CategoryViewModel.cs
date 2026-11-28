using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model backing the category landing and category list pages.</summary>
public sealed class CategoryViewModel
{
    public required CategoryInfo Category { get; init; }
    public IReadOnlyList<TrendingTopic> Topics { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
    public bool IsLive { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
}
