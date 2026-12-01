using System.Net.Http.Headers;
using Microsoft.AspNetCore.HttpOverrides;
using Trendverse.Web.Filters;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;
using Trendverse.Web.Services.Seo;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = ResolveContentRoot()
});

/// <summary>
/// Resolves the folder that holds <c>wwwroot</c> (and the Razor views).
/// <para>
/// The content root normally follows the current working directory, so launching the
/// published assembly from the repository root would leave every static file 404-ing and
/// render the site unstyled. When the working directory has no <c>wwwroot</c>, the lookup
/// walks up from the assembly location until it finds the project folder instead.
/// </para>
/// </summary>
static string ResolveContentRoot()
{
    var current = Directory.GetCurrentDirectory();
    if (Directory.Exists(Path.Combine(current, "wwwroot")))
    {
        return current;
    }

    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null)
    {
        if (Directory.Exists(Path.Combine(directory.FullName, "wwwroot")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    return current;
}

// Hosted platforms (Render, Railway, Fly.io, Azure App Service, ...) inject the
// public port through the PORT environment variable. Bind to it when present so
// the same build runs unchanged behind a reverse proxy.
var platformPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(platformPort)
    && int.TryParse(platformPort, out var port)
    && port > 0)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// ---------------------------------------------------------------------------
// Services
// ---------------------------------------------------------------------------
builder.Services.AddControllersWithViews(options =>
{
    // Global SEO filter: every rendered page gets a canonical URL, an Open Graph URL
    // and a robots directive. Controllers may override any of them via ViewData.
    options.Filters.Add<SeoActionFilter>();
});

builder.Services.AddHttpContextAccessor();

// SEO layer. SiteUrl stays empty by default so canonical URLs follow the incoming host
// (correct on localhost, in preview deployments and behind a reverse proxy).
builder.Services.Configure<SeoOptions>(builder.Configuration.GetSection("Seo"));

// Contact details shown on the Contact Us page.
builder.Services.Configure<ContactOptions>(builder.Configuration.GetSection("Contact"));
builder.Services.AddSingleton<ISeoService, SeoService>();

builder.Services.AddMemoryCache(options =>
{
    options.SizeLimit = 64 * 1024 * 1024;
});

builder.Services.AddResponseCaching();

// Outbound HTTP clients for the live data sources.
builder.Services.AddHttpClient("rss", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/rss+xml"));
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml"));
})
.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
{
    MaxConnectionsPerServer = 16,
    PooledConnectionLifetime = TimeSpan.FromMinutes(5)
});

builder.Services.AddHttpClient("trends", client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/rss+xml"));
});

builder.Services.AddHttpClient("gdelt", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
});

// All data services depend only on singletons (IHttpClientFactory, IMemoryCache,
// IWebHostEnvironment, ILogger) so they can safely be singletons as well. This also
// lets the hosted refresh worker consume ITrendingService without a scope.
builder.Services.AddSingleton<IRssFeedService, RssFeedService>();
builder.Services.AddSingleton<IGoogleTrendsService, GoogleTrendsService>();
builder.Services.AddSingleton<IGdeltService, GdeltService>();
builder.Services.AddSingleton<ISampleDataProvider, SampleDataProvider>();
builder.Services.AddSingleton<ICategoryCountProvider, CategoryCountProvider>();
builder.Services.AddSingleton<ITrendingService, TrendingService>();
builder.Services.AddSingleton<INewsService, NewsService>();
builder.Services.AddHostedService<TrendingRefreshService>();

// Visitor counter. Kept in memory on purpose: the project has no database, and
// the counters are meant to be a live snapshot of the current session.
builder.Services.AddSingleton<IVisitorCounter, VisitorCounter>();

builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));

// Honour the forwarded headers sent by the reverse proxy / Cloudflare tunnel so the
// visitor counter sees the real client address instead of the tunnel's own.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// Pipeline
// ---------------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseResponseCaching();

// Trust the forwarded headers of the reverse proxy / Cloudflare tunnel. This has to run
// before the HTTPS redirection so the public scheme (https) is known.
app.UseForwardedHeaders();

app.UseHttpsRedirection();

// Security headers.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "SAMEORIGIN";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline'; " +
        "style-src 'self' 'unsafe-inline'; " +
        "font-src 'self' data:; " +
        "img-src 'self' data: https:; " +
        "connect-src 'self'; " +
        "frame-ancestors 'self'; " +
        "base-uri 'self'; " +
        "form-action 'self'";

    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        var file = ctx.File.Name;
        if (file.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ||
            file.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
            file.EndsWith(".woff2", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "public,max-age=604800";
        }
    }
});

// Canonical URL enforcement: legacy, mixed-case and slug-query URLs are permanently
// redirected to their single, lowercase SEO equivalent (e.g. /Category?slug=cricket
// becomes /category/cricket). Runs after the static files so assets are served as-is.
app.UseMiddleware<SeoRedirectMiddleware>();

// Visitor counter: records a page view for every rendered HTML page. It runs after the
// static files and the canonical redirect so assets and 301s are never counted.
app.UseMiddleware<VisitorCounterMiddleware>();

// Render the branded 404 page for any unmatched page request (API paths are excluded so
// that JSON consumers keep receiving a plain 404). Registered before routing so the
// re-executed request is matched against the /404 route.
app.Use(async (context, next) =>
{
    await next();

    var response = context.Response;
    if (response.StatusCode == StatusCodes.Status404NotFound &&
        !response.HasStarted &&
        !context.Request.Path.StartsWithSegments("/api"))
    {
        context.Items["tv.originalPath"] = context.Request.Path.Value + context.Request.QueryString.Value;
        response.Clear();
        context.Request.Path = "/404";
        context.Request.QueryString = QueryString.Empty;
        await next();
    }
});

app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
// ---------------------------------------------------------------------------
// Public Web API
// ---------------------------------------------------------------------------
app.MapGet("/api/trending", async (ITrendingService service, CancellationToken ct) =>
{
    var snapshot = await service.GetSnapshotAsync(ct);
    return Results.Ok(new
    {
        generatedAt = snapshot.GeneratedAt,
        isLive = snapshot.IsLive,
        count = snapshot.Topics.Count,
        liveSources = snapshot.LiveSources,
        failedSources = snapshot.FailedSources,
        message = snapshot.Message,
        topics = snapshot.Topics
    });
})
.AllowAnonymous()
.WithName("GetTrending");

app.MapGet("/api/trending/top", async (ITrendingService service, int? count, CancellationToken ct) =>
{
    var topics = await service.GetTopAsync(count ?? 10, ct);
    return Results.Ok(topics);
})
.AllowAnonymous()
.WithName("GetTrendingTop");

app.MapGet("/api/trending/category/{category}", async (ITrendingService service, string category, CancellationToken ct) =>
{
    var slug = category.Trim().ToLowerInvariant();
    if (CategoryCatalog.Find(slug) is null)
    {
        return Results.NotFound(new { message = $"Unknown category '{category}'." });
    }

    var topics = await service.GetByCategoryAsync(slug, ct);
    return Results.Ok(topics);
})
.AllowAnonymous()
.WithName("GetTrendingByCategory");

app.MapGet("/api/trending/search", async (ITrendingService service, string? query, string? category, string? sort, CancellationToken ct) =>
{
    var result = await service.SearchAsync(query, category, sort, ct);
    return Results.Ok(new
    {
        query,
        category,
        sort = sort ?? "latest",
        totalCount = result.TotalCount,
        isLive = result.IsLive,
        generatedAt = result.GeneratedAt,
        results = result.Results
    });
})
.AllowAnonymous()
.WithName("SearchTrending");

app.MapGet("/api/categories", (ICategoryCountProvider counts) => Results.Ok(counts.GetCategories()))
    .AllowAnonymous()
    .WithName("GetCategories");

app.MapGet("/api/news/latest", async (INewsService news, int? count, CancellationToken ct) =>
{
    var articles = await news.GetLatestAsync(count ?? 20, ct);
    return Results.Ok(articles);
})
.AllowAnonymous()
    .WithName("GetLatestNews");

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", application = "TRENDVERSE", utc = DateTimeOffset.UtcNow }))
    .AllowAnonymous()
    .WithName("Health");

app.MapGet("/api/stats", (IVisitorCounter counter) =>
{
    var stats = counter.GetStats();
    return Results.Ok(new
    {
        visitorsToday = stats.VisitorsToday,
        pageViewsToday = stats.PageViewsToday,
        visitorsOnline = stats.VisitorsOnline,
        totalVisitors = stats.TotalVisitors,
        generatedAt = stats.GeneratedAt
    });
})
    .AllowAnonymous()
    .WithName("GetVisitorStats");

// ---------------------------------------------------------------------------
// SEO endpoints
// ---------------------------------------------------------------------------
app.MapGet("/robots.txt", (ISeoService seo) => Results.Text(seo.BuildRobotsTxt(), "text/plain; charset=utf-8"))
    .AllowAnonymous()
    .WithName("RobotsTxt");

app.MapGet("/sitemap.xml", async (ISeoService seo, CancellationToken ct) =>
    Results.Text(await seo.BuildSitemapXmlAsync(ct), "application/xml; charset=utf-8"))
    .AllowAnonymous()
    .WithName("SitemapXml");

app.Run();
