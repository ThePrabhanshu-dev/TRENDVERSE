using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>Tracks how many topics each category currently holds.</summary>
public interface ICategoryCountProvider
{
    IReadOnlyList<CategoryInfo> GetCategories();
    Task RefreshAsync(TrendingSnapshot snapshot, CancellationToken ct = default);
}

public sealed class CategoryCountProvider : ICategoryCountProvider
{
    private readonly ILogger<CategoryCountProvider> _logger;
    private int[] _counts = new int[CategoryCatalog.All.Count];

    public CategoryCountProvider(ILogger<CategoryCountProvider> logger) => _logger = logger;

    public IReadOnlyList<CategoryInfo> GetCategories()
    {
        var result = new List<CategoryInfo>(CategoryCatalog.All.Count);
        for (var i = 0; i < CategoryCatalog.All.Count; i++)
        {
            var source = CategoryCatalog.All[i];
            result.Add(new CategoryInfo
            {
                Slug = source.Slug,
                Name = source.Name,
                Description = source.Description,
                Icon = source.Icon,
                Gradient = source.Gradient,
                Accent = source.Accent,
                Glyph = source.Glyph,
                Intro = Content.CategoryContent.IntroFor(source.Slug),
                TopicCount = _counts[i]
            });
        }

        return result;
    }

    public Task RefreshAsync(TrendingSnapshot snapshot, CancellationToken ct = default)
    {
        _counts = CategoryCatalog.All
            .Select(c => snapshot.Topics.Count(t => string.Equals(t.CategorySlug, c.Slug, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        _logger.LogDebug("Category counts refreshed.");
        return Task.CompletedTask;
    }
}
