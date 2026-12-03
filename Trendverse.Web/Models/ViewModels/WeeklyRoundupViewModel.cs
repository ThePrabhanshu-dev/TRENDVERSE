using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>
/// Backs the weekly roundup page - the one place on the site whose numbers are
/// TRENDVERSE's own observations rather than a figure published by somebody else.
/// </summary>
public sealed class WeeklyRoundupViewModel
{
    /// <summary>The aggregated week.</summary>
    public required WeeklyRoundup Roundup { get; init; }

    /// <summary>Categories for the sidebar chips.</summary>
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();

    /// <summary>True when at least one live snapshot was recorded during the week.</summary>
    public bool HasData => Roundup.HasData;
}
