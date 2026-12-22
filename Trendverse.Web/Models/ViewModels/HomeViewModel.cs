using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;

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

    /// <summary>
    /// The stories climbing fastest, counted by TRENDVERSE from its own snapshots. This is
    /// the original-value rail: no upstream source publishes movement between snapshots.
    /// </summary>
    public IReadOnlyList<TrendMover> Movers { get; init; } = Array.Empty<TrendMover>();

    /// <summary>The poll of the day, or <c>null</c> when live data is unavailable.</summary>
    public DailyPoll? Poll { get; init; }
}

