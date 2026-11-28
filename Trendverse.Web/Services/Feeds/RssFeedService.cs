using System.Xml.Linq;

namespace Trendverse.Web.Services.Feeds;

/// <summary>A single item parsed out of an RSS or Atom feed.</summary>
public sealed record FeedItem(
    string Title,
    string Link,
    string? Description,
    DateTimeOffset PublishedAt,
    string Source,
    string? ImageUrl);

public interface IRssFeedService
{
    Task<IReadOnlyList<FeedItem>> FetchAsync(FeedSource source, CancellationToken ct = default);
}

/// <summary>
/// Minimal, dependency-free RSS / Atom parser. Tolerates feeds that use RSS 2.0,
/// RDF or Atom namespaces and gracefully ignores malformed items.
/// </summary>
public sealed class RssFeedService : IRssFeedService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<RssFeedService> _logger;

    public RssFeedService(IHttpClientFactory httpClientFactory, ILogger<RssFeedService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<FeedItem>> FetchAsync(FeedSource source, CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient("rss");
        // Several publishers reject unknown bots outright, so identify as a regular reader.
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (compatible; TrendverseBot/1.0; +https://github.com/thePrabhanshu-dev/TRENDVERSE)");

        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                var xml = await client.GetStringAsync(source.Url, ct).ConfigureAwait(false);
                return ParseOrThrow(xml, source.Name);
            }
            catch (Exception ex) when (attempt == 0 && ex is HttpRequestException or TaskCanceledException)
            {
                // Publishers rate-limit bursts; one short-delayed retry recovers most feeds.
                await Task.Delay(TimeSpan.FromMilliseconds(750), ct).ConfigureAwait(false);
            }
        }

        return Array.Empty<FeedItem>();
    }

    /// <summary>
    /// Parses an RSS/Atom document into feed items. Malformed documents yield an empty
    /// list instead of throwing, so a single broken feed never breaks the aggregation.
    /// </summary>
    public static IReadOnlyList<FeedItem> Parse(string xml, string sourceName)
    {
        try
        {
            return ParseOrThrow(xml, sourceName);
        }
        catch (Exception ex) when (ex is System.Xml.XmlException or InvalidOperationException or FormatException)
        {
            return Array.Empty<FeedItem>();
        }
    }

    private static IReadOnlyList<FeedItem> ParseOrThrow(string xml, string sourceName)
    {
        var results = new List<FeedItem>();

        XDocument doc;
        try
        {
            doc = XDocument.Parse(xml, LoadOptions.None);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Feed '{sourceName}' returned malformed XML: {ex.Message}", ex);
        }

        XElement? root = doc.Root;
        if (root is null)
            throw new InvalidOperationException($"Feed '{sourceName}' has no root element.");

        // RSS 2.0 / RDF use <item>, Atom uses <entry>.
        var items = root.Descendants().Where(e =>
            e.Name.LocalName.Equals("item", StringComparison.OrdinalIgnoreCase) ||
            e.Name.LocalName.Equals("entry", StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var item in items.Take(60))
        {
            var title = CleanText(Value(item, "title"));
            var link = ExtractLink(item);
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(link))
                continue;

            var description = CleanText(Value(item, "description") ?? Value(item, "summary") ?? Value(item, "content"));
            var published = ParseDate(Value(item, "pubDate") ?? Value(item, "published") ?? Value(item, "updated") ?? Value(item, "date"))
                            ?? DateTimeOffset.UtcNow;
            var image = ExtractImage(item);

            results.Add(new FeedItem(title, link, description, published, sourceName, image));
        }

        return results;
    }

    private static string? Value(XElement parent, string localName) =>
        parent.Elements().FirstOrDefault(e => e.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase))?.Value;

    private static string? ExtractLink(XElement item)
    {
        var linkElement = item.Elements()
            .FirstOrDefault(e => e.Name.LocalName.Equals("link", StringComparison.OrdinalIgnoreCase));

        if (linkElement is not null)
        {
            var href = linkElement.Attribute("href")?.Value;
            if (!string.IsNullOrWhiteSpace(href))
                return href.Trim();

            if (!string.IsNullOrWhiteSpace(linkElement.Value))
                return linkElement.Value.Trim();
        }

        var guid = Value(item, "guid");
        return guid?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true ? guid.Trim() : null;
    }

    private static string? ExtractImage(XElement item)
    {
        // media:content / media:thumbnail, enclosure, or image/itunes elements.
        foreach (var e in item.Elements())
        {
            var name = e.Name.LocalName.ToLowerInvariant();

            if (name is "content" or "thumbnail" && e.Attribute("url") is { } url
                && url.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return url.Value;
            }

            if (name == "enclosure" && e.Attribute("url") is { } enc
                && (e.Attribute("type")?.Value.Contains("image", StringComparison.OrdinalIgnoreCase) ?? true))
            {
                return enc.Value;
            }

            if (name == "image" && !string.IsNullOrWhiteSpace(e.Value))
            {
                var inner = e.Elements().FirstOrDefault(x => x.Name.LocalName.Equals("url", StringComparison.OrdinalIgnoreCase))?.Value;
                return inner ?? e.Value.Trim();
            }
        }

        return null;
    }

    private static DateTimeOffset? ParseDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        const System.Globalization.DateTimeStyles styles =
            System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal;

        if (DateTimeOffset.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture, styles, out var dto))
            return dto;

        // Some feeds ship a weekday name that does not match the date, which makes the
        // strict parser reject the whole value. Retry without the leading day name.
        var comma = raw.IndexOf(',');
        if (comma > 0 && comma < 12)
        {
            var remainder = raw[(comma + 1)..].Trim();
            if (DateTimeOffset.TryParse(remainder, System.Globalization.CultureInfo.InvariantCulture, styles, out var retry))
                return retry;
        }

        return null;
    }

    /// <summary>Strips markup and collapses whitespace so text is safe to render.</summary>
    internal static string? CleanText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var text = raw;
        if (text.Contains('<', StringComparison.Ordinal))
        {
            text = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", " ");
            text = System.Net.WebUtility.HtmlDecode(text);
        }

        text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();
        return text.Length == 0 ? null : text;
    }
}
