namespace Trendverse.Web.Services.Core;

/// <summary>
/// Optional real AI model for the TRENDVERSE chat assistant. The model is an
/// OpenAI-compatible chat-completions endpoint (OpenAI, Groq, OpenRouter, BytePlus ModelArk, ...).
/// <para>
/// Off by default: when <see cref="ApiKey"/> is empty the local <see cref="ChatBotService"/>
/// answers everything from live TRENDVERSE data. Set the key through the environment variable
/// <c>Chat__ApiKey</c> to turn the model on. Every value stays on the server and is never sent
/// to the browser.
/// </para>
/// </summary>
public sealed class ChatOptions
{
    public const string DefaultBaseUrl = "https://api.openai.com/v1";
    public const string DefaultModel = "gpt-4o-mini";

    /// <summary>API key for the model provider. Empty means "local bot only".</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Base URL of an OpenAI-compatible API, without <c>/chat/completions</c>.</summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>Model name understood by the provider.</summary>
    public string Model { get; set; } = DefaultModel;

    /// <summary>How long to wait for the model before using the local answer.</summary>
    public int TimeoutSeconds { get; set; } = 20;

    /// <summary>
    /// How many <c>POST /api/chat</c> requests one visitor IP address may send per minute.
    /// Keeps a single visitor from burning the owner's AI credits. Clamped to 1-240.
    /// </summary>
    public int RateLimitPerMinute { get; set; } = 10;

    /// <summary>
    /// How many visitor addresses the chat rate limiter keeps in memory at once. When the cap
    /// is reached, expired windows and then the oldest tracked visitors are dropped. Clamped to
    /// 100-1000000.
    /// </summary>
    public int RateLimitMaxClients { get; set; } = 10_000;

    /// <summary>True when a key is configured.</summary>
    public bool IsEnabled => !string.IsNullOrWhiteSpace(ApiKey);
}
