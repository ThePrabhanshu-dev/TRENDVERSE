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
        foreach (var path in new[] { "/robots.txt", "/sitemap.xml", "/Home/Error" })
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
}
