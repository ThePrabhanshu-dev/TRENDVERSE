using System.Text.Json;

namespace Trendverse.Web.Services.Core;

/// <summary>One supporter who opted in to appear on the wall.</summary>
/// <param name="Name">The display name the supporter chose.</param>
/// <param name="Message">An optional short message, capped at 140 characters.</param>
/// <param name="CreatedAtUtc">When the supporter opted in.</param>
public sealed record SupporterEntry(string Name, string Message, DateTimeOffset CreatedAtUtc);

/// <summary>Stores the supporters wall between application runs.</summary>
public interface ISupportersStore
{
    /// <summary>Reads every opted-in supporter.</summary>
    IReadOnlyList<SupporterEntry> Load();

    /// <summary>Writes the wall. Returns <c>false</c> when it could not be saved.</summary>
    bool Save(IReadOnlyList<SupporterEntry> entries);
}

/// <summary>
/// Keeps the supporters wall in a small JSON file. Only the name a supporter typed and
/// an optional short message are stored - never an address, an amount or a payment id.
/// </summary>
public sealed class FileSupportersStore : ISupportersStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<FileSupportersStore> _logger;

    public FileSupportersStore(string path, ILogger<FileSupportersStore> logger)
    {
        Path = path;
        _logger = logger;
    }

    /// <summary>Absolute path of the supporters file.</summary>
    public string Path { get; }

    public IReadOnlyList<SupporterEntry> Load()
    {
        try
        {
            if (!File.Exists(Path))
                return Array.Empty<SupporterEntry>();

            using var stream = File.OpenRead(Path);
            return JsonSerializer.Deserialize<List<SupporterEntry>>(stream, JsonOptions)
                   ?? new List<SupporterEntry>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Supporters could not be restored from {Path}.", Path);
            return Array.Empty<SupporterEntry>();
        }
    }

    public bool Save(IReadOnlyList<SupporterEntry> entries)
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var temporary = Path + ".tmp";
            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, entries, JsonOptions);
            }

            File.Move(temporary, Path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Supporters could not be saved to {Path}.", Path);
            return false;
        }
    }
}
