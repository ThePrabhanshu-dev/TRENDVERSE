using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Tests;

/// <summary>Minimal in-memory trending service used to exercise the SEO layer without network access.</summary>
internal sealed class StubTrendingService : ITrendingService
{
    public IReadOnlyList<TrendingTopic> Topics { get; set; } = Array.Empty<TrendingTopic>();

    public IReadOnlyList<NewsArticle> Articles { get; set; } = Array.Empty<NewsArticle>();

    public bool IsLive { get; set; } = true;

    public string? Message { get; set; }

    public string? LastSearchQuery { get; private set; }

    public string? LastSearchCategory { get; private set; }

    public string? LastSearchSort { get; private set; }

    public TrendingTopic? LastRelatedTopic { get; private set; }

    public Task<TrendingSnapshot> GetSnapshotAsync(CancellationToken ct = default) =>
        Task.FromResult(new TrendingSnapshot
        {
            Topics = Topics,
            Articles = Articles,
            GeneratedAt = DateTimeOffset.UtcNow,
            IsLive = IsLive,
            LiveSources = new[] { "RSS" },
            Message = Message
        });

    public Task<IReadOnlyList<TrendingTopic>> GetTopAsync(int count = 10, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TrendingTopic>>(Topics.Take(count).ToList());

    public Task<IReadOnlyList<TrendingTopic>> GetByCategoryAsync(string categorySlug, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TrendingTopic>>(Topics.Where(t => t.CategorySlug == categorySlug).ToList());

    public Task<IReadOnlyList<TrendingTopic>> GetPopularAsync(int count = 10, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TrendingTopic>>(Topics.Take(count).ToList());

    public Task<SearchResult> SearchAsync(string? query, string? categorySlug, string? sort, CancellationToken ct = default)
    {
        LastSearchQuery = query;
        LastSearchCategory = categorySlug;
        LastSearchSort = sort;

        return Task.FromResult(new SearchResult(Topics, Topics.Count, IsLive, DateTimeOffset.UtcNow));
    }

    public Task<TrendingTopic?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(Topics.FirstOrDefault(t => t.Id == id));

    public Task<IReadOnlyList<TrendingTopic>> GetRelatedAsync(TrendingTopic topic, int count = 6, CancellationToken ct = default)
    {
        LastRelatedTopic = topic;

        return Task.FromResult<IReadOnlyList<TrendingTopic>>(
            Topics.Where(t => t.Id != topic.Id).Take(count).ToList());
    }
}

public class SeoServiceTests
{
    private static SeoService Create(
        string configuredSiteUrl = "",
        Action<DefaultHttpContext>? configureContext = null,
        StubTrendingService? trending = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "http";
        httpContext.Request.Host = new HostString("localhost:5210");
        configureContext?.Invoke(httpContext);

        var accessor = new HttpContextAccessor { HttpContext = httpContext };

        return new SeoService(
            Options.Create(new SeoOptions { SiteUrl = configuredSiteUrl }),
            accessor,
            trending ?? new StubTrendingService(),
            NullLogger<SeoService>.Instance);
    }

    [Fact]
    public void SiteUrl_PrefersTheConfiguredPublicUrl()
    {
        var service = Create("https://trendverse.app/");

        Assert.Equal("https://trendverse.app", service.SiteUrl);
    }

    [Fact]
    public void SiteUrl_FallsBackToTheRequestHost()
    {
        var service = Create();

        Assert.Equal("http://localhost:5210", service.SiteUrl);
    }

    [Fact]
    public void SiteUrl_HonoursTheForwardedProtocolSoProxiedUrlsStayHttps()
    {
        var service = Create(configureContext: ctx =>
            ctx.Request.Headers["X-Forwarded-Proto"] = "https");

        Assert.Equal("https://localhost:5210", service.SiteUrl);
    }

    [Fact]
    public void SiteUrl_HonoursTheForwardedHostBehindATunnel()
    {
        var service = Create(configureContext: ctx =>
        {
            ctx.Request.Headers["X-Forwarded-Proto"] = "https";
            ctx.Request.Headers["X-Forwarded-Host"] = "trendverse.example.com";
        });

        Assert.Equal("https://trendverse.example.com", service.SiteUrl);
    }

    [Fact]
    public void SiteUrl_UsesOnlyTheFirstForwardedValue()
    {
        var service = Create(configureContext: ctx =>
        {
            ctx.Request.Headers["X-Forwarded-Proto"] = "https, http";
            ctx.Request.Headers["X-Forwarded-Host"] = "a.example.com, b.example.com";
        });

        Assert.Equal("https://a.example.com", service.SiteUrl);
    }

    [Fact]
    public void AbsoluteUrl_BuildsAbsoluteUrlsFromTheSiteRoot()
    {
        var service = Create("https://trendverse.app");

        Assert.Equal("https://trendverse.app/img/og-cover.png", service.AbsoluteUrl("/img/og-cover.png"));
    }

    [Fact]
    public void BuildRobotsTxt_AllowsTheSiteAndPointsAtTheSitemap()
    {
        var service = Create("https://trendverse.app");

        var robots = service.BuildRobotsTxt();

        Assert.Contains("User-agent: *", robots);
        Assert.Contains("Allow: /", robots);
        Assert.Contains("Disallow: /api/", robots);
        Assert.Contains("Sitemap: https://trendverse.app/sitemap.xml", robots);
    }

    [Fact]
    public void BuildRobotsTxt_AllowsSearchPagesSoCrawlersCanReadTheNoindexDirective()
    {
        var robots = Create("https://trendverse.app").BuildRobotsTxt();

        Assert.Contains("Allow: /search", robots);
        Assert.DoesNotContain("Disallow: /search", robots);
    }

    [Fact]
    public async Task BuildSitemapEntriesAsync_ContainsTheCorePagesAndEveryCategory()
    {
        var service = Create("https://trendverse.app");

        var entries = await service.BuildSitemapEntriesAsync();

        var paths = entries.Select(e => e.Path).ToList();

        Assert.Contains("/", paths);
        Assert.Contains("/trending", paths);
        Assert.Contains("/categories", paths);
        Assert.Contains("/about", paths);
        Assert.Equal(18, paths.Count(p => p.StartsWith("/category/", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task BuildSitemapEntriesAsync_IncludesTopicDetailPages()
    {
        var trending = new StubTrendingService
        {
            Topics = new[]
            {
                new TrendingTopic
                {
                    Id = "rss-abc123",
                    Title = "Test topic",
                    Source = "Example",
                    Url = "https://example.com/a",
                    Category = "Technology",
                    CategorySlug = "technology",
                    Origin = "RSS",
                    PublishedAt = DateTimeOffset.UtcNow
                }
            }
        };

        var service = Create("https://trendverse.app", trending: trending);

        var entries = await service.BuildSitemapEntriesAsync();

        Assert.Contains(entries, e => e.Path == "/topic/rss-abc123");
    }

    [Fact]
    public async Task BuildSitemapXmlAsync_ProducesWellFormedXml()
    {
        var xml = await Create("https://trendverse.app").BuildSitemapXmlAsync();

        var document = System.Xml.Linq.XDocument.Parse(xml);

        Assert.Equal("urlset", document.Root!.Name.LocalName);
        Assert.True(document.Root.Elements().Count() > 20);
    }
}

public class SeoMetadataEdgeCaseTests
{
    [Fact]
    public void BuildTitle_DoesNotRepeatTheBrandWhenTheTitleAlreadyHasIt()
    {
        Assert.Equal("About TRENDVERSE", SeoMetadata.BuildTitle("About TRENDVERSE"));
    }

    [Fact]
    public void BuildTitle_AppendsTheBrandForOrdinaryTitles()
    {
        Assert.Equal("Cricket | TRENDVERSE", SeoMetadata.BuildTitle("Cricket"));
    }

    [Fact]
    public void BuildTitle_KeepsTheSiteNameWhenTheTitleIsOnlyWhitespace()
    {
        Assert.Equal("TRENDVERSE", SeoMetadata.BuildTitle("   "));
    }

    [Fact]
    public void BuildDescription_TrimsTheDescription()
    {
        Assert.Equal("Hello there", SeoMetadata.BuildDescription("  Hello there  "));
    }
}

public class SeoActionFilterTests
{
    private static async Task<Controller> RunFilterAsync(
        HttpContext httpContext,
        Action<Controller>? arrange = null)
    {
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var seo = new SeoService(
            Options.Create(new SeoOptions { SiteUrl = "https://trendverse.app" }),
            accessor,
            new StubTrendingService(),
            NullLogger<SeoService>.Instance);

        var filter = new Trendverse.Web.Filters.SeoActionFilter(accessor, seo);

        var controller = new ControllerStub
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        arrange?.Invoke(controller);

        var actionContext = new Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext(
            new Microsoft.AspNetCore.Mvc.ActionContext(
                httpContext,
                new Microsoft.AspNetCore.Routing.RouteData(),
                new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()),
            new List<Microsoft.AspNetCore.Mvc.Filters.IFilterMetadata>(),
            new Dictionary<string, object?>(),
            controller);

        await filter.OnActionExecutionAsync(actionContext, () => Task.FromResult(
            new Microsoft.AspNetCore.Mvc.Filters.ActionExecutedContext(
                actionContext,
                new List<Microsoft.AspNetCore.Mvc.Filters.IFilterMetadata>(),
                controller)));

        return controller;
    }

    [Fact]
    public async Task OnActionExecutionAsync_SetsACanonicalUrlForIndexablePages()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/trending";

        var controller = await RunFilterAsync(httpContext);

        Assert.Equal("https://trendverse.app/trending", controller.ViewData["Canonical"]);
        Assert.Equal("index, follow", controller.ViewData["Robots"]);
    }

    [Fact]
    public async Task OnActionExecutionAsync_NoIndexesErrorPages()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/404";
        httpContext.Response.StatusCode = 404;

        var controller = await RunFilterAsync(httpContext);

        Assert.Equal("noindex, follow", controller.ViewData["Robots"]);
    }

    [Fact]
    public async Task OnActionExecutionAsync_NoIndexesPagesWithMeaningfulQueryStrings()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/search";
        httpContext.Request.QueryString = new QueryString("?query=cricket");

        var controller = await RunFilterAsync(httpContext);

        Assert.Equal("noindex, follow", controller.ViewData["Robots"]);
    }

    [Fact]
    public async Task OnActionExecutionAsync_IndexesPagesThatOnlyCarryTrackingParameters()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/trending";
        httpContext.Request.QueryString = new QueryString("?utm_source=newsletter");

        var controller = await RunFilterAsync(httpContext);

        Assert.Equal("index, follow", controller.ViewData["Robots"]);
    }

    [Fact]
    public async Task OnActionExecutionAsync_ResolvesTheCanonicalFromTheOriginal404Request()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/404";
        httpContext.Response.StatusCode = 404;
        httpContext.Items[Trendverse.Web.Filters.SeoActionFilter.OriginalRequestItem] = "/does-not-exist?x=1";

        var controller = await RunFilterAsync(httpContext);

        Assert.Equal("https://trendverse.app/does-not-exist", controller.ViewData["Canonical"]);
    }

    [Fact]
    public async Task OnActionExecutionAsync_KeepsACanonicalSetByTheController()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/trending";

        var controller = await RunFilterAsync(httpContext, c =>
            c.ViewData["Canonical"] = "https://trendverse.app/custom");

        Assert.Equal("https://trendverse.app/custom", controller.ViewData["Canonical"]);
    }

    private sealed class ControllerStub : Controller
    {
    }
}
