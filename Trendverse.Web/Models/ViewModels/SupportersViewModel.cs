using Trendverse.Web.Services.Core;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>Everything the supporters wall page needs to render.</summary>
public sealed class SupportersViewModel
{
    /// <summary>The opted-in supporters, newest first.</summary>
    public IReadOnlyList<SupporterEntry> Supporters { get; init; } = Array.Empty<SupporterEntry>();

    /// <summary>How many names are on the wall.</summary>
    public int Count => Supporters.Count;

    /// <summary>Optional line shown under the heading.</summary>
    public string Note { get; init; } = string.Empty;

    /// <summary>Last result of a join attempt, shown next to the form.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Whether <see cref="Status" /> is an error rather than a confirmation.</summary>
    public bool StatusIsError { get; init; }
}
