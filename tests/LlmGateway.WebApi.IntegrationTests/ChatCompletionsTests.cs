using System.Net;
using System.Net.Http.Json;
using LlmGateway.Application.Abstractions.Llm;
using LlmGateway.Application.Features.Chat.Commands.CreateChatCompletion;
using LlmGateway.Application.Features.Providers.Queries.GetProviders;
using LlmGateway.Domain.Common;
using LlmGateway.Domain.Providers;
using LlmGateway.Domain.Tenants;
using LlmGateway.Domain.ValueObjects;
using LlmGateway.Infrastructure.Persistence;
using LlmGateway.WebApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace LlmGateway.WebApi.IntegrationTests;

public class ChatCompletionsTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    [DockerFact]
    public async Task Fails_over_between_providers_and_records_usage()
    {
        var tenantId = await SeedAsync();
        var primary = Substitute.For<IChatClient>();
        primary.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new LlmProviderException(Error.Unavailable("Provider.Error", "down")));
        var secondary = Substitute.For<IChatClient>();
        secondary.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Hello!"))
            {
                Usage = new UsageDetails { InputTokenCount = 10, OutputTokenCount = 5 },
            });
        factory.ChatClients.Resolve("primary").Returns(primary);
        factory.ChatClients.Resolve("secondary").Returns(secondary);

        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat/completions")
        {
            Content = JsonContent.Create(new CreateChatCompletionCommand("test-model", [new ChatMessageDto("user", "Hi")])),
        };
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>();
        Assert.Equal("secondary", body!.Provider);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(2, await db.UsageRecords.CountAsync(r => r.TenantId == tenantId));
    }

    [DockerFact]
    public async Task Lists_providers_with_pricing()
    {
        await SeedAsync();
        using var client = factory.CreateClient();

        var providers = await client.GetFromJsonAsync<List<ProviderDto>>("/api/providers");

        Assert.Contains(providers!, p => p.Name == "primary" && p.Models.Any(m => m.InputPricePerMillion == 1m));
    }

    [DockerFact]
    public async Task Rejects_requests_without_a_tenant()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/chat/completions",
            new CreateChatCompletionCommand("test-model", [new ChatMessageDto("user", "Hi")]));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<Guid> SeedAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (!await db.Providers.AnyAsync())
        {
            foreach (var (name, priority) in new[] { ("primary", 0), ("secondary", 1) })
            {
                var provider = LlmProvider.Create(name, priority);
                provider.AddModel("test-model", "upstream-model", new ModelPricing(1m, 2m), 8_192);
                db.Providers.Add(provider);
            }
        }

        var tenant = Tenant.Create($"tenant-{Guid.NewGuid():N}", null, DateTimeOffset.UtcNow);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        return tenant.Id;
    }
}
