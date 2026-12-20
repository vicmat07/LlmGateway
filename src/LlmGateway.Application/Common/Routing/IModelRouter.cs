using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Application.Common.Routing;

public sealed record RouteCandidate(
    Guid ProviderModelId,
    string ProviderName,
    string UpstreamModel,
    ModelPricing Pricing);

/// <summary>Picks, in failover order, the upstream deployments that can serve a model alias.</summary>
public interface IModelRouter
{
    Task<IReadOnlyList<RouteCandidate>> GetCandidatesAsync(string modelAlias, CancellationToken cancellationToken);
}
