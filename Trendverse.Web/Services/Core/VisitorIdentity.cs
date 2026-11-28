using System.Security.Cryptography;
using System.Text;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Builds an anonymous, stable identifier for a visitor.
/// The address and user agent are hashed, so no personal data is ever stored.
/// </summary>
public static class VisitorIdentity
{
    /// <summary>
    /// Hashes the client address and user agent into a short opaque id.
    /// </summary>
    public static string Compute(string? clientAddress, string? userAgent)
    {
        var raw = $"{clientAddress ?? "unknown"}|{userAgent ?? "unknown"}";

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash)[..16].ToLowerInvariant();
    }

    /// <summary>
    /// Resolves the client address, preferring the first entry of
    /// <c>X-Forwarded-For</c> so the counter works behind a proxy or tunnel.
    /// </summary>
    public static string? ResolveAddress(string? forwardedFor, string? remoteAddress)
    {
        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            var first = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(first))
                return first;
        }

        return string.IsNullOrWhiteSpace(remoteAddress) ? null : remoteAddress;
    }
}
