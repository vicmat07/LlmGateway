using LlmGateway.Domain.Exceptions;
using LlmGateway.Domain.Providers;
using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.UnitTests.Providers;

public class LlmProviderTests
{
    private static LlmProvider CreateProvider() =>
        LlmProvider.Create("openai", priority: 0);

    [Fact]
    public void AddModel_links_model_to_provider()
    {
        var provider = CreateProvider();

        var model = provider.AddModel("gpt-4o", "gpt-4o-2024-08-06", new ModelPricing(2.5m, 10m), 128_000);

        Assert.Equal(provider.Id, model.ProviderId);
        Assert.Contains(model, provider.Models);
    }

    [Fact]
    public void AddModel_rejects_duplicate_alias()
    {
        var provider = CreateProvider();
        provider.AddModel("gpt-4o", "gpt-4o", new ModelPricing(1m, 1m), 1_000);

        Assert.Throws<DomainException>(() => provider.AddModel("GPT-4o", "gpt-4o", new ModelPricing(1m, 1m), 1_000));
    }

    [Fact]
    public void Create_rejects_negative_priority() =>
        Assert.Throws<DomainException>(() => LlmProvider.Create("local", priority: -1));
}
