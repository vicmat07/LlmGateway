using LlmGateway.Domain.Common;

namespace LlmGateway.Domain.Budgets;

public sealed record BudgetExhaustedEvent(Guid BudgetId, Guid TenantId, DateTimeOffset OccurredAt) : IDomainEvent;
