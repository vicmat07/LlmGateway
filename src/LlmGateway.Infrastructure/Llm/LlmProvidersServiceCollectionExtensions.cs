using LlmGateway.Application.Abstractions.Llm;
using LlmGateway.Application.Common.Diagnostics;
using LlmGateway.Infrastructure.Llm.Connectors;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LlmGateway.Infrastructure.Llm;

internal static class LlmProvidersServiceCollectionExtensions
{
    /// <summary>
    /// Registers one keyed <see cref="IChatClient"/> per configured provider, each built by its connector and wrapped in
    /// Microsoft.Extensions.AI middleware: error normalization (outermost), OpenTelemetry, then logging.
    /// </summary>
    public static IServiceCollection AddLlmProviders(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(LlmProvidersOptions.SectionName);

        services.AddOptions<LlmProvidersOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<LlmProvidersOptions>, LlmProvidersOptionsValidator>();

        services.AddSingleton<IChatClientConnector, OpenAiCompatibleConnector>();
        services.AddScoped<IChatClientResolver, ChatClientResolver>();

        var providerNames = section.GetSection("Providers").GetChildren().Select(c => c.Key);
        foreach (var providerName in providerNames)
        {
            var httpClientName = $"llm-provider:{providerName}";

            services.AddHttpClient(httpClientName, (sp, client) =>
                client.Timeout = sp.GetRequiredService<IOptions<LlmProvidersOptions>>().Value.RequestTimeout);

            // Scoped so each request gets an HttpClient from IHttpClientFactory, which rotates handlers safely.
            services
                .AddKeyedChatClient(
                    providerName,
                    sp =>
                    {
                        var connection = sp.GetRequiredService<IOptions<LlmProvidersOptions>>().Value.Providers[providerName];
                        var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient(httpClientName);
                        return GetConnector(sp, connection).CreateClient(connection, httpClient);
                    },
                    ServiceLifetime.Scoped)
                .Use((inner, sp) =>
                {
                    var connection = sp.GetRequiredService<IOptions<LlmProvidersOptions>>().Value.Providers[providerName];
                    return new ProviderErrorNormalizingChatClient(inner, GetConnector(sp, connection));
                })
                .UseOpenTelemetry(sourceName: GatewayTelemetry.SourceName)
                .UseLogging();
        }

        return services;
    }

    private static IChatClientConnector GetConnector(IServiceProvider sp, LlmProviderConnection connection) =>
        sp.GetServices<IChatClientConnector>()
            .First(c => string.Equals(c.Name, connection.Connector, StringComparison.OrdinalIgnoreCase));
}
