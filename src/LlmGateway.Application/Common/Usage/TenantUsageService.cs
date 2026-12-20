using LlmGateway.Application.Abstractions.Persistence;
using LlmGateway.Application.Common.Errors;
using LlmGateway.Domain.Common;
using LlmGateway.Domain.Usage;
using Microsoft.EntityFrameworkCore;

namespace LlmGateway.Application.Common.Usage;

internal sealed class TenantUsageService(IApplicationDbContext db, TimeProvider timeProvider) : ITenantUsageService
{
    public async Task<Result> AuthorizeAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants
            .AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => new { t.IsActive })
            .FirstOrDefaultAsync(cancellationToken);

        if (tenant is null)
        {
            return Result.Failure(TenantErrors.NotFound);
        }

        if (!tenant.IsActive)
        {
            return Result.Failure(TenantErrors.Inactive);
        }

        var now = timeProvider.GetUtcNow();
        var budgets = await db.Budgets
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        foreach (var budget in budgets)
        {
            budget.Refresh(now);
        }

        return budgets.Any(b => b.IsExhausted)
            ? Result.Failure(BudgetErrors.Exhausted)
            : Result.Success();
    }

    public async Task RecordAsync(Guid tenantId, IReadOnlyList<UsageRecord> attempts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(attempts);

        if (attempts.Count == 0)
        {
            return;
        }

        db.UsageRecords.AddRange(attempts);

        var now = timeProvider.GetUtcNow();
        var budgets = await db.Budgets
            .Where(b => b.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        foreach (var attempt in attempts.Where(a => a.Status == RequestStatus.Succeeded))
        {
            foreach (var budget in budgets.Where(b => b.Limit.Currency == attempt.Cost.Currency))
            {
                budget.RecordSpend(attempt.Cost, now);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
