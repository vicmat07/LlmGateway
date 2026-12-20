using LlmGateway.Domain.Exceptions;

namespace LlmGateway.Domain.ValueObjects;

/// <summary>Price per one million tokens, split by direction.</summary>
public sealed record ModelPricing
{
    private const decimal TokensPerUnit = 1_000_000m;

    public ModelPricing(decimal inputPricePerMillion, decimal outputPricePerMillion, string currency = Money.DefaultCurrency)
    {
        if (inputPricePerMillion < 0 || outputPricePerMillion < 0)
        {
            throw new DomainException("Model prices cannot be negative.");
        }

        InputPricePerMillion = inputPricePerMillion;
        OutputPricePerMillion = outputPricePerMillion;
        Currency = currency;
    }

    public decimal InputPricePerMillion { get; }

    public decimal OutputPricePerMillion { get; }

    public string Currency { get; }

    public Money CalculateCost(TokenUsage usage)
    {
        ArgumentNullException.ThrowIfNull(usage);

        var amount = (usage.InputTokens * InputPricePerMillion / TokensPerUnit)
                   + (usage.OutputTokens * OutputPricePerMillion / TokensPerUnit);

        return new Money(amount, Currency);
    }
}
