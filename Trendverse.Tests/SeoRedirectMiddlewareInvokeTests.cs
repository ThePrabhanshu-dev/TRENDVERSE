using Microsoft.AspNetCore.Http;
using Trendverse.Web.Filters;

namespace Trendverse.Tests;

public class SeoRedirectMiddlewareInvokeTests
{
    private sealed class Pipeline
    {
        public bool Continued { get; private set; }

        public SeoRedirectMiddleware Middleware => new(_ =>
        {
            Continued = true;
            return Task.CompletedTask;
        });
    }

    private static DefaultHttpContext CreateContext(string method, string path, string queryString = "")
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(queryString);
        context.Response.Body = new MemoryStream();
        return context;
    }

    [Fact]
    public async Task InvokeAsync_LeavesCanonicalPathsUntouched()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/trending");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.True(pipeline.Continued);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_DoesNotTouchPostRequests()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("POST", "/Home/Index");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.True(pipeline.Continued);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_DoesNotTouchTheApiSurface()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/api/v1/trending");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.True(pipeline.Continued);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_DoesNotTouchTheErrorPath()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/Home/Error");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.True(pipeline.Continued);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_RemembersTheOriginalPath()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/does-not-exist");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.Equal("/does-not-exist", context.Items["tv.seo.originalPath"]);
    }

    [Fact]
    public async Task InvokeAsync_RedirectsLegacyHomeRoutesToTheSiteRoot()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/Home/Index");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.False(pipeline.Continued);
        Assert.Equal(301, context.Response.StatusCode);
        Assert.Equal("/", context.Response.Headers["Location"]);
    }

    [Fact]
    public async Task InvokeAsync_RedirectsLegacyCategoryRoutesToTheCanonicalSlug()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/Category/Index", "?slug=Cricket");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.False(pipeline.Continued);
        Assert.Equal(301, context.Response.StatusCode);
        Assert.Equal("/category/cricket", context.Response.Headers["Location"]);
    }

    [Fact]
    public async Task InvokeAsync_RedirectsCaseOnlyDifferencesOfCanonicalPaths()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/Trending");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.False(pipeline.Continued);
        Assert.Equal(301, context.Response.StatusCode);
        Assert.Equal("/trending", context.Response.Headers["Location"]);
    }

    [Fact]
    public async Task InvokeAsync_KeepsMeaningfulQueryParametersOnTheRedirect()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/Search/Index", "?query=icc%20champions&utm_source=newsletter");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.Equal(301, context.Response.StatusCode);
        Assert.Equal("/search?query=icc%20champions", context.Response.Headers["Location"]);
    }

    [Fact]
    public async Task InvokeAsync_LeavesUnknownPathsAlone()
    {
        var pipeline = new Pipeline();
        var context = CreateContext("GET", "/does-not-exist");

        await pipeline.Middleware.InvokeAsync(context);

        Assert.True(pipeline.Continued);
        Assert.Equal(200, context.Response.StatusCode);
    }
}
