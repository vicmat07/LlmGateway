using LlmGateway.Domain.Common;
using LlmGateway.Domain.Exceptions;
using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.Budgets;

/// <summary>A spending cap for a tenant over a rolling calendar period.</summary>
public sealed class Budget : Entity
{
    private Budget()
    {
    }

    private Budget(Guid id, Guid tenantId, BudgetPeriod period, Money limit, DateTimeOffset periodStart)
        : base(id)
    {
        TenantId = tenantId;
        Period = period;
        Limit = limit;
        Spent = Money.Zero(limit.Currency);
        PeriodStart = periodStart;
    }

    public Guid TenantId { get; private init; }

    public BudgetPeriod Period { get; private set; }

    public Money Limit { get; private set; } = null!;

    public Money Spent { get; private set; } = null!;

    public DateTimeOffset PeriodStart { get; private set; }

    public bool IsExhausted => Spent.Amount >= Limit.Amount;

    public static Budget Create(Guid tenantId, BudgetPeriod period, Money limit, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
        {
            throw new DomainException("Budget must belong to a tenant.");
        }

        ArgumentNullException.ThrowIfNull(limit);

        if (limit.Amount <= 0)
        {
            throw new DomainException("Budget limit must be positive.");
        }

        return new Budget(Guid.CreateVersion7(), tenantId, period, limit, StartOfPeriod(period, now));
    }

    /// <summary>Resets spend when the current period has rolled over.</summary>
    public void Refresh(DateTimeOffset now)
    {
        var currentStart = StartOfPeriod(Period, now);
        if (currentStart > PeriodStart)
        {
            PeriodStart = currentStart;
            Spent = Money.Zero(Limit.Currency);
        }
    }

    public void RecordSpend(Money cost, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(cost);

        Refresh(now);

        var wasExhausted = IsExhausted;
        Spent += cost;

        if (!wasExhausted && IsExhausted)
        {
            Raise(new BudgetExhaustedEvent(Id, TenantId, now));
        }
    }

    public void ChangeLimit(Money limit)
    {
        ArgumentNullException.ThrowIfNull(limit);

        if (limit.Amount <= 0 || limit.Currency != Limit.Currency)
        {
            throw new DomainException("Budget limit must be positive and keep the same currency.");
        }

        Limit = limit;
    }

    private static DateTimeOffset StartOfPeriod(BudgetPeriod period, DateTimeOffset now)
    {
        var utc = now.ToUniversalTime();
        return period switch
        {
            BudgetPeriod.Daily => new DateTimeOffset(utc.Year, utc.Month, utc.Day, 0, 0, 0, TimeSpan.Zero),
            BudgetPeriod.Monthly => new DateTimeOffset(utc.Year, utc.Month, 1, 0, 0, 0, TimeSpan.Zero),
            _ => throw new DomainException($"Unsupported budget period '{period}'."),
        };
    }
}
