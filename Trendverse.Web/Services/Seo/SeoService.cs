using Microsoft.Extensions.Options;
using System.Xml.Linq;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Content;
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
        DateTimeOffset? lastModified = null;
        IReadOnlyList<TrendingTopic> topics = Array.Empty<TrendingTopic>();

        try
        {
            topics = await _trendingService.GetTopAsync(150, ct).ConfigureAwait(false);

            // The freshest item is an honest lastmod for the live listing pages: their
            // content really does change whenever a new story is published.
            if (topics.Count > 0)
                lastModified = topics.Max(t => t.PublishedAt);
        }
        catch (Exception ex)
        {
            // The sitemap must always be served, even if the live data source is temporarily down.
            _logger.LogWarning(ex, "Sitemap topic lookup failed; serving static entries only.");
        }

        var entries = new List<SitemapEntry>
        {
            new("/", lastModified, "hourly", 1.0),
            new("/trending", lastModified, "hourly", 0.9),
            new("/trending/today", lastModified, "hourly", 0.9),
            new("/trending/week", lastModified, "daily", 0.8),
            new("/categories", lastModified, "daily", 0.8),
            new("/explainer", lastModified, "weekly", 0.8),
            new("/about", Priority: 0.4, ChangeFrequency: "monthly"),
            new("/contact", Priority: 0.4, ChangeFrequency: "monthly"),
            new("/support", Priority: 0.3, ChangeFrequency: "monthly"),
            new("/newsletter", Priority: 0.5, ChangeFrequency: "monthly"),
            new("/supporters", Priority: 0.3, ChangeFrequency: "monthly"),
            new("/hire", Priority: 0.5, ChangeFrequency: "monthly")
        };

        // Evergreen explainers: they keep earning traffic on the days nothing is trending.
        foreach (var explainer in ExplainerCatalog.All)
        {
            entries.Add(new SitemapEntry(
                $"/explainer/{explainer.Slug}",
                explainer.Updated,
                "monthly",
                0.7));
        }

        foreach (var category in CategoryCatalog.All)
            entries.Add(new SitemapEntry($"/category/{category.Slug}", lastModified, "hourly", 0.7));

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

        return entries;
    }

    /// <inheritdoc />
    public async Task<string> BuildSitemapXmlAsync(CancellationToken ct = default)
    {
        var entries = await BuildSitemapEntriesAsync(ct).ConfigureAwait(false);
        return SitemapBuilder.Build(SiteUrl, entries);
    }

    /// <inheritdoc />
    public async Task<string> BuildFeedXmlAsync(CancellationToken ct = default)
    {
        var snapshot = await _trendingService.GetSnapshotAsync(ct).ConfigureAwait(false);

        XNamespace atom = "http://www.w3.org/2005/Atom";

        var channel = new XElement("channel",
            new XElement("title", $"{SeoMetadata.SiteName} — Trending Now"),
            new XElement("link", AbsoluteUrl("/")),
            new XElement("description", "Live trending topics aggregated from public news feeds and Google Trends."),
            new XElement("language", "en-in"),
            new XElement("lastBuildDate", snapshot.GeneratedAt.UtcDateTime.ToString("r")),
            new XElement(atom + "link",
                new XAttribute("href", AbsoluteUrl("/feed.xml")),
                new XAttribute("rel", "self"),
                new XAttribute("type", "application/rss+xml")));

        foreach (var topic in snapshot.Topics.Take(40))
        {
            var link = AbsoluteUrl($"/topic/{SeoUrlBuilder.Slugify(topic.Id)}");

            channel.Add(new XElement("item",
                new XElement("title", topic.Title),
                new XElement("link", link),
                new XElement("guid", new XAttribute("isPermaLink", "true"), link),
                new XElement("pubDate", topic.PublishedAt.UtcDateTime.ToString("r")),
                new XElement("category", topic.Category),
                new XElement("description", string.IsNullOrWhiteSpace(topic.Description)
                    ? $"{topic.Title} — trending in {topic.Category}, via {topic.Source}."
                    : topic.Description!)));
        }

        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement("rss",
                new XAttribute("version", "2.0"),
                new XAttribute(XNamespace.Xmlns + "atom", atom),
                channel));

        return document.ToString();
    }
}