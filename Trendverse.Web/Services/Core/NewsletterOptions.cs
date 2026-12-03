namespace Trendverse.Web.Services.Core;

/// <summary>
/// Configuration for the weekly newsletter. Bound from the "Newsletter" section of
/// <c>appsettings.json</c>, so switching provider or turning the feature off never
/// requires a code change.
/// </summary>
public sealed class NewsletterOptions
{
    /// <summary>
    /// Master switch. When false the subscribe endpoint answers with a clear
    /// "not available yet" message and nothing is stored.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Where the subscriber list is written.</summary>
    public string DataFile { get; set; } = string.Empty;

    /// <summary>
    /// Optional forwarding target for the captured addresses:
    /// <c>none</c> (keep them locally only), <c>buttondown</c> or <c>brevo</c>.
    /// </summary>
    public string Provider { get; set; } = "none";

    /// <summary>API key of the forwarding provider.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>List or audience id of the forwarding provider.</summary>
    public string ListId { get; set; } = string.Empty;

    /// <summary>Name shown as the sender of the weekly email.</summary>
    public string SenderName { get; set; } = "TRENDVERSE";

    /// <summary>Address the weekly email is sent from.</summary>
    public string SenderEmail { get; set; } = string.Empty;

    /// <summary>How often the briefing goes out, shown on the newsletter page.</summary>
    public string Frequency { get; set; } = "Every week";

    /// <summary>Short subject line used for the weekly email.</summary>
    public string Subject { get; set; } = "The week in trends";

    /// <summary>Resolves the configured provider into a known value.</summary>
    public string ProviderName => string.IsNullOrWhiteSpace(Provider)
        ? "none"
        : Provider.Trim().ToLowerInvariant();
}
