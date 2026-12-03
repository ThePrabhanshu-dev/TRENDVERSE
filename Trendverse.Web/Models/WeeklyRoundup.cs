namespace Trendverse.Web.Models;

/// <summary>
/// One topic in the weekly roundup.
/// <para>
/// Every number here is TRENDVERSE's own observation, recorded from the snapshots the
/// site built during the week. Nothing is attributed to an external estimate.
/// </para>
/// </summary>
public sealed class WeeklyRoundupEntry
{
    /// <summary>Headline of the topic.</summary>
    public required string Title { get; init; }

    /// <summary>Internal topic id, used to link to the topic page.</summary>
    public required string Slug { get; init; }

    /// <summary>Display name of the category.</summary>
    public required string Category { get; init; }

    /// <summary>Category slug.</summary>
    public required string CategorySlug { get; init; }

    /// <summary>How many distinct days of the week the topic appeared in the snapshot.</summary>
    public required int DaysSeen { get; init; }

    /// <summary>Total snapshots of the week that contained the topic.</summary>
    public required int SnapshotCount { get; init; }

    /// <summary>Best position published by the source during the week, when there was one.</summary>
    public int? BestRank { get; init; }

    /// <summary>Search-volume bucket published by the source, when there was one.</summary>
    public string? Traffic { get; init; }

    /// <summary>Number of distinct publishers that carried the topic during the week.</summary>
    public required int PublisherCount { get; init; }

    /// <summary>The most recent day the topic was recorded, formatted as <c>yyyy-MM-dd</c>.</summary>
    public required string LastSeenDay { get; init; }
}

/// <summary>How many distinct topics of the week fell into one category.</summary>
public sealed class WeeklyRoundupCategory
{
    /// <summary>Category slug.</summary>
    public required string Slug { get; init; }

    /// <summary>Category display name.</summary>
    public required string Name { get; init; }

    /// <summary>Number of distinct topics recorded in this category during the week.</summary>
    public required int TopicCount { get; init; }

    /// <summary>Number of week days on which the category had at least one topic.</summary>
    public required int ActiveDays { get; init; }
}

/// <summary>The whole weekly roundup.</summary>
public sealed class WeeklyRoundup
{
    /// <summary>First UTC day of the window, formatted as <c>yyyy-MM-dd</c>.</summary>
    public required string StartDay { get; init; }

    /// <summary>Last UTC day of the window, formatted as <c>yyyy-MM-dd</c>.</summary>
    public required string EndDay { get; init; }

    /// <summary>Number of distinct days that have any recorded data.</summary>
    public required int DaysWithData { get; init; }

    /// <summary>Number of snapshots the week is built from.</summary>
    public required int SnapshotCount { get; init; }

    /// <summary>Number of distinct topics recorded during the week.</summary>
    public required int TopicCount { get; init; }

    /// <summary>The topics of the week, most persistent first.</summary>
    public IReadOnlyList<WeeklyRoundupEntry> Entries { get; init; } = Array.Empty<WeeklyRoundupEntry>();

    /// <summary>The category breakdown of the week.</summary>
    public IReadOnlyList<WeeklyRoundupCategory> Categories { get; init; } = Array.Empty<WeeklyRoundupCategory>();

    /// <summary>True when at least one day of real data was recorded.</summary>
    public bool HasData => DaysWithData > 0;
}