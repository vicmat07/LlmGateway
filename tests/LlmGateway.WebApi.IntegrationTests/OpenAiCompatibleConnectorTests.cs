using System.Net;
using System.Text;
using LlmGateway.Application.Abstractions.Llm;
using LlmGateway.Domain.Common;
using LlmGateway.Infrastructure.Llm;
using LlmGateway.Infrastructure.Llm.Connectors;
using Microsoft.Extensions.AI;

namespace LlmGateway.WebApi.IntegrationTests;

/// <summary>Runs the real connector pipeline against a stubbed HTTP endpoint (no network, no Docker).</summary>
public class OpenAiCompatibleConnectorTests
{
    private const string SuccessBody = """
        {
          "id": "chatcmpl-1", "object": "chat.completion", "created": 1, "model": "llama3.2",
          "choices": [{ "index": 0, "message": { "role": "assistant", "content": "Hello!" }, "finish_reason": "stop" }],
          "usage": { "prompt_tokens": 12, "completion_tokens": 3, "total_tokens": 15 }
        }
        """;

    private static (IChatClient Client, StubHandler Handler) CreateClient(HttpStatusCode status, string body)
    {
        var handler = new StubHandler(status, body);
        var connector = new OpenAiCompatibleConnector();
        var inner = connector.CreateClient(
            new LlmProviderConnection { Connector = connector.Name, Endpoint = new Uri("http://ollama.test/v1/") },
            new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(5) });

        return (new ProviderErrorNormalizingChatClient(inner, connector), handler);
    }

    [Fact]
    public async Task Sends_requested_model_and_maps_text_and_usage()
    {
        var (client, handler) = CreateClient(HttpStatusCode.OK, SuccessBody);

        var response = await client.GetResponseAsync("Hi", new ChatOptions { ModelId = "llama3.2" });

        Assert.Equal("Hello!", response.Text);
        Assert.Equal(12, response.Usage?.InputTokenCount);
        Assert.Equal(3, response.Usage?.OutputTokenCount);
        Assert.Equal(new Uri("http://ollama.test/v1/chat/completions"), handler.LastRequestUri);
        Assert.Contains("\"model\":\"llama3.2\"", handler.LastRequestBody, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, ErrorType.TooManyRequests, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, ErrorType.Unavailable, true)]
    [InlineData(HttpStatusCode.Unauthorized, ErrorType.Unavailable, true)]
    [InlineData(HttpStatusCode.BadRequest, ErrorType.Validation, false)]
    public async Task Upstream_errors_become_provider_exceptions(HttpStatusCode status, ErrorType expectedType, bool transient)
    {
        var (client, _) = CreateClient(status, """{ "error": { "message": "nope" } }""");

        var ex = await Assert.ThrowsAsync<LlmProviderException>(() => client.GetResponseAsync("Hi", new ChatOptions { ModelId = "m" }));

        Assert.Equal(expectedType, ex.Error.Type);
        Assert.Equal(transient, ex.IsTransient);
    }

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public Uri? LastRequestUri { get; private set; }

        public string LastRequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            LastRequestBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
