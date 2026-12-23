using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>Answers visitor questions about trending topics and the site.</summary>
public interface IChatBotService
{
    Task<ChatResponse> AnswerAsync(string? message, CancellationToken ct = default);
}
