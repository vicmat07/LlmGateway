using Microsoft.Extensions.AI;

namespace LlmGateway.Application.Abstractions.Llm;

/// <summary>Looks up the configured <see cref="IChatClient"/> for a provider by its name.</summary>
public interface IChatClientResolver
{
    IChatClient? Resolve(string providerName);
}
