using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model backing the homepage dashboard.</summary>
public sealed class HomeViewModel
{
    public IReadOnlyList<TrendingTopic> TrendingNow { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<TrendingTopic> TopTen { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<TrendingTopic> MostPopular { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<NewsArticle> LatestStories { get; init; } = Array.Empty<NewsArticle>();
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
    public DateTimeOffset GeneratedAt { get; init; }
    public bool IsLive { get; init; }
    public IReadOnlyList<string> LiveSources { get; init; } = Array.Empty<string>();
}

