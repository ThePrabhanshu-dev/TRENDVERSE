using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace Trendverse.Web.Services.Core;

/// <summary>Outcome of a subscribe or unsubscribe request.</summary>
/// <param name="Succeeded">Whether the request was handled.</param>
/// <param name="Message">The message shown to the visitor.</param>
/// <param name="AlreadySubscribed">Whether the address was already on the list.</param>
public sealed record NewsletterResult(bool Succeeded, string Message, bool AlreadySubscribed = false);

/// <summary>Captures newsletter signups and forwards them to the configured provider.</summary>
public interface INewsletterService
{
    /// <summary>Adds an address to the list, or reports that it was already there.</summary>
    Task<NewsletterResult> SubscribeAsync(string? email, string? source = null, CancellationToken ct = default);

    /// <summary>Marks an address as unsubscribed.</summary>
    Task<NewsletterResult> UnsubscribeAsync(string? email, CancellationToken ct = default);

    /// <summary>Whether the newsletter accepts signups at all.</summary>
    bool IsEnabled { get; }

    /// <summary>Number of addresses that are currently subscribed.</summary>
    int SubscriberCount { get; }

    /// <summary>Whether an address is currently subscribed.</summary>
    bool IsSubscribed(string? email);
}

/// <summary>
/// The real newsletter signup. Addresses are stored locally so the list is never lost,
/// and - when a provider is configured - forwarded to Buttondown or Brevo so the
/// weekly email can actually be sent from there.
/// </summary>
public sealed class NewsletterService : INewsletterService
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly INewsletterStore _store;
    private readonly NewsletterOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<NewsletterService> _logger;

    public NewsletterService(
        INewsletterStore store,
        IOptions<NewsletterOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<NewsletterService> logger)
    {
        _store = store;
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <summary>Whether the newsletter accepts signups at all.</summary>
    public bool IsEnabled => _options.Enabled;

    public int SubscriberCount
    {
        get
        {
            var subscribers = _store.Load();
            return subscribers.Count(s => s.IsActive);
        }
    }

    public bool IsSubscribed(string? email)
    {
        var normalised = Normalise(email);
        if (normalised is null)
            return false;

        return _store.Load().Any(s => s.IsActive && string.Equals(s.Email, normalised, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<NewsletterResult> SubscribeAsync(string? email, string? source = null, CancellationToken ct = default)
    {
        if (!_options.Enabled)
            return new NewsletterResult(false, "The newsletter is not accepting signups at the moment.");

        var normalised = Normalise(email);
        if (normalised is null)
            return new NewsletterResult(false, "Please enter a valid e-mail address.");

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var subscribers = _store.Load().ToList();

            var existing = subscribers.FirstOrDefault(s =>
                string.Equals(s.Email, normalised, StringComparison.OrdinalIgnoreCase));

            if (existing is not null && existing.IsActive)
            {
                return new NewsletterResult(true, "You are already on the list - thank you.", AlreadySubscribed: true);
            }

            if (existing is not null)
            {
                // Re-subscribing after an opt-out reactivates the same row.
                var index = subscribers.IndexOf(existing);
                subscribers[index] = existing with { UnsubscribedAtUtc = null, SubscribedAtUtc = DateTimeOffset.UtcNow };
            }
            else
            {
                subscribers.Add(new NewsletterSubscriber(
                    normalised,
                    DateTimeOffset.UtcNow,
                    string.IsNullOrWhiteSpace(source) ? "unknown" : source.Trim().ToLowerInvariant(),
                    null));
            }

            _store.Save(subscribers);

            await ForwardAsync(normalised, ct).ConfigureAwait(false);

            return new NewsletterResult(true, "You are subscribed. The next briefing will land in your inbox.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Newsletter signup failed for {Email}.", normalised);
            return new NewsletterResult(false, "Something went wrong while saving your address. Please try again.");
        }
        finally
        {
            Gate.Release();
        }
    }

    public async Task<NewsletterResult> UnsubscribeAsync(string? email, CancellationToken ct = default)
    {
        var normalised = Normalise(email);
        if (normalised is null)
            return new NewsletterResult(false, "Please enter a valid e-mail address.");

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var subscribers = _store.Load().ToList();

            var index = subscribers.FindIndex(s =>
                string.Equals(s.Email, normalised, StringComparison.OrdinalIgnoreCase) && s.IsActive);

            if (index < 0)
                return new NewsletterResult(false, "That address is not on the list.");

            subscribers[index] = subscribers[index] with { UnsubscribedAtUtc = DateTimeOffset.UtcNow };
            _store.Save(subscribers);

            return new NewsletterResult(true, "You are unsubscribed. Sorry to see you go.");
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>
    /// Sends the captured address to the configured provider. Any provider failure is
    /// logged but never fails the signup - the address is already stored locally.
    /// </summary>
    private async Task ForwardAsync(string email, CancellationToken ct)
    {
        var provider = _options.ProviderName;

        if (provider is "none" || string.IsNullOrWhiteSpace(_options.ApiKey))
            return;

        try
        {
            var client = _httpClientFactory.CreateClient("newsletter");

            if (provider == "buttondown")
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Token", _options.ApiKey);

                var payload = new Dictionary<string, object?>
                {
                    ["email_address"] = email,
                    ["type"] = "regular",
                    ["tags"] = new[] { _options.SenderName }
                };

                var response = await client.PostAsJsonAsync("https://api.buttondown.email/v1/subscribers", payload, ct)
                    .ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Buttondown rejected the signup for {Email} with status {Status}.",
                        email,
                        (int)response.StatusCode);
                }
            }
            else if (provider == "brevo")
            {
                client.DefaultRequestHeaders.Add("api-key", _options.ApiKey);

                var payload = new Dictionary<string, object?>
                {
                    ["email"] = email,
                    ["listIds"] = string.IsNullOrWhiteSpace(_options.ListId)
                        ? Array.Empty<long>()
                        : new[] { long.Parse(_options.ListId) }
                };

                var response = await client.PostAsJsonAsync("https://api.brevo.com/v3/contacts", payload, ct)
                    .ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Brevo rejected the signup for {Email} with status {Status}.",
                        email,
                        (int)response.StatusCode);
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Newsletter provider forwarding failed for {Email}; the address is stored locally.", email);
        }
    }

    /// <summary>
    /// Normalises an address and rejects the shapes that could never be delivered to.
    /// </summary>
    internal static string? Normalise(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var trimmed = email.Trim();

        if (trimmed.Length > 254 || trimmed.Contains(' '))
            return null;

        var at = trimmed.IndexOf('@');
        if (at <= 0 || at != trimmed.LastIndexOf('@') || at == trimmed.Length - 1)
            return null;

        var domain = trimmed[(at + 1)..];
        if (!domain.Contains('.') || domain.StartsWith('.') || domain.EndsWith('.'))
            return null;

        return trimmed.ToLowerInvariant();
    }
}
