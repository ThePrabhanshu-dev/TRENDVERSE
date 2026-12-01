using Microsoft.Extensions.Options;
using Trendverse.Web.Services.Core;

namespace Trendverse.Web.Services.Seo;

/// <summary>Strongly typed options for the SEO layer.</summary>
public sealed class SeoOptions
{
    /// <summary>
    /// Public base URL of the deployed site. When empty the current request host is used,
    /// which keeps canonical URLs correct on localhost and in preview deployments.
    /// </summary>
    public string SiteUrl { get; set; } = string.Empty;
}

/// <summary>
/// Default <see cref="ISeoService"/> implementation. Registered as a singleton because it
/// only reads configuration and performs read-only cached data access.
/// </summary>
public sealed class SeoService : ISeoService
{
    private readonly IOptions<SeoOptions> _options;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITrendingService _trendingService;
    private readonly ILogger<SeoService> _logger;

    public SeoService(
        IOptions<SeoOptions> options,
        IHttpContextAccessor httpContextAccessor,
        ITrendingService trendingService,
        ILogger<SeoService> logger)
    {
        _options = options;
        _httpContextAccessor = httpContextAccessor;
        _trendingService = trendingService;
        _logger = logger;
    }

    /// <inheritdoc />
    public string SiteUrl
    {
        get
        {
            var configured = _options.Value.SiteUrl?.Trim();
            if (!string.IsNullOrEmpty(configured))
                return configured.TrimEnd('/');

            var request = _httpContextAccessor.HttpContext?.Request;
            if (request is not null && request.Host.HasValue)
            {
                // Behind a reverse proxy or a tunnel (Cloudflare, Render, ...) the incoming
                // scheme is http even though the public URL is https. Honour the forwarded
                // protocol so canonical / og / sitemap URLs always use the public scheme.
                var scheme = request.Scheme;
                var forwardedProto = request.Headers["X-Forwarded-Proto"].ToString();
                if (!string.IsNullOrWhiteSpace(forwardedProto))
                {
                    var first = forwardedProto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(first))
                        scheme = first;
                }

                var host = request.Host.Value;
                var forwardedHost = request.Headers["X-Forwarded-Host"].ToString();
                if (!string.IsNullOrWhiteSpace(forwardedHost))
                {
                    var firstHost = forwardedHost.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(firstHost))
                        host = firstHost;
                }

                return $"{scheme}://{host}";
            }

            return "https://trendverse.local";
        }
    }

    /// <inheritdoc />
    public string AbsoluteUrl(string relativePath) => SeoUrlBuilder.Absolute(SiteUrl, relativePath);

    /// <inheritdoc />
    public string BuildRobotsTxt()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# TRENDVERSE - robots.txt");
        sb.AppendLine("User-agent: *");
        sb.AppendLine("Allow: /");
        sb.AppendLine("Disallow: /api/");
        // Search result pages carry a "noindex, follow" meta tag instead of being blocked
        // here - blocking them would stop crawlers from ever seeing that directive.
        sb.AppendLine("Allow: /search");
        sb.AppendLine();
        sb.AppendLine("# Crawl politely - the trending snapshot refreshes every 5 minutes.");
        sb.Append("Crawl-delay: 1");
        sb.AppendLine();
        sb.Append("Sitemap: ").Append(AbsoluteUrl("/sitemap.xml"));
        return sb.ToString();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SitemapEntry>> BuildSitemapEntriesAsync(CancellationToken ct = default)
    {
        var entries = new List<SitemapEntry>
        {
            new("/", Priority: 1.0, ChangeFrequency: "hourly"),
            new("/trending", Priority: 0.9, ChangeFrequency: "hourly"),
            new("/categories", Priority: 0.8, ChangeFrequency: "weekly"),
            new("/about", Priority: 0.4, ChangeFrequency: "monthly"),
            new("/contact", Priority: 0.4, ChangeFrequency: "monthly")
        };

        foreach (var category in CategoryCatalog.All)
            entries.Add(new SitemapEntry($"/category/{category.Slug}", Priority: 0.7, ChangeFrequency: "daily"));

        try
        {
            var topics = await _trendingService.GetTopAsync(150, ct).ConfigureAwait(false);

            foreach (var topic in topics)
            {
                if (string.IsNullOrWhiteSpace(topic.Id))
                    continue;

                entries.Add(new SitemapEntry(
                    $"/topic/{SeoUrlBuilder.Slugify(topic.Id)}",
                    topic.PublishedAt,
                    "daily",
                    0.6));
            }
        }
        catch (Exception ex)
        {
            // The sitemap must always be served, even if the live data source is temporarily down.
            _logger.LogWarning(ex, "Sitemap topic lookup failed; serving static entries only.");
        }

        return entries;
    }

    /// <inheritdoc />
    public async Task<string> BuildSitemapXmlAsync(CancellationToken ct = default)
    {
        var entries = await BuildSitemapEntriesAsync(ct).ConfigureAwait(false);
        return SitemapBuilder.Build(SiteUrl, entries);
    }
}