using System.Diagnostics;
using LlmGateway.Application.Abstractions.Llm;
using LlmGateway.Application.Abstractions.Tenancy;
using LlmGateway.Application.Common.Diagnostics;
using LlmGateway.Application.Common.Errors;
using LlmGateway.Application.Common.Routing;
using LlmGateway.Application.Common.Usage;
using LlmGateway.Domain.Common;
using LlmGateway.Domain.Usage;
using LlmGateway.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace LlmGateway.Application.Features.Chat.Commands.CreateChatCompletion;

internal sealed class CreateChatCompletionCommandHandler(
    ITenantContext tenantContext,
    ITenantUsageService usageService,
    IModelRouter router,
    IChatClientResolver chatClients,
    TimeProvider timeProvider,
    ILogger<CreateChatCompletionCommandHandler> logger)
    : IRequestHandler<CreateChatCompletionCommand, Result<ChatCompletionResponse>>
{
    public async Task<Result<ChatCompletionResponse>> Handle(CreateChatCompletionCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
        {
            return TenantErrors.Missing;
        }

        using var activity = GatewayTelemetry.ActivitySource.StartActivity("chat.completion");
        activity?.SetTag("llm_gateway.tenant_id", tenantId);
        activity?.SetTag("llm_gateway.model", request.Model);

        var authorization = await usageService.AuthorizeAsync(tenantId, cancellationToken);
        if (authorization.IsFailure)
        {
            return authorization.Error;
        }

        var candidates = await router.GetCandidatesAsync(request.Model, cancellationToken);
        if (candidates.Count == 0)
        {
            return RoutingErrors.ModelNotFound(request.Model);
        }

        var traceId = GatewayTelemetry.CurrentTraceId();
        var messages = request.Messages.Select(m => new ChatMessage(new ChatRole(m.Role), m.Content)).ToList();
        var attempts = new List<UsageRecord>(candidates.Count);
        Error lastError = RoutingErrors.AllProvidersFailed;

        foreach (var candidate in candidates)
        {
            var client = chatClients.Resolve(candidate.ProviderName);
            if (client is null)
            {
                logger.LogWarning("Provider {Provider} has no configured connection; skipping", candidate.ProviderName);
                lastError = RoutingErrors.ProviderNotConfigured(candidate.ProviderName);
                continue;
            }

            var options = new ChatOptions
            {
                ModelId = candidate.UpstreamModel,
                Temperature = (float?)request.Temperature,
                MaxOutputTokens = request.MaxTokens,
            };

            var started = timeProvider.GetTimestamp();
            try
            {
                var response = await client.GetResponseAsync(messages, options, cancellationToken);
                var latency = timeProvider.GetElapsedTime(started);

                var usage = ToTokenUsage(response.Usage);
                var cost = candidate.Pricing.CalculateCost(usage);

                attempts.Add(UsageRecord.Succeeded(
                    tenantId, candidate.ProviderModelId, traceId, request.Model, usage, cost, latency, timeProvider.GetUtcNow()));
                await usageService.RecordAsync(tenantId, attempts, cancellationToken);

                activity?.SetTag("llm_gateway.provider", candidate.ProviderName);
                activity?.SetTag("llm_gateway.attempts", attempts.Count);

                return new ChatCompletionResponse(
                    traceId,
                    request.Model,
                    candidate.ProviderName,
                    response.Text,
                    response.FinishReason?.Value,
                    new ChatCompletionUsageDto(usage.InputTokens, usage.OutputTokens, usage.TotalTokens, cost.Amount, cost.Currency));
            }
            catch (LlmProviderException ex)
            {
                var latency = timeProvider.GetElapsedTime(started);
                lastError = ex.Error;
                attempts.Add(UsageRecord.Failed(
                    tenantId, candidate.ProviderModelId, traceId, request.Model, ex.Error.Code, latency, timeProvider.GetUtcNow()));

                logger.LogWarning("Provider {Provider} failed for model {Model}: {ErrorCode}", candidate.ProviderName, request.Model, ex.Error.Code);

                if (!ex.IsTransient)
                {
                    break;
                }
            }
        }

        await usageService.RecordAsync(tenantId, attempts, cancellationToken);
        activity?.SetStatus(ActivityStatusCode.Error, lastError.Code);

        return lastError.Type is ErrorType.Unavailable or ErrorType.TooManyRequests
            ? RoutingErrors.AllProvidersFailed
            : lastError;
    }

    private static TokenUsage ToTokenUsage(UsageDetails? usage) =>
        new(ClampToInt(usage?.InputTokenCount), ClampToInt(usage?.OutputTokenCount));

    private static int ClampToInt(long? value) => (int)Math.Clamp(value ?? 0, 0, int.MaxValue);
}
