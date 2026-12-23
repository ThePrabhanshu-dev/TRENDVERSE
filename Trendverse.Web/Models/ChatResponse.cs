namespace Trendverse.Web.Models;

/// <summary>Reply produced by the TRENDVERSE AI chat assistant.</summary>
public sealed class ChatResponse
{
    public required string Reply { get; init; }
    public IReadOnlyList<ChatTopicRef> Topics { get; init; } = Array.Empty<ChatTopicRef>();
    public IReadOnlyList<string> Suggestions { get; init; } = Array.Empty<string>();
    public bool IsLive { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
}
