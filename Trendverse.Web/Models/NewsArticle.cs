namespace Trendverse.Web.Models;

/// <summary>
/// A raw news article, used by the "Latest Trending Stories" section and the news API.
/// </summary>
public sealed class NewsArticle
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required string Source { get; init; }
    public required string Url { get; init; }
    public required string Category { get; init; }
    public required string CategorySlug { get; init; }
    public DateTimeOffset PublishedAt { get; init; }
    public string? ImageUrl { get; init; }
    public bool IsLive { get; init; } = true;
}
