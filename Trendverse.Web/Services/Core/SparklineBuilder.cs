using System.Globalization;
using System.Text;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Renders the observation history of a story as a tiny inline SVG chart.
/// <para>
/// The sparkline is drawn from TRENDVERSE's own observations, which is what makes it
/// original: no upstream source publishes the shape of a story over time. Rank is used
/// when the sources publish one (a lower position number is drawn higher); otherwise the
/// number of publishers carrying the story is used.
/// </para>
/// </summary>
public static class SparklineBuilder
{
    /// <summary>How many of the most recent observations are drawn.</summary>
    public const int MaxPoints = 24;

    /// <summary>
    /// Builds the SVG markup, or an empty string when there is not enough history to draw
    /// a line. The result contains numbers only, so it is safe to emit with
    /// <c>Html.Raw</c>.
    /// </summary>
    public static string Build(IReadOnlyList<TrendObservation>? observations, int width = 120, int height = 32)
    {
        if (observations is null || observations.Count < 2)
            return string.Empty;

        var window = observations.Count > MaxPoints
            ? observations.Skip(observations.Count - MaxPoints).ToList()
            : observations.ToList();

        var ranks = window.Where(o => o.Rank.HasValue).Select(o => o.Rank!.Value).ToList();
        var values = ranks.Count >= 2
            ? ranks.Select(r => (double)-r).ToList()   // lower rank number = better = drawn higher
            : window.Select(o => (double)o.SourceCount).ToList();

        if (values.Count < 2)
            return string.Empty;

        var min = values.Min();
        var max = values.Max();
        var range = max - min;

        var padding = 3.0;
        var innerWidth = Math.Max(1, width - padding * 2);
        var innerHeight = Math.Max(1, height - padding * 2);

        var points = new List<string>(values.Count);
        for (var i = 0; i < values.Count; i++)
        {
            var x = padding + innerWidth * i / (values.Count - 1);
            var normalized = range <= 0 ? 0.5 : (values[i] - min) / range;
            var y = padding + innerHeight * (1 - normalized);
            points.Add(Format(x) + " " + Format(y));
        }

        var line = string.Join(" ", points);
        var area = $"M{Format(padding)} {Format(height - padding)} L{line} L{Format(width - padding)} {Format(height - padding)} Z";

        var sb = new StringBuilder();
        sb.Append("<svg class=\"tv-spark\" viewBox=\"0 0 ").Append(width).Append(' ').Append(height)
          .Append("\" width=\"").Append(width).Append("\" height=\"").Append(height)
          .Append("\" preserveAspectRatio=\"none\" aria-hidden=\"true\" focusable=\"false\">")
          .Append("<path class=\"tv-spark__area\" d=\"").Append(area).Append("\"/>")
          .Append("<polyline class=\"tv-spark__line\" points=\"").Append(line).Append("\"/>")
          .Append("</svg>");

        return sb.ToString();
    }

    private static string Format(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
