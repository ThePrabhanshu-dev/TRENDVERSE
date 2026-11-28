using System.Xml.Linq;

namespace Trendverse.Web.Services.Seo;

/// <summary>One entry of the XML sitemap.</summary>
/// <param name="Path">Site-relative path, e.g. "/trending".</param>
/// <param name="LastModified">Optional last-modified timestamp.</param>
/// <param name="ChangeFrequency">How often the page is expected to change.</param>
/// <param name="Priority">Relative priority between 0.0 and 1.0.</param>
public sealed record SitemapEntry(string Path, DateTimeOffset? LastModified = null, string ChangeFrequency = "daily", double Priority = 0.6);

/// <summary>
/// Builds an XML sitemap. <see cref="XDocument"/> is used instead of string concatenation so that
/// URLs containing "&", "<" or quotes are escaped automatically and the document is always well-formed.
/// </summary>
public static class SitemapBuilder
{
    private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    /// <summary>Serialises the entries into a sitemap XML document.</summary>
    public static string Build(string siteUrl, IEnumerable<SitemapEntry> entries)
    {
        var root = new XElement(SitemapNamespace + "urlset",
            new XAttribute(XNamespace.Xmlns + "xsi", "http://www.w3.org/2001/XMLSchema-instance"),
            new XAttribute(XNamespace.Xmlns + "schemaLocation", "http://www.sitemaps.org/schemas/sitemap/0.9 http://www.sitemaps.org/schemas/sitemap/0.9/sitemap.xsd"));

        foreach (var entry in entries ?? Enumerable.Empty<SitemapEntry>())
        {
            if (string.IsNullOrWhiteSpace(entry.Path))
                continue;

            var url = new XElement(SitemapNamespace + "url",
                new XElement(SitemapNamespace + "loc", SeoUrlBuilder.Absolute(siteUrl, entry.Path)));

            if (entry.LastModified.HasValue)
            {
                url.Add(new XElement(SitemapNamespace + "lastmod",
                    entry.LastModified.Value.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ")));
            }

            if (!string.IsNullOrWhiteSpace(entry.ChangeFrequency))
                url.Add(new XElement(SitemapNamespace + "changefreq", entry.ChangeFrequency));

            url.Add(new XElement(SitemapNamespace + "priority",
                Math.Round(Math.Clamp(entry.Priority, 0.0, 1.0), 1).ToString(System.Globalization.CultureInfo.InvariantCulture)));

            root.Add(url);
        }

        return new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root).ToString();
    }
}