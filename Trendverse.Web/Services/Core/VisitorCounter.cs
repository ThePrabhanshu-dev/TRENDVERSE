using System.Globalization;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// A point-in-time snapshot of the visitor statistics shown on the site.
/// </summary>
/// <param name="VisitorsToday">Unique visitors seen since midnight (UTC).</param>
/// <param name="PageViewsToday">Pages rendered since midnight (UTC).</param>
/// <param name="VisitorsOnline">Visitors seen within the last few minutes.</param>
/// <param name="TotalVisitors">Unique visitors since records began.</param>
/// <param name="GeneratedAt">When the snapshot was taken.</param>
public sealed record VisitorStats(
    int VisitorsToday,
    int PageViewsToday,
    int VisitorsOnline,
    int TotalVisitors,
    DateTimeOffset GeneratedAt)
{
    /// <summary>Unique visitors seen on the previous UTC day.</summary>
    public int VisitorsYesterday { get; init; }

    /// <summary>Pages rendered on the previous UTC day.</summary>
    public int PageViewsYesterday { get; init; }

    /// <summary>The most recent finished days, oldest first.</summary>
    public IReadOnlyList<DailyHistoryEntry> DailyHistory { get; init; } = Array.Empty<DailyHistoryEntry>();
}

/// <summary>Tracks anonymous visitor counts. No personal data is stored.</summary>
public interface IVisitorCounter
{
    /// <summary>Records a page view for the given anonymous visitor id.</summary>
    VisitorStats RecordVisit(string visitorId);

    /// <summary>Returns the current statistics without recording a visit.</summary>
    VisitorStats GetStats();
}

/// <summary>
/// Visitor counter whose snapshot is persisted, so today's numbers and the lifetime total
/// survive a restart instead of resetting to zero. Visitors are identified by an opaque hash
/// of their address and user agent, so no raw IP address or personal data is ever stored.
/// </summary>
public sealed class VisitorCounter : IVisitorCounter, IDisposable
{
    /// <summary>A visitor counts as "online" while they were seen recently.</summary>
    private static readonly TimeSpan OnlineWindow = TimeSpan.FromMinutes(5);

    /// <summary>Pages are counted constantly, so the snapshot is written at most this often.</summary>
    private static readonly TimeSpan SaveInterval = TimeSpan.FromSeconds(5);

    /// <summary>How many finished days are remembered, so "yesterday" stays answerable.</summary>
    private const int MaxHistoryDays = 30;

    private readonly TimeProvider _timeProvider;
    private readonly IVisitorStatsStore? _store;
    private readonly ILogger<VisitorCounter>? _logger;
    private readonly object _gate = new();
    private readonly HashSet<string> _todayVisitors = new(StringComparer.Ordinal);
    private readonly HashSet<string> _totalVisitors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _activeVisitors = new(StringComparer.Ordinal);
    private readonly List<DailyHistoryEntry> _dailyHistory = new();

    private DateOnly _day;
    private long _pageViewsToday;
    private DateTimeOffset _lastSaved;
    private bool _dirty;

    public VisitorCounter()
        : this(TimeProvider.System)
    {
    }

    public VisitorCounter(TimeProvider timeProvider)
        : this(timeProvider, null, null)
    {
    }

    public VisitorCounter(TimeProvider timeProvider, IVisitorStatsStore? store, ILogger<VisitorCounter>? logger = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _store = store;
        _logger = logger;

        var now = _timeProvider.GetUtcNow();
        _day = DateOnly.FromDateTime(now.UtcDateTime);
        _lastSaved = now;

        Restore();
    }

    public VisitorStats RecordVisit(string visitorId)
    {
        if (string.IsNullOrWhiteSpace(visitorId))
            return GetStats();

        var now = _timeProvider.GetUtcNow();
        VisitorStats stats;
        bool save;

        lock (_gate)
        {
            RollOver(now);

            _pageViewsToday++;
            _todayVisitors.Add(visitorId);
            _totalVisitors.Add(visitorId);
            _activeVisitors[visitorId] = now;
            _dirty = true;

            stats = BuildStats(now);
            save = now - _lastSaved >= SaveInterval;
        }

        if (save)
            Persist();

        return stats;
    }

    public VisitorStats GetStats()
    {
        var now = _timeProvider.GetUtcNow();

        lock (_gate)
        {
            RollOver(now);
            return BuildStats(now);
        }
    }

    /// <summary>
    /// Writes the current snapshot to the store. Called on a throttle after page views and
    /// once more when the application shuts down.
    /// </summary>
    public void Persist()
    {
        if (_store is null)
            return;

        VisitorStatsState state;

        lock (_gate)
        {
            if (!_dirty)
                return;

            _dirty = false;
            _lastSaved = _timeProvider.GetUtcNow();

            state = new VisitorStatsState(
                _day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                _pageViewsToday,
                _todayVisitors.ToArray(),
                _totalVisitors.ToArray())
            {
                DailyHistory = _dailyHistory.ToArray()
            };
        }

        if (_store.Save(state))
            return;

        // Keep the data marked unsaved so the next page view (or shutdown) retries.
        lock (_gate)
        {
            _dirty = true;
        }
    }

    public void Dispose() => Persist();

    /// <summary>Rebuilds the counters from the last saved snapshot, if there is one.</summary>
    private void Restore()
    {
        if (_store is null)
            return;

        var state = _store.Load();
        if (state is null)
            return;

        if (state.AllVisitorIds is not null)
        {
            foreach (var id in state.AllVisitorIds)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    _totalVisitors.Add(id);
            }
        }

        // The finished days that are still remembered.
        if (state.DailyHistory is not null)
        {
            foreach (var entry in state.DailyHistory)
            {
                if (!string.IsNullOrWhiteSpace(entry?.Day))
                    ArchiveDay(entry.Day, entry.PageViews, entry.UniqueVisitors);
            }
        }

        if (!DateOnly.TryParse(state.Day, CultureInfo.InvariantCulture, out var savedDay))
            return;

        // Daily counters only carry over while the saved snapshot belongs to today (UTC).
        if (savedDay != _day)
        {
            // The snapshot belongs to a day that has already ended, so it becomes a
            // history entry - this is what keeps "yesterday" answerable after a restart.
            if (state.PageViewsToday > 0 || state.TodayVisitorIds is { Length: > 0 })
                ArchiveDay(state.Day, state.PageViewsToday, state.TodayVisitorIds?.Length ?? 0);

            return;
        }

        if (state.TodayVisitorIds is not null)
        {
            foreach (var id in state.TodayVisitorIds)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    _todayVisitors.Add(id);
            }
        }

        _pageViewsToday = Math.Max(0, state.PageViewsToday);
    }

    /// <summary>
    /// Resets the daily counters when the UTC day changes. The day that just ended keeps
    /// its final numbers in the history, so they survive the rollover.
    /// </summary>
    private void RollOver(DateTimeOffset now)
    {
        var day = DateOnly.FromDateTime(now.UtcDateTime);
        if (day == _day)
            return;

        if (_pageViewsToday > 0 || _todayVisitors.Count > 0)
            ArchiveDay(_day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), _pageViewsToday, _todayVisitors.Count);

        _day = day;
        _todayVisitors.Clear();
        _pageViewsToday = 0;
        _dirty = true;
    }

    /// <summary>
    /// Stores the final numbers of a finished day, keeping only the most recent
    /// <see cref="MaxHistoryDays"/> days.
    /// </summary>
    private void ArchiveDay(string day, long pageViews, int uniqueVisitors)
    {
        var entry = new DailyHistoryEntry(day, Math.Max(0, pageViews), Math.Max(0, uniqueVisitors));

        var existing = _dailyHistory.FindIndex(e => string.Equals(e.Day, day, StringComparison.Ordinal));
        if (existing >= 0)
            _dailyHistory[existing] = entry;
        else
            _dailyHistory.Add(entry);

        _dailyHistory.Sort((a, b) => string.CompareOrdinal(a.Day, b.Day));

        if (_dailyHistory.Count > MaxHistoryDays)
            _dailyHistory.RemoveRange(0, _dailyHistory.Count - MaxHistoryDays);
    }

    /// <summary>Returns the remembered numbers of a finished day, or zeroes when unknown.</summary>
    private DailyHistoryEntry FindDay(string day)
    {
        var entry = _dailyHistory.Find(e => string.Equals(e.Day, day, StringComparison.Ordinal));

        return entry ?? new DailyHistoryEntry(day, 0, 0);
    }

    private VisitorStats BuildStats(DateTimeOffset now)
    {
        var cutoff = now - OnlineWindow;
        foreach (var key in _activeVisitors.Where(p => p.Value < cutoff).Select(p => p.Key).ToList())
            _activeVisitors.Remove(key);

        var yesterday = DateOnly.FromDateTime(now.UtcDateTime).AddDays(-1)
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var yesterdayStats = FindDay(yesterday);

        return new VisitorStats(
            _todayVisitors.Count,
            (int)_pageViewsToday,
            _activeVisitors.Count,
            _totalVisitors.Count,
            now)
        {
            VisitorsYesterday = yesterdayStats.UniqueVisitors,
            PageViewsYesterday = (int)Math.Min(int.MaxValue, yesterdayStats.PageViews),
            DailyHistory = _dailyHistory.ToArray()
        };
    }
}
