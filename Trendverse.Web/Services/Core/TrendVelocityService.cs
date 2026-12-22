using System.Text.Json;
using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// One observation of a topic in one snapshot. The pair of "what the source said" and
/// "when TRENDVERSE saw it" is the raw material for everything that is original to this
/// site: how fast a topic is climbing, how many publishers carry it and how long it has
/// been alive.
/// </summary>
/// <param name="At">When the snapshot that contained this observation was built.</param>
/// <param name="Rank">Position published by the source, when it publishes one.</param>
/// <param name="Traffic">Search-volume bucket published by the source, when it publishes one.</param>
/// <param name="SourceCount">How many publishers carried the same story in that snapshot.</param>
/// <param name="Source">Publisher that produced the observation.</param>
public sealed record TrendObservation(
    DateTimeOffset At,
    int? Rank,
    string? Traffic,
    int SourceCount,
    string Source);

/// <summary>
/// The rolling observation history of one story (a normalised headline), which is what
/// makes velocity, "first seen" and cross-source counts answerable.
/// </summary>
public sealed class TrendTrack
{
    /// <summary>Stable key of the story (normalised headline).</summary>
    public required string Key { get; init; }

    /// <summary>Internal id of the topic, used to link straight to its page.</summary>
    public required string TopicId { get; set; }

    /// <summary>Latest headline seen for this story.</summary>
    public required string Title { get; set; }

    /// <summary>Category slug of the story.</summary>
    public required string CategorySlug { get; set; }

    /// <summary>Category display name.</summary>
    public required string Category { get; set; }

    /// <summary>When TRENDVERSE first saw the story.</summary>
    public required DateTimeOffset FirstSeen { get; init; }

    /// <summary>When TRENDVERSE last saw the story.</summary>
    public required DateTimeOffset LastSeen { get; set; }

    /// <summary>Best (lowest) position any source published for this story.</summary>
    public int? BestRank { get; set; }

    /// <summary>Latest search-volume bucket published by a source.</summary>
    public string? Traffic { get; set; }

    /// <summary>Most publishers seen carrying this story at once.</summary>
    public int MaxSourceCount { get; set; } = 1;

    /// <summary>Publishers that carried this story, most recent first.</summary>
    public List<string> Sources { get; set; } = new();

    /// <summary>Observation history, oldest first.</summary>
    public List<TrendObservation> Observations { get; set; } = new();
}

/// <summary>Everything the velocity tracker keeps between application runs.</summary>
public sealed class TrendVelocityState
{
    public TrendTrack[] Tracks { get; init; } = Array.Empty<TrendTrack>();
}

/// <summary>Stores the velocity history between application runs.</summary>
public interface ITrendVelocityStore
{
    /// <summary>Reads the saved history, or an empty state when nothing usable exists.</summary>
    TrendVelocityState Load();

    /// <summary>Writes the history. Returns <c>false</c> when it could not be saved.</summary>
    bool Save(TrendVelocityState state);
}

/// <summary>
/// Keeps the velocity history in a small JSON file, in the same spirit as the other
/// stores on this site: no database, no personal data, just the site's own observations.
/// </summary>
public sealed class FileTrendVelocityStore : ITrendVelocityStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<FileTrendVelocityStore> _logger;

    public FileTrendVelocityStore(string path, ILogger<FileTrendVelocityStore> logger)
    {
        Path = path;
        _logger = logger;
    }

    /// <summary>Absolute path of the history file.</summary>
    public string Path { get; }

    public TrendVelocityState Load()
    {
        try
        {
            if (!File.Exists(Path))
                return new TrendVelocityState();

            using var stream = File.OpenRead(Path);
            return JsonSerializer.Deserialize<TrendVelocityState>(stream, JsonOptions) ?? new TrendVelocityState();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Trend velocity history could not be restored from {Path}.", Path);
            return new TrendVelocityState();
        }
    }

    public bool Save(TrendVelocityState state)
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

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
            _logger.LogWarning(ex, "Trend velocity history could not be saved to {Path}.", Path);
            return false;
        }
    }
}

/// <summary>
/// One story as the velocity engine sees it right now: what it is, how many publishers
/// carry it and how its source-published position has moved since TRENDVERSE first saw it.
/// </summary>
public sealed class TrendMover
{
    public required string TopicId { get; init; }
    public required string Title { get; init; }
    public required string Category { get; init; }
    public required string CategorySlug { get; init; }
    public string? Traffic { get; init; }
    public int? Rank { get; init; }
    public int? PreviousRank { get; init; }

    /// <summary>Positive when the story climbed, negative when it slipped. Null when no source ranks it.</summary>
    public int? RankDelta { get; init; }

    public int SourceCount { get; init; }
    public required DateTimeOffset FirstSeen { get; init; }
    public required DateTimeOffset LastSeen { get; init; }
    public required IReadOnlyList<TrendObservation> Observations { get; init; }

    /// <summary>Minutes the story has been alive on TRENDVERSE.</summary>
    public double AgeMinutes => Math.Max(0, (LastSeen - FirstSeen).TotalMinutes);

    /// <summary>How many snapshots TRENDVERSE saw the story in.</summary>
    public int ObservationCount => Observations.Count;

    /// <summary>True when the story is climbing or newly seen.</summary>
    public bool IsRising => RankDelta is > 0 || (RankDelta is null && AgeMinutes <= 180);
}

/// <summary>Tracks how every story moves between snapshots. This is the layer that is
/// original to TRENDVERSE: the sources publish a moment, the site publishes the movement.</summary>
public interface ITrendVelocityService
{
    /// <summary>Folds a freshly built snapshot into the history. Live snapshots only.</summary>
    Task RecordAsync(TrendingSnapshot snapshot, CancellationToken ct = default);

    /// <summary>The stories that are climbing fastest, strongest first.</summary>
    IReadOnlyList<TrendMover> GetMovers(int count = 12);

    /// <summary>The most recently discovered stories.</summary>
    IReadOnlyList<TrendMover> GetNewcomers(int count = 12);

    /// <summary>The stories carried by the most publishers at once.</summary>
    IReadOnlyList<TrendMover> GetCrossSource(int count = 12);

    /// <summary>Everything currently tracked, most recently seen first.</summary>
    IReadOnlyList<TrendMover> GetAll(int count = 200);

    /// <summary>The movement record of one topic id, or <c>null</c> when it is not tracked.</summary>
    TrendMover? Find(string? topicId);

    /// <summary>Number of snapshots the tracker has recorded.</summary>
    int SnapshotCount { get; }

    /// <summary>When the tracker last recorded a snapshot.</summary>
    DateTimeOffset? LastRecordedAt { get; }
}

/// <summary>
/// Records every snapshot into a rolling per-story history and derives the signals that
/// no single source publishes: velocity, first-seen time and cross-source corroboration.
/// </summary>
public sealed class TrendVelocityService : ITrendVelocityService
{
    /// <summary>How long a story is remembered after it was last seen.</summary>
    public const int RetainedHours = 72;

    /// <summary>Observations kept per story (one every ~4 minutes is ~24 hours).</summary>
    public const int MaxObservationsPerTrack = 64;

    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly ITrendVelocityStore _store;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TrendVelocityService> _logger;

    private readonly object _readLock = new();
    private IReadOnlyList<TrendMover> _movers = Array.Empty<TrendMover>();
    private DateTimeOffset? _lastRecordedAt;
    private int _snapshotCount;
    private bool _initialised;

    public TrendVelocityService(
        ITrendVelocityStore store,
        TimeProvider timeProvider,
        ILogger<TrendVelocityService> logger)
    {
        _store = store;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public int SnapshotCount
    {
        get { lock (_readLock) return _snapshotCount; }
    }

    public DateTimeOffset? LastRecordedAt
    {
        get { lock (_readLock) return _lastRecordedAt; }
    }

    public async Task RecordAsync(TrendingSnapshot snapshot, CancellationToken ct = default)
    {
        if (!snapshot.IsLive || snapshot.Topics.Count == 0)
        {
            // The bundled sample dataset is never tracked: the numbers on this layer must
            // describe what the live sources actually returned.
            return;
        }

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var state = _store.Load();
            var now = _timeProvider.GetUtcNow();

            var tracks = state.Tracks.ToDictionary(t => t.Key, StringComparer.Ordinal);

            // The same story can arrive from several feeds. Grouping by normalised headline
            // is what turns "12 publishers reported this" into a real, checkable number.
            var groups = snapshot.Topics
                .Where(t => !string.IsNullOrWhiteSpace(t.Title))
                .GroupBy(t => TrendingService.Normalize(t.Title), StringComparer.Ordinal);

            foreach (var group in groups)
            {
                var key = group.Key;
                if (string.IsNullOrWhiteSpace(key))
                    continue;

                var newest = group.OrderByDescending(t => t.PublishedAt).First();
                var sources = group.Select(t => t.Source)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var observation = new TrendObservation(
                    snapshot.GeneratedAt,
                    newest.Rank,
                    newest.Traffic,
                    Math.Max(1, sources.Count),
                    newest.Source);

                if (!tracks.TryGetValue(key, out var track))
                {
                    track = new TrendTrack
                    {
                        Key = key,
                        TopicId = newest.Id,
                        Title = newest.Title,
                        CategorySlug = newest.CategorySlug,
                        Category = newest.Category,
                        FirstSeen = snapshot.GeneratedAt,
                        LastSeen = snapshot.GeneratedAt
                    };
                    tracks[key] = track;
                }

                track.Title = newest.Title;
                track.CategorySlug = newest.CategorySlug;
                track.Category = newest.Category;
                track.LastSeen = snapshot.GeneratedAt;
                track.TopicId = newest.Id;
                track.BestRank = Min(track.BestRank, newest.Rank);
                track.Traffic = MaxTraffic(track.Traffic, newest.Traffic);
                track.MaxSourceCount = Math.Max(track.MaxSourceCount, observation.SourceCount);

                foreach (var source in sources)
                {
                    track.Sources.RemoveAll(s => string.Equals(s, source, StringComparison.OrdinalIgnoreCase));
                    track.Sources.Insert(0, source);
                }

                track.Sources = track.Sources.Take(12).ToList();
                track.Observations.Add(observation);

                if (track.Observations.Count > MaxObservationsPerTrack)
                {
                    track.Observations.RemoveRange(0, track.Observations.Count - MaxObservationsPerTrack);
                }
            }

            var cutoff = now.AddHours(-RetainedHours);
            var kept = tracks.Values
                .Where(t => t.LastSeen >= cutoff)
                .OrderBy(t => t.LastSeen)
                .ToArray();

            _store.Save(new TrendVelocityState { Tracks = kept });

            var movers = kept.Select(ToMover).ToList();
            var snapshotCount = Math.Max(1, CountDistinctSnapshots(movers));

            lock (_readLock)
            {
                _movers = movers;
                _lastRecordedAt = snapshot.GeneratedAt;
                _snapshotCount = snapshotCount;
                _initialised = true;
            }

            _logger.LogDebug("Trend velocity recorded: {TrackCount} stories tracked.", movers.Count);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Trend velocity history could not be updated.");
        }
        finally
        {
            Gate.Release();
        }
    }

    public IReadOnlyList<TrendMover> GetMovers(int count = 12) => Snapshot()
        .OrderByDescending(m => m.RankDelta ?? int.MinValue)
        .ThenByDescending(m => m.SourceCount)
        .ThenByDescending(m => m.LastSeen)
        .Take(Math.Clamp(count, 1, 200))
        .ToList();

    public IReadOnlyList<TrendMover> GetNewcomers(int count = 12) => Snapshot()
        .OrderByDescending(m => m.FirstSeen)
        .ThenByDescending(m => m.SourceCount)
        .Take(Math.Clamp(count, 1, 200))
        .ToList();

    public IReadOnlyList<TrendMover> GetCrossSource(int count = 12) => Snapshot()
        .OrderByDescending(m => m.SourceCount)
        .ThenBy(m => m.Rank ?? int.MaxValue)
        .ThenByDescending(m => m.LastSeen)
        .Take(Math.Clamp(count, 1, 200))
        .ToList();

    public IReadOnlyList<TrendMover> GetAll(int count = 200) => Snapshot()
        .OrderByDescending(m => m.LastSeen)
        .Take(Math.Clamp(count, 1, 2000))
        .ToList();

    public TrendMover? Find(string? topicId)
    {
        if (string.IsNullOrWhiteSpace(topicId))
            return null;

        return Snapshot().FirstOrDefault(m => string.Equals(m.TopicId, topicId, StringComparison.OrdinalIgnoreCase));
    }

    private IReadOnlyList<TrendMover> Snapshot()
    {
        lock (_readLock)
        {
            if (_initialised)
                return _movers;
        }

        // First read after a restart: serve whatever is on disk rather than an empty page.
        var state = _store.Load();
        var movers = state.Tracks.Select(ToMover).ToList();

        lock (_readLock)
        {
            if (!_initialised)
            {
                _movers = movers;
                _initialised = true;
            }

            return _movers;
        }
    }

    private static int CountDistinctSnapshots(IReadOnlyList<TrendMover> movers) =>
        movers.SelectMany(m => m.Observations)
            .Select(o => o.At.UtcDateTime.ToString("yyyy-MM-ddTHH:mm"))
            .Distinct(StringComparer.Ordinal)
            .Count();

    private static TrendMover ToMover(TrendTrack track)
    {
        var newest = track.Observations.Count > 0 ? track.Observations[^1] : null;
        var oldest = track.Observations.Count > 0 ? track.Observations[0] : null;

        int? rank = newest?.Rank;
        int? previous = null;

        if (rank.HasValue)
        {
            // The position the source published before this one, ignoring snapshots where
            // the source published no position at all.
            for (var i = track.Observations.Count - 2; i >= 0; i--)
            {
                if (track.Observations[i].Rank.HasValue)
                {
                    previous = track.Observations[i].Rank;
                    break;
                }
            }
        }

        return new TrendMover
        {
            TopicId = track.TopicId,
            Title = track.Title,
            Category = track.Category,
            CategorySlug = track.CategorySlug,
            Traffic = track.Traffic,
            Rank = rank ?? track.BestRank,
            PreviousRank = previous,
            // A lower position number is a better rank, so climbing is a positive delta.
            RankDelta = rank.HasValue && previous.HasValue ? previous.Value - rank.Value : null,
            SourceCount = Math.Max(track.MaxSourceCount, 1),
            FirstSeen = track.FirstSeen,
            LastSeen = track.LastSeen,
            Observations = track.Observations.ToList()
        };
    }

    private static int? Min(int? a, int? b)
    {
        if (!a.HasValue) return b;
        if (!b.HasValue) return a;
        return Math.Min(a.Value, b.Value);
    }

    private static string? MaxTraffic(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a)) return b;
        if (string.IsNullOrWhiteSpace(b)) return a;
        return WeeklyRoundupService.ParseTraffic(a) >= WeeklyRoundupService.ParseTraffic(b) ? a : b;
    }
}
