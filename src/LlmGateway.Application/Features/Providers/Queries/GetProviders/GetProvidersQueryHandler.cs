using LlmGateway.Application.Abstractions.Persistence;
using LlmGateway.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LlmGateway.Application.Features.Providers.Queries.GetProviders;

internal sealed class GetProvidersQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetProvidersQuery, Result<IReadOnlyList<ProviderDto>>>
{
    public async Task<Result<IReadOnlyList<ProviderDto>>> Handle(GetProvidersQuery request, CancellationToken cancellationToken)
    {
        var providers = await db.Providers
            .AsNoTracking()
            .OrderBy(p => p.Priority)
            .ThenBy(p => p.Name)
            .Select(p => new ProviderDto(
                p.Id,
                p.Name,
                p.Priority,
                p.IsEnabled,
                p.Models
                    .OrderBy(m => m.Alias)
                    .Select(m => new ProviderModelDto(
                        m.Id,
                        m.Alias,
                        m.UpstreamName,
                        m.Pricing.InputPricePerMillion,
                        m.Pricing.OutputPricePerMillion,
                        m.Pricing.Currency,
                        m.ContextWindow,
                        m.IsEnabled))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return providers;
    }
}
