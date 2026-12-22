using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Tests;

/// <summary>
/// Covers the crawlability and discovery surfaces added with the original-value layer:
/// the Google News sitemap, llms.txt and the IndexNow guard that stops a developer
/// machine from burning a real key.
/// </summary>
public class DiscoverySurfaceTests
{
    private static readonly XNamespace Sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private static readonly XNamespace News = "http://www.google.com/schemas/sitemap-news/0.9";

    [Fact]
    public void NewsSitemapCarriesThePublicationAndDateNewsRequires()
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

        var xml = NewsSitemapBuilder.Build(
            "https://trendverse.app",
            new[] { new NewsSitemapEntry("/topic/a", "Alpha", now.AddHours(-2)) },
            now);

        var doc = XDocument.Parse(xml);
        var url = doc.Root!.Elements(Sitemap + "url").Single();

        Assert.Equal("https://trendverse.app/topic/a", url.Element(Sitemap + "loc")!.Value);
        Assert.Equal("TRENDVERSE", url.Descendants(News + "name").Single().Value);
        Assert.Equal("en", url.Descendants(News + "language").Single().Value);
        Assert.Equal("2026-03-01T10:00:00Z", url.Descendants(News + "publication_date").Single().Value);
        Assert.Equal("Alpha", url.Descendants(News + "title").Single().Value);
    }

    [Fact]
    public void NewsSitemapDropsStoriesOlderThanTwoDays()
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

        var xml = NewsSitemapBuilder.Build(
            "https://trendverse.app",
            new[]
            {
                new NewsSitemapEntry("/topic/fresh", "Fresh", now.AddHours(-3)),
                new NewsSitemapEntry("/topic/stale", "Stale", now.AddDays(-5))
            },
            now);

        var doc = XDocument.Parse(xml);
        var locs = doc.Root!.Elements(Sitemap + "url").Select(u => u.Element(Sitemap + "loc")!.Value).ToList();

        Assert.Equal(new[] { "https://trendverse.app/topic/fresh" }, locs);
    }

    [Fact]
    public void NewsSitemapSkipsEntriesWithoutAHeadlineOrPath()
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

        var xml = NewsSitemapBuilder.Build(
            "https://trendverse.app",
            new[]
            {
                new NewsSitemapEntry("", "Alpha", now),
                new NewsSitemapEntry("/topic/b", "   ", now)
            },
            now);

        Assert.Empty(XDocument.Parse(xml).Root!.Elements(Sitemap + "url"));
    }

    [Fact]
    public void NewsSitemapIsStillAValidDocumentWithNoEntries()
    {
        var xml = NewsSitemapBuilder.Build("https://trendverse.app", Array.Empty<NewsSitemapEntry>(), DateTimeOffset.UtcNow);

        Assert.StartsWith("<?xml", xml, StringComparison.Ordinal);
        Assert.Empty(XDocument.Parse(xml).Root!.Elements(Sitemap + "url"));
    }

    [Fact]
    public void LlmsTxtNamesTheSiteAndLinksTheCanonicalPages()
    {
        var text = LlmsTxtBuilder.Build(
            "https://trendverse.app",
            new[] { ("/movers", "What is climbing fastest") });

        Assert.StartsWith("# TRENDVERSE", text, StringComparison.Ordinal);
        Assert.Contains("https://trendverse.app/movers", text, StringComparison.Ordinal);
        Assert.Contains("What is climbing fastest", text, StringComparison.Ordinal);
    }

    [Fact]
    public void LlmsTxtHasADataSectionOnlyWhenDataIsSupplied()
    {
        var without = LlmsTxtBuilder.Build("https://trendverse.app", Array.Empty<(string, string)>());
        var with = LlmsTxtBuilder.Build(
            "https://trendverse.app",
            Array.Empty<(string, string)>(),
            new[] { ("/api/movers", "Movement JSON") });

        Assert.DoesNotContain("## Data", without, StringComparison.Ordinal);
        Assert.Contains("## Data", with, StringComparison.Ordinal);
        Assert.Contains("https://trendverse.app/api/movers", with, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("LOCALHOST")]
    [InlineData("127.0.0.1")]
    [InlineData("127.1.2.3")]
    [InlineData("::1")]
    [InlineData("trendverse.local")]
    [InlineData("preview.test")]
    public void IndexNowRefusesToPingFromAMachineThatIsNotOnTheInternet(string host)
    {
        Assert.True(IndexNowService.IsLocal(host));
    }

    [Theory]
    [InlineData("trendverse.app")]
    [InlineData("www.trendverse.app")]
    [InlineData("localhost.example.com")]
    public void IndexNowStillPingsRealHosts(string host)
    {
        Assert.False(IndexNowService.IsLocal(host));
    }

    [Fact]
    public async Task IndexNowSendsNothingWhenNoKeyIsConfigured()
    {
        var service = new IndexNowService(
            new ThrowingHttpClientFactory(),
            new Microsoft.AspNetCore.Http.HttpContextAccessor(),
            Options.Create(new IndexNowOptions { Key = "" }),
            NullLogger<IndexNowService>.Instance);

        Assert.False(service.IsEnabled);
        Assert.Equal(0, await service.NotifyAsync(new[] { "https://trendverse.app/topic/a" }));
    }

    [Fact]
    public async Task IndexNowSendsNothingForALocalDeployment()
    {
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Request.Host = new Microsoft.AspNetCore.Http.HostString("localhost:5268");

        var service = new IndexNowService(
            new ThrowingHttpClientFactory(),
            new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = context },
            Options.Create(new IndexNowOptions { Key = "abc123" }),
            NullLogger<IndexNowService>.Instance);

        Assert.True(service.IsEnabled);
        Assert.Equal(0, await service.NotifyAsync(new[] { "https://localhost:5268/topic/a" }));
    }

    [Fact]
    public void IndexNowIsOffByDefaultInConfiguration()
    {
        // An unconfigured deployment must never ping anything, so the shipped default is empty.
        var options = new IndexNowOptions();

        Assert.False(options.IsEnabled);
        Assert.Equal("https://api.indexnow.org/indexnow", options.Endpoint);
    }

    /// <summary>Fails the test loudly if a request is ever attempted.</summary>
    private sealed class ThrowingHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            throw new InvalidOperationException("No request should have been made.");
    }
}
