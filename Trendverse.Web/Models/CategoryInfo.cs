namespace Trendverse.Web.Models;

/// <summary>
/// A trending category (AI, Cricket, Bollywood, ...) shown on the homepage grid.
/// </summary>
public sealed class CategoryInfo
{
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Icon { get; init; }
    public required string Gradient { get; init; }
    public required string Accent { get; init; }
    public required string Glyph { get; init; }
    public int TopicCount { get; set; }
}
