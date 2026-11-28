namespace Trendverse.Web.Services.Core;

/// <summary>
/// A point-in-time snapshot of the visitor statistics shown on the site.
/// </summary>
/// <param name="VisitorsToday">Unique visitors seen since midnight (UTC).</param>
/// <param name="PageViewsToday">Pages rendered since midnight (UTC).</param>
/// <param name="VisitorsOnline">Visitors seen within the last few minutes.</param>
/// <param name="TotalVisitors">Unique visitors since the application started.</param>
/// <param name="GeneratedAt">When the snapshot was taken.</param>
public sealed record VisitorStats(
    int VisitorsToday,
    int PageViewsToday,
    int VisitorsOnline,
    int TotalVisitors,
    DateTimeOffset GeneratedAt);

/// <summary>Tracks anonymous visitor counts. No personal data is stored.</summary>
public interface IVisitorCounter
{
    /// <summary>Records a page view for the given anonymous visitor id.</summary>
    VisitorStats RecordVisit(string visitorId);

    /// <summary>Returns the current statistics without recording a visit.</summary>
    VisitorStats GetStats();
}

/// <summary>
/// In-memory visitor counter. Visitors are identified by an opaque hash of their
/// address and user agent, so no raw IP address or personal data is ever stored.
/// </summary>
public sealed class VisitorCounter : IVisitorCounter
{
    /// <summary>A visitor counts as "online" while they were seen recently.</summary>
    private static readonly TimeSpan OnlineWindow = TimeSpan.FromMinutes(5);

    private readonly TimeProvider _timeProvider;
    private readonly object _gate = new();
    private readonly HashSet<string> _todayVisitors = new(StringComparer.Ordinal);
    private readonly HashSet<string> _totalVisitors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _activeVisitors = new(StringComparer.Ordinal);

    private DateOnly _day = DateOnly.FromDateTime(DateTime.UtcNow);
    private long _pageViewsToday;

    public VisitorCounter()
        : this(TimeProvider.System)
    {
    }

    public VisitorCounter(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public VisitorStats RecordVisit(string visitorId)
    {
        if (string.IsNullOrWhiteSpace(visitorId))
            return GetStats();

        var now = _timeProvider.GetUtcNow();

        lock (_gate)
        {
            RollOver(now);

            _pageViewsToday++;
            _todayVisitors.Add(visitorId);
            _totalVisitors.Add(visitorId);
            _activeVisitors[visitorId] = now;

            return BuildStats(now);
        }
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

    /// <summary>Resets the daily counters when the UTC day changes.</summary>
    private void RollOver(DateTimeOffset now)
    {
        var day = DateOnly.FromDateTime(now.UtcDateTime);
        if (day == _day)
            return;

        _day = day;
        _todayVisitors.Clear();
        _pageViewsToday = 0;
    }

    private VisitorStats BuildStats(DateTimeOffset now)
    {
        var cutoff = now - OnlineWindow;
        foreach (var key in _activeVisitors.Where(p => p.Value < cutoff).Select(p => p.Key).ToList())
            _activeVisitors.Remove(key);

        return new VisitorStats(
            _todayVisitors.Count,
            (int)_pageViewsToday,
            _activeVisitors.Count,
            _totalVisitors.Count,
            now);
    }
}
