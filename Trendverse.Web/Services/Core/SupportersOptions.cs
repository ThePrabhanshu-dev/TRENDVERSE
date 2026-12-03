namespace Trendverse.Web.Services.Core;

/// <summary>Strongly typed options for the supporters wall.</summary>
public sealed class SupportersOptions
{
    /// <summary>
    /// Whether the wall is shown and whether new names can be added. When this is off the
    /// <c>/supporters</c> route is not rendered at all.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Path of the JSON file that keeps the wall. When empty the site falls back to
    /// <c>App_Data/supporters.json</c> next to the content root.
    /// </summary>
    public string DataFile { get; set; } = string.Empty;

    /// <summary>
    /// Short line shown under the heading, e.g. what the wall is for.
    /// </summary>
    public string Note { get; set; } = string.Empty;
}
