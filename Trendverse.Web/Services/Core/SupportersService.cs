namespace Trendverse.Web.Services.Core;

/// <summary>Result of a supporter-wall opt-in.</summary>
/// <param name="Succeeded">Whether the entry was accepted.</param>
/// <param name="Message">The message shown to the visitor.</param>
public sealed record SupporterResult(bool Succeeded, string Message);

/// <summary>Manages the supporters wall.</summary>
public interface ISupportersService
{
    /// <summary>Every opted-in supporter, newest first.</summary>
    IReadOnlyList<SupporterEntry> GetWall();

    /// <summary>Adds a name to the wall after the supporter explicitly opted in.</summary>
    Task<SupporterResult> AddAsync(string? name, string? message, CancellationToken ct = default);
}

/// <summary>
/// The supporters wall. A supporter types their own name, ticks the opt-in box, and the
/// name is shown publicly - nothing else. No e-mail address, no amount and no payment
/// reference is ever stored, because a public wall does not need them.
/// </summary>
public sealed class SupportersService : ISupportersService
{
    /// <summary>Longest message a supporter can leave.</summary>
    public const int MaxMessageLength = 140;

    /// <summary>Longest name a supporter can leave.</summary>
    public const int MaxNameLength = 40;

    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly ISupportersStore _store;
    private readonly ILogger<SupportersService> _logger;

    public SupportersService(ISupportersStore store, ILogger<SupportersService> logger)
    {
        _store = store;
        _logger = logger;
    }

    public IReadOnlyList<SupporterEntry> GetWall() =>
        _store.Load()
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToList();

    public async Task<SupporterResult> AddAsync(string? name, string? message, CancellationToken ct = default)
    {
        var cleanedName = Clean(name, MaxNameLength);
        if (cleanedName is null)
            return new SupporterResult(false, "Please enter the name you want shown.");

        var cleanedMessage = Clean(message, MaxMessageLength);

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var entries = _store.Load().ToList();

            // The same name may only appear once, so the wall stays a list of people
            // rather than a list of entries.
            if (entries.Any(e => string.Equals(e.Name, cleanedName, StringComparison.OrdinalIgnoreCase)))
            {
                return new SupporterResult(false, "That name is already on the wall.");
            }

            entries.Add(new SupporterEntry(cleanedName, cleanedMessage ?? string.Empty, DateTimeOffset.UtcNow));
            _store.Save(entries);

            return new SupporterResult(true, "Thank you - your name is on the wall.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Could not add a supporter to the wall.");
            return new SupporterResult(false, "Something went wrong. Please try again.");
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>
    /// Trims a user-supplied string, removes control characters and caps the length.
    /// </summary>
    internal static string? Clean(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var cleaned = new string(value.Trim()
            .Where(c => !char.IsControl(c))
            .ToArray());

        cleaned = cleaned.Trim();

        if (cleaned.Length == 0)
            return null;

        return cleaned.Length > maxLength ? cleaned[..maxLength] : cleaned;
    }
}
