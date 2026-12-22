using System.Text.Json;
using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>One option of the daily poll.</summary>
/// <param name="Id">Stable option key inside the poll.</param>
/// <param name="Title">Headline shown to the reader.</param>
/// <param name="TopicId">Topic the option links to, when it is a live story.</param>
/// <param name="Votes">Number of votes this option has received.</param>
public sealed record PollOption(string Id, string Title, string? TopicId, int Votes);

/// <summary>
/// The poll of one day. The question is generated from the live snapshot so it is always
/// about something that is actually trending, and the day key pins it to the IST calendar
/// the audience reads.
/// </summary>
/// <param name="Day">IST day, formatted as <c>yyyy-MM-dd</c>.</param>
/// <param name="Question">The question shown to the reader.</param>
/// <param name="Options">The options, in display order.</param>
/// <param name="CreatedAtUtc">When the poll was generated.</param>
public sealed record DailyPoll(
    string Day,
    string Question,
    PollOption[] Options,
    DateTimeOffset CreatedAtUtc)
{
    /// <summary>Total votes across every option.</summary>
    public int TotalVotes => Options.Sum(o => o.Votes);
}

/// <summary>Everything the poll store keeps between application runs.</summary>
public sealed class PollState
{
    /// <summary>Polls by day key, most recent first.</summary>
    public DailyPoll[] Polls { get; init; } = Array.Empty<DailyPoll>();
}

/// <summary>Stores the daily polls between application runs.</summary>
public interface IPollStore
{
    PollState Load();
    bool Save(PollState state);
}

/// <summary>Keeps the daily polls in a small JSON file.</summary>
public sealed class FilePollStore : IPollStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<FilePollStore> _logger;

    public FilePollStore(string path, ILogger<FilePollStore> logger)
    {
        Path = path;
        _logger = logger;
    }

    public string Path { get; }

    public PollState Load()
    {
        try
        {
            if (!File.Exists(Path))
                return new PollState();

            using var stream = File.OpenRead(Path);
            return JsonSerializer.Deserialize<PollState>(stream, JsonOptions) ?? new PollState();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Daily polls could not be restored from {Path}.", Path);
            return new PollState();
        }
    }

    public bool Save(PollState state)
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
            _logger.LogWarning(ex, "Daily polls could not be saved to {Path}.", Path);
            return false;
        }
    }
}

/// <summary>Serves and tallies the poll of the day.</summary>
public interface IDailyPollService
{
    /// <summary>
    /// The poll of the current IST day, generating it from the live snapshot on first use.
    /// Returns <c>null</c> when no live snapshot is available, so a poll never invents options.
    /// </summary>
    Task<DailyPoll?> GetTodayAsync(CancellationToken ct = default);

    /// <summary>Records one vote. Returns the updated poll, or <c>null</c> for an unknown option.</summary>
    Task<DailyPoll?> VoteAsync(string? optionId, CancellationToken ct = default);
}

/// <summary>
/// A one-question-a-day poll built from the live trending snapshot. The point is a reason
/// to come back tomorrow: the question, the options and the leaderboard all change at
/// midnight IST, and a vote is one click with no login.
/// </summary>
public sealed class DailyPollService : IDailyPollService
{
    /// <summary>Days of poll history kept on disk.</summary>
    public const int RetainedDays = 30;

    /// <summary>Number of options in a poll.</summary>
    public const int OptionCount = 4;

    private static readonly TimeSpan IndiaOffset = TimeSpan.FromHours(5.5);
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private static readonly string[] Questions =
    {
        "Which of these will still be trending tomorrow?",
        "Which story are you following most closely today?",
        "Which of these deserves more attention than it is getting?",
        "If you could only read one more story today, which would it be?",
        "Which topic will dominate the conversation this week?"
    };

    private readonly IPollStore _store;
    private readonly ITrendingService _trending;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DailyPollService> _logger;

    public DailyPollService(
        IPollStore store,
        ITrendingService trending,
        TimeProvider timeProvider,
        ILogger<DailyPollService> logger)
    {
        _store = store;
        _trending = trending;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<DailyPoll?> GetTodayAsync(CancellationToken ct = default)
    {
        var day = TodayKey();

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var state = _store.Load();
            var existing = state.Polls.FirstOrDefault(p => string.Equals(p.Day, day, StringComparison.Ordinal));
            if (existing is not null)
                return existing;

            var snapshot = await _trending.GetSnapshotAsync(ct).ConfigureAwait(false);
            var options = BuildOptions(snapshot);
            if (options.Count < 2)
            {
                // Without live data there is nothing honest to ask about.
                return null;
            }

            var poll = new DailyPoll(day, PickQuestion(day), options.ToArray(), _timeProvider.GetUtcNow());
            var polls = state.Polls.Where(p => !string.Equals(p.Day, day, StringComparison.Ordinal)).ToList();
            polls.Insert(0, poll);

            _store.Save(new PollState { Polls = Prune(polls).ToArray() });

            return poll;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Daily poll could not be generated.");
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }

    public async Task<DailyPoll?> VoteAsync(string? optionId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(optionId))
            return null;

        // The first vote of a day also has to create the poll, so make sure today's poll
        // exists before taking the write lock.
        var today = await GetTodayAsync(ct).ConfigureAwait(false);
        if (today is null)
            return null;

        var day = today.Day;

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var state = _store.Load();
            var poll = state.Polls.FirstOrDefault(p => string.Equals(p.Day, day, StringComparison.Ordinal)) ?? today;

            var index = Array.FindIndex(poll.Options, o => string.Equals(o.Id, optionId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (index < 0)
                return null;

            var options = poll.Options.ToArray();
            options[index] = options[index] with { Votes = options[index].Votes + 1 };
            var updated = poll with { Options = options };

            var polls = state.Polls.Where(p => !string.Equals(p.Day, day, StringComparison.Ordinal)).ToList();
            polls.Insert(0, updated);
            _store.Save(new PollState { Polls = Prune(polls).ToArray() });

            return updated;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Daily poll vote could not be stored.");
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>IST day key - the poll rolls over at midnight in the audience's timezone.</summary>
    private string TodayKey() =>
        _timeProvider.GetUtcNow().ToOffset(IndiaOffset).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Picks the options from the strongest live signals: ranked topics first, then the
    /// newest, never two options with the same headline.
    /// </summary>
    private static List<PollOption> BuildOptions(TrendingSnapshot snapshot)
    {
        if (!snapshot.IsLive || snapshot.Topics.Count == 0)
            return new List<PollOption>();

        var candidates = snapshot.Topics
            .Where(t => !string.IsNullOrWhiteSpace(t.Title))
            .GroupBy(t => TrendingService.Normalize(t.Title), StringComparer.Ordinal)
            .Select(g => g.OrderByDescending(t => t.PublishedAt).First())
            .OrderBy(t => t.Rank.HasValue ? 0 : 1)
            .ThenBy(t => t.Rank ?? int.MaxValue)
            .ThenByDescending(t => t.PublishedAt)
            .Take(OptionCount * 4)
            .ToList();

        var options = new List<PollOption>(OptionCount);
        var index = 0;

        foreach (var topic in candidates)
        {
            if (options.Count == OptionCount)
                break;

            // Short, readable options only: a 200-character headline is not a poll answer.
            if (topic.Title.Length > 120)
                continue;

            options.Add(new PollOption($"opt{++index}", topic.Title, topic.Id, 0));
        }

        return options;
    }

    /// <summary>Deterministic question per day, so a reload never changes the wording.</summary>
    private static string PickQuestion(string day)
    {
        var hash = 0;
        foreach (var ch in day)
            hash = (hash * 31 + ch) & int.MaxValue;

        return Questions[hash % Questions.Length];
    }

    private static IEnumerable<DailyPoll> Prune(IEnumerable<DailyPoll> polls) =>
        polls.OrderByDescending(p => p.Day, StringComparer.Ordinal).Take(RetainedDays);
}
