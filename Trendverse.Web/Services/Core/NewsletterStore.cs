using System.Text.Json;

namespace Trendverse.Web.Services.Core;

/// <summary>One captured newsletter subscriber.</summary>
/// <param name="Email">The captured address, stored lower-cased.</param>
/// <param name="SubscribedAtUtc">When the address was captured.</param>
/// <param name="Source">Which page the signup came from.</param>
/// <param name="UnsubscribedAtUtc">When the address opted out, or <c>null</c> while it is active.</param>
public sealed record NewsletterSubscriber(
    string Email,
    DateTimeOffset SubscribedAtUtc,
    string Source,
    DateTimeOffset? UnsubscribedAtUtc)
{
    /// <summary>Whether the address is currently subscribed.</summary>
    public bool IsActive => UnsubscribedAtUtc is null;
}

/// <summary>Stores the captured newsletter addresses between application runs.</summary>
public interface INewsletterStore
{
    /// <summary>Reads every known subscriber, active or not.</summary>
    IReadOnlyList<NewsletterSubscriber> Load();

    /// <summary>Writes the subscriber list. Returns <c>false</c> when it could not be saved.</summary>
    bool Save(IReadOnlyList<NewsletterSubscriber> subscribers);
}

/// <summary>
/// Keeps the subscriber list in a small JSON file. The site has no database, so this is
/// what makes the newsletter real: an address that survives a restart is an address that
/// can actually be mailed.
/// </summary>
public sealed class FileNewsletterStore : INewsletterStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<FileNewsletterStore> _logger;

    public FileNewsletterStore(string path, ILogger<FileNewsletterStore> logger)
    {
        Path = path;
        _logger = logger;
    }

    /// <summary>Absolute path of the subscriber file.</summary>
    public string Path { get; }

    public IReadOnlyList<NewsletterSubscriber> Load()
    {
        try
        {
            if (!File.Exists(Path))
                return Array.Empty<NewsletterSubscriber>();

            using var stream = File.OpenRead(Path);
            return JsonSerializer.Deserialize<List<NewsletterSubscriber>>(stream, JsonOptions)
                   ?? new List<NewsletterSubscriber>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Newsletter subscribers could not be restored from {Path}.", Path);
            return Array.Empty<NewsletterSubscriber>();
        }
    }

    public bool Save(IReadOnlyList<NewsletterSubscriber> subscribers)
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var temporary = Path + ".tmp";
            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, subscribers, JsonOptions);
            }

            File.Move(temporary, Path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Newsletter subscribers could not be saved to {Path}.", Path);
            return false;
        }
    }
}
