using Trendverse.Web.Models;

namespace Trendverse.Web.Services;

/// <summary>Result of a keyword / category search.</summary>
public sealed record SearchResult(
    IReadOnlyList<TrendingTopic> Results,
    int TotalCount,
    bool IsLive,
    DateTimeOffset GeneratedAt);

public interface ITrendingService
{
    Task<TrendingSnapshot> GetSnapshotAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TrendingTopic>> GetTopAsync(int count = 10, CancellationToken ct = default);
    Task<IReadOnlyList<TrendingTopic>> GetByCategoryAsync(string categorySlug, CancellationToken ct = default);
    Task<IReadOnlyList<TrendingTopic>> GetPopularAsync(int count = 10, CancellationToken ct = default);
    Task<SearchResult> SearchAsync(string? query, string? categorySlug, string? sort, CancellationToken ct = default);
    Task<TrendingTopic?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<TrendingTopic>> GetRelatedAsync(TrendingTopic topic, int count = 6, CancellationToken ct = default);
}
