using Trendverse.Web.Models;

namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model for the explainer library index.</summary>
public sealed class ExplainerIndexViewModel
{
    /// <summary>Every published explainer.</summary>
    public IReadOnlyList<Explainer> Explainers { get; init; } = Array.Empty<Explainer>();

    /// <summary>Category list used by the sidebar filter.</summary>
    public IReadOnlyList<CategoryInfo> Categories { get; init; } = Array.Empty<CategoryInfo>();
}
