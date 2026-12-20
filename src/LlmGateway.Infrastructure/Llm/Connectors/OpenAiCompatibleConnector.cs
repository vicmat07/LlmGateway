using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using OpenAI;

namespace LlmGateway.Infrastructure.Llm.Connectors;

/// <summary>
/// Any endpoint that speaks the OpenAI Chat Completions protocol: OpenAI, Azure OpenAI (v1 endpoint),
/// Ollama, vLLM, LM Studio, OpenRouter, Groq, and the OpenAI-compatible endpoints of Gemini and Anthropic.
/// Uses the official OpenAI SDK through its Microsoft.Extensions.AI adapter.
/// </summary>
internal sealed class OpenAiCompatibleConnector : IChatClientConnector
{
    public const string ConnectorName = "OpenAICompatible";

    // The model is chosen per request through ChatOptions.ModelId; this only fills the SDK's required argument.
    private const string PlaceholderModel = "unspecified";

    // The SDK requires a credential; self-hosted servers usually ignore it.
    private const string PlaceholderApiKey = "unused";

    public string Name => ConnectorName;

    public IChatClient CreateClient(LlmProviderConnection connection, HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(httpClient);

        var options = new OpenAIClientOptions
        {
            Transport = new HttpClientPipelineTransport(httpClient),
            NetworkTimeout = httpClient.Timeout,
            RetryPolicy = new ClientRetryPolicy(connection.MaxRetries),
        };

        if (connection.Endpoint is not null)
        {
            options.Endpoint = connection.Endpoint;
        }

        var credential = new ApiKeyCredential(string.IsNullOrEmpty(connection.ApiKey) ? PlaceholderApiKey : connection.ApiKey);

        return new OpenAIClient(credential, options).GetChatClient(PlaceholderModel).AsIChatClient();
    }

    public int? GetStatusCode(Exception exception) =>
        exception is ClientResultException { Status: > 0 } result ? result.Status : null;
}
