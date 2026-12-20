using LlmGateway.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LlmGateway.Application.Common.Routing;

/// <summary>Priority-based routing. Swap in latency/cost/health-aware strategies here.</summary>
internal sealed class ModelRouter(IApplicationDbContext db) : IModelRouter
{
    public async Task<IReadOnlyList<RouteCandidate>> GetCandidatesAsync(string modelAlias, CancellationToken cancellationToken) =>
        await db.ProviderModels
            .AsNoTracking()
            .Where(m => m.Alias == modelAlias && m.IsEnabled && m.Provider.IsEnabled)
            .OrderBy(m => m.Provider.Priority)
            .ThenBy(m => m.Provider.Name)
            .Select(m => new RouteCandidate(
                m.Id,
                m.Provider.Name,
                m.UpstreamName,
                m.Pricing))
            .ToListAsync(cancellationToken);
}
