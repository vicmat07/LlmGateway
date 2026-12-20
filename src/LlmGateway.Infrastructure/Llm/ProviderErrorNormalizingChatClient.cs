using LlmGateway.Application.Abstractions.Llm;
using LlmGateway.Domain.Common;
using Microsoft.Extensions.AI;

namespace LlmGateway.Infrastructure.Llm;

/// <summary>
/// Outermost middleware of every provider pipeline: turns SDK-specific exceptions into
/// <see cref="LlmProviderException"/> so routing and failover stay provider-agnostic.
/// </summary>
/// <remarks>Streaming is passed through untouched until the gateway exposes a streaming endpoint.</remarks>
internal sealed class ProviderErrorNormalizingChatClient(IChatClient innerClient, IChatClientConnector connector)
    : DelegatingChatClient(innerClient)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.GetResponseAsync(messages, options, cancellationToken);
        }
        catch (Exception ex) when (ex is not LlmProviderException && !IsCallerCancellation(ex, cancellationToken))
        {
            throw new LlmProviderException(Classify(ex, connector.GetStatusCode(ex)), ex);
        }
    }

    internal static Error Classify(Exception exception, int? statusCode)
    {
        statusCode ??= (int?)(exception as HttpRequestException)?.StatusCode;

        return statusCode switch
        {
            429 => Error.TooManyRequests("Provider.RateLimited", "The provider rate-limited the request."),
            400 or 413 or 422 => Error.Validation("Provider.BadRequest", "The provider rejected the request."),
            401 or 403 => Error.Unavailable("Provider.Unauthorized", "The gateway's credentials were rejected by the provider."),
            { } status => Error.Unavailable("Provider.Error", $"The provider returned HTTP {status}."),
            null when exception is TimeoutException or OperationCanceledException =>
                Error.Unavailable("Provider.Timeout", "The provider did not respond in time."),
            null when exception is HttpRequestException =>
                Error.Unavailable("Provider.Unreachable", "The provider could not be reached."),
            null => Error.Unavailable("Provider.Error", "The provider call failed."),
        };
    }

    private static bool IsCallerCancellation(Exception exception, CancellationToken cancellationToken) =>
        exception is OperationCanceledException && cancellationToken.IsCancellationRequested;
}
