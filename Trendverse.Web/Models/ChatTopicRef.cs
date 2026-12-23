namespace Trendverse.Web.Models;

/// <summary>A trending topic referenced in a chat reply, so the client can render a link card.</summary>
public sealed class ChatTopicRef
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Url { get; init; }
    public required string Category { get; init; }
    public required string CategorySlug { get; init; }

    public static ChatTopicRef From(TrendingTopic topic) => new()
    {
        Id = topic.Id,
        Title = topic.Title,
        Url = $"/topic/{Uri.EscapeDataString(topic.Id)}",
        Category = topic.Category,
        CategorySlug = topic.CategorySlug
    };
}
