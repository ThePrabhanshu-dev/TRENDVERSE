using System.Text.Json;

namespace Trendverse.Web.Services.Core;

/// <summary>The reactions a reader can leave on a topic.</summary>
public static class ReactionKinds
{
    public const string Fire = "fire";
    public const string Mind = "mind";
    public const string Laugh = "laugh";
    public const string Sad = "sad";

    /// <summary>Every supported reaction key, in display order.</summary>
    public static readonly IReadOnlyList<string> All = new[] { Fire, Mind, Laugh, Sad };

    /// <summary>Returns true when <paramref name="kind"/> is one of the supported reactions.</summary>
    public static bool IsValid(string? kind) =>
        !string.IsNullOrWhiteSpace(kind) && All.Contains(kind, StringComparer.OrdinalIgnoreCase);

    /// <summary>Normalises a reaction key to its canonical lowercase form, or <c>null</c>.</summary>
    public static string? Normalize(string? kind)
    {
        if (string.IsNullOrWhiteSpace(kind))
            return null;

        var trimmed = kind.Trim();
        return IsValid(trimmed) ? trimmed.ToLowerInvariant() : null;
    }
}

/// <summary>
/// The tallies of one topic. Only counts are stored - never an address, a cookie or a
/// fingerprint, so the same reader can vote from every device without being identified.
/// </summary>
/// <param name="TopicId">Internal id of the topic.</param>
/// <param name="Counts">Reaction key to number of votes.</param>
/// <param name="UpdatedAtUtc">When the last vote landed.</param>
public sealed record TopicReactions(
    string TopicId,
    Dictionary<string, int> Counts,
    DateTimeOffset UpdatedAtUtc)
{
    /// <summary>Total votes across every reaction.</summary>
    public int Total => Counts.Values.Sum();
}

/// <summary>Everything the reaction store keeps between application runs.</summary>
public sealed class ReactionState
{
    public TopicReactions[] Topics { get; init; } = Array.Empty<TopicReactions>();
}

/// <summary>Stores the reaction tallies between application runs.</summary>
public interface IReactionStore
{
    ReactionState Load();
    bool Save(ReactionState state);
}

/// <summary>Keeps the reaction tallies in a small JSON file.</summary>
public sealed class FileReactionStore : IReactionStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<FileReactionStore> _logger;

    public FileReactionStore(string path, ILogger<FileReactionStore> logger)
    {
        Path = path;
        _logger = logger;
    }

    public string Path { get; }

    public ReactionState Load()
    {
        try
        {
            if (!File.Exists(Path))
                return new ReactionState();

            using var stream = File.OpenRead(Path);
            return JsonSerializer.Deserialize<ReactionState>(stream, JsonOptions) ?? new ReactionState();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Reactions could not be restored from {Path}.", Path);
            return new ReactionState();
        }
    }

    public bool Save(ReactionState state)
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
            _logger.LogWarning(ex, "Reactions could not be saved to {Path}.", Path);
            return false;
        }
    }
}

/// <summary>Reads and writes the per-topic reaction tallies.</summary>
public interface IReactionService
{
    /// <summary>The tallies of a topic; every reaction key is present, even at zero.</summary>
    TopicReactions Get(string? topicId);

    /// <summary>Records one vote. Returns the updated tallies, or <c>null</c> for an unknown reaction.</summary>
    Task<TopicReactions?> VoteAsync(string? topicId, string? kind, CancellationToken ct = default);
}

/// <summary>
/// Reaction tallies backed by the JSON store. Votes are deliberately anonymous: the site
/// has no accounts, so a vote is a number, not a person.
/// </summary>
public sealed class ReactionService : IReactionService
{
    /// <summary>How many topics keep their tallies; older entries are dropped.</summary>
    public const int MaxTopics = 4000;

    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly IReactionStore _store;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReactionService> _logger;

    // A topic card asks for its tallies on every render, so the file is read once and kept
    // in memory. Votes mutate this cache and are written through to the store.
    private readonly object _readLock = new();
    private Dictionary<string, TopicReactions>? _cache;

    public ReactionService(IReactionStore store, TimeProvider timeProvider, ILogger<ReactionService> logger)
    {
        _store = store;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public TopicReactions Get(string? topicId) => Read(topicId);

    public async Task<TopicReactions?> VoteAsync(string? topicId, string? kind, CancellationToken ct = default)
    {
        var normalizedKind = ReactionKinds.Normalize(kind);
        if (string.IsNullOrWhiteSpace(topicId) || normalizedKind is null)
            return null;

        var id = topicId.Trim();

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var topics = new Dictionary<string, TopicReactions>(Snapshot(), StringComparer.OrdinalIgnoreCase);

            var now = _timeProvider.GetUtcNow();
            var entry = topics.TryGetValue(id, out var existing)
                ? existing
                : new TopicReactions(id, new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase), now);

            var counts = new Dictionary<string, int>(entry.Counts, StringComparer.OrdinalIgnoreCase);
            counts[normalizedKind] = (counts.TryGetValue(normalizedKind, out var current) ? current : 0) + 1;

            var updated = entry with { Counts = counts, UpdatedAtUtc = now };
            topics[id] = updated;

            // Keep the file bounded: the least recently voted topics are dropped first.
            var kept = topics.Values
                .OrderByDescending(t => t.UpdatedAtUtc)
                .Take(MaxTopics)
                .ToArray();

            _store.Save(new ReactionState { Topics = kept });
            Replace(kept);

            return Fill(updated);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Reaction vote could not be stored.");
            return Read(id);
        }
        finally
        {
            Gate.Release();
        }
    }

    private TopicReactions Read(string? topicId)
    {
        if (string.IsNullOrWhiteSpace(topicId))
            return Empty(string.Empty);

        var id = topicId.Trim();
        var entry = Snapshot().TryGetValue(id, out var found) ? found : null;

        return entry is null ? Empty(id) : Fill(entry);
    }

    /// <summary>
    /// The in-memory view of the store. It is loaded on first use and only replaced when a
    /// vote succeeds, so a failed write never leaves the cache disagreeing with the file.
    /// </summary>
    private Dictionary<string, TopicReactions> Snapshot()
    {
        lock (_readLock)
        {
            return _cache ??= _store.Load().Topics
                .GroupBy(t => t.TopicId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);
        }
    }

    private void Replace(IReadOnlyList<TopicReactions> topics)
    {
        lock (_readLock)
        {
            _cache = topics.ToDictionary(t => t.TopicId, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>Ensures every supported reaction key is present so the client never has to guess.</summary>
    private static TopicReactions Fill(TopicReactions entry)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var kind in ReactionKinds.All)
            counts[kind] = entry.Counts.TryGetValue(kind, out var value) ? value : 0;

        return entry with { Counts = counts };
    }

    private static TopicReactions Empty(string topicId) =>
        new(topicId, ReactionKinds.All.ToDictionary(k => k, _ => 0, StringComparer.OrdinalIgnoreCase), DateTimeOffset.UnixEpoch);
}
