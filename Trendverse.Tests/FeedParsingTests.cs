using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Tests;

/// <summary>
/// Edge cases of the offline feed parsers that are not already covered by
/// <see cref="RssFeedServiceTests"/>: item filtering, the per-feed cap, date
/// recovery, text cleaning and the Google Trends daily-trends parser.
/// </summary>
public class FeedParsingTests
{
    [Fact]
    public void Parse_ExtractsTheImageFromAnEnclosure()
    {
        const string xml = """
            <rss version="2.0"><channel>
              <item>
                <title>Story with a picture</title>
                <link>https://example.com/story</link>
                <enclosure url="https://example.com/img.jpg" type="image/jpeg" />
              </item>
            </channel></rss>
            """;

        var item = Assert.Single(RssFeedService.Parse(xml, "Example"));

        Assert.Equal("https://example.com/img.jpg", item.ImageUrl);
    }

    [Fact]
    public void Parse_SkipsItemsWithoutATitleOrLink()
    {
        const string xml = """
            <rss version="2.0"><channel>
              <item><link>https://example.com/no-title</link></item>
              <item><title>No link here</title></item>
              <item><title>Complete</title><link>https://example.com/ok</link></item>
            </channel></rss>
            """;

        var item = Assert.Single(RssFeedService.Parse(xml, "Example"));

        Assert.Equal("Complete", item.Title);
    }

    [Fact]
    public void Parse_CapsTheNumberOfItemsReadFromASingleFeed()
    {
        var items = string.Join(string.Empty, Enumerable.Range(0, 70).Select(i =>
            $"<item><title>Story number {i}</title><link>https://example.com/{i}</link></item>"));

        var parsed = RssFeedService.Parse($"<rss version=\"2.0\"><channel>{items}</channel></rss>", "Example");

        Assert.Equal(60, parsed.Count);
    }

    [Fact]
    public void Parse_RecoversFromAWeekdayNameThatDoesNotMatchTheDate()
    {
        const string xml = """
            <rss version="2.0"><channel>
              <item>
                <title>Mismatched weekday</title>
                <link>https://example.com/x</link>
                <pubDate>Fri, 01 Jan 2024 10:00:00 GMT</pubDate>
              </item>
            </channel></rss>
            """;

        var item = Assert.Single(RssFeedService.Parse(xml, "Example"));

        Assert.Equal(new DateTimeOffset(2024, 1, 1, 10, 0, 0, TimeSpan.Zero), item.PublishedAt);
    }

    [Fact]
    public void Parse_FallsBackToTheCurrentTimeWhenNoDateIsPublished()
    {
        const string xml = """
            <rss version="2.0"><channel>
              <item><title>No date</title><link>https://example.com/x</link></item>
            </channel></rss>
            """;

        var item = Assert.Single(RssFeedService.Parse(xml, "Example"));

        Assert.True(item.PublishedAt <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public void CleanText_StripsMarkupDecodesEntitiesAndCollapsesWhitespace()
    {
        Assert.Equal("Some HTML description", RssFeedService.CleanText("<p>Some  <b>HTML</b>\n description</p>"));
        Assert.Equal("Rock & Roll", RssFeedService.CleanText("<p>Rock &amp; Roll</p>"));
        Assert.Null(RssFeedService.CleanText("   "));
        Assert.Null(RssFeedService.CleanText(null));
    }

    [Fact]
    public void GoogleTrendsParse_ReadsTermsTrafficRankAndRelatedNews()
    {
        const string xml = """
            <rss xmlns:ht="https://trends.google.com/trending/rss" xmlns:news="https://trends.google.com/news">
              <channel>
                <item>
                  <title>Cricket India</title>
                  <ht:approx_traffic>5000+</ht:approx_traffic>
                  <pubDate>Mon, 01 Jan 2024 10:00:00 GMT</pubDate>
                  <ht:picture>https://trends.google.com/pic.png</ht:picture>
                  <news:news_item>
                    <news:news_item_title>Headline about cricket</news:news_item_title>
                    <news:news_item_url>https://news.example.com/1</news:news_item_url>
                    <news:news_item_source>NDTV</news:news_item_source>
                  </news:news_item>
                </item>
              </channel>
            </rss>
            """;

        var entry = Assert.Single(GoogleTrendsService.Parse(xml));

        Assert.Equal("Cricket India", entry.Term);
        Assert.Equal("5000+", entry.Traffic);
        Assert.Equal(1, entry.Rank);
        Assert.Equal("Headline about cricket", entry.RelatedNewsTitle);
        Assert.Equal("https://news.example.com/1", entry.RelatedNewsUrl);
        Assert.Equal("NDTV", entry.RelatedNewsSource);
        Assert.Equal("https://trends.google.com/pic.png", entry.ImageUrl);
        Assert.Equal(new DateTimeOffset(2024, 1, 1, 10, 0, 0, TimeSpan.Zero), entry.PublishedAt);
    }

    [Fact]
    public void GoogleTrendsParse_AssignsAscendingRanksAndSkipsBlankTerms()
    {
        const string xml = """
            <rss><channel>
              <item><title>First</title></item>
              <item><title>   </title></item>
              <item><title>Second</title></item>
            </channel></rss>
            """;

        var entries = GoogleTrendsService.Parse(xml);

        Assert.Equal(2, entries.Count);
        Assert.Equal(1, entries[0].Rank);
        Assert.Equal(3, entries[1].Rank);
    }

    [Fact]
    public void GoogleTrendsParse_ThrowsOnMalformedXml()
    {
        Assert.Throws<InvalidOperationException>(() => GoogleTrendsService.Parse("<rss><channel>"));
    }
}
