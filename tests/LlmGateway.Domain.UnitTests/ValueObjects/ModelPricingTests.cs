using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.UnitTests.ValueObjects;

public class ModelPricingTests
{
    [Fact]
    public void CalculateCost_prices_input_and_output_tokens_per_million()
    {
        var pricing = new ModelPricing(inputPricePerMillion: 2.50m, outputPricePerMillion: 10m);

        var cost = pricing.CalculateCost(new TokenUsage(inputTokens: 1_000, outputTokens: 500));

        // 1,000 * 2.50 / 1M + 500 * 10 / 1M = 0.0025 + 0.005
        Assert.Equal(new Money(0.0075m), cost);
    }

    [Fact]
    public void TokenUsage_total_is_sum_of_input_and_output() =>
        Assert.Equal(15, new TokenUsage(10, 5).TotalTokens);
}
