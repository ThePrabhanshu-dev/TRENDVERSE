namespace Trendverse.Web.Models;

/// <summary>Body of a chat request sent to <c>POST /api/chat</c>.</summary>
public sealed class ChatRequest
{
    /// <summary>The visitor's question. Length is capped by the chat service.</summary>
    public string? Message { get; set; }
}
