using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

public interface INewsService
{
    Task<IReadOnlyList<NewsArticle>> GetLatestAsync(int count = 20, CancellationToken ct = default);
    Task<IReadOnlyList<NewsArticle>> GetByCategoryAsync(string categorySlug, int count = 20, CancellationToken ct = default);
}

/// <summary>
/// Read-model over the aggregated snapshot that exposes the latest trending stories.
/// </summary>
public sealed class NewsService : INewsService
{
    private readonly ITrendingService _trending;

    public NewsService(ITrendingService trending) => _trending = trending;

    public async Task<IReadOnlyList<NewsArticle>> GetLatestAsync(int count = 20, CancellationToken ct = default)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct).ConfigureAwait(false);
        return snapshot.Articles.Take(Math.Clamp(count, 1, 100)).ToList();
    }

    public async Task<IReadOnlyList<NewsArticle>> GetByCategoryAsync(string categorySlug, int count = 20, CancellationToken ct = default)
    {
        var snapshot = await _trending.GetSnapshotAsync(ct).ConfigureAwait(false);
        return snapshot.Articles
            .Where(a => string.Equals(a.CategorySlug, categorySlug, StringComparison.OrdinalIgnoreCase))
            .Take(Math.Clamp(count, 1, 100))
            .ToList();
    }
}
