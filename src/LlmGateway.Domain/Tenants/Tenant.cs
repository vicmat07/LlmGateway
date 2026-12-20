using LlmGateway.Domain.Common;
using LlmGateway.Domain.Exceptions;
using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.Tenants;

/// <summary>An application or customer that consumes the gateway.</summary>
public sealed class Tenant : Entity
{
    private Tenant()
    {
    }

    private Tenant(Guid id, string name, RateLimitPolicy rateLimit, DateTimeOffset createdAt)
        : base(id)
    {
        Name = name;
        RateLimit = rateLimit;
        IsActive = true;
        CreatedAt = createdAt;
    }

    public string Name { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public RateLimitPolicy RateLimit { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private init; }

    public static Tenant Create(string name, RateLimitPolicy? rateLimit, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Tenant name is required.");
        }

        return new Tenant(Guid.CreateVersion7(), name.Trim(), rateLimit ?? RateLimitPolicy.Default, now);
    }

    public void ChangeRateLimit(RateLimitPolicy rateLimit) =>
        RateLimit = rateLimit ?? throw new DomainException("Rate limit policy is required.");

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
