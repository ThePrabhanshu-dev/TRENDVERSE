using Microsoft.Extensions.Options;

namespace Trendverse.Web.Services.Seo;

/// <summary>Configuration for IndexNow, the open protocol search engines support for
/// telling them a URL changed instead of waiting for the next crawl.</summary>
public sealed class IndexNowOptions
{
    /// <summary>
    /// The IndexNow key. It must match the name of the file served at
    /// <c>/{key}.txt</c>, which is how the engines verify the claim. Empty disables the
    /// whole feature.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Where the ping is sent. Bing's endpoint relays to every participating engine.</summary>
    public string Endpoint { get; set; } = "https://api.indexnow.org/indexnow";

    public bool IsEnabled => !string.IsNullOrWhiteSpace(Key);
}

/// <summary>Notifies search engines that URLs changed, through the IndexNow protocol.</summary>
public interface IIndexNowService
{
    /// <summary>True when a key is configured and pings are allowed.</summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Pings the configured endpoint with the given URLs. Returns the number of URLs that
    /// were actually submitted; a disabled or local deployment returns 0 without a request.
    /// </summary>
    Task<int> NotifyAsync(IEnumerable<string> absoluteUrls, CancellationToken ct = default);
}

/// <summary>
/// Sends IndexNow pings. Three rules keep this from ever becoming noise: it only fires
/// when a key is configured, it never fires for a localhost/loopback site (a ping from a
/// developer machine is worthless and would burn the key's reputation), and it sends at
/// most one batch per refresh cycle.
/// </summary>
public sealed class IndexNowService : IIndexNowService
{
    /// <summary>IndexNow accepts at most 10,000 URLs per request; a sensible cap keeps payloads small.</summary>
    public const int MaxUrlsPerPing = 50;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IOptions<IndexNowOptions> _options;
    private readonly ILogger<IndexNowService> _logger;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTimeOffset _lastPingAt = DateTimeOffset.MinValue;
    private static readonly TimeSpan MinInterval = TimeSpan.FromMinutes(10);

    public IndexNowService(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<IndexNowOptions> options,
        ILogger<IndexNowService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
        _options = options;
        _logger = logger;
    }

    public bool IsEnabled => _options.Value.IsEnabled;

    public async Task<int> NotifyAsync(IEnumerable<string> absoluteUrls, CancellationToken ct = default)
    {
        var options = _options.Value;
        if (!options.IsEnabled)
            return 0;

        var host = _httpContextAccessor.HttpContext?.Request.Host.Host;
        if (string.IsNullOrWhiteSpace(host) || IsLocal(host))
            return 0;

        var urls = absoluteUrls
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxUrlsPerPing)
            .ToList();

        if (urls.Count == 0)
            return 0;

        if (!await _gate.WaitAsync(0, ct).ConfigureAwait(false))
            return 0;

        try
        {
            if (DateTimeOffset.UtcNow - _lastPingAt < MinInterval)
                return 0;

            var client = _httpClientFactory.CreateClient("indexnow");
            var payload = new
            {
                host,
                key = options.Key.Trim(),
                keyLocation = $"https://{host}/{options.Key.Trim()}.txt",
                urlList = urls
            };

            using var response = await client
                .PostAsJsonAsync(options.Endpoint, payload, ct)
                .ConfigureAwait(false);

            _lastPingAt = DateTimeOffset.UtcNow;

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("IndexNow ping returned {StatusCode}.", (int)response.StatusCode);
                return 0;
            }

            _logger.LogInformation("IndexNow ping accepted for {UrlCount} URLs.", urls.Count);
            return urls.Count;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "IndexNow ping failed.");
            return 0;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>True for hosts that are not reachable from the public internet.</summary>
    internal static bool IsLocal(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
        host.StartsWith("127.", StringComparison.Ordinal) ||
        host.Equals("::1", StringComparison.Ordinal) ||
        host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith(".test", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("trendverse.local", StringComparison.OrdinalIgnoreCase);
}
