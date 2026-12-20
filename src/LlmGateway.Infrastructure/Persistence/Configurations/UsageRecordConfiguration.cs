using LlmGateway.Domain.Providers;
using LlmGateway.Domain.Tenants;
using LlmGateway.Domain.Usage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LlmGateway.Infrastructure.Persistence.Configurations;

internal sealed class UsageRecordConfiguration : IEntityTypeConfiguration<UsageRecord>
{
    public void Configure(EntityTypeBuilder<UsageRecord> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.TraceId).HasMaxLength(64).IsRequired();
        builder.Property(r => r.ModelAlias).HasMaxLength(200).IsRequired();
        builder.Property(r => r.ErrorCode).HasMaxLength(200);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

        builder.ComplexProperty(r => r.Tokens, tokens =>
        {
            tokens.Property(x => x.InputTokens);
            tokens.Property(x => x.OutputTokens);
        });

        builder.ComplexProperty(r => r.Cost, cost =>
        {
            cost.Property(x => x.Amount).HasPrecision(18, 8);
            cost.Property(x => x.Currency).HasMaxLength(3);
        });

        builder.HasOne<Tenant>().WithMany().HasForeignKey(r => r.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProviderModel>().WithMany().HasForeignKey(r => r.ProviderModelId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.TenantId, r.CreatedAt });
        builder.HasIndex(r => r.TraceId);
    }
}
