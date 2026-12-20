using FluentValidation;

namespace LlmGateway.Application.Features.Usage.Queries.GetUsageSummary;

public sealed class GetUsageSummaryQueryValidator : AbstractValidator<GetUsageSummaryQuery>
{
    private static readonly TimeSpan MaxRange = TimeSpan.FromDays(366);

    public GetUsageSummaryQueryValidator()
    {
        RuleFor(x => x.To)
            .GreaterThan(x => x.From)
            .WithMessage("'To' must be after 'From'.");

        RuleFor(x => x)
            .Must(x => x.To - x.From <= MaxRange)
            .WithName("Range")
            .WithMessage("The range cannot exceed 366 days.");
    }
}
