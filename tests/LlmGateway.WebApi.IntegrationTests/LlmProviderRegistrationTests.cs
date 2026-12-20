using LlmGateway.Application.Abstractions.Llm;
using LlmGateway.Infrastructure;
using LlmGateway.Infrastructure.Llm;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LlmGateway.WebApi.IntegrationTests;

public class LlmProviderRegistrationTests
{
    private static ServiceProvider BuildServices(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection()
            .AddLogging()
            .AddInfrastructure(configuration)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    [Fact]
    public void Configured_provider_resolves_case_insensitively_through_the_normalizing_pipeline()
    {
        using var services = BuildServices(new()
        {
            ["LlmProviders:Providers:ollama:Connector"] = "OpenAICompatible",
            ["LlmProviders:Providers:ollama:Endpoint"] = "http://localhost:11434/v1/",
        });
        using var scope = services.CreateScope();
        var resolver = scope.ServiceProvider.GetRequiredService<IChatClientResolver>();

        var client = resolver.Resolve("OLLAMA");

        Assert.IsType<ProviderErrorNormalizingChatClient>(client);
        Assert.Null(resolver.Resolve("not-configured"));
    }

    [Fact]
    public void Unknown_connector_fails_options_validation()
    {
        using var services = BuildServices(new()
        {
            ["LlmProviders:Providers:mystery:Connector"] = "DoesNotExist",
        });

        var ex = Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IOptions<LlmProvidersOptions>>().Value);

        Assert.Contains("DoesNotExist", ex.Message, StringComparison.Ordinal);
    }
}
