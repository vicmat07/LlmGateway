using LlmGateway.Application.Abstractions.Persistence;
using LlmGateway.Application.Abstractions.Tenancy;
using LlmGateway.Application.Common.Errors;
using LlmGateway.Domain.Common;
using LlmGateway.Domain.Usage;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LlmGateway.Application.Features.Usage.Queries.GetUsageSummary;

internal sealed class GetUsageSummaryQueryHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<GetUsageSummaryQuery, Result<UsageSummaryDto>>
{
    public async Task<Result<UsageSummaryDto>> Handle(GetUsageSummaryQuery request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
        {
            return TenantErrors.Missing;
        }

        var byModel = await db.UsageRecords
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.CreatedAt >= request.From && r.CreatedAt < request.To)
            .GroupBy(r => r.ModelAlias)
            .Select(g => new
            {
                Model = g.Key,
                Requests = g.Count(r => r.Status == RequestStatus.Succeeded),
                Failed = g.Count(r => r.Status == RequestStatus.Failed),
                InputTokens = g.Sum(r => (long)r.Tokens.InputTokens),
                OutputTokens = g.Sum(r => (long)r.Tokens.OutputTokens),
                Cost = g.Sum(r => r.Cost.Amount),
            })
            .OrderByDescending(x => x.Cost)
            .ToListAsync(cancellationToken);

        return new UsageSummaryDto(
            request.From,
            request.To,
            byModel.Sum(x => x.Requests),
            byModel.Sum(x => x.Failed),
            byModel.Sum(x => x.InputTokens),
            byModel.Sum(x => x.OutputTokens),
            byModel.Sum(x => x.Cost),
            byModel.Select(x => new ModelUsageDto(x.Model, x.Requests, x.InputTokens, x.OutputTokens, x.Cost)).ToList());
    }
}
