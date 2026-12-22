using System.Globalization;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Formats a timestamp as a short, human phrase ("12 min ago") for the server-rendered
/// markup, so the page reads correctly before any JavaScript runs and search engines see
/// real words instead of a placeholder.
/// </summary>
public static class RelativeTime
{
    /// <summary>How long ago something happened, e.g. "just now", "7 min ago", "3 h ago".</summary>
    public static string Ago(DateTimeOffset value, DateTimeOffset? now = null)
    {
        var reference = now ?? DateTimeOffset.UtcNow;
        var elapsed = reference - value;

        if (elapsed < TimeSpan.Zero)
            elapsed = TimeSpan.Zero;

        if (elapsed.TotalSeconds < 90)
            return "just now";

        if (elapsed.TotalMinutes < 60)
            return Plural((int)elapsed.TotalMinutes, "min") + " ago";

        if (elapsed.TotalHours < 24)
            return Plural((int)elapsed.TotalHours, "hour") + " ago";

        if (elapsed.TotalDays < 7)
            return Plural((int)elapsed.TotalDays, "day") + " ago";

        return value.UtcDateTime.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>How long something lasted, e.g. "45 min", "6 h".</summary>
    public static string For(double minutes)
    {
        if (minutes < 1)
            return "under a minute";

        if (minutes < 60)
            return Plural((int)minutes, "min");

        if (minutes < 60 * 24)
            return Plural((int)(minutes / 60), "hour");

        return Plural((int)(minutes / (60 * 24)), "day");
    }

    private static string Plural(int count, string unit) =>
        count == 1 ? $"1 {unit}" : $"{count} {unit}s";
}
