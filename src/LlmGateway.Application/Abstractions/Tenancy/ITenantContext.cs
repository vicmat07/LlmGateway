namespace LlmGateway.Application.Abstractions.Tenancy;

/// <summary>Resolves the tenant making the current request.</summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
}
