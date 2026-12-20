using LlmGateway.Domain.Common;
using LlmGateway.Domain.Exceptions;
using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.Providers;

/// <summary>
/// An upstream LLM endpoint the gateway can route to. How to reach it (connector, endpoint, credentials)
/// is configuration, keyed by <see cref="Name"/>; the domain only knows routing and pricing.
/// </summary>
public sealed class LlmProvider : Entity
{
    private readonly List<ProviderModel> _models = [];

    private LlmProvider()
    {
    }

    private LlmProvider(Guid id, string name, int priority)
        : base(id)
    {
        Name = name;
        Priority = priority;
        IsEnabled = true;
    }

    /// <summary>Unique name; also the key of the provider's connection in configuration.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Lower value is tried first when several providers serve the same model.</summary>
    public int Priority { get; private set; }

    public bool IsEnabled { get; private set; }

    public IReadOnlyCollection<ProviderModel> Models => _models.AsReadOnly();

    public static LlmProvider Create(string name, int priority)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Provider name is required.");
        }

        if (priority < 0)
        {
            throw new DomainException("Provider priority cannot be negative.");
        }

        return new LlmProvider(Guid.CreateVersion7(), name.Trim(), priority);
    }

    public ProviderModel AddModel(string alias, string upstreamName, ModelPricing pricing, int contextWindow)
    {
        if (_models.Any(m => string.Equals(m.Alias, alias, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Provider '{Name}' already exposes model alias '{alias}'.");
        }

        var model = ProviderModel.Create(Id, alias, upstreamName, pricing, contextWindow);
        _models.Add(model);
        return model;
    }

    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;

    public void ChangePriority(int priority)
    {
        if (priority < 0)
        {
            throw new DomainException("Provider priority cannot be negative.");
        }

        Priority = priority;
    }
}
