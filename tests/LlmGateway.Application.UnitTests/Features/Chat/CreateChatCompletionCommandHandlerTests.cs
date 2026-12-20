using LlmGateway.Application.Abstractions.Llm;
using LlmGateway.Application.Abstractions.Tenancy;
using LlmGateway.Application.Common.Errors;
using LlmGateway.Application.Common.Routing;
using LlmGateway.Application.Common.Usage;
using LlmGateway.Application.Features.Chat.Commands.CreateChatCompletion;
using LlmGateway.Domain.Common;
using LlmGateway.Domain.Usage;
using LlmGateway.Domain.ValueObjects;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace LlmGateway.Application.UnitTests.Features.Chat;

public class CreateChatCompletionCommandHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    private readonly ITenantContext _tenantContext = Substitute.For<ITenantContext>();
    private readonly ITenantUsageService _usageService = Substitute.For<ITenantUsageService>();
    private readonly IModelRouter _router = Substitute.For<IModelRouter>();
    private readonly IChatClientResolver _resolver = Substitute.For<IChatClientResolver>();

    private readonly CreateChatCompletionCommand _command =
        new("gpt-4o", [new ChatMessageDto("user", "Hello")]);

    public CreateChatCompletionCommandHandlerTests()
    {
        _tenantContext.TenantId.Returns(TenantId);
        _usageService.AuthorizeAsync(TenantId, Arg.Any<CancellationToken>()).Returns(Result.Success());
    }

    private CreateChatCompletionCommandHandler CreateHandler() =>
        new(_tenantContext, _usageService, _router, _resolver, TimeProvider.System,
            NullLogger<CreateChatCompletionCommandHandler>.Instance);

    private static RouteCandidate Candidate(string provider) =>
        new(Guid.NewGuid(), provider, $"{provider}-upstream-model",
            new ModelPricing(1_000_000m, 2_000_000m)); // $1 per input token, $2 per output token: easy maths.

    private void RouteTo(params RouteCandidate[] candidates) =>
        _router.GetCandidatesAsync(_command.Model, Arg.Any<CancellationToken>()).Returns(candidates);

    private IChatClient ClientFor(string provider)
    {
        var client = Substitute.For<IChatClient>();
        _resolver.Resolve(provider).Returns(client);
        return client;
    }

    private static void Responds(IChatClient client, string text, int input, int output) =>
        client.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(new ChatResponse(new ChatMessage(ChatRole.Assistant, text))
            {
                FinishReason = ChatFinishReason.Stop,
                Usage = new UsageDetails { InputTokenCount = input, OutputTokenCount = output },
            });

    private static void Fails(IChatClient client, Error error) =>
        client.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new LlmProviderException(error));

    [Fact]
    public async Task Fails_over_to_next_provider_on_transient_error_and_records_both_attempts()
    {
        RouteTo(Candidate("primary"), Candidate("secondary"));
        Fails(ClientFor("primary"), Error.Unavailable("Provider.Error", "down"));
        var secondary = ClientFor("secondary");
        Responds(secondary, "Hi!", input: 3, output: 2);

        var result = await CreateHandler().Handle(_command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("secondary", result.Value.Provider);
        Assert.Equal("Hi!", result.Value.Content);
        Assert.Equal("stop", result.Value.FinishReason);
        Assert.Equal(7m, result.Value.Usage.Cost); // 3 * $1 + 2 * $2

        await secondary.Received(1).GetResponseAsync(
            Arg.Any<IEnumerable<ChatMessage>>(),
            Arg.Is<ChatOptions?>(o => o!.ModelId == "secondary-upstream-model"),
            Arg.Any<CancellationToken>());
        await _usageService.Received(1).RecordAsync(
            TenantId,
            Arg.Is<IReadOnlyList<UsageRecord>>(a =>
                a.Count == 2 && a[0].Status == RequestStatus.Failed && a[1].Status == RequestStatus.Succeeded),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Stops_on_non_transient_error_without_trying_other_providers()
    {
        RouteTo(Candidate("primary"), Candidate("secondary"));
        Fails(ClientFor("primary"), Error.Validation("Provider.BadRequest", "bad"));
        var secondary = ClientFor("secondary");

        var result = await CreateHandler().Handle(_command, CancellationToken.None);

        Assert.Equal("Provider.BadRequest", result.Error.Code);
        await secondary.DidNotReceiveWithAnyArgs().GetResponseAsync(default!, default, default);
    }

    [Fact]
    public async Task Returns_all_providers_failed_when_every_provider_is_unavailable()
    {
        RouteTo(Candidate("primary"), Candidate("secondary"));
        Fails(ClientFor("primary"), Error.Unavailable("Provider.Error", "down"));
        Fails(ClientFor("secondary"), Error.TooManyRequests("Provider.RateLimited", "slow down"));

        var result = await CreateHandler().Handle(_command, CancellationToken.None);

        Assert.Equal(RoutingErrors.AllProvidersFailed, result.Error);
    }

    [Fact]
    public async Task Skips_providers_without_a_configured_connection()
    {
        RouteTo(Candidate("unconfigured"), Candidate("secondary"));
        _resolver.Resolve("unconfigured").Returns((IChatClient?)null);
        Responds(ClientFor("secondary"), "Hi!", input: 1, output: 1);

        var result = await CreateHandler().Handle(_command, CancellationToken.None);

        Assert.Equal("secondary", result.Value.Provider);
    }

    [Fact]
    public async Task Returns_model_not_found_when_no_provider_serves_the_model()
    {
        RouteTo();

        var result = await CreateHandler().Handle(_command, CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Returns_unauthorized_when_tenant_is_missing()
    {
        _tenantContext.TenantId.Returns((Guid?)null);

        var result = await CreateHandler().Handle(_command, CancellationToken.None);

        Assert.Equal(TenantErrors.Missing, result.Error);
        await _router.DidNotReceiveWithAnyArgs().GetCandidatesAsync(default!, default);
    }

    [Fact]
    public async Task Does_not_call_providers_when_budget_is_exhausted()
    {
        _usageService.AuthorizeAsync(TenantId, Arg.Any<CancellationToken>()).Returns(Result.Failure(BudgetErrors.Exhausted));

        var result = await CreateHandler().Handle(_command, CancellationToken.None);

        Assert.Equal(BudgetErrors.Exhausted, result.Error);
        await _router.DidNotReceiveWithAnyArgs().GetCandidatesAsync(default!, default);
    }
}
