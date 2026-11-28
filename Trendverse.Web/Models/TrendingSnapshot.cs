namespace Trendverse.Web.Models;

/// <summary>
/// Lightweight status envelope returned by the public API endpoints.
/// </summary>
public sealed class TrendingSnapshot
{
    public required IReadOnlyList<TrendingTopic> Topics { get; init; }
    public required IReadOnlyList<NewsArticle> Articles { get; init; }
    public required DateTimeOffset GeneratedAt { get; init; }
    public required bool IsLive { get; init; }
    public required IReadOnlyList<string> LiveSources { get; init; }
    public IReadOnlyList<string> FailedSources { get; init; } = Array.Empty<string>();
    public string? Message { get; init; }
}
