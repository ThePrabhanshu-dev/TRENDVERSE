using System.Globalization;
using System.Xml.Linq;

namespace Trendverse.Web.Services.Feeds;

/// <summary>A Google Trends daily-trend entry (real search term + real traffic bucket).</summary>
public sealed record TrendEntry(
    string Term,
    string? Traffic,
    int Rank,
    DateTimeOffset PublishedAt,
    string? RelatedNewsTitle,
    string? RelatedNewsUrl,
    string? RelatedNewsSource,
    string? ImageUrl);

public interface IGoogleTrendsService
{
    Task<IReadOnlyList<TrendEntry>> GetTrendingAsync(string geo = "IN", CancellationToken ct = default);
}

/// <summary>
/// Reads the public Google Trends daily-trends RSS feed. Every value surfaced by this
/// service (term, traffic bucket, rank, timestamp) comes straight from the feed.
/// </summary>
public sealed class GoogleTrendsService : IGoogleTrendsService
{
    private const string FeedFormat = "https://trends.google.com/trending/rss?geo={0}";
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GoogleTrendsService> _logger;

    public GoogleTrendsService(IHttpClientFactory httpClientFactory, ILogger<GoogleTrendsService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<TrendEntry>> GetTrendingAsync(string geo = "IN", CancellationToken ct = default)
    {
        var client = _httpClientFactory.CreateClient("trends");
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "TrendverseBot/1.0 (+https://github.com/thePrabhanshu-dev/TRENDVERSE)");

        var url = string.Format(CultureInfo.InvariantCulture, FeedFormat, geo);
        var xml = await client.GetStringAsync(url, ct).ConfigureAwait(false);
        return Parse(xml);
    }

    public static IReadOnlyList<TrendEntry> Parse(string xml)
    {
        var results = new List<TrendEntry>();
        XDocument doc;

        try
        {
            doc = XDocument.Parse(xml, LoadOptions.None);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Google Trends feed returned malformed XML: {ex.Message}", ex);
        }

        var items = (doc.Root?.Descendants() ?? Enumerable.Empty<XElement>())
            .Where(e => e.Name.LocalName.Equals("item", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var rank = 0;
        foreach (var item in items)
        {
            rank++;
            var term = RssFeedService.CleanText(NsValue(item, "title"));
            if (string.IsNullOrWhiteSpace(term))
                continue;

            var traffic = NsValue(item, "approx_traffic");
            var published = DateTimeOffset.TryParse(NsValue(item, "pubDate"), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto)
                ? dto
                : DateTimeOffset.UtcNow;

            var news = item.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("news_item", StringComparison.OrdinalIgnoreCase));

            results.Add(new TrendEntry(
                term,
                traffic?.Trim(),
                rank,
                published,
                news is null ? null : NsValue(news, "news_item_title"),
                news is null ? null : NsValue(news, "news_item_url"),
                news is null ? null : NsValue(news, "news_item_source"),
                NsValue(item, "picture")));
        }

        return results;
    }

    /// <summary>Reads an element value by local name, regardless of namespace prefix.</summary>
    private static string? NsValue(XElement parent, string localName)
    {
        var element = parent.Elements().FirstOrDefault(e =>
            e.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase));
        return element?.Value;
    }
}
