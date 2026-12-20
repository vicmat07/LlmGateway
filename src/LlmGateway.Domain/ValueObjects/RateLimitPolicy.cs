using LlmGateway.Domain.Exceptions;

namespace LlmGateway.Domain.ValueObjects;

public sealed record RateLimitPolicy
{
    public RateLimitPolicy(int requestsPerMinute, int tokensPerMinute)
    {
        if (requestsPerMinute <= 0 || tokensPerMinute <= 0)
        {
            throw new DomainException("Rate limits must be positive.");
        }

        RequestsPerMinute = requestsPerMinute;
        TokensPerMinute = tokensPerMinute;
    }

    public int RequestsPerMinute { get; }

    public int TokensPerMinute { get; }

    public static RateLimitPolicy Default { get; } = new(60, 100_000);
}
