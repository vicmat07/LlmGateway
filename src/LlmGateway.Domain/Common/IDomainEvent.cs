namespace LlmGateway.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
