using LlmGateway.Application.Features.Chat.Commands.CreateChatCompletion;

namespace LlmGateway.Application.UnitTests.Features.Chat;

public class CreateChatCompletionCommandValidatorTests
{
    private readonly CreateChatCompletionCommandValidator _validator = new();

    [Fact]
    public void Valid_command_passes() =>
        Assert.True(_validator.Validate(new CreateChatCompletionCommand("gpt-4o", [new ChatMessageDto("user", "hi")], 0.7, 100)).IsValid);

    [Theory]
    [InlineData("", "user", "hi", null, null)]
    [InlineData("gpt-4o", "robot", "hi", null, null)]
    [InlineData("gpt-4o", "user", "", null, null)]
    [InlineData("gpt-4o", "user", "hi", 2.5, null)]
    [InlineData("gpt-4o", "user", "hi", null, 0)]
    public void Invalid_command_fails(string model, string role, string content, double? temperature, int? maxTokens) =>
        Assert.False(_validator.Validate(new CreateChatCompletionCommand(model, [new ChatMessageDto(role, content)], temperature, maxTokens)).IsValid);

    [Fact]
    public void Empty_messages_fail() =>
        Assert.False(_validator.Validate(new CreateChatCompletionCommand("gpt-4o", [])).IsValid);
}
