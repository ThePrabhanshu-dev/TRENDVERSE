namespace Trendverse.Web.Services.Seo;

/// <summary>
/// Maps every legacy MVC route onto a single, stable, lowercase SEO-friendly URL.
/// Centralising the mapping keeps canonical tags, the XML sitemap, internal links and
/// 301 redirects perfectly consistent, which is what prevents duplicate-content splits.
/// </summary>
public static class SeoUrlBuilder
{
    /// <summary>Query-string parameters that must never appear in a canonical URL.</summary>
    public static readonly IReadOnlySet<string> TrackingParameters = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "utm_source", "utm_medium", "utm_campaign", "utm_term", "utm_content", "utm_id",
        "gclid", "dclid", "fbclid", "msclkid", "mc_cid", "mc_eid", "igshid", "ref", "ref_src", "_ga"
    };

    /// <summary>Canonical URL for the site's home page.</summary>
    public const string Home = "/";

    /// <summary>
    /// Builds the canonical (absolute) URL for a request path + query string.
    /// </summary>
    public static string BuildCanonical(string siteUrl, string? path, IReadOnlyDictionary<string, string?>? query = null)
    {
        var relative = BuildRelative(path, query);
        return Absolute(siteUrl, relative);
    }

    /// <summary>
    /// Builds the canonical path (relative to the site root) for a request path + query string.
    /// Only the parts that identify the resource are kept - volatile query parameters
    /// (sorting, tracking ids, ...) are intentionally dropped.
    /// </summary>
    public static string BuildRelative(string? path, IReadOnlyDictionary<string, string?>? query = null)
    {
        var segments = (path ?? "/")
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.ToLowerInvariant())
            .ToArray();

        var slug = query is not null && query.TryGetValue("slug", out var raw) ? raw : null;
        slug = string.IsNullOrWhiteSpace(slug) ? null : Slugify(slug);

        return segments switch
        {
            [] => Home,

            ["category"] => slug is null ? "/categories" : $"/category/{slug}",
            ["category", "index"] => slug is null ? "/categories" : $"/category/{slug}",
            ["category", "all"] => "/categories",
            ["categories"] => "/categories",
            ["category", var categorySlug] => $"/category/{categorySlug}",

            ["trending"] => "/trending",
            ["trending", "index"] => "/trending",

            ["trending", "details", var id] => $"/topic/{id.ToLowerInvariant()}",
            ["topic", var topicId] => $"/topic/{topicId.ToLowerInvariant()}",

            ["search"] => "/search",
            ["search", "index"] => "/search",

            ["home"] => Home,
            ["home", "index"] => Home,
            ["home", "about"] => "/about",
            ["about"] => "/about",
            ["home", "privacy"] => "/privacy",
            ["privacy"] => "/privacy",

            // The exception handler re-executes the pipeline on "/Home/Error"; it must not
            // be redirected away, otherwise a 500 would turn into a 404.
            ["home", "error"] => "/home/error",
            ["error"] => "/home/error",

            _ => "/" + string.Join("/", segments)
        };
    }

    /// <summary>Joins a site root and a relative path into an absolute URL.</summary>
    public static string Absolute(string siteUrl, string relativePath)
    {
        var root = (siteUrl ?? string.Empty).TrimEnd('/');
        if (string.IsNullOrEmpty(root))
            return relativePath;

        if (string.IsNullOrEmpty(relativePath) || relativePath == Home)
            return root + "/";

        return root + (relativePath.StartsWith('/') ? relativePath : "/" + relativePath);
    }

    /// <summary>
    /// Normalises free text into a URL-safe slug (lowercase, ASCII, hyphen separated).
    /// </summary>
    public static string Slugify(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var buffer = new System.Text.StringBuilder(value.Length);
        var lastWasDash = false;

        foreach (var ch in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                buffer.Append(ch);
                lastWasDash = false;
            }
            else if (!lastWasDash && buffer.Length > 0)
            {
                buffer.Append('-');
                lastWasDash = true;
            }
        }

        return buffer.ToString().Trim('-');
    }

    /// <summary>Returns true when the query string contains only parameters that must be stripped.</summary>
    public static bool HasOnlyTrackingParameters(IReadOnlyDictionary<string, string?>? query)
    {
        if (query is null || query.Count == 0)
            return true;

        return query.Keys.All(k => TrackingParameters.Contains(k));
    }
}