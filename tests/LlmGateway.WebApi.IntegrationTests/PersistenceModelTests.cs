using LlmGateway.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LlmGateway.WebApi.IntegrationTests;

/// <summary>Builds the EF Core model without a database, so mapping mistakes fail fast even without Docker.</summary>
public class PersistenceModelTests
{
    [Fact]
    public void Model_builds_and_maps_every_entity()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=model_only")
            .UseSnakeCaseNamingConvention()
            .Options;
        using var context = new ApplicationDbContext(options);

        var script = context.Database.GenerateCreateScript();

        Assert.Contains("CREATE TABLE tenants", script, StringComparison.Ordinal);
        Assert.Contains("CREATE TABLE provider_models", script, StringComparison.Ordinal);
        Assert.Contains("pricing_input_price_per_million", script, StringComparison.Ordinal);
        Assert.Contains("CREATE TABLE usage_records", script, StringComparison.Ordinal);
        Assert.Contains("spent_amount", script, StringComparison.Ordinal);
    }
}
