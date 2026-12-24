namespace Trendverse.Web.Services.Core;

/// <summary>
/// Small in-memory fixed-window rate limiter keyed by visitor address, used by
/// <c>POST /api/chat</c>.
/// <para>
/// The set of tracked visitors is capped at <c>maxTrackedClients</c>. When the cap is reached
/// the limiter first drops every expired window and then the oldest tracked visitor, so a
/// stream of new addresses can never make memory grow without a bound. The limiter is per
/// running instance, like the rest of the site's state.
/// </para>
/// </summary>
public sealed class ChatRateLimiter
{
    private sealed class Window
    {
        public long StartTicks;
        public int Count;
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, Window> _windows = new(StringComparer.Ordinal);
    private readonly Queue<(string Key, long StartTicks)> _arrivalOrder = new();
    private readonly int _permitLimit;
    private readonly long _windowTicks;
    private readonly int _maxTrackedClients;
    private readonly TimeProvider _timeProvider;

    public ChatRateLimiter(
        int permitLimit,
        TimeSpan window,
        int maxTrackedClients,
        TimeProvider? timeProvider = null)
    {
        _permitLimit = Math.Max(1, permitLimit);
        _windowTicks = (window > TimeSpan.Zero ? window : TimeSpan.FromMinutes(1)).Ticks;
        _maxTrackedClients = Math.Max(1, maxTrackedClients);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>How many visitors the limiter currently keeps in memory.</summary>
    public int TrackedClients
    {
        get
        {
            lock (_gate)
                return _windows.Count;
        }
    }

    /// <summary>Counts one request for <paramref name="key"/>; false means over the limit.</summary>
    public bool TryAcquire(string key)
    {
        key = string.IsNullOrWhiteSpace(key) ? ChatClientIp.UnknownKey : key;
        var now = _timeProvider.GetUtcNow().UtcTicks;

        lock (_gate)
        {
            if (_windows.TryGetValue(key, out var window))
            {
                if (now - window.StartTicks < _windowTicks)
                {
                    if (window.Count >= _permitLimit)
                        return false;

                    window.Count++;
                    return true;
                }

                // The previous window ended: start a fresh one for this visitor.
                window.StartTicks = now;
                window.Count = 1;
                return true;
            }

            if (_windows.Count >= _maxTrackedClients)
                MakeRoom(now);

            _windows[key] = new Window { StartTicks = now, Count = 1 };
            _arrivalOrder.Enqueue((key, now));
            return true;
        }
    }

    private void MakeRoom(long now)
    {
        // First choice: drop windows that already expired - they cost nothing to forget.
        List<string>? expired = null;
        foreach (var pair in _windows)
        {
            if (now - pair.Value.StartTicks >= _windowTicks)
                (expired ??= new List<string>()).Add(pair.Key);
        }

        if (expired is not null)
        {
            foreach (var key in expired)
                _windows.Remove(key);
        }

        // Still full: drop the oldest tracked visitor.
        while (_windows.Count >= _maxTrackedClients && _arrivalOrder.Count > 0)
        {
            var (key, startTicks) = _arrivalOrder.Dequeue();
            if (_windows.TryGetValue(key, out var window) && window.StartTicks == startTicks)
                _windows.Remove(key);
        }
    }
}
