using LlmGateway.Domain.Budgets;
using LlmGateway.Domain.Providers;
using LlmGateway.Domain.Tenants;
using LlmGateway.Domain.Usage;
using Microsoft.EntityFrameworkCore;

namespace LlmGateway.Application.Abstractions.Persistence;

public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }

    DbSet<LlmProvider> Providers { get; }

    DbSet<ProviderModel> ProviderModels { get; }

    DbSet<UsageRecord> UsageRecords { get; }

    DbSet<Budget> Budgets { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
