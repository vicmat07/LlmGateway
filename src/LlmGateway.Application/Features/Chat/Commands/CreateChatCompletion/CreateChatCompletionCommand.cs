using LlmGateway.Domain.Common;
using MediatR;

namespace LlmGateway.Application.Features.Chat.Commands.CreateChatCompletion;

public sealed record ChatMessageDto(string Role, string Content);

public sealed record CreateChatCompletionCommand(
    string Model,
    IReadOnlyList<ChatMessageDto> Messages,
    double? Temperature = null,
    int? MaxTokens = null) : IRequest<Result<ChatCompletionResponse>>;
