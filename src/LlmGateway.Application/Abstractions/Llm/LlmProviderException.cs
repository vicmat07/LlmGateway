using LlmGateway.Domain.Common;

namespace LlmGateway.Application.Abstractions.Llm;

/// <summary>
/// An upstream failure translated into gateway terms. Resolved <see cref="Microsoft.Extensions.AI.IChatClient"/>s
/// throw this instead of SDK-specific exceptions, so routing can decide on failover without knowing the provider.
/// </summary>
public sealed class LlmProviderException : Exception
{
    public LlmProviderException()
        : this(Error.Unavailable("Provider.Error", "The provider call failed."))
    {
    }

    public LlmProviderException(string message)
        : this(Error.Unavailable("Provider.Error", message))
    {
    }

    public LlmProviderException(string message, Exception innerException)
        : this(Error.Unavailable("Provider.Error", message), innerException)
    {
    }

    public LlmProviderException(Error error, Exception? innerException = null)
        : base(error?.Description, innerException) =>
        Error = error ?? throw new ArgumentNullException(nameof(error));

    public Error Error { get; }

    /// <summary>True when another provider may succeed (outage, timeout, rate limit, bad credentials).</summary>
    public bool IsTransient => Error.Type is ErrorType.Unavailable or ErrorType.TooManyRequests;
}
