using LlmGateway.Domain.Budgets;
using LlmGateway.Domain.Exceptions;
using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.UnitTests.Budgets;

public class BudgetTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_starts_at_beginning_of_period_with_zero_spend()
    {
        var budget = Budget.Create(TenantId, BudgetPeriod.Monthly, new Money(100m), Now);

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), budget.PeriodStart);
        Assert.Equal(Money.Zero(), budget.Spent);
        Assert.False(budget.IsExhausted);
    }

    [Fact]
    public void Create_rejects_non_positive_limit() =>
        Assert.Throws<DomainException>(() => Budget.Create(TenantId, BudgetPeriod.Daily, Money.Zero(), Now));

    [Fact]
    public void RecordSpend_raises_event_once_when_limit_is_crossed()
    {
        var budget = Budget.Create(TenantId, BudgetPeriod.Daily, new Money(1m), Now);

        budget.RecordSpend(new Money(0.6m), Now);
        budget.RecordSpend(new Money(0.6m), Now);
        budget.RecordSpend(new Money(0.6m), Now);

        Assert.True(budget.IsExhausted);
        var exhausted = Assert.Single(budget.DomainEvents);
        Assert.IsType<BudgetExhaustedEvent>(exhausted);
    }

    [Fact]
    public void RecordSpend_resets_spend_when_period_rolls_over()
    {
        var budget = Budget.Create(TenantId, BudgetPeriod.Daily, new Money(1m), Now);
        budget.RecordSpend(new Money(1m), Now);

        budget.RecordSpend(new Money(0.25m), Now.AddDays(1));

        Assert.Equal(new Money(0.25m), budget.Spent);
        Assert.False(budget.IsExhausted);
    }
}
