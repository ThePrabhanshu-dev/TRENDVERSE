using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model backing the single-topic detail page.</summary>
public sealed class TopicDetailsViewModel
{
    public TrendingTopic? Topic { get; init; }
    public IReadOnlyList<TrendingTopic> RelatedTopics { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<NewsArticle> RelatedStories { get; init; } = Array.Empty<NewsArticle>();
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
    public bool IsLive { get; init; }
}
