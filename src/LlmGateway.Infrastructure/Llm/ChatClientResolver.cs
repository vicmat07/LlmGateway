using LlmGateway.Application.Abstractions.Llm;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LlmGateway.Infrastructure.Llm;

internal sealed class ChatClientResolver(IServiceProvider services, IOptions<LlmProvidersOptions> options) : IChatClientResolver
{
    public IChatClient? Resolve(string providerName)
    {
        var key = options.Value.Providers.Keys
            .FirstOrDefault(k => string.Equals(k, providerName, StringComparison.OrdinalIgnoreCase));

        return key is null ? null : services.GetKeyedService<IChatClient>(key);
    }
}
