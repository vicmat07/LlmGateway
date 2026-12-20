using LlmGateway.Domain.Common;
using LlmGateway.Domain.Exceptions;
using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.Usage;

/// <summary>Immutable ledger entry for one upstream LLM call (one per attempt, including failovers).</summary>
public sealed class UsageRecord : Entity
{
    private UsageRecord()
    {
    }

    private UsageRecord(
        Guid id,
        Guid tenantId,
        Guid providerModelId,
        string traceId,
        string modelAlias,
        TokenUsage tokens,
        Money cost,
        TimeSpan latency,
        RequestStatus status,
        string? errorCode,
        DateTimeOffset createdAt)
        : base(id)
    {
        TenantId = tenantId;
        ProviderModelId = providerModelId;
        TraceId = traceId;
        ModelAlias = modelAlias;
        Tokens = tokens;
        Cost = cost;
        Latency = latency;
        Status = status;
        ErrorCode = errorCode;
        CreatedAt = createdAt;
    }

    public Guid TenantId { get; private init; }

    public Guid ProviderModelId { get; private init; }

    public string TraceId { get; private init; } = null!;

    public string ModelAlias { get; private init; } = null!;

    public TokenUsage Tokens { get; private init; } = null!;

    public Money Cost { get; private init; } = null!;

    public TimeSpan Latency { get; private init; }

    public RequestStatus Status { get; private init; }

    public string? ErrorCode { get; private init; }

    public DateTimeOffset CreatedAt { get; private init; }

    public static UsageRecord Succeeded(
        Guid tenantId, Guid providerModelId, string traceId, string modelAlias,
        TokenUsage tokens, Money cost, TimeSpan latency, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(cost);
        Guard(tenantId, providerModelId, traceId, modelAlias);

        return new UsageRecord(Guid.CreateVersion7(), tenantId, providerModelId, traceId, modelAlias,
            tokens, cost, latency, RequestStatus.Succeeded, null, now);
    }

    public static UsageRecord Failed(
        Guid tenantId, Guid providerModelId, string traceId, string modelAlias,
        string errorCode, TimeSpan latency, DateTimeOffset now)
    {
        Guard(tenantId, providerModelId, traceId, modelAlias);

        return new UsageRecord(Guid.CreateVersion7(), tenantId, providerModelId, traceId, modelAlias,
            TokenUsage.Empty, Money.Zero(), latency, RequestStatus.Failed, errorCode, now);
    }

    private static void Guard(Guid tenantId, Guid providerModelId, string traceId, string modelAlias)
    {
        if (tenantId == Guid.Empty || providerModelId == Guid.Empty)
        {
            throw new DomainException("Usage record must reference a tenant and a provider model.");
        }

        if (string.IsNullOrWhiteSpace(traceId) || string.IsNullOrWhiteSpace(modelAlias))
        {
            throw new DomainException("Usage record requires a trace id and model alias.");
        }
    }
}
