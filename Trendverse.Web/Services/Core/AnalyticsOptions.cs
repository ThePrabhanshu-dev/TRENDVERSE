namespace Trendverse.Web.Services.Core;

/// <summary>
/// Optional, privacy-friendly and cookieless page analytics. The tracker is Umami-compatible
/// (self-hosted or Umami Cloud), so the page simply loads <see cref="ScriptUrl"/> with
/// <see cref="WebsiteId"/> as <c>data-website-id</c>.
/// <para>
/// Off by default: with an empty <see cref="ScriptUrl"/> or <see cref="WebsiteId"/> no script
/// is rendered, no request leaves the browser and the Content-Security-Policy stays strict.
/// </para>
/// </summary>
public sealed class AnalyticsOptions
{
    /// <summary>URL of the tracker script, e.g. <c>https://cloud.umami.is/script.js</c>.</summary>
    public string ScriptUrl { get; set; } = string.Empty;

    /// <summary>Website id issued by the analytics dashboard.</summary>
    public string WebsiteId { get; set; } = string.Empty;

    /// <summary>Honour the browser's Do Not Track preference.</summary>
    public bool RespectDoNotTrack { get; set; } = true;

    /// <summary>True when both the script URL and the website id are configured.</summary>
    public bool IsEnabled =>
        !string.IsNullOrWhiteSpace(ScriptUrl) && !string.IsNullOrWhiteSpace(WebsiteId);

    /// <summary>Origin of the tracker script, used for the Content-Security-Policy allow-list.</summary>
    public string ScriptOrigin =>
        Uri.TryCreate(ScriptUrl, UriKind.Absolute, out var uri)
            ? uri.GetLeftPart(UriPartial.Authority)
            : string.Empty;
}
