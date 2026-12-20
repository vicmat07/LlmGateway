using LlmGateway.Domain.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LlmGateway.Infrastructure.Persistence.Configurations;

internal sealed class ProviderModelConfiguration : IEntityTypeConfiguration<ProviderModel>
{
    public void Configure(EntityTypeBuilder<ProviderModel> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.Alias).HasMaxLength(200).IsRequired();
        builder.Property(m => m.UpstreamName).HasMaxLength(200).IsRequired();

        builder.HasIndex(m => new { m.ProviderId, m.Alias }).IsUnique();
        builder.HasIndex(m => m.Alias);

        builder.ComplexProperty(m => m.Pricing, pricing =>
        {
            pricing.Property(x => x.InputPricePerMillion).HasPrecision(18, 6);
            pricing.Property(x => x.OutputPricePerMillion).HasPrecision(18, 6);
            pricing.Property(x => x.Currency).HasMaxLength(3);
        });
    }
}
