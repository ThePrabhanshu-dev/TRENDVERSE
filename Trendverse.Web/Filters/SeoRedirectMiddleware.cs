using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Filters;

/// <summary>
/// Issues 301 redirects from every legacy MVC route to its canonical, lowercase
/// SEO-friendly equivalent (for example <c>/Category/Index?slug=cricket</c> becomes
/// <c>/category/cricket</c>). Tracking parameters are stripped while meaningful
/// query strings (sort, search terms, ...) are preserved.
/// </summary>
public sealed class SeoRedirectMiddleware
{
    /// <summary>
    /// First path segments that belong to the legacy (pre-SEO) MVC layout. Only requests
    /// starting with one of these are rewritten, so unrelated URLs are not touched.
    /// </summary>
    private static readonly IReadOnlySet<string> LegacyRouteSegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "home", "trending", "category", "categories", "search", "topic"
    };

    private readonly RequestDelegate _next;

    public SeoRedirectMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;

        // Never touch the JSON API or non-GET traffic.
        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
            return _next(context);

        if (request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            return _next(context);

        // The exception handler re-executes the pipeline on /Home/Error. Redirecting it
        // would turn a 500 into a 301, so that path is always passed through untouched.
        if (request.Path.Value?.EndsWith("/error", StringComparison.OrdinalIgnoreCase) == true)
            return _next(context);

        // Remember the original path so the canonical tag is built from the URL the
        // visitor actually requested (the branded 404 page rewrites the path later).
        context.Items["tv.seo.originalPath"] = request.Path.Value ?? "/";

        var query = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in request.Query)
        {
            query[entry.Key] = entry.Value.ToString();
        }

        var canonicalPath = SeoUrlBuilder.BuildRelative(request.Path.Value, query);
        var target = BuildTarget(canonicalPath, query);

        var current = request.Path.Value ?? "/";
        var currentPathOnly = current.TrimEnd('/');
        var targetPathOnly = target.Split('?')[0].TrimEnd('/');

        if (string.Equals(currentPathOnly, targetPathOnly, StringComparison.Ordinal))
            return _next(context);

        // Only normalise case for paths that are already the canonical shape. Anything else
        // (an unknown URL, for instance) is left untouched so it renders the 404 page
        // instead of bouncing through an extra redirect.
        if (string.Equals(currentPathOnly, targetPathOnly, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Redirect(target, permanent: true);
            return Task.CompletedTask;
        }

        var firstSegment = currentPathOnly.TrimStart('/');
        var slashIndex = firstSegment.IndexOf('/');
        if (slashIndex >= 0)
            firstSegment = firstSegment[..slashIndex];

        if (!LegacyRouteSegments.Contains(firstSegment))
            return _next(context);

        context.Response.Redirect(target, permanent: true);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Rebuilds the target URL: canonical path + the query parameters that still carry meaning.
    /// </summary>
    internal static string BuildTarget(string canonicalPath, IReadOnlyDictionary<string, string?> query)
    {
        var meaningful = query
            .Where(q => !SeoUrlBuilder.TrackingParameters.Contains(q.Key))
            .Where(q => !string.Equals(q.Key, "slug", StringComparison.OrdinalIgnoreCase))
            .Where(q => !string.IsNullOrWhiteSpace(q.Value))
            .ToList();

        if (meaningful.Count == 0)
            return canonicalPath;

        var pairs = meaningful.Select(q =>
            $"{Uri.EscapeDataString(q.Key)}={Uri.EscapeDataString(q.Value!)}");

        return $"{canonicalPath}?{string.Join("&", pairs)}";
    }
}