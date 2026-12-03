using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model for a single explainer article.</summary>
public sealed class ExplainerShowViewModel
{
    /// <summary>The article being shown.</summary>
    public required Explainer Explainer { get; init; }

    /// <summary>A few other articles, for internal linking.</summary>
    public IReadOnlyList<Explainer> Related { get; init; } = Array.Empty<Explainer>();

    /// <summary>Category list used by the sidebar.</summary>
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
}
