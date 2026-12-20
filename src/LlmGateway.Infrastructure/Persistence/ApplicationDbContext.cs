using LlmGateway.Application.Abstractions.Persistence;
using LlmGateway.Domain.Budgets;
using LlmGateway.Domain.Providers;
using LlmGateway.Domain.Tenants;
using LlmGateway.Domain.Usage;
using Microsoft.EntityFrameworkCore;

namespace LlmGateway.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<LlmProvider> Providers => Set<LlmProvider>();

    public DbSet<ProviderModel> ProviderModels => Set<ProviderModel>();

    public DbSet<UsageRecord> UsageRecords => Set<UsageRecord>();

    public DbSet<Budget> Budgets => Set<Budget>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
