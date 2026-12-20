using FluentValidation;

namespace LlmGateway.Application.Features.Providers.Queries.GetProviders;

/// <summary>The query has no parameters yet; kept so every request has a validator.</summary>
public sealed class GetProvidersQueryValidator : AbstractValidator<GetProvidersQuery>;
