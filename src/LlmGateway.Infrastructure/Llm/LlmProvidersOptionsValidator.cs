using Microsoft.Extensions.Options;

namespace LlmGateway.Infrastructure.Llm;

internal sealed class LlmProvidersOptionsValidator(IEnumerable<IChatClientConnector> connectors)
    : IValidateOptions<LlmProvidersOptions>
{
    public ValidateOptionsResult Validate(string? name, LlmProvidersOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var known = connectors.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var failures = options.Providers
            .Where(p => !known.Contains(p.Value.Connector))
            .Select(p => $"{LlmProvidersOptions.SectionName}:Providers:{p.Key}:Connector '{p.Value.Connector}' is unknown. Known connectors: {string.Join(", ", known)}.")
            .ToList();

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
