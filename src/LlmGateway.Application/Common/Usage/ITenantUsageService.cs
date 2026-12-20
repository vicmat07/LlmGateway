using LlmGateway.Domain.Common;
using LlmGateway.Domain.Usage;

namespace LlmGateway.Application.Common.Usage;

public interface ITenantUsageService
{
    /// <summary>Checks the tenant exists, is active and is within its budgets.</summary>
    Task<Result> AuthorizeAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>Persists the attempts of one request and charges their cost against the tenant's budgets.</summary>
    Task RecordAsync(Guid tenantId, IReadOnlyList<UsageRecord> attempts, CancellationToken cancellationToken);
}
