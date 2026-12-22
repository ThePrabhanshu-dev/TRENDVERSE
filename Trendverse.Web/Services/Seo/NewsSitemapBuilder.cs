using System.Globalization;
using System.Xml.Linq;

namespace Trendverse.Web.Services.Seo;

/// <summary>One entry of the Google News sitemap.</summary>
/// <param name="Path">Site-relative path.</param>
/// <param name="Title">Headline of the story.</param>
/// <param name="PublishedAt">When the story was published.</param>
public sealed record NewsSitemapEntry(string Path, string Title, DateTimeOffset PublishedAt);

/// <summary>
/// Builds a Google News sitemap: the last two days of stories only, with the publication
/// name and date the News crawler requires.
/// </summary>
public static class NewsSitemapBuilder
{
    private static readonly XNamespace Sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private static readonly XNamespace News = "http://www.google.com/schemas/sitemap-news/0.9";

    /// <summary>Google News only considers the last two days of stories.</summary>
    public const int MaxAgeDays = 2;

    /// <summary>Serialises the entries into a news sitemap document.</summary>
    public static string Build(
        string siteUrl,
        IEnumerable<NewsSitemapEntry> entries,
        DateTimeOffset now,
        string publicationName = SeoMetadata.SiteName)
    {
        var cutoff = now.AddDays(-MaxAgeDays);

        var root = new XElement(Sitemap + "urlset",
            new XAttribute(XNamespace.Xmlns + "news", News.NamespaceName));

        foreach (var entry in entries ?? Enumerable.Empty<NewsSitemapEntry>())
        {
            if (string.IsNullOrWhiteSpace(entry.Path) || string.IsNullOrWhiteSpace(entry.Title))
                continue;

            if (entry.PublishedAt < cutoff)
                continue;

            root.Add(new XElement(Sitemap + "url",
                new XElement(Sitemap + "loc", SeoUrlBuilder.Absolute(siteUrl, entry.Path)),
                new XElement(News + "news",
                    new XElement(News + "publication",
                        new XElement(News + "name", publicationName),
                        new XElement(News + "language", "en")),
                    new XElement(News + "publication_date",
                        entry.PublishedAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)),
                    new XElement(News + "title", entry.Title))));
        }

        var document = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
        return document.Declaration + Environment.NewLine + document.ToString();
    }
}

/// <summary>
/// Builds <c>/llms.txt</c>: a short, machine-readable map of the site for AI agents.
/// <para>
/// This is not a ranking factor for Google - the company says so explicitly - but Lighthouse
/// now audits it and non-Google agents use it to find the canonical pages instead of
/// guessing from the HTML. It costs one static endpoint, so it is worth serving.
/// </para>
/// </summary>
public static class LlmsTxtBuilder
{
    /// <summary>Serialises the llms.txt document.</summary>
    public static string Build(
        string siteUrl,
        IEnumerable<(string Path, string Description)> pages,
        IEnumerable<(string Path, string Description)>? data = null)
    {
        var sb = new System.Text.StringBuilder();

        sb.AppendLine($"# {SeoMetadata.SiteName}");
        sb.AppendLine();
        sb.AppendLine("> Live trending topics aggregated from Google Trends and public publisher RSS feeds,");
        sb.AppendLine("> classified into 18 categories. Every figure shown is either published by the");
        sb.AppendLine("> source or counted by TRENDVERSE itself, and is labelled as such on the page.");
        sb.AppendLine();
        sb.AppendLine("## Pages");

        foreach (var (path, description) in pages ?? Enumerable.Empty<(string, string)>())
        {
            sb.AppendLine($"- [{description}]({SeoUrlBuilder.Absolute(siteUrl, path)})");
        }

        var dataEntries = data?.ToList() ?? new List<(string, string)>();
        if (dataEntries.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Data");
            foreach (var (path, description) in dataEntries)
            {
                sb.AppendLine($"- [{description}]({SeoUrlBuilder.Absolute(siteUrl, path)})");
            }
        }

        return sb.ToString();
    }
}
