using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Filters;

/// <summary>
/// Global filter that guarantees every rendered page carries a canonical URL, an
/// Open Graph URL and a robots directive. Controllers can override any of these by
/// setting the corresponding <c>ViewData</c> key themselves.
/// </summary>
public sealed class SeoActionFilter : IAsyncActionFilter
{
    /// <summary>Item key holding the path the visitor originally requested.</summary>
    public const string OriginalPathItem = "tv.seo.originalPath";

    /// <summary>Item key holding the original path plus query string (set by the 404 handler).</summary>
    public const string OriginalRequestItem = "tv.originalPath";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ISeoService _seoService;

    public SeoActionFilter(IHttpContextAccessor httpContextAccessor, ISeoService seoService)
    {
        _httpContextAccessor = httpContextAccessor;
        _seoService = seoService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        await next().ConfigureAwait(false);

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return;

        if (context.Controller is not Controller controller)
            return;

        var viewData = controller.ViewData;

        // --- Canonical URL -------------------------------------------------
        if (viewData["Canonical"] is null)
        {
            var (path, query) = ResolveOriginalRequest(httpContext);
            var relative = SeoUrlBuilder.BuildRelative(path, query);
            viewData["Canonical"] = SeoUrlBuilder.Absolute(_seoService.SiteUrl, relative);
        }

        // --- Open Graph URL ------------------------------------------------
        if (viewData["OgUrl"] is null)
            viewData["OgUrl"] = viewData["Canonical"];

        // --- Robots directive ----------------------------------------------
        if (viewData["Robots"] is null)
        {
            var statusCode = httpContext.Response.StatusCode;

            if (statusCode >= 400)
            {
                // 404 / 500 pages must never be indexed.
                viewData["Robots"] = SeoMetadata.NoIndexFollow;
            }
            else if (HasMeaningfulQuery(httpContext.Request))
            {
                // Filtered variants (search results, filtered lists) stay crawlable so the
                // internal links are discovered, but they are not indexable.
                viewData["Robots"] = SeoMetadata.NoIndexFollow;
            }
            else
            {
                viewData["Robots"] = SeoMetadata.Robots(index: true, follow: true);
            }
        }
    }

    /// <summary>
    /// Resolves the URL the visitor actually asked for. The branded 404 page rewrites
    /// <c>Request.Path</c> to "/404", so the original path has to be read back from the
    /// pipeline items; otherwise the canonical of a 404 would point at /404.
    /// </summary>
    private static (string Path, IReadOnlyDictionary<string, string?> Query) ResolveOriginalRequest(HttpContext httpContext)
    {
        var original = httpContext.Items.TryGetValue(OriginalRequestItem, out var raw)
            ? raw as string
            : null;

        if (!string.IsNullOrWhiteSpace(original))
        {
            var separator = original.IndexOf('?');
            var path = separator >= 0 ? original[..separator] : original;
            var queryString = separator >= 0 ? original[(separator + 1)..] : string.Empty;
            return (path, ParseQuery(queryString));
        }

        var originalPath = httpContext.Items.TryGetValue(OriginalPathItem, out var stored)
            ? stored as string
            : null;

        var effectivePath = string.IsNullOrWhiteSpace(originalPath)
            ? httpContext.Request.Path.Value ?? "/"
            : originalPath!;

        var query = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in httpContext.Request.Query)
            query[pair.Key] = pair.Value.ToString();

        return (effectivePath, query);
    }

    private static IReadOnlyDictionary<string, string?> ParseQuery(string queryString)
    {
        if (string.IsNullOrWhiteSpace(queryString))
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in queryString.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=');
            var key = separator >= 0 ? pair[..separator] : pair;
            var value = separator >= 0 ? Uri.UnescapeDataString(pair[(separator + 1)..]) : string.Empty;

            if (!string.IsNullOrWhiteSpace(key))
                result[Uri.UnescapeDataString(key)] = value;
        }

        return result;
    }

    /// <summary>True when the request carries query parameters other than tracking ids.</summary>
    private static bool HasMeaningfulQuery(HttpRequest request)
    {
        foreach (var key in request.Query.Keys)
        {
            if (!SeoUrlBuilder.TrackingParameters.Contains(key))
                return true;
        }

        return false;
    }
}