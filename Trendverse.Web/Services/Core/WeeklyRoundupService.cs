using System.Globalization;
using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Records what the site observed and turns it into the weekly roundup.
/// </summary>
public interface IWeeklyRoundupService
{
    /// <summary>
    /// Folds a freshly built snapshot into the daily history. Called by the background
    /// refresh worker, so the week grows one observation at a time.
    /// </summary>
    Task RecordAsync(TrendingSnapshot snapshot, CancellationToken ct = default);

    /// <summary>
    /// Builds the roundup for the last <paramref name="days"/> days, ending today (UTC).
    /// </summary>
    WeeklyRoundup Build(int days = 7);
}

/// <summary>
/// Weekly roundup built from TRENDVERSE's own recorded snapshots.
/// <para>
/// This is the one page on the site whose numbers nobody else publishes: they are the
/// site's own record of which topics kept appearing across a week, how many publishers
/// carried them and which category they belonged to. The source-published rank and
/// search volume are carried through unchanged and stay labelled as such.
/// </para>
/// </summary>
public sealed class WeeklyRoundupService : IWeeklyRoundupService
{
    /// <summary>Number of days of history that are kept on disk.</summary>
    public const int RetainedDays = 30;

    /// <summary>Maximum number of topics shown on the roundup page.</summary>
    public const int MaxEntries = 40;

    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly ITrendHistoryStore _store;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<WeeklyRoundupService> _logger;

    public WeeklyRoundupService(
        ITrendHistoryStore store,
        TimeProvider timeProvider,
        ILogger<WeeklyRoundupService> logger)
    {
        _store = store;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task RecordAsync(TrendingSnapshot snapshot, CancellationToken ct = default)
    {
        if (!snapshot.IsLive || snapshot.Topics.Count == 0)
        {
            // The sample dataset is never folded into the history: the roundup must only
            // ever describe what the live sources actually returned.
            return;
        }

        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var day = _timeProvider.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var state = _store.Load();

            var entries = state.Entries.ToDictionary(
                e => (e.Day, e.Slug),
                e => e,
                StringTupleComparer.Instance);

            foreach (var topic in snapshot.Topics)
            {
                if (string.IsNullOrWhiteSpace(topic.Id))
                    continue;

                var key = (day, topic.Id);
                if (entries.TryGetValue(key, out var existing))
                {
                    entries[key] = existing with
                    {
                        // Keep the best position the source published that day and the
                        // highest search-volume bucket that was published.
                        BestRank = Min(existing.BestRank, topic.Rank),
                        Traffic = MaxTraffic(existing.Traffic, topic.Traffic),
                        SnapshotCount = existing.SnapshotCount + 1
                    };
                }
                else
                {
                    entries[key] = new TrendHistoryEntry(
                        day,
                        topic.Id,
                        topic.Title,
                        topic.CategorySlug,
                        topic.Category,
                        topic.Source,
                        topic.Rank,
                        topic.Traffic,
                        1);
                }
            }

            var cutoff = _timeProvider.GetUtcNow().UtcDateTime.AddDays(-RetainedDays);
            var kept = entries.Values
                .Where(e => ParseDay(e.Day) is { } parsed && parsed >= cutoff)
                .OrderBy(e => e.Day, StringComparer.Ordinal)
                .ToArray();

            _store.Save(new TrendHistoryState { Entries = kept });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Weekly roundup history could not be updated.");
        }
        finally
        {
            Gate.Release();
        }
    }

    public WeeklyRoundup Build(int days = 7)
    {
        days = Math.Clamp(days, 1, RetainedDays);

        var today = _timeProvider.GetUtcNow().UtcDateTime.Date;
        var start = today.AddDays(-(days - 1));

        var state = _store.Load();
        var window = state.Entries
            .Where(e => ParseDay(e.Day) is { } parsed && parsed >= start && parsed <= today)
            .ToList();

        var startDay = start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var endDay = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (window.Count == 0)
        {
            return new WeeklyRoundup
            {
                StartDay = startDay,
                EndDay = endDay,
                DaysWithData = 0,
                SnapshotCount = 0,
                TopicCount = 0
            };
        }

        var grouped = window
            .GroupBy(e => e.Slug, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var newest = g.OrderBy(e => e.Day, StringComparer.Ordinal).Last();
                var ranks = g.Where(e => e.BestRank.HasValue).Select(e => e.BestRank!.Value).ToList();

                return new
                {
                    Slug = g.Key,
                    Title = newest.Title,
                    Category = newest.Category,
                    CategorySlug = newest.CategorySlug,
                    DaysSeen = g.Select(e => e.Day).Distinct(StringComparer.Ordinal).Count(),
                    SnapshotCount = g.Sum(e => e.SnapshotCount),
                    Publishers = g.Select(e => e.Source).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                    BestRank = ranks.Count > 0 ? ranks.Min() : (int?)null,
                    Traffic = g.Select(e => e.Traffic).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t)),
                    LastSeenDay = g.Max(e => e.Day)!
                };
            })
            .ToList();

        // Ordering: the topics that kept showing up first, then the ones a source ranked
        // highest, then the ones the most publishers carried.
        var ordered = grouped
            .OrderByDescending(g => g.DaysSeen)
            .ThenBy(g => g.BestRank ?? int.MaxValue)
            .ThenByDescending(g => g.Publishers)
            .ThenByDescending(g => g.SnapshotCount)
            .ThenByDescending(g => g.LastSeenDay)
            .ToList();

        var entries = ordered.Take(MaxEntries).Select(g => new WeeklyRoundupEntry
        {
            Title = g.Title,
            Slug = g.Slug,
            Category = g.Category,
            CategorySlug = g.CategorySlug,
            DaysSeen = g.DaysSeen,
            SnapshotCount = g.SnapshotCount,
            BestRank = g.BestRank,
            Traffic = g.Traffic,
            PublisherCount = g.Publishers,
            LastSeenDay = g.LastSeenDay
        }).ToList();

        var categories = window
            .GroupBy(e => e.CategorySlug, StringComparer.OrdinalIgnoreCase)
            .Select(g => new WeeklyRoundupCategory
            {
                Slug = g.Key,
                Name = g.OrderByDescending(e => e.Day).First().Category,
                TopicCount = g.Select(e => e.Slug).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                ActiveDays = g.Select(e => e.Day).Distinct(StringComparer.Ordinal).Count()
            })
            .OrderByDescending(c => c.TopicCount)
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .ToList();

        return new WeeklyRoundup
        {
            StartDay = startDay,
            EndDay = endDay,
            DaysWithData = window.Select(e => e.Day).Distinct(StringComparer.Ordinal).Count(),
            SnapshotCount = window.Sum(e => e.SnapshotCount),
            TopicCount = grouped.Count,
            Entries = entries,
            Categories = categories
        };
    }

    private static DateTime? ParseDay(string day) =>
        DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var parsed)
            ? parsed
            : null;

    private static int? Min(int? a, int? b)
    {
        if (!a.HasValue) return b;
        if (!b.HasValue) return a;
        return Math.Min(a.Value, b.Value);
    }

    /// <summary>
    /// Picks the larger of two published traffic buckets, e.g. "50K+" over "10K+".
    /// The comparison is on the numeric part only; the original string is what gets shown.
    /// </summary>
    private static string? MaxTraffic(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a)) return b;
        if (string.IsNullOrWhiteSpace(b)) return a;
        return ParseTraffic(a) >= ParseTraffic(b) ? a : b;
    }

    /// <summary>Parses a traffic bucket such as "50K+" into a comparable number.</summary>
    internal static double ParseTraffic(string? traffic)
    {
        if (string.IsNullOrWhiteSpace(traffic))
            return 0;

        var digits = new string(traffic.Where(char.IsDigit).Take(8).ToArray());
        if (!double.TryParse(digits, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
            return 0;

        var upper = traffic.ToUpperInvariant();
        if (upper.Contains("B")) value *= 1_000_000_000;
        else if (upper.Contains("M")) value *= 1_000_000;
        else if (upper.Contains("K")) value *= 1_000;

        return value;
    }

    /// <summary>Comparer for the (day, slug) tuple key.</summary>
    private sealed class StringTupleComparer : IEqualityComparer<(string Day, string Slug)>
    {
        public static readonly StringTupleComparer Instance = new();

        public bool Equals((string Day, string Slug) x, (string Day, string Slug) y) =>
            string.Equals(x.Day, y.Day, StringComparison.Ordinal) &&
            string.Equals(x.Slug, y.Slug, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Day, string Slug) obj) =>
            HashCode.Combine(obj.Day, StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Slug));
    }
}
