using System.Net;
using System.Net.Sockets;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Chooses the visitor address that keys the <c>POST /api/chat</c> rate limit.
/// <para>
/// Cloudflare puts the real visitor address in <c>CF-Connecting-IP</c>. Behind a proxy the
/// connection address (<see cref="HttpContext.Connection"/>) belongs to the proxy or the shared
/// Cloudflare edge, so all visitors would share one limit. This helper prefers the Cloudflare
/// header, then falls back to the connection address that ASP.NET Core filled from the
/// forwarded headers.
/// </para>
/// </summary>
public static class ChatClientIp
{
    /// <summary>Header that Cloudflare sets to the address of the visitor.</summary>
    public const string CloudflareHeader = "CF-Connecting-IP";

    /// <summary>Key used when no address can be found at all.</summary>
    public const string UnknownKey = "unknown";

    /// <summary>Returns a stable, normalised key for the visitor of this request.</summary>
    public static string Resolve(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var cloudflare = context.Request.Headers[CloudflareHeader].ToString();
        if (TryNormalize(cloudflare, out var visitor))
            return visitor;

        if (TryNormalize(context.Connection.RemoteIpAddress, out var remote))
            return remote;

        return UnknownKey;
    }

    /// <summary>Parses the first address of a header value and normalises it.</summary>
    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        // A header can carry a list ("client, proxy"); the first entry is the visitor.
        var first = value.Split(',')[0].Trim();
        return IPAddress.TryParse(first, out var address) && TryNormalize(address, out normalized);
    }

    /// <summary>Normalises an address for use as a rate-limit key.</summary>
    public static bool TryNormalize(IPAddress? address, out string normalized)
    {
        normalized = string.Empty;
        if (address is null)
            return false;

        // ::ffff:203.0.113.5 (dual-stack listener) is the same visitor as 203.0.113.5.
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        // One IPv6 connection usually owns a whole /64 block. Group by that block so a single
        // visitor cannot rotate through addresses inside it to get a fresh limit.
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var bytes = address.GetAddressBytes();
            for (var i = 8; i < bytes.Length; i++)
                bytes[i] = 0;

            address = new IPAddress(bytes);
        }

        normalized = address.ToString();
        return true;
    }
}
