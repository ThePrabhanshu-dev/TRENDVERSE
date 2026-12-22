using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model backing the movers page.</summary>
public sealed class MoversViewModel
{
    /// <summary>Stories climbing fastest.</summary>
    public IReadOnlyList<TrendMover> Rising { get; init; } = Array.Empty<TrendMover>();

    /// <summary>Stories TRENDVERSE saw for the first time most recently.</summary>
    public IReadOnlyList<TrendMover> Newcomers { get; init; } = Array.Empty<TrendMover>();

    /// <summary>Stories carried by the most publishers at once.</summary>
    public IReadOnlyList<TrendMover> CrossSource { get; init; } = Array.Empty<TrendMover>();

    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
    public bool IsLive { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }

    /// <summary>How many snapshots the movement numbers are built from.</summary>
    public int SnapshotCount { get; init; }

    /// <summary>When the tracker last folded in a snapshot.</summary>
    public DateTimeOffset? LastRecordedAt { get; init; }

    /// <summary>How many stories are currently tracked.</summary>
    public int TrackedCount { get; init; }
}

/// <summary>View model backing the daily poll page.</summary>
public sealed class PollViewModel
{
    public DailyPoll? Poll { get; init; }
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
}

/// <summary>View model backing the widget landing page.</summary>
public sealed class WidgetViewModel
{
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();

    /// <summary>Public base URL used to build the embed snippet.</summary>
    public string SiteUrl { get; init; } = string.Empty;

    public bool IsLive { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
}

/// <summary>View model backing the embeddable widget itself.</summary>
public sealed class WidgetEmbedViewModel
{
    public IReadOnlyList<TrendingTopic> Topics { get; init; } = Array.Empty<TrendingTopic>();
    public string? CategorySlug { get; init; }
    public string CategoryName { get; init; } = "All categories";
    public bool IsLive { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
}
