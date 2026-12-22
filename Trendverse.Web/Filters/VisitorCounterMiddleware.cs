using Trendverse.Web.Services.Core;

namespace Trendverse.Web.Filters;

/// <summary>
/// Counts page views for the visitor counter. Only real HTML page requests are
/// counted — static files, API calls and machine readable endpoints are skipped.
/// </summary>
public sealed class VisitorCounterMiddleware
{
    private static readonly string[] IgnoredFiles =
    {
        "/robots.txt", "/sitemap.xml", "/news-sitemap.xml", "/feed.xml", "/ads.txt", "/llms.txt",
        "/favicon.ico", "/site.webmanifest", "/manifest.json", "/manifest.webmanifest", "/sw.js"
    };

    private static readonly string[] IgnoredPrefixes =
    {
        "/api", "/css", "/js", "/img", "/lib", "/fonts", "/data", "/embed", "/_framework", "/_blazor", "/_content"
    };

    /// <summary>Paths that must never be counted (error pages are re-executed).</summary>
    private static readonly string[] IgnoredSuffixes = { "/error" };

    private readonly RequestDelegate _next;

    public VisitorCounterMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IVisitorCounter counter)
    {
        var userAgent = context.Request.Headers.UserAgent.FirstOrDefault();

        if (ShouldCount(context.Request) && !BotUserAgent.IsBot(userAgent))
        {
            var address = VisitorIdentity.ResolveAddress(
                context.Request.Headers["X-Forwarded-For"].FirstOrDefault(),
                context.Connection.RemoteIpAddress?.ToString());

            counter.RecordVisit(VisitorIdentity.Compute(address, userAgent));
        }

        await _next(context);
    }

    private static bool ShouldCount(HttpRequest request)
    {
        if (!HttpMethods.IsGet(request.Method))
            return false;

        var path = request.Path.Value ?? "/";

        foreach (var prefix in IgnoredPrefixes)
        {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        foreach (var file in IgnoredFiles)
        {
            if (path.Equals(file, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        foreach (var suffix in IgnoredSuffixes)
        {
            if (path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }
}
