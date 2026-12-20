using LlmGateway.Domain.Common;
using MediatR;

namespace LlmGateway.Application.Features.Providers.Queries.GetProviders;

public sealed record GetProvidersQuery : IRequest<Result<IReadOnlyList<ProviderDto>>>;

public sealed record ProviderDto(
    Guid Id,
    string Name,
    int Priority,
    bool IsEnabled,
    IReadOnlyList<ProviderModelDto> Models);

public sealed record ProviderModelDto(
    Guid Id,
    string Alias,
    string UpstreamName,
    decimal InputPricePerMillion,
    decimal OutputPricePerMillion,
    string Currency,
    int ContextWindow,
    bool IsEnabled);
