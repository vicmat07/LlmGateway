using LlmGateway.Domain.Budgets;
using LlmGateway.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LlmGateway.Infrastructure.Persistence.Configurations;

internal sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();

        builder.Property(b => b.Period).HasConversion<string>().HasMaxLength(20);

        builder.ComplexProperty(b => b.Limit, limit =>
        {
            limit.Property(x => x.Amount).HasPrecision(18, 8);
            limit.Property(x => x.Currency).HasMaxLength(3);
        });

        builder.ComplexProperty(b => b.Spent, spent =>
        {
            spent.Property(x => x.Amount).HasPrecision(18, 8);
            spent.Property(x => x.Currency).HasMaxLength(3);
        });

        builder.HasOne<Tenant>().WithMany().HasForeignKey(b => b.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(b => new { b.TenantId, b.Period }).IsUnique();
    }
}
