using LlmGateway.Domain.Common;
using LlmGateway.Domain.Exceptions;
using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.Providers;

/// <summary>
/// A model offered by a provider. <see cref="Alias"/> is the gateway-wide name clients request
/// (e.g. "gpt-4o"); several providers may expose the same alias, which enables failover.
/// </summary>
public sealed class ProviderModel : Entity
{
    private ProviderModel()
    {
    }

    private ProviderModel(Guid id, Guid providerId, string alias, string upstreamName, ModelPricing pricing, int contextWindow)
        : base(id)
    {
        ProviderId = providerId;
        Alias = alias;
        UpstreamName = upstreamName;
        Pricing = pricing;
        ContextWindow = contextWindow;
        IsEnabled = true;
    }

    public Guid ProviderId { get; private init; }

    public LlmProvider Provider { get; private set; } = null!;

    public string Alias { get; private set; } = null!;

    /// <summary>The model identifier sent to the upstream provider.</summary>
    public string UpstreamName { get; private set; } = null!;

    public ModelPricing Pricing { get; private set; } = null!;

    public int ContextWindow { get; private set; }

    public bool IsEnabled { get; private set; }

    internal static ProviderModel Create(Guid providerId, string alias, string upstreamName, ModelPricing pricing, int contextWindow)
    {
        if (string.IsNullOrWhiteSpace(alias))
        {
            throw new DomainException("Model alias is required.");
        }

        if (string.IsNullOrWhiteSpace(upstreamName))
        {
            throw new DomainException("Upstream model name is required.");
        }

        ArgumentNullException.ThrowIfNull(pricing);

        if (contextWindow <= 0)
        {
            throw new DomainException("Context window must be positive.");
        }

        return new ProviderModel(Guid.CreateVersion7(), providerId, alias.Trim(), upstreamName.Trim(), pricing, contextWindow);
    }

    public void UpdatePricing(ModelPricing pricing) =>
        Pricing = pricing ?? throw new DomainException("Pricing is required.");

    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;
}
