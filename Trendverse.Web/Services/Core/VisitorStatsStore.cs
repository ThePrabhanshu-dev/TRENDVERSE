using System.Text.Json;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// The numbers of one finished day, kept so that "yesterday" stays answerable after
/// the daily counters have rolled over.
/// </summary>
/// <param name="Day">UTC day, formatted as <c>yyyy-MM-dd</c>.</param>
/// <param name="PageViews">Pages rendered on that day.</param>
/// <param name="UniqueVisitors">Unique visitors seen on that day.</param>
public sealed record DailyHistoryEntry(string Day, long PageViews, int UniqueVisitors);

/// <summary>
/// The persisted visitor snapshot: the UTC day the daily counters belong to, today's page
/// views, and the anonymous visitor ids (truncated hashes) seen today and overall.
/// </summary>
/// <param name="Day">UTC day of the daily counters, formatted as <c>yyyy-MM-dd</c>.</param>
/// <param name="PageViewsToday">Pages rendered on <paramref name="Day"/>.</param>
/// <param name="TodayVisitorIds">Anonymous visitor ids seen on <paramref name="Day"/>.</param>
/// <param name="AllVisitorIds">Anonymous visitor ids seen since records began.</param>
public sealed record VisitorStatsState(
    string Day,
    long PageViewsToday,
    string[] TodayVisitorIds,
    string[] AllVisitorIds)
{
    /// <summary>
    /// The finished days that are still remembered. Missing in older snapshot files, so it
    /// defaults to an empty history.
    /// </summary>
    public DailyHistoryEntry[] DailyHistory { get; init; } = Array.Empty<DailyHistoryEntry>();
}

/// <summary>Stores the visitor snapshot between application runs.</summary>
public interface IVisitorStatsStore
{
    /// <summary>Reads the last saved snapshot, or <c>null</c> when nothing usable exists.</summary>
    VisitorStatsState? Load();

    /// <summary>Writes a snapshot. Returns <c>false</c> when it could not be saved.</summary>
    bool Save(VisitorStatsState state);
}

/// <summary>
/// Keeps the visitor snapshot in a small JSON file. The site has no database, so this is
/// what makes "visitors today" and the lifetime total survive a restart. Only the opaque,
/// non-reversible visitor ids are written - never an address or user agent.
/// </summary>
public sealed class FileVisitorStatsStore : IVisitorStatsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<FileVisitorStatsStore> _logger;

    public FileVisitorStatsStore(string path, ILogger<FileVisitorStatsStore> logger)
    {
        Path = path;
        _logger = logger;
    }

    /// <summary>Absolute path of the snapshot file.</summary>
    public string Path { get; }

    public VisitorStatsState? Load()
    {
        try
        {
            if (!File.Exists(Path))
                return null;

            using var stream = File.OpenRead(Path);
            return JsonSerializer.Deserialize<VisitorStatsState>(stream, JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Visitor statistics could not be restored from {Path}; counting starts from zero.", Path);
            return null;
        }
    }

    public bool Save(VisitorStatsState state)
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            // Write to a temporary file first so a crash can never leave a half-written snapshot.
            var temporary = Path + ".tmp";

            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, state, JsonOptions);
            }

            File.Move(temporary, Path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Visitor statistics could not be saved to {Path}.", Path);
            return false;
        }
    }
}
