using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class BudgetService
{
    public sealed record ServiceError(int Status, string Code, string Message);
    public sealed record BudgetLineInput(Guid AccountId, int PeriodNumber, decimal Amount, Guid? DepartmentId = null, Guid? BranchId = null, Guid? ProjectId = null, string? Notes = null);

    public sealed record BudgetVsActualRow(
        Guid AccountId,
        string AccountCode,
        string AccountName,
        string AccountType,
        decimal BudgetAmount,
        decimal ActualAmount,
        decimal FavorableVariance,
        decimal? VariancePercent);

    public sealed record BudgetVsActualReport(
        Guid BudgetVersionId,
        string BudgetCode,
        string BudgetName,
        string Category,
        int FiscalYear,
        int FromPeriodNumber,
        int ToPeriodNumber,
        decimal TotalBudgetRevenue,
        decimal TotalActualRevenue,
        decimal TotalBudgetExpense,
        decimal TotalActualExpense,
        decimal BudgetNetIncome,
        decimal ActualNetIncome,
        decimal NetIncomeVariance,
        IReadOnlyList<BudgetVsActualRow> Rows);

    public static (decimal FavorableVariance, decimal? VariancePercent) ComputeVariance(string accountType, decimal budget, decimal actual)
    {
        var fav = accountType == GlAccountTypes.Revenue
            ? decimal.Round(actual - budget, 2, MidpointRounding.AwayFromZero)
            : decimal.Round(budget - actual, 2, MidpointRounding.AwayFromZero);
        decimal? pct = budget == 0m ? null : decimal.Round(fav / budget * 100m, 2, MidpointRounding.AwayFromZero);
        return (fav, pct);
    }

    public static async Task<ServiceError?> ReplaceLinesAsync(
        AtheraDbContext db, BudgetVersion version, IReadOnlyList<BudgetLineInput> inputs, CancellationToken ct)
    {
        try { version.EnsureDraft(); }
        catch (InvalidOperationException ex) { return new ServiceError(409, "budget_version_locked", ex.Message); }

        var existing = await db.BudgetLines
            .Where(l => l.TenantId == version.TenantId && l.LegalEntityId == version.LegalEntityId && l.BudgetVersionId == version.BudgetVersionId)
            .ToListAsync(ct);
        db.BudgetLines.RemoveRange(existing);

        try
        {
            foreach (var i in inputs)
            {
                db.BudgetLines.Add(BudgetLine.Create(Guid.NewGuid(), version.TenantId, version.LegalEntityId, version.BudgetVersionId,
                    i.AccountId, i.PeriodNumber, i.DepartmentId, i.BranchId, i.ProjectId, i.Amount, i.Notes));
            }
        }
        catch (ArgumentException ex) { return new ServiceError(400, "budget_line_invalid", ex.Message); }

        await db.SaveChangesAsync(ct);
        return null;
    }

    public static async Task<(BudgetVsActualReport? Report, ServiceError? Error)> BuildBudgetVsActualAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid budgetVersionId,
        int fromPeriodNumber, int toPeriodNumber, Guid? departmentId, Guid? branchId, Guid? projectId, CancellationToken ct)
    {
        if (fromPeriodNumber < 1 || toPeriodNumber > 12 || fromPeriodNumber > toPeriodNumber)
            return (null, new ServiceError(400, "invalid_period_range", "Period range must satisfy 1 <= fromPeriodNumber <= toPeriodNumber <= 12."));

        var version = await db.BudgetVersions.AsNoTracking()
            .SingleOrDefaultAsync(b => b.TenantId == tenantId && b.LegalEntityId == entityId && b.BudgetVersionId == budgetVersionId, ct);
        if (version is null) return (null, new ServiceError(404, "budget_version_not_found", "Budget version not found."));

        var accounts = await db.GlAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AllowPosting
                && (a.AccountType == GlAccountTypes.Revenue || a.AccountType == GlAccountTypes.Expense))
            .OrderBy(a => a.AccountCode).ToListAsync(ct);

        var budgetTotals = await db.BudgetLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.BudgetVersionId == budgetVersionId
                && l.PeriodNumber >= fromPeriodNumber && l.PeriodNumber <= toPeriodNumber
                && (!departmentId.HasValue || l.DepartmentId == departmentId.Value)
                && (!branchId.HasValue || l.BranchId == branchId.Value)
                && (!projectId.HasValue || l.ProjectId == projectId.Value))
            .GroupBy(l => l.AccountId)
            .Select(g => new { AccountId = g.Key, Total = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.AccountId, x => decimal.Round(x.Total, 2, MidpointRounding.AwayFromZero), ct);

        var actualTotals = await (
            from jl in db.JournalLines.AsNoTracking()
            join je in db.JournalEntries.AsNoTracking().Where(j => j.AccountingBookId == null) on new { jl.TenantId, jl.LegalEntityId, jl.JournalId } equals new { je.TenantId, je.LegalEntityId, je.JournalId }
            join p in db.FinancialPeriods.AsNoTracking() on new { je.TenantId, je.LegalEntityId, je.PeriodId } equals new { p.TenantId, p.LegalEntityId, p.PeriodId }
            where jl.TenantId == tenantId && jl.LegalEntityId == entityId
                && je.SourceModule != GlSourceModules.YearEnd
                && p.FiscalYear == version.FiscalYear
                && p.PeriodNumber >= fromPeriodNumber && p.PeriodNumber <= toPeriodNumber
                && (!departmentId.HasValue || jl.DepartmentId == departmentId.Value)
                && (!branchId.HasValue || jl.BranchId == branchId.Value)
                && (!projectId.HasValue || jl.ProjectId == projectId.Value)
            group jl by jl.AccountId into g
            select new { AccountId = g.Key, NetDebit = g.Sum(x => x.DebitAmount - x.CreditAmount) })
            .ToDictionaryAsync(x => x.AccountId, x => decimal.Round(x.NetDebit, 2, MidpointRounding.AwayFromZero), ct);

        var rows = new List<BudgetVsActualRow>();
        decimal totBudRev = 0m, totActRev = 0m, totBudExp = 0m, totActExp = 0m;
        foreach (var acc in accounts)
        {
            var bud = budgetTotals.GetValueOrDefault(acc.AccountId, 0m);
            var rawNetDr = actualTotals.GetValueOrDefault(acc.AccountId, 0m);
            var act = acc.AccountType == GlAccountTypes.Revenue ? -rawNetDr : rawNetDr;
            if (bud == 0m && act == 0m) continue;

            var (fav, pct) = ComputeVariance(acc.AccountType, bud, act);
            rows.Add(new BudgetVsActualRow(acc.AccountId, acc.AccountCode, acc.Name, acc.AccountType, bud, act, fav, pct));
            if (acc.AccountType == GlAccountTypes.Revenue) { totBudRev += bud; totActRev += act; }
            else { totBudExp += bud; totActExp += act; }
        }

        var budNet = totBudRev - totBudExp;
        var actNet = totActRev - totActExp;
        return (new BudgetVsActualReport(
            version.BudgetVersionId, version.Code, version.Name, version.Category, version.FiscalYear,
            fromPeriodNumber, toPeriodNumber, totBudRev, totActRev, totBudExp, totActExp, budNet, actNet, actNet - budNet, rows), null);
    }
}
