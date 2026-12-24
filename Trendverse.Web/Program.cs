using System.Net.Http.Headers;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Trendverse.Web.Filters;
using Trendverse.Web.Models;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;
using Trendverse.Web.Services.Seo;

var contentRoot = ResolveContentRoot();

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = contentRoot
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

builder.Services.AddAntiforgery(options =>
{
    // The anonymous engagement endpoints (poll vote, reactions) are plain form posts, so
    // they need a stable cookie name that works behind a reverse proxy on any host.
    options.Cookie.Name = "trendverse.antiforgery";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddHttpContextAccessor();

// SEO layer. SiteUrl stays empty by default so canonical URLs follow the incoming host
// (correct on localhost, in preview deployments and behind a reverse proxy).
builder.Services.Configure<SeoOptions>(builder.Configuration.GetSection("Seo"));

// Contact details shown on the Contact Us page.
builder.Services.Configure<ContactOptions>(builder.Configuration.GetSection("Contact"));

// Optional real AI model for the chat assistant. Off by default: the local assistant answers
// everything unless Chat:ApiKey is set (environment variable Chat__ApiKey).
builder.Services.Configure<ChatOptions>(builder.Configuration.GetSection("Chat"));

// Per-IP rate limit for POST /api/chat. One visitor cannot send more than
// Chat:RateLimitPerMinute requests per minute (environment variable Chat__RateLimitPerMinute).
// This protects the owner's AI credits when Chat:ApiKey is set and also stops scripted abuse
// when the local bot answers. The limiter is in memory, like the rest of the site's state.
var chatRateLimit = Math.Clamp(
    builder.Configuration.GetValue("Chat:RateLimitPerMinute", 10),
    1,
    240);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("chat", context =>
    {
        // UseForwardedHeaders runs before the limiter, so RemoteIpAddress is the visitor address
        // behind the Render / Cloudflare proxy rather than the proxy's own address.
        var key = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = chatRateLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            message = "Too many chat requests from this address. Please wait a minute and try again."
        }, ct);
    };
});

// Affiliate placements. Off by default: a slot is only ever rendered when the owner has
// explicitly listed it, and every rendered slot carries a visible disclosure.
builder.Services.Configure<AffiliateOptions>(builder.Configuration.GetSection("Affiliate"));

// Sponsored category sections. Off by default, and never changes which topics are ranked.
builder.Services.Configure<SponsorOptions>(builder.Configuration.GetSection("Sponsor"));

// Supporters wall. The list holds a display name and an optional short message - nothing else.
builder.Services.Configure<SupportersOptions>(builder.Configuration.GetSection("Supporters"));

var supportersFile = builder.Configuration["Supporters:DataFile"];
if (string.IsNullOrWhiteSpace(supportersFile))
{
    supportersFile = Path.Combine(contentRoot, "App_Data", "supporters.json");
}

builder.Services.AddSingleton<ISupportersStore>(sp => new FileSupportersStore(
    supportersFile,
    sp.GetRequiredService<ILogger<FileSupportersStore>>()));

builder.Services.AddSingleton<ISupportersService, SupportersService>();

// Weekly newsletter. Signups are written to a small JSON file so the list survives a
// restart, and - when a provider is configured - forwarded to Buttondown or Brevo.
builder.Services.Configure<NewsletterOptions>(builder.Configuration.GetSection("Newsletter"));

var newsletterFile = builder.Configuration["Newsletter:DataFile"];
if (string.IsNullOrWhiteSpace(newsletterFile))
{
    newsletterFile = Path.Combine(contentRoot, "App_Data", "newsletter-subscribers.json");
}

builder.Services.AddSingleton<INewsletterStore>(sp => new FileNewsletterStore(
    newsletterFile,
    sp.GetRequiredService<ILogger<FileNewsletterStore>>()));

builder.Services.AddSingleton<ISignupThrottle, SignupThrottle>();
builder.Services.AddSingleton<INewsletterService, NewsletterService>();

// Google AdSense. Empty by default, which keeps ads, the AdSense script and the
// widened Content-Security-Policy completely off until a publisher id is configured.
builder.Services.Configure<AdOptions>(builder.Configuration.GetSection("Ads"));

// Privacy-friendly, cookieless page analytics (Umami-compatible). Empty by default, which
// keeps the tracker script out of every page and leaves the CSP untouched.
builder.Services.Configure<AnalyticsOptions>(builder.Configuration.GetSection("Analytics"));
builder.Services.AddSingleton<ISeoService, SeoService>();

builder.Services.AddMemoryCache(options =>
{
    options.SizeLimit = 64 * 1024 * 1024;
});

builder.Services.AddResponseCaching();

// Brotli + Gzip for the HTML, JSON, XML and CSS/JS the site serves. The feeds and the
// trend data are the bulk of the page weight, so compressing them is the cheapest
// Core Web Vitals win available. HTTPS is included because the site is always served
// over TLS in production (behind Cloudflare or the platform's own proxy).
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
    {
        "application/json",
        "application/xml",
        "application/rss+xml",
        "image/svg+xml"
    });
});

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

// Newsletter provider forwarding (Buttondown / Brevo).
builder.Services.AddHttpClient("newsletter", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});

// Optional AI chat model (OpenAI-compatible chat-completions API). The chat service also
// applies its own Chat:TimeoutSeconds limit per request.
builder.Services.AddHttpClient("chat-ai", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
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

// Visitor counter. The live counters stay in memory (the project has no database), but the
// snapshot is written to a small JSON file so today's numbers and the lifetime total survive
// a restart instead of resetting to zero.
var visitorStatsFile = builder.Configuration["VisitorCounter:DataFile"];
if (string.IsNullOrWhiteSpace(visitorStatsFile))
{
    visitorStatsFile = Path.Combine(contentRoot, "App_Data", "visitor-stats.json");
}

builder.Services.AddSingleton<IVisitorStatsStore>(sp => new FileVisitorStatsStore(
    visitorStatsFile,
    sp.GetRequiredService<ILogger<FileVisitorStatsStore>>()));

// Trend history. Every live snapshot is folded into a small daily record so the weekly
// roundup can show what the site itself observed over seven days - the one place where
// the numbers belong to TRENDVERSE rather than to an upstream source.
var trendHistoryFile = builder.Configuration["TrendHistory:DataFile"];
if (string.IsNullOrWhiteSpace(trendHistoryFile))
{
    trendHistoryFile = Path.Combine(contentRoot, "App_Data", "trend-history.json");
}

builder.Services.AddSingleton<ITrendHistoryStore>(sp => new FileTrendHistoryStore(
    trendHistoryFile,
    sp.GetRequiredService<ILogger<FileTrendHistoryStore>>()));

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddSingleton<IWeeklyRoundupService, WeeklyRoundupService>();

// Trend velocity. This is the layer that is original to TRENDVERSE: the sources publish a
// moment, this records the movement between moments (rank delta, first seen, how many
// publishers carry the same story) and persists it so it survives a restart.
var velocityFile = builder.Configuration["TrendVelocity:DataFile"];
if (string.IsNullOrWhiteSpace(velocityFile))
{
    velocityFile = Path.Combine(contentRoot, "App_Data", "trend-velocity.json");
}

builder.Services.AddSingleton<ITrendVelocityStore>(sp => new FileTrendVelocityStore(
    velocityFile,
    sp.GetRequiredService<ILogger<FileTrendVelocityStore>>()));

builder.Services.AddSingleton<ITrendVelocityService, TrendVelocityService>();

// Reader reactions. Anonymous tallies only - no accounts, no cookies, no identifiers.
var reactionFile = builder.Configuration["Reactions:DataFile"];
if (string.IsNullOrWhiteSpace(reactionFile))
{
    reactionFile = Path.Combine(contentRoot, "App_Data", "reactions.json");
}

builder.Services.AddSingleton<IReactionStore>(sp => new FileReactionStore(
    reactionFile,
    sp.GetRequiredService<ILogger<FileReactionStore>>()));

builder.Services.AddSingleton<IReactionService, ReactionService>();

// The poll of the day, generated from the live snapshot so it is always about something
// that is genuinely trending right now.
var pollFile = builder.Configuration["DailyPoll:DataFile"];
if (string.IsNullOrWhiteSpace(pollFile))
{
    pollFile = Path.Combine(contentRoot, "App_Data", "daily-polls.json");
}

builder.Services.AddSingleton<IPollStore>(sp => new FilePollStore(
    pollFile,
    sp.GetRequiredService<ILogger<FilePollStore>>()));

builder.Services.AddSingleton<IDailyPollService, DailyPollService>();

// IndexNow. Off until a key is configured, and never fired for a local host.
builder.Services.Configure<IndexNowOptions>(builder.Configuration.GetSection("IndexNow"));
builder.Services.AddHttpClient("indexnow", client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddSingleton<IIndexNowService, IndexNowService>();
// Built-in AI chat assistant. By default it answers from the live snapshot, categories,
// explainers and site configuration - no external model, no API key and no database. When
// Chat:ApiKey is set, general questions go to the configured OpenAI-compatible model.
builder.Services.AddSingleton<IChatBotService, ChatBotService>();

builder.Services.AddSingleton<IVisitorCounter>(sp => new VisitorCounter(
    TimeProvider.System,
    sp.GetRequiredService<IVisitorStatsStore>(),
    sp.GetRequiredService<ILogger<VisitorCounter>>()));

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
// Monetisation-aware Content-Security-Policy
// ---------------------------------------------------------------------------
// AdSense needs its own hosts in script/img/connect/frame. Those entries are only
// added when a publisher id exists, so a site without ads keeps the strict policy.
var adsClientId = builder.Configuration["Ads:ClientId"]?.Trim();
var adsEnabled = !string.IsNullOrWhiteSpace(adsClientId);

var adHosts = adsEnabled
    ? " https://pagead2.googlesyndication.com https://*.googlesyndication.com https://adservice.google.com https://*.google.com"
    : string.Empty;

var adFrameDirective = adsEnabled
    ? "frame-src https://googleads.g.doubleclick.net https://tpc.googlesyndication.com https://*.doubleclick.net; "
    : string.Empty;

// Privacy-friendly analytics only widens the policy once a tracker is configured. The tracker
// script and the endpoint it reports to share one origin, so the same host covers both.
var analytics = new AnalyticsOptions();
builder.Configuration.GetSection("Analytics").Bind(analytics);
var analyticsHost = analytics.IsEnabled && !string.IsNullOrWhiteSpace(analytics.ScriptOrigin)
    ? " " + analytics.ScriptOrigin
    : string.Empty;

var contentSecurityPolicy =
    "default-src 'self'; " +
    "script-src 'self' 'unsafe-inline'" + adHosts + analyticsHost + " https://news.google.com; " +
    "style-src 'self' 'unsafe-inline'; " +
    "font-src 'self' data:; " +
    "img-src 'self' data: https:" + adHosts + "; " +
    "connect-src 'self'" + adHosts + analyticsHost + "; " +
    adFrameDirective +
    "frame-src 'self' https://news.google.com; " +
    "worker-src 'self'; " +
    "manifest-src 'self'; " +
    "frame-ancestors 'self'; " +
    "base-uri 'self'; " +
    "form-action 'self'";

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
    headers["Content-Security-Policy"] = contentSecurityPolicy;

    // The widget is meant to be framed by other sites, so it - and only it - opts out of
    // the framing restrictions. The response is still noindex, so an embed can never
    // compete with the canonical page it links to.
    if (context.Request.Path.StartsWithSegments("/embed", StringComparison.OrdinalIgnoreCase))
    {
        headers.Remove("X-Frame-Options");
        headers["Content-Security-Policy"] = contentSecurityPolicy.Replace(
            "frame-ancestors 'self'",
            "frame-ancestors *",
            StringComparison.Ordinal);
    }

    await next();
});

// Caching and compression. Both sit outside the static-file and MVC pipeline so HTML,
// JSON, XML, CSS and JS are all served with Brotli (or Gzip) when the client supports it.
//
// The order matters: compression is the outer wrapper, so the response cache stores the
// canonical uncompressed body and every response - cached or freshly generated - is
// compressed on the way out. The reverse order would cache a Brotli body and then serve
// it to a client that only understands Gzip.
app.UseResponseCompression();
app.UseResponseCaching();

// The JSON API is public, read-only and changes at most every few minutes, so it can be
// cached by the browser, by the server and by any CDN in front of the site. The live
// counters and the health check are the exception - they must always be fresh.
//
// The header is written before the endpoint runs, because the response caching middleware
// reads it when the response is complete.
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? string.Empty;

    if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
    {
        if (path.StartsWith("/api/stats", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/api/health", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/api/chat", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Headers.CacheControl = "no-store";
        }
        else
        {
            context.Response.Headers.CacheControl = "public, max-age=60";
        }
    }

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
app.UseRateLimiter();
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

// AI chat assistant. Accepts { "message": "..." } and returns { reply, topics, suggestions,
// isLive, generatedAt }. Site answers come from the live snapshot; general questions use the
// optional AI model only when Chat:ApiKey is configured, and the local bot otherwise.
// Limited per IP address (Chat:RateLimitPerMinute, default 10 per minute). Over the limit the
// endpoint returns 429 with a JSON message and a Retry-After: 60 header.
app.MapPost("/api/chat", async (ChatRequest? request, IChatBotService chat, CancellationToken ct) =>
{
    if (request is null)
    {
        return Results.BadRequest(new { message = "Send a JSON body with a 'message' field." });
    }

    var reply = await chat.AnswerAsync(request.Message, ct);
    return Results.Ok(reply);
})
.RequireRateLimiting("chat")
.AllowAnonymous()
.WithName("Chat");

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", application = "TRENDVERSE", utc = DateTimeOffset.UtcNow }))
    .AllowAnonymous()
    .WithName("Health");

// ---------------------------------------------------------------------------
// Velocity API - the layer that only TRENDVERSE can produce
// ---------------------------------------------------------------------------
app.MapGet("/api/movers", (ITrendVelocityService velocity, int? count) => Results.Ok(new
{
    generatedAt = velocity.LastRecordedAt,
    snapshotCount = velocity.SnapshotCount,
    rising = velocity.GetMovers(count ?? 12),
    newcomers = velocity.GetNewcomers(count ?? 12),
    crossSource = velocity.GetCrossSource(count ?? 12)
}))
    .AllowAnonymous()
    .WithName("GetMovers");

app.MapGet("/api/movers/{topicId}", (ITrendVelocityService velocity, string topicId) =>
{
    var mover = velocity.Find(topicId);
    return mover is null
        ? Results.NotFound(new { message = $"No movement history for '{topicId}'." })
        : Results.Ok(mover);
})
    .AllowAnonymous()
    .WithName("GetMoverById");

// IndexNow key verification file: the engines fetch /{key}.txt to confirm ownership.
app.MapGet("/{key}.txt", (IConfiguration configuration, string key) =>
{
    var configured = configuration["IndexNow:Key"]?.Trim();
    if (string.IsNullOrWhiteSpace(configured) || !string.Equals(configured, key, StringComparison.Ordinal))
        return Results.NotFound();

    return Results.Text(configured, "text/plain; charset=utf-8");
})
    .AllowAnonymous()
    .WithName("IndexNowKey");

app.MapGet("/api/stats", (IVisitorCounter counter) =>
{
    var stats = counter.GetStats();
    return Results.Ok(new
    {
        visitorsToday = stats.VisitorsToday,
        pageViewsToday = stats.PageViewsToday,
        visitorsOnline = stats.VisitorsOnline,
        totalVisitors = stats.TotalVisitors,
        visitorsYesterday = stats.VisitorsYesterday,
        pageViewsYesterday = stats.PageViewsYesterday,
        dailyHistory = stats.DailyHistory,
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

// RSS feed: lets feed readers, aggregators and news bots subscribe to the live list.
app.MapGet("/feed.xml", async (ISeoService seo, CancellationToken ct) =>
    Results.Text(await seo.BuildFeedXmlAsync(ct), "application/rss+xml; charset=utf-8"))
    .AllowAnonymous()
    .WithName("RssFeed");

// Google News sitemap: only the last two days of stories, which is the window Google News
// actually considers. Keeping it separate stops the main sitemap from being rebuilt for
// every perishable story.
app.MapGet("/news-sitemap.xml", async (ISeoService seo, CancellationToken ct) =>
    Results.Text(await seo.BuildNewsSitemapXmlAsync(ct), "application/xml; charset=utf-8"))
    .AllowAnonymous()
    .WithName("NewsSitemapXml");

// llms.txt: a short map of the site for AI agents. Not a Google ranking factor, but it is
// now audited by Lighthouse and used by non-Google agents to find the canonical pages.
app.MapGet("/llms.txt", (ISeoService seo) =>
    Results.Text(seo.BuildLlmsTxt(), "text/plain; charset=utf-8"))
    .AllowAnonymous()
    .WithName("LlmsTxt");

// The trend dataset as CSV, so the numbers can be downloaded and cited.
app.MapGet("/data/trends.csv", async (ISeoService seo, CancellationToken ct) =>
{
    var csv = await seo.BuildDatasetCsvAsync(ct);
    return Results.Text(csv, "text/csv; charset=utf-8");
})
    .AllowAnonymous()
    .WithName("TrendDatasetCsv");

// ads.txt authorises Google to sell inventory for this site. It is only served once a
// publisher id is configured - an empty or wrong ads.txt can block ad serving entirely.
app.MapGet("/ads.txt", (IConfiguration configuration) =>
{
    var clientId = configuration["Ads:ClientId"]?.Trim();

    if (string.IsNullOrWhiteSpace(clientId))
        return Results.NotFound();

    var publisherId = clientId.StartsWith("ca-", StringComparison.OrdinalIgnoreCase)
        ? clientId[3..]
        : clientId;

    return Results.Text($"google.com, {publisherId}, DIRECT, f08c47fec0942fa0\n", "text/plain; charset=utf-8");
})
    .AllowAnonymous()
    .WithName("AdsTxt");

app.Run();
