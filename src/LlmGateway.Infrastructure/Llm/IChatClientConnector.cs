using Microsoft.Extensions.AI;

namespace LlmGateway.Infrastructure.Llm;

/// <summary>
/// Builds a Microsoft.Extensions.AI <see cref="IChatClient"/> for one family of providers.
/// This is the only place where an SDK may be referenced. Add a provider family by
/// implementing this interface over the SDK's own <c>IChatClient</c> adapter and registering it.
/// </summary>
public interface IChatClientConnector
{
    /// <summary>Value used in <see cref="LlmProviderConnection.Connector"/>.</summary>
    string Name { get; }

    IChatClient CreateClient(LlmProviderConnection connection, HttpClient httpClient);

    /// <summary>The upstream HTTP status carried by an SDK exception, or <see langword="null"/> if it has none.</summary>
    int? GetStatusCode(Exception exception);
}
