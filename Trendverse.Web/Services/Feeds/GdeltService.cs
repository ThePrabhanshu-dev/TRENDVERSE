using System.Net.Http.Json;
using System.Text.Json;

namespace Trendverse.Web.Services.Feeds;

/// <summary>A GDELT DOC 2.0 article record.</summary>
public sealed record GdeltArticle(
    string Title,
    string Url,
    string Domain,
    DateTimeOffset PublishedAt,
    string Language,
    string? ImageUrl);

public interface IGdeltService
{
    Task<IReadOnlyList<GdeltArticle>> SearchAsync(string query, int maxRecords = 20, CancellationToken ct = default);
}

/// <summary>
/// Optional secondary live source built on the free GDELT DOC 2.0 API.
/// The public endpoint is aggressively rate-limited, so failures are expected and are
/// handled by the aggregator (<see cref="TrendingService"/>), which records the source
/// as unavailable and continues with the remaining live sources.
/// </summary>
public sealed class GdeltService : IGdeltService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GdeltService> _logger;

    public GdeltService(IHttpClientFactory httpClientFactory, ILogger<GdeltService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<GdeltArticle>> SearchAsync(string query, int maxRecords = 20, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Array.Empty<GdeltArticle>();

        var client = _httpClientFactory.CreateClient("gdelt");
        var url = $"https://api.gdeltproject.org/api/v2/doc/doc?query={Uri.EscapeDataString(query)}" +
                  $"&mode=artlist&format=json&maxrecords={Math.Clamp(maxRecords, 1, 50)}&sort=datedesc";

        try
        {
            var payload = await client.GetFromJsonAsync<JsonElement>(url, ct).ConfigureAwait(false);
            if (payload.ValueKind != JsonValueKind.Object ||
                !payload.TryGetProperty("articles", out var articles) ||
                articles.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<GdeltArticle>();
            }

            var results = new List<GdeltArticle>();
            foreach (var article in articles.EnumerateArray())
            {
                var title = article.TryGetProperty("title", out var t) ? t.GetString() : null;
                var url2 = article.TryGetProperty("url", out var u) ? u.GetString() : null;
                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(url2))
                    continue;

                var domain = article.TryGetProperty("domain", out var d) ? d.GetString() ?? "GDELT" : "GDELT";
                var language = article.TryGetProperty("language", out var l) ? l.GetString() ?? "English" : "English";
                var image = article.TryGetProperty("socialimage", out var si) ? si.GetString() : null;
                var seen = article.TryGetProperty("seendate", out var sd) ? sd.GetString() : null;

                // GDELT reports "seendate" as 20261128T093000Z.
                var published = DateTimeOffset.TryParseExact(
                    seen, "yyyyMMdd'T'HHmmss'Z'", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                    out var exact)
                    ? exact
                    : DateTimeOffset.TryParse(
                        seen, System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                        out var parsed)
                        ? parsed
                        : DateTimeOffset.UtcNow;

                results.Add(new GdeltArticle(title.Trim(), url2.Trim(), domain, published, language, image));
            }

            return results;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "GDELT query failed; the aggregator will report the source as unavailable.");
            throw;
        }
    }
}
