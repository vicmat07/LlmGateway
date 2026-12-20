namespace LlmGateway.Application.Features.Chat.Commands.CreateChatCompletion;

public sealed record ChatCompletionResponse(
    string Id,
    string Model,
    string Provider,
    string Content,
    string? FinishReason,
    ChatCompletionUsageDto Usage);

public sealed record ChatCompletionUsageDto(
    int InputTokens,
    int OutputTokens,
    int TotalTokens,
    decimal Cost,
    string Currency);
