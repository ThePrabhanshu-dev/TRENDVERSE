using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>
/// Backs the dated "Trending in India Today" hub. A stable URL with a dated heading is the
/// page Google and readers can cite day after day, unlike a feed that changes every minute.
/// </summary>
public sealed class TodayTrendingViewModel
{
    /// <summary>Human-readable date, e.g. "Monday, 1 December 2026" (IST).</summary>
    public string DateLabel { get; init; } = string.Empty;

    /// <summary>ISO date used in the &lt;time&gt; element, e.g. "2026-12-01".</summary>
    public string DateIso { get; init; } = string.Empty;

    public IReadOnlyList<TrendingTopic> Topics { get; init; } = Array.Empty<TrendingTopic>();

    /// <summary>Topics that carry a genuine rank or search volume from the source.</summary>
    public int SignalCount { get; init; }

    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();

    public int TotalCount { get; init; }

    public bool IsLive { get; init; }

    public DateTimeOffset GeneratedAt { get; init; }
}
