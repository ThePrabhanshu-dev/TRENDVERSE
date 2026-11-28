using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Tests;

/// <summary>Handler that replays a canned response (or throws) for every request.</summary>
internal sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;

    public List<Uri> Requests { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        return Task.FromResult(_responder(request));
    }
}

internal sealed class StubHttpClientFactory : IHttpClientFactory
{
    private readonly HttpMessageHandler _handler;

    public StubHttpClientFactory(HttpMessageHandler handler) => _handler = handler;

    public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
}

public class GdeltServiceTests
{
    private static GdeltService Create(HttpMessageHandler handler) =>
        new(new StubHttpClientFactory(handler), NullLogger<GdeltService>.Instance);

    private static HttpResponseMessage Json(string payload) =>
        new(HttpStatusCode.OK) { Content = new StringContent(payload, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task SearchAsync_ReturnsTheArticlesPublishedInTheResponse()
    {
        const string payload = """
            {
              "articles": [
                {
                  "title": "  Cricket final  ",
                  "url": " https://example.com/a ",
                  "domain": "example.com",
                  "language": "English",
                  "socialimage": "https://example.com/i.jpg",
                  "seendate": "20240101T100000Z"
                }
              ]
            }
            """;

        var handler = new StubHttpHandler(_ => Json(payload));

        var article = Assert.Single(await Create(handler).SearchAsync("cricket"));

        Assert.Equal("Cricket final", article.Title);
        Assert.Equal("https://example.com/a", article.Url);
        Assert.Equal("example.com", article.Domain);
        Assert.Equal("English", article.Language);
        Assert.Equal("https://example.com/i.jpg", article.ImageUrl);
        Assert.Equal(new DateTimeOffset(2024, 1, 1, 10, 0, 0, TimeSpan.Zero), article.PublishedAt);
    }

    [Fact]
    public async Task SearchAsync_ClampsTheRequestedRecordCountAndEscapesTheQuery()
    {
        var handler = new StubHttpHandler(_ => Json("{\"articles\":[]}"));

        await Create(handler).SearchAsync("a b&c", 500);

        var url = Assert.Single(handler.Requests).AbsoluteUri;
        Assert.Contains("maxrecords=50", url);
        Assert.Contains("a%20b%26c", url);
    }

    [Fact]
    public async Task SearchAsync_SkipsArticlesWithoutATitleOrUrl()
    {
        const string payload = """
            {
              "articles": [
                { "title": "No url", "domain": "example.com" },
                { "url": "https://example.com/b", "domain": "example.com" }
              ]
            }
            """;

        var handler = new StubHttpHandler(_ => Json(payload));

        Assert.Empty(await Create(handler).SearchAsync("cricket"));
    }

    [Fact]
    public async Task SearchAsync_AppliesTheDefaultDomainAndLanguageWhenTheApiOmitsThem()
    {
        const string payload = """
            { "articles": [ { "title": "Headline", "url": "https://example.com/b" } ] }
            """;

        var handler = new StubHttpHandler(_ => Json(payload));

        var article = Assert.Single(await Create(handler).SearchAsync("cricket"));

        Assert.Equal("GDELT", article.Domain);
        Assert.Equal("English", article.Language);
        Assert.Null(article.ImageUrl);
    }

    [Fact]
    public async Task SearchAsync_ReturnsNothingForAnEmptyQueryWithoutCallingTheApi()
    {
        var handler = new StubHttpHandler(_ => throw new InvalidOperationException("should not be called"));

        Assert.Empty(await Create(handler).SearchAsync("   "));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task SearchAsync_ReturnsNothingWhenTheResponseIsNotTheExpectedShape()
    {
        var handler = new StubHttpHandler(_ => Json("{\"unexpected\":true}"));

        Assert.Empty(await Create(handler).SearchAsync("cricket"));
    }

    [Fact]
    public async Task SearchAsync_SurfacesTransportFailuresToTheAggregator()
    {
        var handler = new StubHttpHandler(_ => throw new HttpRequestException("network down"));

        await Assert.ThrowsAsync<HttpRequestException>(() => Create(handler).SearchAsync("cricket"));
    }
}
