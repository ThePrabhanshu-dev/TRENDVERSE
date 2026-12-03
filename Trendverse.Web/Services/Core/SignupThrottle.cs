namespace Trendverse.Web.Services.Core;

/// <summary>Limits how many signup attempts a single address may make.</summary>
public interface ISignupThrottle
{
    /// <summary>Returns <c>true</c> when the attempt is allowed.</summary>
    bool TryAcquire(string? key);
}

/// <summary>
/// A small in-memory rate limiter. Signups are the one write endpoint on the site, so it
/// keeps a spammer from filling the subscriber file with junk addresses.
/// </summary>
public sealed class SignupThrottle : ISignupThrottle
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);
    private const int MaxAttempts = 10;

    private readonly Dictionary<string, (int Count, DateTimeOffset ResetAt)> _attempts = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    public bool TryAcquire(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return true;

        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;

            if (_attempts.TryGetValue(key, out var entry) && entry.ResetAt > now)
            {
                if (entry.Count >= MaxAttempts)
                    return false;

                _attempts[key] = (entry.Count + 1, entry.ResetAt);
                return true;
            }

            _attempts[key] = (1, now.Add(Window));

            // Keep the dictionary from growing without bound.
            if (_attempts.Count > 5000)
            {
                foreach (var pair in _attempts.Where(p => p.Value.ResetAt <= now).ToList())
                {
                    _attempts.Remove(pair.Key);
                }
            }

            return true;
        }
    }
}
