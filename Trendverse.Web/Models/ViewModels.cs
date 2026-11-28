using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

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

public sealed class TopicDetailsViewModel
{
    public TrendingTopic? Topic { get; init; }
    public IReadOnlyList<TrendingTopic> RelatedTopics { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<NewsArticle> RelatedStories { get; init; } = Array.Empty<NewsArticle>();
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
    public bool IsLive { get; init; }
}

public sealed class CategoryViewModel
{
    public required CategoryInfo Category { get; init; }
    public IReadOnlyList<TrendingTopic> Topics { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
    public bool IsLive { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
}

public sealed class ErrorViewModel
{
    public string? RequestId { get; init; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    public int StatusCode { get; init; } = 500;
    public string Title { get; init; } = "Something went wrong";
    public string Message { get; init; } = "An unexpected error occurred while loading TRENDVERSE.";
}
