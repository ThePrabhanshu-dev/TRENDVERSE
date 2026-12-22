using Microsoft.AspNetCore.Http;
using Trendverse.Web.Filters;
using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

public class VisitorCounterMiddlewareTests
{
    private sealed class RecordingCounter : IVisitorCounter
    {
        public List<string> Visits { get; } = new();

        public VisitorStats RecordVisit(string visitorId)
        {
            Visits.Add(visitorId);
            return GetStats();
        }

        public VisitorStats GetStats() => new(Visits.Count, Visits.Count, Visits.Count, Visits.Count, DateTimeOffset.UtcNow);
    }

    private static DefaultHttpContext CreateContext(string method, string path, string? forwardedFor = null, string? userAgent = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();

        if (forwardedFor is not null)
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;

        if (userAgent is not null)
            context.Request.Headers.UserAgent = userAgent;

        return context;
    }

    private static async Task<(RecordingCounter Counter, bool Continued)> RunAsync(
        HttpContext context,
        RecordingCounter? counter = null)
    {
        counter ??= new RecordingCounter();
        var continued = false;

        var middleware = new VisitorCounterMiddleware(_ =>
        {
            continued = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, counter);
        return (counter, continued);
    }

    [Fact]
    public async Task InvokeAsync_CountsHtmlPageRequests()
    {
        var context = CreateContext("GET", "/trending");

        var (counter, continued) = await RunAsync(context);

        Assert.True(continued);
        Assert.Single(counter.Visits);
    }

    [Fact]
    public async Task InvokeAsync_IgnoresApiRequests()
    {
        var context = CreateContext("GET", "/api/trending");

        var (counter, _) = await RunAsync(context);

        Assert.Empty(counter.Visits);
    }

    [Fact]
    public async Task InvokeAsync_IgnoresStaticAssets()
    {
        foreach (var path in new[] { "/css/site.css", "/js/site.js", "/img/og-cover.png", "/lib/bootstrap/dist/css/bootstrap.min.css" })
        {
            var (counter, _) = await RunAsync(CreateContext("GET", path));
            Assert.Empty(counter.Visits);
        }
    }

    [Fact]
    public async Task InvokeAsync_IgnoresSeoEndpointsAndErrorPages()
    {
        foreach (var path in new[] { "/robots.txt", "/sitemap.xml", "/news-sitemap.xml", "/llms.txt", "/Home/Error" })
        {
            var (counter, _) = await RunAsync(CreateContext("GET", path));
            Assert.Empty(counter.Visits);
        }
    }

    [Fact]
    public async Task InvokeAsync_IgnoresMachineReadableDataAndEmbeds()
    {
        // The CSV dataset, the service worker, the web app manifest and the widget iframe
        // are all rendered by other people's pages or tools - never a person browsing.
        foreach (var path in new[] { "/data/trends.csv", "/sw.js", "/manifest.webmanifest", "/embed/trending?category=cricket" })
        {
            var (counter, _) = await RunAsync(CreateContext("GET", path));
            Assert.Empty(counter.Visits);
        }
    }

    [Fact]
    public async Task InvokeAsync_IgnoresNonGetRequests()
    {
        var context = CreateContext("POST", "/search");

        var (counter, _) = await RunAsync(context);

        Assert.Empty(counter.Visits);
    }

    [Fact]
    public async Task InvokeAsync_UsesTheForwardedAddressBehindAProxy()
    {
        var context = CreateContext("GET", "/", "203.0.113.7", "Mozilla/5.0");

        var (counter, _) = await RunAsync(context);

        var expected = VisitorIdentity.Compute("203.0.113.7", "Mozilla/5.0");
        Assert.Equal(expected, counter.Visits[0]);
    }

    [Fact]
    public async Task InvokeAsync_IgnoresBotsAndCrawlers()
    {
        var agents = new[]
        {
            "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)",
            "Mozilla/5.0 (compatible; bingbot/2.0; +http://www.bing.com/bingbot.htm)",
            "facebookexternalhit/1.1 (+http://www.facebook.com/externalhit_uatext.php)",
            "Twitterbot/1.0",
            "curl/8.4.0",
            "python-requests/2.31.0",
            "Mozilla/5.0 (compatible; AhrefsBot/7.0; +http://ahrefs.com/robot/)",
            "Mozilla/5.0 (compatible; GPTBot/1.0; +https://openai.com/gptbot)",
            "SomeUnknownBot/1.0"
        };

        foreach (var agent in agents)
        {
            var (counter, continued) = await RunAsync(CreateContext("GET", "/trending", null, agent));

            Assert.True(continued);
            Assert.Empty(counter.Visits);
        }
    }

    [Fact]
    public async Task InvokeAsync_CountsRealBrowsers()
    {
        var agents = new[]
        {
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36",
            "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Safari/605.1.15",
            "Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1",
            "Mozilla/5.0 (X11; Linux x86_64; rv:133.0) Gecko/20100101 Firefox/133.0"
        };

        foreach (var agent in agents)
        {
            var (counter, _) = await RunAsync(CreateContext("GET", "/trending", null, agent));

            Assert.Single(counter.Visits);
        }
    }

    [Fact]
    public async Task InvokeAsync_CountsRequestsWithoutAUserAgent()
    {
        // A privacy-minded client may strip the header - that is still a possible person.
        var (counter, _) = await RunAsync(CreateContext("GET", "/trending"));

        Assert.Single(counter.Visits);
    }

    [Fact]
    public async Task InvokeAsync_CountsInAppBrowsersThatLookLikeBots()
    {
        // The Telegram and WhatsApp apps embed a real browser engine and append a
        // bot-like vendor name, so these are people reading the page.
        var agents = new[]
        {
            "Mozilla/5.0 (Linux; Android 13; SM-S918B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36 TelegramBot",
            "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1 WhatsApp/2.23.20.0"
        };

        foreach (var agent in agents)
        {
            var (counter, _) = await RunAsync(CreateContext("GET", "/trending", null, agent));

            Assert.Single(counter.Visits);
        }
    }

    [Fact]
    public async Task InvokeAsync_IgnoresTheLinkPreviewFetchersOfThoseApps()
    {
        // The same apps fetch link previews from their own servers, without a browser engine.
        var agents = new[]
        {
            "TelegramBot (like TwitterBot)",
            "WhatsApp/2.23.20.0 A",
            "Mozilla/5.0 (compatible; Discordbot/2.0)"
        };

        foreach (var agent in agents)
        {
            var (counter, _) = await RunAsync(CreateContext("GET", "/trending", null, agent));

            Assert.Empty(counter.Visits);
        }
    }
}
