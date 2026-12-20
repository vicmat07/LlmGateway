using System.ComponentModel.DataAnnotations;

namespace LlmGateway.Infrastructure.Llm;

public sealed class LlmProvidersOptions
{
    public const string SectionName = "LlmProviders";

    [Range(typeof(TimeSpan), "00:00:01", "00:10:00")]
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(100);

    /// <summary>Connections keyed by provider name (matches <c>LlmProvider.Name</c> in the database).</summary>
    public Dictionary<string, LlmProviderConnection> Providers { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>How to reach one provider. Keep <see cref="ApiKey"/> in user secrets or a vault, never in appsettings.</summary>
public sealed class LlmProviderConnection
{
    /// <summary>Name of the <see cref="IChatClientConnector"/> that builds the client, e.g. <c>OpenAICompatible</c>.</summary>
    public string Connector { get; set; } = string.Empty;

    public Uri? Endpoint { get; set; }

    public string? ApiKey { get; set; }

    /// <summary>Retries inside one provider before the gateway fails over to the next. Defaults to none.</summary>
    [Range(0, 5)]
    public int MaxRetries { get; set; }
}
