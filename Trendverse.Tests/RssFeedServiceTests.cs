using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Tests;

public class RssFeedServiceTests
{
    private const string Rss2 = """
    <?xml version="1.0" encoding="UTF-8"?>
    <rss version="2.0" xmlns:media="http://search.yahoo.com/mrss/">
      <channel>
        <title>Example News</title>
        <link>https://example.com</link>
        <item>
          <title>India wins the match</title>
          <link>https://example.com/story/1</link>
          <description><![CDATA[<p>A <b>great</b> story about <i>India</i>.</p>]]></description>
          <pubDate>Mon, 27 Nov 2026 10:00:00 GMT</pubDate>
          <media:content url="https://example.com/img/1.jpg" />
        </item>
        <item>
          <title>Second story</title>
          <link>https://example.com/story/2</link>
          <pubDate>Mon, 27 Nov 2026 09:00:00 GMT</pubDate>
        </item>
      </channel>
    </rss>
    """;

    private const string Atom = """
    <?xml version="1.0" encoding="utf-8"?>
    <feed xmlns="http://www.w3.org/2005/Atom">
      <title>Example Atom</title>
      <entry>
        <title>Atom entry title</title>
        <link rel="alternate" href="https://example.com/atom/1" />
        <summary>Atom summary text</summary>
        <updated>2026-11-27T10:00:00Z</updated>
      </entry>
    </feed>
    """;

    private const string Rdf = """
    <?xml version="1.0" encoding="UTF-8"?>
    <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
             xmlns="http://purl.org/rss/1.0/"
             xmlns:dc="http://purl.org/dc/elements/1.1/">
      <item rdf:about="https://example.com/rdf/1">
        <title>RDF item title</title>
        <link>https://example.com/rdf/1</link>
        <description>RDF item description</description>
        <dc:date>2026-11-27T08:00:00Z</dc:date>
      </item>
    </rdf:RDF>
    """;

    [Fact]
    public void Parse_Rss2_ReadsTitleLinkDescriptionAndDate()
    {
        var items = RssFeedService.Parse(Rss2, "Example News");

        Assert.Equal(2, items.Count);

        var first = items[0];
        Assert.Equal("India wins the match", first.Title);
        Assert.Equal("https://example.com/story/1", first.Link);
        Assert.Equal("Example News", first.Source);
        Assert.Equal(new DateTimeOffset(2026, 11, 27, 10, 0, 0, TimeSpan.Zero), first.PublishedAt.UtcDateTime);
        Assert.Equal("https://example.com/img/1.jpg", first.ImageUrl);
    }

    [Fact]
    public void Parse_Rss2_StripsMarkupFromTheDescription()
    {
        var items = RssFeedService.Parse(Rss2, "Example News");

        Assert.NotNull(items[0].Description);
        Assert.DoesNotContain("<p>", items[0].Description!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<b>", items[0].Description!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("India", items[0].Description!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_Atom_ReadsEntryLinksAndSummaries()
    {
        var items = RssFeedService.Parse(Atom, "Example Atom");

        Assert.Single(items);
        Assert.Equal("Atom entry title", items[0].Title);
        Assert.Equal("https://example.com/atom/1", items[0].Link);
        Assert.Contains("Atom summary", items[0].Description ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_Rdf_ReadsItems()
    {
        var items = RssFeedService.Parse(Rdf, "Example Rdf");

        Assert.Single(items);
        Assert.Equal("RDF item title", items[0].Title);
        Assert.Equal("https://example.com/rdf/1", items[0].Link);
    }

    [Fact]
    public void Parse_InvalidXml_ReturnsEmptyListInsteadOfThrowing()
    {
        var items = RssFeedService.Parse("<not-xml", "Broken");

        Assert.Empty(items);
    }
}