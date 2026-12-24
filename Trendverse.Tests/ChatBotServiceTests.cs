using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

/// <summary>
/// Covers the local-by-default chat bot and the optional OpenAI-compatible AI model that is
/// switched on with <c>Chat:ApiKey</c>.
/// </summary>
public class ChatBotServiceTests
{
    private static ChatBotService Create(
        string apiKey = "",
        IHttpClientFactory? factory = null) =>
        new(
            new StubTrendingService(),
            Options.Create(new ContactOptions { OwnerName = "Owner", Email = "owner@example.com" }),
            Options.Create(new ChatOptions
            {
                ApiKey = apiKey,
                BaseUrl = "https://ai.example/v1",
                Model = "test-model",
                TimeoutSeconds = 10
            }),
            factory);

    [Fact]
    public async Task NoKey_UnmatchedQuestion_UsesLocalFallback_AndMakesNoHttpCall()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, "{}");
        var bot = Create(factory: new FakeHttpClientFactory(handler));

        var response = await bot.AnswerAsync("Explain why the sky is blue");

        Assert.Contains("I do not call an external AI model", response.Reply);
        Assert.Equal(0, handler.Calls);
        Assert.Empty(response.Topics);
    }

    [Fact]
    public async Task WithKey_UnmatchedQuestion_UsesModelReply()
    {
        var handler = new RecordingHandler(
            HttpStatusCode.OK,
            "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"The sky looks blue because air scatters blue light.\"}}]}");
        var bot = Create(apiKey: "test-key", factory: new FakeHttpClientFactory(handler));

        var response = await bot.AnswerAsync("Explain why the sky is blue");

        Assert.Equal("The sky looks blue because air scatters blue light.", response.Reply);
        Assert.Equal(1, handler.Calls);
        Assert.Equal("Bearer", handler.LastRequest!.Headers.Authorization!.Scheme);
        Assert.Equal("test-key", handler.LastRequest.Headers.Authorization.Parameter);
        Assert.Equal("https://ai.example/v1/chat/completions", handler.LastRequest.RequestUri!.ToString());
        Assert.Contains("\"model\":\"test-model\"", handler.LastBody);
        Assert.Contains("Explain why the sky is blue", handler.LastBody);
        Assert.Contains("/trending", handler.LastBody);
    }

    [Fact]
    public async Task WithKey_ModelFailure_FallsBackToLocalText()
    {
        var handler = new RecordingHandler(HttpStatusCode.InternalServerError, "{}");
        var bot = Create(apiKey: "test-key", factory: new FakeHttpClientFactory(handler));

        var response = await bot.AnswerAsync("Explain why the sky is blue");

        Assert.Contains("AI model did not answer", response.Reply);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task WithKey_SiteQuestions_StayLocal_AndMakeNoHttpCall()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, "{}");
        var bot = Create(apiKey: "test-key", factory: new FakeHttpClientFactory(handler));

        var response = await bot.AnswerAsync("how can I contact the owner?");

        Assert.Contains("owner@example.com", response.Reply);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task WithKey_Greeting_MentionsTheAiModel()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, "{}");
        var bot = Create(apiKey: "test-key", factory: new FakeHttpClientFactory(handler));

        var response = await bot.AnswerAsync("hello");

        Assert.Contains("AI model", response.Reply);
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public FakeHttpClientFactory(HttpMessageHandler handler) => _handler = handler;

        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public RecordingHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        public int Calls { get; private set; }

        public HttpRequestMessage? LastRequest { get; private set; }

        public string LastBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            LastRequest = request;
            LastBody = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            };
        }
    }
}
