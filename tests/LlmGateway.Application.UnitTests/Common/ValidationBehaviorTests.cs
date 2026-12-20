using FluentValidation;
using LlmGateway.Application.Common.Behaviors;
using LlmGateway.Domain.Common;
using MediatR;

namespace LlmGateway.Application.UnitTests.Common;

public class ValidationBehaviorTests
{
    public sealed record Ping(string Value) : IRequest<Result<string>>;

    private sealed class PingValidator : AbstractValidator<Ping>
    {
        public PingValidator() => RuleFor(x => x.Value).NotEmpty();
    }

    [Fact]
    public async Task Invalid_request_short_circuits_with_validation_error()
    {
        var behavior = new ValidationBehavior<Ping, Result<string>>([new PingValidator()]);
        var nextCalled = false;

        var result = await behavior.Handle(new Ping(""), _ =>
        {
            nextCalled = true;
            return Task.FromResult(Result.Success("pong"));
        }, CancellationToken.None);

        Assert.False(nextCalled);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Single(error.Errors);
    }

    [Fact]
    public async Task Valid_request_calls_next()
    {
        var behavior = new ValidationBehavior<Ping, Result<string>>([new PingValidator()]);

        var result = await behavior.Handle(new Ping("x"), _ => Task.FromResult(Result.Success("pong")), CancellationToken.None);

        Assert.Equal("pong", result.Value);
    }
}
