using LlmGateway.Domain.Exceptions;

namespace LlmGateway.Domain.ValueObjects;

public sealed record TokenUsage
{
    public TokenUsage(int inputTokens, int outputTokens)
    {
        if (inputTokens < 0 || outputTokens < 0)
        {
            throw new DomainException("Token counts cannot be negative.");
        }

        InputTokens = inputTokens;
        OutputTokens = outputTokens;
    }

    public int InputTokens { get; }

    public int OutputTokens { get; }

    public int TotalTokens => InputTokens + OutputTokens;

    public static TokenUsage Empty { get; } = new(0, 0);
}
