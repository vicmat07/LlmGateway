using LlmGateway.Application.Abstractions.Llm;
using LlmGateway.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Testcontainers.PostgreSql;

namespace LlmGateway.WebApi.IntegrationTests.Infrastructure;

/// <summary>Boots the API against a throwaway PostgreSQL container, with upstream LLM calls stubbed.</summary>
public sealed class GatewayApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    /// <summary>Stand-in for the configured provider clients; tests set up <c>Resolve(name)</c> per provider.</summary>
    public IChatClientResolver ChatClients { get; } = Substitute.For<IChatClientResolver>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", _database.GetConnectionString());

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IChatClientResolver>();
            services.AddSingleton(ChatClients);
        });
    }

    public async Task InitializeAsync()
    {
        await _database.StartAsync();

        // Swap for context.Database.MigrateAsync() once the first migration exists.
        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _database.DisposeAsync();
        await base.DisposeAsync();
    }
}
