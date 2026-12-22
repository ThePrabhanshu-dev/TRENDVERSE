using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model backing the single-topic detail page.</summary>
public sealed class TopicDetailsViewModel
{
    public TrendingTopic? Topic { get; init; }
    public IReadOnlyList<TrendingTopic> RelatedTopics { get; init; } = Array.Empty<TrendingTopic>();
    public IReadOnlyList<NewsArticle> RelatedStories { get; init; } = Array.Empty<NewsArticle>();
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
    public bool IsLive { get; init; }

    /// <summary>
    /// What TRENDVERSE itself has recorded about this story: how its source rank moved, when
    /// the site first saw it and how many publishers carried it. <c>null</c> when the story
    /// is not (yet) in the velocity history.
    /// </summary>
    public TrendMover? Mover { get; init; }

    /// <summary>The reaction tallies of this topic.</summary>
    public TopicReactions? Reactions { get; init; }

    /// <summary>Snapshot timestamp, used as the reference point for every "x ago" label.</summary>
    public DateTimeOffset GeneratedAt { get; init; }
}
