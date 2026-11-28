namespace Trendverse.Web.Services.Core;

/// <summary>
/// Central policy for publisher thumbnails referenced by topics and articles.
/// <para>
/// The site ships a strict Content-Security-Policy (<c>img-src 'self' data: https:</c>), so any
/// plain-HTTP thumbnail would be blocked by the browser (and trigger a mixed-content warning when
/// the site itself is served over HTTPS). Instead of emitting a URL the browser is guaranteed to
/// reject, such a value is dropped here and the card renders its branded gradient placeholder.
/// </para>
/// </summary>
public static class ImageUrlPolicy
{
    /// <summary>
    /// Returns <paramref name="url"/> when it is safe to load, otherwise <c>null</c>.
    /// Root-relative paths and absolute HTTPS URLs are kept; plain HTTP and malformed values are dropped.
    /// </summary>
    public static string? Normalize(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var trimmed = url.Trim();

        if (trimmed.StartsWith("//", StringComparison.Ordinal))
        {
            // Protocol-relative URLs inherit the page scheme; force HTTPS so they stay allowed.
            return "https:" + trimmed;
        }

        if (trimmed.StartsWith('/'))
        {
            return trimmed;
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            return uri.Scheme == Uri.UriSchemeHttps ? uri.AbsoluteUri : null;
        }

        return null;
    }
}
