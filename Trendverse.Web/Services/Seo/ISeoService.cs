namespace Trendverse.Web.Services.Seo;

/// <summary>SEO helpers used by controllers, views and the sitemap/robots endpoints.</summary>
public interface ISeoService
{
    /// <summary>Absolute base URL of the public site, e.g. "https://trendverse.app".</summary>
    string SiteUrl { get; }

    /// <summary>Builds an absolute URL from a site-relative path.</summary>
    string AbsoluteUrl(string relativePath);

    /// <summary>Content of /robots.txt.</summary>
    string BuildRobotsTxt();

    /// <summary>Serialises the XML sitemap for the whole site.</summary>
    Task<string> BuildSitemapXmlAsync(CancellationToken ct = default);

    /// <summary>
    /// Serialises an RSS 2.0 feed of the current top topics, served at /feed.xml so feed
    /// readers, aggregators and news bots can pick the site up.
    /// </summary>
    Task<string> BuildFeedXmlAsync(CancellationToken ct = default);

    /// <summary>Relative paths that should be listed in the sitemap.</summary>
    Task<IReadOnlyList<SitemapEntry>> BuildSitemapEntriesAsync(CancellationToken ct = default);
}