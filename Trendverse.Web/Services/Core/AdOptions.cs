namespace Trendverse.Web.Services.Core;

/// <summary>
/// Google AdSense settings, bound from the "Ads" section of <c>appsettings.json</c>.
/// <para>
/// Everything stays switched off while <see cref="ClientId"/> is empty: no script is loaded
/// into the page, no ad containers are rendered and the Content-Security-Policy is not
/// widened. Once Google approves the site, pasting the publisher id and two slot ids here
/// turns the ad units on without any code change.
/// </para>
/// </summary>
public sealed class AdOptions
{
    /// <summary>AdSense publisher id, e.g. "ca-pub-1234567890123456".</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Ad unit slot id used on the home page (below the Top 10 list).</summary>
    public string HomeSlot { get; set; } = string.Empty;

    /// <summary>Ad unit slot id used on topic detail pages (top of the sidebar).</summary>
    public string TopicSlot { get; set; } = string.Empty;

    /// <summary>True when a publisher id is configured, i.e. ads may be rendered.</summary>
    public bool IsEnabled => !string.IsNullOrWhiteSpace(ClientId);
}
