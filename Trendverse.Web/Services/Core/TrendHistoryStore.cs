using System.Text.Json;
using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// One topic recorded on one UTC day.
/// <para>
/// This is TRENDVERSE's own record of what it observed, not a figure published by
/// somebody else. It is the raw material for the weekly roundup, which is the only
/// place on the site where the numbers are the site's own.
/// </para>
/// </summary>
/// <param name="Day">UTC day, formatted as <c>yyyy-MM-dd</c>.</param>
/// <param name="Slug">Stable identifier of the topic (the internal topic id).</param>
/// <param name="Title">Headline as published on that day.</param>
/// <param name="CategorySlug">Category the headline was classified into.</param>
/// <param name="Category">Display name of that category.</param>
/// <param name="Source">Publisher or feed the topic came from.</param>
/// <param name="BestRank">Best position published by the source that day, when there was one.</param>
/// <param name="Traffic">Search-volume bucket published by the source, when there was one.</param>
/// <param name="SnapshotCount">How many snapshots that day contained this topic.</param>
public sealed record TrendHistoryEntry(
    string Day,
    string Slug,
    string Title,
    string CategorySlug,
    string Category,
    string Source,
    int? BestRank,
    string? Traffic,
    int SnapshotCount);

/// <summary>The persisted trend history: every topic recorded per day.</summary>
public sealed record TrendHistoryState
{
    /// <summary>All recorded day/topic pairs, oldest first.</summary>
    public TrendHistoryEntry[] Entries { get; init; } = Array.Empty<TrendHistoryEntry>();
}

/// <summary>Stores the daily trend history between application runs.</summary>
public interface ITrendHistoryStore
{
    /// <summary>Reads the saved history, or an empty state when nothing usable exists.</summary>
    TrendHistoryState Load();

    /// <summary>Writes the history. Returns <c>false</c> when it could not be saved.</summary>
    bool Save(TrendHistoryState state);
}

/// <summary>
/// Keeps the daily trend history in a small JSON file. The site has no database, so
/// this is what lets the weekly roundup show a real, week-long picture instead of a
/// single moment that has already expired.
/// </summary>
public sealed class FileTrendHistoryStore : ITrendHistoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<FileTrendHistoryStore> _logger;

    public FileTrendHistoryStore(string path, ILogger<FileTrendHistoryStore> logger)
    {
        Path = path;
        _logger = logger;
    }

    /// <summary>Absolute path of the history file.</summary>
    public string Path { get; }

    public TrendHistoryState Load()
    {
        try
        {
            if (!File.Exists(Path))
                return new TrendHistoryState();

            using var stream = File.OpenRead(Path);
            return JsonSerializer.Deserialize<TrendHistoryState>(stream, JsonOptions) ?? new TrendHistoryState();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Trend history could not be restored from {Path}.", Path);
            return new TrendHistoryState();
        }
    }

    public bool Save(TrendHistoryState state)
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            // Write to a temporary file first so a crash can never leave a half-written file.
            var temporary = Path + ".tmp";

            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, state, JsonOptions);
            }

            File.Move(temporary, Path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Trend history could not be saved to {Path}.", Path);
            return false;
        }
    }
}
