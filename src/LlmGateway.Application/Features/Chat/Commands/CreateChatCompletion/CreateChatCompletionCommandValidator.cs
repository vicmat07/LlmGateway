using FluentValidation;

namespace LlmGateway.Application.Features.Chat.Commands.CreateChatCompletion;

public sealed class CreateChatCompletionCommandValidator : AbstractValidator<CreateChatCompletionCommand>
{
    private static readonly string[] AllowedRoles = ["system", "user", "assistant"];

    public CreateChatCompletionCommandValidator()
    {
        RuleFor(x => x.Model).NotEmpty().MaximumLength(200);

        RuleFor(x => x.Messages).NotEmpty();

        RuleForEach(x => x.Messages).ChildRules(message =>
        {
            message.RuleFor(m => m.Role)
                .NotEmpty()
                .Must(role => AllowedRoles.Contains(role))
                .WithMessage($"Role must be one of: {string.Join(", ", AllowedRoles)}.");

            message.RuleFor(m => m.Content).NotEmpty();
        });

        RuleFor(x => x.Temperature).InclusiveBetween(0, 2).When(x => x.Temperature.HasValue);

        RuleFor(x => x.MaxTokens).GreaterThan(0).When(x => x.MaxTokens.HasValue);
    }
}
