using LlmGateway.Domain.Common;
using MediatR;

namespace LlmGateway.Application.Features.Usage.Queries.GetUsageSummary;

/// <summary>Token and cost totals for the calling tenant over [From, To).</summary>
public sealed record GetUsageSummaryQuery(DateTimeOffset From, DateTimeOffset To) : IRequest<Result<UsageSummaryDto>>;

public sealed record UsageSummaryDto(
    DateTimeOffset From,
    DateTimeOffset To,
    int Requests,
    int FailedAttempts,
    long InputTokens,
    long OutputTokens,
    decimal Cost,
    IReadOnlyList<ModelUsageDto> ByModel);

public sealed record ModelUsageDto(string Model, int Requests, long InputTokens, long OutputTokens, decimal Cost);
