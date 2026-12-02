using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.FixedAssets;
using Orphac.Athera.Modules.Receivables;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record TrialBalanceRow(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    string AccountType,
    string NormalBalance,
    decimal OpeningDebit,
    decimal OpeningCredit,
    decimal PeriodDebit,
    decimal PeriodCredit,
    decimal EndingDebit,
    decimal EndingCredit);

public sealed record TrialBalanceReport(
    Guid? PeriodId,
    string PeriodCode,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal TotalOpeningDebit,
    decimal TotalOpeningCredit,
    decimal TotalPeriodDebit,
    decimal TotalPeriodCredit,
    decimal TotalEndingDebit,
    decimal TotalEndingCredit,
    bool IsBalanced,
    IReadOnlyList<TrialBalanceRow> Rows);

public sealed record StatementAccountLine(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    string AccountType,
    decimal Amount);

public sealed record ProfitAndLossReport(
    decimal TotalRevenue,
    decimal TotalExpense,
    decimal NetIncome,
    IReadOnlyList<StatementAccountLine> RevenueLines,
    IReadOnlyList<StatementAccountLine> ExpenseLines);

public sealed record BalanceSheetReport(
    decimal TotalAssets,
    decimal TotalLiabilities,
    decimal TotalEquity,
    decimal CurrentEarnings,
    decimal PriorYearsUnclosedEarnings,
    decimal TotalLiabilitiesAndEquity,
    bool IsBalanced,
    IReadOnlyList<StatementAccountLine> AssetLines,
    IReadOnlyList<StatementAccountLine> LiabilityLines,
    IReadOnlyList<StatementAccountLine> EquityLines);


public sealed record CashFlowReport(
    decimal NetIncome,
    decimal OperatingActivities,
    decimal InvestingActivities,
    decimal FinancingActivities,
    decimal NetChangeInCash,
    decimal OpeningCash,
    decimal ClosingCash,
    bool IsReconciled,
    IReadOnlyList<StatementAccountLine> OperatingLines,
    IReadOnlyList<StatementAccountLine> FinancingLines);

public sealed record ControlReconciliationRow(
    string PurposeCode,
    string ControlLabel,
    string? AccountCode,
    string? AccountName,
    Guid? AccountId,
    decimal GlBalance,
    decimal SubledgerBalance,
    decimal VarianceAmount,
    string Status,
    int OpenItemCount,
    string Explanation);

public sealed record AgingBucketTotals(
    decimal CurrentAmount,
    decimal Days1To30Amount,
    decimal Days31To60Amount,
    decimal Days61To90Amount,
    decimal Over90Amount,
    decimal TotalOpenAmount,
    int OpenItemCount);

public sealed record AccountLedgerEntryRow(
    Guid JournalId,
    string JournalNumber,
    DateOnly PostingDate,
    string EntryKind,
    string SourceModule,
    string SourceDocumentType,
    string SourceDocumentId,
    string Description,
    decimal DebitAmount,
    decimal CreditAmount,
    decimal RunningBalance);

public sealed record DimensionPnlRow(
    Guid? DimensionValueId,
    string Code,
    string Name,
    decimal TotalRevenue,
    decimal TotalExpense,
    decimal NetIncome);

public sealed record AccountingReportsSnapshot(
    TrialBalanceReport TrialBalance,
    ProfitAndLossReport ProfitAndLoss,
    BalanceSheetReport BalanceSheet,
    CashFlowReport CashFlow,
    Guid? FromPeriodId,
    Guid? ToPeriodId,
    IReadOnlyList<ControlReconciliationRow> Reconciliations,
    AgingBucketTotals ApAging,
    AgingBucketTotals ArAging,
    IReadOnlyList<FinancialPeriod> Periods,
    IReadOnlyList<PeriodCloseReview> CloseReviews,
    string? GroupByDimension = null,
    IReadOnlyList<DimensionPnlRow>? DimensionBreakdown = null);

public sealed record PeriodCloseOutcome(
    bool Succeeded,
    int StatusCode,
    string? ErrorCode,
    string? Title,
    string? Detail,
    FinancialPeriod? Period,
    PeriodCloseReview? Review)
{
    public static PeriodCloseOutcome Ok(FinancialPeriod period, PeriodCloseReview review) =>
        new(true, 200, null, null, null, period, review);

    public static PeriodCloseOutcome Fail(int statusCode, string errorCode, string title, string detail) =>
        new(false, statusCode, errorCode, title, detail, null, null);
}

public static class AccountingReportsService
{
    public static async Task<AccountingReportsSnapshot> BuildSnapshotAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid? requestedPeriodId,
        DateOnly asOfDate,
        CancellationToken ct,
        Guid? fromPeriodId = null,
        Guid? toPeriodId = null,
        Guid? departmentId = null,
        Guid? branchId = null,
        Guid? projectId = null,
        string? groupByDimension = null)
    {
        var periods = await db.FinancialPeriods.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId)
            .OrderBy(p => p.FiscalYear).ThenBy(p => p.PeriodNumber)
            .ToListAsync(ct);

        var selectedTo = toPeriodId.HasValue
            ? periods.FirstOrDefault(p => p.PeriodId == toPeriodId.Value)
            : requestedPeriodId.HasValue
                ? periods.FirstOrDefault(p => p.PeriodId == requestedPeriodId.Value)
                : periods.FirstOrDefault(p => p.StartDate <= asOfDate && p.EndDate >= asOfDate) ?? periods.LastOrDefault();
        var selectedFrom = fromPeriodId.HasValue
            ? periods.FirstOrDefault(p => p.PeriodId == fromPeriodId.Value)
            : selectedTo;
        var explicitSelection = toPeriodId.HasValue || requestedPeriodId.HasValue || fromPeriodId.HasValue;
        if ((selectedTo is null || selectedFrom is null) && explicitSelection
            || selectedTo is not null && selectedFrom is not null
                && (selectedFrom.FiscalYear != selectedTo.FiscalYear || selectedFrom.PeriodNumber > selectedTo.PeriodNumber))
        {
            throw new InvalidOperationException("invalid_report_range: Report range must stay inside one fiscal year and from-period must not follow to-period.");
        }

        static int PeriodKey(FinancialPeriod p) => p.FiscalYear * 100 + p.PeriodNumber;
        // No periods configured: an empty report for the as-of month (no projection rows can exist).
        var fromKey = selectedFrom is null ? 0 : PeriodKey(selectedFrom);
        var toKey = selectedTo is null ? 0 : PeriodKey(selectedTo);
        var toFiscalYear = selectedTo?.FiscalYear ?? asOfDate.Year;
        var startDate = selectedFrom?.StartDate ?? new DateOnly(asOfDate.Year, asOfDate.Month, 1);
        var endDate = selectedTo?.EndDate ?? asOfDate;
        var periodCode = selectedTo is null ? $"{asOfDate:yyyy-MM}"
            : selectedFrom!.PeriodId == selectedTo.PeriodId ? selectedTo.PeriodCode : $"{selectedFrom.PeriodCode}..{selectedTo.PeriodCode}";

        var accounts = await db.GlAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LegalEntityId == legalEntityId && a.AllowPosting)
            .OrderBy(a => a.AccountCode)
            .ToListAsync(ct);

        var hasDimensionFilter = departmentId.HasValue || branchId.HasValue || projectId.HasValue;
        var projectionRows = hasDimensionFilter
            ? await (
                from jl in db.JournalLines.AsNoTracking()
                join je in db.JournalEntries.AsNoTracking()
                    on new { jl.TenantId, jl.LegalEntityId, jl.JournalId } equals new { je.TenantId, je.LegalEntityId, je.JournalId }
                join p in db.FinancialPeriods.AsNoTracking()
                    on new { je.TenantId, je.LegalEntityId, je.PeriodId } equals new { p.TenantId, p.LegalEntityId, p.PeriodId }
                where jl.TenantId == tenantId && jl.LegalEntityId == legalEntityId
                    && (!departmentId.HasValue || jl.DepartmentId == departmentId.Value)
                    && (!branchId.HasValue || jl.BranchId == branchId.Value)
                    && (!projectId.HasValue || jl.ProjectId == projectId.Value)
                group jl by new { jl.AccountId, p.FiscalYear, p.PeriodNumber, IsYearEnd = je.SourceModule == GlSourceModules.YearEnd } into g
                select new
                {
                    g.Key.AccountId,
                    g.Key.FiscalYear,
                    g.Key.PeriodNumber,
                    g.Key.IsYearEnd,
                    DebitTotal = g.Sum(x => x.DebitAmount),
                    CreditTotal = g.Sum(x => x.CreditAmount)
                }).ToListAsync(ct)
            : await (
                from b in db.PeriodAccountBalances.AsNoTracking()
                join p in db.FinancialPeriods.AsNoTracking()
                    on new { b.TenantId, b.LegalEntityId, b.PeriodId } equals new { p.TenantId, p.LegalEntityId, p.PeriodId }
                where b.TenantId == tenantId && b.LegalEntityId == legalEntityId
                select new { b.AccountId, p.FiscalYear, p.PeriodNumber, b.IsYearEnd, b.DebitTotal, b.CreditTotal })
                .ToListAsync(ct);
        var rows = projectionRows.Select(x => new {
            x.AccountId,
            Key = x.FiscalYear * 100 + x.PeriodNumber,
            x.FiscalYear,
            x.IsYearEnd,
            x.DebitTotal,
            x.CreditTotal
        }).ToList();

        var tbRows = new List<TrialBalanceRow>();
        decimal totOpenDr = 0m, totOpenCr = 0m, totPerDr = 0m, totPerCr = 0m, totEndDr = 0m, totEndCr = 0m;
        var endingNetByAccountId = new Dictionary<Guid, decimal>();
        var activityNetByAccountId = new Dictionary<Guid, decimal>();
        var activityNetExclClosingByAccountId = new Dictionary<Guid, decimal>();
        var yearToDateNetByAccountId = new Dictionary<Guid, decimal>();

        foreach (var acct in accounts)
        {
            var ar = rows.Where(x => x.AccountId == acct.AccountId).ToList();
            var openNet = ar.Where(x => x.Key < fromKey).Sum(x => x.DebitTotal - x.CreditTotal);
            var perDr = ar.Where(x => x.Key >= fromKey && x.Key <= toKey).Sum(x => x.DebitTotal);
            var perCr = ar.Where(x => x.Key >= fromKey && x.Key <= toKey).Sum(x => x.CreditTotal);
            var endNet = ar.Where(x => x.Key <= toKey).Sum(x => x.DebitTotal - x.CreditTotal);
            var actNet = perDr - perCr;
            var actExclClosing = ar.Where(x => x.Key >= fromKey && x.Key <= toKey && !x.IsYearEnd).Sum(x => x.DebitTotal - x.CreditTotal);
            // Includes the closing journal, so current-year earnings drop to zero once the year is closed into Retained Earnings.
            var ytd = ar.Where(x => x.FiscalYear == toFiscalYear && x.Key <= toKey).Sum(x => x.DebitTotal - x.CreditTotal);
            endingNetByAccountId[acct.AccountId] = endNet;
            activityNetByAccountId[acct.AccountId] = actNet;
            activityNetExclClosingByAccountId[acct.AccountId] = actExclClosing;
            yearToDateNetByAccountId[acct.AccountId] = ytd;

            var openDr = openNet > 0m ? openNet : 0m;
            var openCr = openNet < 0m ? -openNet : 0m;
            var endDr = endNet > 0m ? endNet : 0m;
            var endCr = endNet < 0m ? -endNet : 0m;
            if (openDr == 0m && openCr == 0m && perDr == 0m && perCr == 0m) continue;
            tbRows.Add(new TrialBalanceRow(acct.AccountId, acct.AccountCode, acct.Name, acct.AccountType, acct.NormalBalance,
                openDr, openCr, perDr, perCr, endDr, endCr));
            totOpenDr += openDr; totOpenCr += openCr; totPerDr += perDr; totPerCr += perCr; totEndDr += endDr; totEndCr += endCr;
        }

        var tb = new TrialBalanceReport(selectedTo?.PeriodId, periodCode, startDate, endDate,
            totOpenDr, totOpenCr, totPerDr, totPerCr, totEndDr, totEndCr, totEndDr == totEndCr, tbRows);

        var revLines = accounts.Where(a => a.AccountType == GlAccountTypes.Revenue)
            .Select(a => new StatementAccountLine(a.AccountId, a.AccountCode, a.Name, a.AccountType, -activityNetExclClosingByAccountId.GetValueOrDefault(a.AccountId)))
            .Where(x => x.Amount != 0m).ToList();
        var expLines = accounts.Where(a => a.AccountType == GlAccountTypes.Expense)
            .Select(a => new StatementAccountLine(a.AccountId, a.AccountCode, a.Name, a.AccountType, activityNetExclClosingByAccountId.GetValueOrDefault(a.AccountId)))
            .Where(x => x.Amount != 0m).ToList();
        var totRev = revLines.Sum(x => x.Amount);
        var totExp = expLines.Sum(x => x.Amount);
        var netIncome = totRev - totExp;
        var pnl = new ProfitAndLossReport(totRev, totExp, netIncome, revLines, expLines);

        var assetLines = accounts.Where(a => a.AccountType == GlAccountTypes.Asset)
            .Select(a => new StatementAccountLine(a.AccountId, a.AccountCode, a.Name, a.AccountType, endingNetByAccountId.GetValueOrDefault(a.AccountId)))
            .Where(x => x.Amount != 0m).ToList();
        var liabLines = accounts.Where(a => a.AccountType == GlAccountTypes.Liability)
            .Select(a => new StatementAccountLine(a.AccountId, a.AccountCode, a.Name, a.AccountType, -endingNetByAccountId.GetValueOrDefault(a.AccountId)))
            .Where(x => x.Amount != 0m).ToList();
        var eqLines = accounts.Where(a => a.AccountType == GlAccountTypes.Equity)
            .Select(a => new StatementAccountLine(a.AccountId, a.AccountCode, a.Name, a.AccountType, -endingNetByAccountId.GetValueOrDefault(a.AccountId)))
            .Where(x => x.Amount != 0m).ToList();
        var currentEarnings = accounts.Where(a => a.AccountType is GlAccountTypes.Revenue or GlAccountTypes.Expense)
            .Sum(a => -yearToDateNetByAccountId.GetValueOrDefault(a.AccountId));
        var totalPnlToDate = accounts.Where(a => a.AccountType is GlAccountTypes.Revenue or GlAccountTypes.Expense)
            .Sum(a => -endingNetByAccountId.GetValueOrDefault(a.AccountId));
        var priorUnclosed = totalPnlToDate - currentEarnings;
        var totAssets = assetLines.Sum(x => x.Amount);
        var totLiab = liabLines.Sum(x => x.Amount);
        var totEq = eqLines.Sum(x => x.Amount);
        var totLiabEq = totLiab + totEq + currentEarnings + priorUnclosed;
        var bs = new BalanceSheetReport(totAssets, totLiab, totEq, currentEarnings, priorUnclosed, totLiabEq, totAssets == totLiabEq, assetLines, liabLines, eqLines);

        var cashFlow = BuildCashFlow(accounts, activityNetExclClosingByAccountId, endingNetByAccountId, netIncome);

        // 5-Control Reconciliations (historical GL carrying balances excluding period-end FX revaluation adjustments which auto-reverse on Day 1 per OD-18)
        var allGlTotals = await (
            from jl in db.JournalLines.AsNoTracking()
            join je in db.JournalEntries.AsNoTracking()
                on new { jl.TenantId, jl.LegalEntityId, jl.JournalId } equals new { je.TenantId, je.LegalEntityId, je.JournalId }
            where jl.TenantId == tenantId && jl.LegalEntityId == legalEntityId
                && je.SourceModule != GlSourceModules.FxRevaluation
            group jl by jl.AccountId into g
            select new { AccountId = g.Key, NetDebit = g.Sum(x => x.DebitAmount - x.CreditAmount) })
            .ToDictionaryAsync(x => x.AccountId, x => decimal.Round(x.NetDebit, 2, MidpointRounding.AwayFromZero), ct);

        var mappings = await db.AccountMappings.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LegalEntityId == legalEntityId)
            .ToDictionaryAsync(m => m.PurposeCode, m => m.AccountId, StringComparer.Ordinal, ct);
        var accountById = accounts.ToDictionary(a => a.AccountId);

        // Subledger totals (functional carrying balances so FX subledgers tie cleanly to functional GL control accounts)
        var openClearingPayments = await db.SupplierPayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.RemainingClearingAmount > 0m)
            .Select(p => p.FunctionalRemainingClearingAmount > 0m ? p.FunctionalRemainingClearingAmount : p.RemainingClearingAmount)
            .ToListAsync(ct);
        var subClearing = decimal.Round(openClearingPayments.Sum(), 2, MidpointRounding.AwayFromZero);

        var openArRows = await db.CustomerReceivables.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId && r.OpenAmount > 0m)
            .Select(r => new { r.DueDate, OpenAmount = r.FunctionalOpenAmount > 0m ? r.FunctionalOpenAmount : r.OpenAmount })
            .ToListAsync(ct);
        var unappliedReceipts = await db.CustomerReceipts.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId && r.Status != CustomerReceiptStatuses.Reversed && r.UnappliedAmount > 0m)
            .Select(r => r.FunctionalUnappliedAmount > 0m ? r.FunctionalUnappliedAmount : r.UnappliedAmount)
            .ToListAsync(ct);
        var subArNet = decimal.Round(openArRows.Sum(x => x.OpenAmount) - unappliedReceipts.Sum(), 2, MidpointRounding.AwayFromZero);

        var invPools = await db.ValuationPools.AsNoTracking()
            .Where(v => v.TenantId == tenantId && v.LegalEntityId == legalEntityId)
            .Select(v => v.CarryingValueAmount)
            .ToListAsync(ct);
        var subInventory = decimal.Round(invPools.Sum(), 2, MidpointRounding.AwayFromZero);

        var openGrniLines = await db.ReceiptAccrualLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.LegalEntityId == legalEntityId && l.RemainingOpenLineAmount > 0m)
            .Select(l => l.RemainingOpenLineAmount)
            .ToListAsync(ct);
        var subGrni = decimal.Round(openGrniLines.Sum(), 2, MidpointRounding.AwayFromZero);

        var openApRows = await db.PayableItems.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.RemainingOpenAmount > 0m)
            .Select(p => new { p.DueDate, RemainingOpenAmount = p.FunctionalRemainingOpenAmount > 0m ? p.FunctionalRemainingOpenAmount : p.RemainingOpenAmount })
            .ToListAsync(ct);
        var subAp = decimal.Round(openApRows.Sum(x => x.RemainingOpenAmount), 2, MidpointRounding.AwayFromZero);

        ControlReconciliationRow BuildRecon(string purpose, string label, bool creditNormal, decimal subBal, int openCount, string okNote)
        {
            if (!mappings.TryGetValue(purpose, out var acctId) || !accountById.TryGetValue(acctId, out var acct))
            {
                return new ControlReconciliationRow(purpose, label, null, null, null, 0m, subBal, -subBal, "UNMAPPED", openCount, "Akun kontrol GL belum dipetakan.");
            }

            var rawNetDr = allGlTotals.GetValueOrDefault(acctId, 0m);
            var glBal = creditNormal ? -rawNetDr : rawNetDr;
            var variance = decimal.Round(glBal - subBal, 2, MidpointRounding.AwayFromZero);
            var status = variance == 0m ? "RECONCILED" : "VARIANCE";
            var exp = status == "RECONCILED" ? $"GL {acct.AccountCode} {okNote}" : $"Selisih GL vs Subledger sebesar {variance:N2} IDR perlu ditelusuri.";
            return new ControlReconciliationRow(purpose, label, acct.AccountCode, acct.Name, acctId, glBal, subBal, variance, status, openCount, exp);
        }

        var reconciliations = new List<ControlReconciliationRow>
        {
            BuildRecon(GlMappingPurposes.BankOutboundClearing, "Kliring Pembayaran Keluar", true, subClearing, openClearingPayments.Count, "seimbang dengan pembayaran keluar belum terekonsiliasi bank."),
            BuildRecon(GlMappingPurposes.ArTradeControl, "Kontrol Piutang Usaha (AR)", false, subArNet, openArRows.Count, "seimbang dengan Piutang Terbuka dikurangi Penerimaan Belum Alokasi."),
            BuildRecon(GlMappingPurposes.InventoryAsset, "Persediaan Barang Dagang", false, subInventory, invPools.Count, "seimbang dengan total nilai tercatat rata-rata tertimbang."),
            BuildRecon(GlMappingPurposes.GrniClearing, "Akrual GRNI Belum Difaktur", true, subGrni, openGrniLines.Count, "seimbang dengan sisa baris penerimaan bernilai yang belum ditagih pemasok."),
            BuildRecon(GlMappingPurposes.ApTradeControl, "Kontrol Hutang Usaha (AP)", true, subAp, openApRows.Count, "seimbang dengan total saldo terbuka kartu Hutang Usaha (AP).")
        };

        if (mappings.ContainsKey(GlMappingPurposes.SupplierAdvances))
        {
            var openSupAdv = await db.SupplierAdvances.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.LegalEntityId == legalEntityId && (a.Status == AdvanceStatuses.Open || a.Status == AdvanceStatuses.PartiallyApplied) && a.RemainingAmount > 0m)
                .Select(a => a.RemainingAmount).ToListAsync(ct);
            var openSupRef = await db.SupplierRefundReceivables.AsNoTracking()
                .Where(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId && r.Status == RefundReceivableStatuses.Open)
                .Select(r => r.Amount).ToListAsync(ct);
            reconciliations.Add(BuildRecon(GlMappingPurposes.SupplierAdvances, "Uang Muka & Piutang Pengembalian Pemasok", false,
                decimal.Round(openSupAdv.Sum() + openSupRef.Sum(), 2, MidpointRounding.AwayFromZero), openSupAdv.Count + openSupRef.Count,
                "seimbang dengan uang muka pemasok dan piutang pengembalian terbuka."));
        }

        if (mappings.ContainsKey(GlMappingPurposes.CustomerAdvances))
        {
            var openCustAdv = await db.CustomerAdvances.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.LegalEntityId == legalEntityId && (a.Status == AdvanceStatuses.Open || a.Status == AdvanceStatuses.PartiallyApplied) && a.RemainingAmount > 0m)
                .Select(a => a.RemainingAmount).ToListAsync(ct);
            reconciliations.Add(BuildRecon(GlMappingPurposes.CustomerAdvances, "Uang Muka Pelanggan", true,
                decimal.Round(openCustAdv.Sum(), 2, MidpointRounding.AwayFromZero), openCustAdv.Count,
                "seimbang dengan saldo uang muka pelanggan yang belum diaplikasikan."));
        }

        if (mappings.ContainsKey(GlMappingPurposes.InventoryInTransit))
        {
            var openTransit = await db.InventoryTransferOrders.AsNoTracking()
                .Where(t => t.TenantId == tenantId && t.LegalEntityId == legalEntityId && t.Status == Inventory.InventoryOperationStatuses.Dispatched)
                .Select(t => new { t.TransferOrderId, t.DispatchedCarryingAmount }).ToListAsync(ct);
            var openTransferIds = openTransit.Select(transfer => transfer.TransferOrderId).ToArray();
            var transitPriceDifferences = await db.FifoTransitBillAdjustments.AsNoTracking()
                .Where(adjustment => adjustment.TenantId == tenantId && adjustment.LegalEntityId == legalEntityId &&
                    openTransferIds.Contains(adjustment.TransferOrderId))
                .SumAsync(adjustment => adjustment.ValueDelta, ct);
            var transitStandardChanges = await db.StandardCostTransitAdjustments.AsNoTracking()
                .Where(adjustment => adjustment.TenantId == tenantId && adjustment.LegalEntityId == legalEntityId &&
                    openTransferIds.Contains(adjustment.TransferOrderId)).SumAsync(adjustment => adjustment.ValueDelta, ct);
            var transitLandedCosts = await db.Set<Inventory.LandedCostTransitFragment>().AsNoTracking()
                .Where(fragment => fragment.TenantId == tenantId && fragment.LegalEntityId == legalEntityId &&
                    openTransferIds.Contains(fragment.TransferOrderId)).SumAsync(fragment => fragment.ValueDelta, ct);
            reconciliations.Add(BuildRecon(GlMappingPurposes.InventoryInTransit, "Persediaan Dalam Perjalanan (In-Transit)", false,
                decimal.Round(openTransit.Sum(transfer => transfer.DispatchedCarryingAmount) + transitPriceDifferences + transitStandardChanges + transitLandedCosts, 2, MidpointRounding.AwayFromZero), openTransit.Count,
                "seimbang dengan transfer antar-gudang yang sedang dalam perjalanan."));
        }

        var apAging = ComputeAging(openApRows.Select(x => (x.DueDate, x.RemainingOpenAmount)), asOfDate);
        var arAging = ComputeAging(openArRows.Select(x => (x.DueDate, x.OpenAmount)), asOfDate);

        var closeReviews = await db.PeriodCloseReviews.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(30)
            .ToListAsync(ct);

        string? normalizedGroupBy = null;
        IReadOnlyList<DimensionPnlRow>? breakdown = null;
        if (!string.IsNullOrWhiteSpace(groupByDimension) && DimensionTypes.IsValid(groupByDimension))
        {
            normalizedGroupBy = DimensionTypes.Normalize(groupByDimension);
            var pnlAccountTypes = accounts
                .Where(a => a.AccountType is GlAccountTypes.Revenue or GlAccountTypes.Expense)
                .ToDictionary(a => a.AccountId, a => a.AccountType);
            var pnlAccountIds = pnlAccountTypes.Keys.ToList();

            var rawPnlLines = await (
                from jl in db.JournalLines.AsNoTracking()
                join je in db.JournalEntries.AsNoTracking()
                    on new { jl.TenantId, jl.LegalEntityId, jl.JournalId } equals new { je.TenantId, je.LegalEntityId, je.JournalId }
                join p in db.FinancialPeriods.AsNoTracking()
                    on new { je.TenantId, je.LegalEntityId, je.PeriodId } equals new { p.TenantId, p.LegalEntityId, p.PeriodId }
                where jl.TenantId == tenantId && jl.LegalEntityId == legalEntityId
                    && je.SourceModule != GlSourceModules.YearEnd
                    && pnlAccountIds.Contains(jl.AccountId)
                    && (p.FiscalYear * 100 + p.PeriodNumber) >= fromKey
                    && (p.FiscalYear * 100 + p.PeriodNumber) <= toKey
                    && (!departmentId.HasValue || jl.DepartmentId == departmentId.Value)
                    && (!branchId.HasValue || jl.BranchId == branchId.Value)
                    && (!projectId.HasValue || jl.ProjectId == projectId.Value)
                select new { jl.AccountId, jl.DebitAmount, jl.CreditAmount, jl.DepartmentId, jl.BranchId, jl.ProjectId })
                .ToListAsync(ct);

            var dimValues = await db.DimensionValues.AsNoTracking()
                .Where(d => d.TenantId == tenantId && d.DimensionType == normalizedGroupBy)
                .ToDictionaryAsync(d => d.DimensionValueId, ct);

            breakdown = rawPnlLines
                .GroupBy(x => normalizedGroupBy switch
                {
                    DimensionTypes.Department => x.DepartmentId,
                    DimensionTypes.Branch => x.BranchId,
                    _ => x.ProjectId
                })
                .Select(g =>
                {
                    decimal rev = 0m, exp = 0m;
                    foreach (var row in g)
                    {
                        var net = row.DebitAmount - row.CreditAmount;
                        if (pnlAccountTypes[row.AccountId] == GlAccountTypes.Revenue) rev += -net;
                        else exp += net;
                    }

                    var dim = g.Key.HasValue ? dimValues.GetValueOrDefault(g.Key.Value) : null;
                    return new DimensionPnlRow(g.Key, dim?.Code ?? "UNASSIGNED", dim?.Name ?? "(Unassigned)", rev, exp, rev - exp);
                })
                .Where(r => r.TotalRevenue != 0m || r.TotalExpense != 0m)
                .OrderBy(r => r.DimensionValueId is null ? 1 : 0)
                .ThenBy(r => r.Code, StringComparer.Ordinal)
                .ToList();
        }

        return new AccountingReportsSnapshot(tb, pnl, bs, cashFlow, selectedFrom?.PeriodId, selectedTo?.PeriodId, reconciliations, apAging, arAging,
            periods.OrderByDescending(p => p.FiscalYear).ThenByDescending(p => p.PeriodNumber).ToList(), closeReviews, normalizedGroupBy, breakdown);
    }

    /// <summary>Indirect method. Cash = CASH_BANK accounts; financing = equity; investing has no category until S33; all other balance-sheet accounts are operating.</summary>
    public static CashFlowReport BuildCashFlow(
        IReadOnlyList<GlAccount> accounts,
        IReadOnlyDictionary<Guid, decimal> activityNetDebit,
        IReadOnlyDictionary<Guid, decimal> endingNetDebit,
        decimal netIncome)
    {
        decimal cashDelta = 0m, closingCash = 0m;
        var operating = new List<StatementAccountLine>();
        var financing = new List<StatementAccountLine>();
        foreach (var acct in accounts)
        {
            var n = activityNetDebit.GetValueOrDefault(acct.AccountId);
            if (acct.AccountCategory == GlAccountCategories.CashBank)
            {
                cashDelta += n;
                closingCash += endingNetDebit.GetValueOrDefault(acct.AccountId);
                continue;
            }

            if (n == 0m) continue;
            var line = new StatementAccountLine(acct.AccountId, acct.AccountCode, acct.Name, acct.AccountType, -n);
            if (acct.AccountType == GlAccountTypes.Equity) financing.Add(line);
            else if (acct.AccountType is GlAccountTypes.Asset or GlAccountTypes.Liability) operating.Add(line);
        }

        var op = operating.Sum(l => l.Amount);
        var fin = financing.Sum(l => l.Amount);
        return new CashFlowReport(netIncome, op, 0m, fin, cashDelta, closingCash - cashDelta, closingCash,
            netIncome + op + fin == cashDelta, operating, financing);
    }

    public static async Task<IReadOnlyList<AccountLedgerEntryRow>> GetAccountLedgerAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid accountId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken ct)
    {
        var acct = await db.GlAccounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == legalEntityId && a.AccountId == accountId, ct);
        if (acct is null) return [];

        var query =
            from jl in db.JournalLines.AsNoTracking()
            join je in db.JournalEntries.AsNoTracking()
                on new { jl.TenantId, jl.LegalEntityId, jl.JournalId } equals new { je.TenantId, je.LegalEntityId, je.JournalId }
            where jl.TenantId == tenantId
                && jl.LegalEntityId == legalEntityId
                && jl.AccountId == accountId
            select new
            {
                je.JournalId,
                je.JournalNumber,
                je.PostingDate,
                je.EntryKind,
                je.SourceModule,
                je.SourceDocumentType,
                je.SourceDocumentId,
                Description = jl.Description ?? je.Description,
                jl.DebitAmount,
                jl.CreditAmount,
                je.PostedAtUtc,
                jl.LineNumber
            };

        if (fromDate.HasValue) query = query.Where(x => x.PostingDate >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(x => x.PostingDate <= toDate.Value);

        var rows = await query
            .OrderBy(x => x.PostingDate)
            .ThenBy(x => x.PostedAtUtc)
            .ThenBy(x => x.LineNumber)
            .ToListAsync(ct);

        var creditNormal = acct.NormalBalance == GlNormalBalances.Credit;
        decimal running = 0m;
        var result = new List<AccountLedgerEntryRow>(rows.Count);
        foreach (var r in rows)
        {
            var delta = creditNormal ? (r.CreditAmount - r.DebitAmount) : (r.DebitAmount - r.CreditAmount);
            running = decimal.Round(running + delta, 2, MidpointRounding.AwayFromZero);
            result.Add(new AccountLedgerEntryRow(
                r.JournalId, r.JournalNumber, r.PostingDate, r.EntryKind,
                r.SourceModule, r.SourceDocumentType, r.SourceDocumentId, r.Description,
                r.DebitAmount, r.CreditAmount, running));
        }

        return result;
    }

    public static string BuildTrialBalanceCsv(TrialBalanceReport tb)
    {
        var sb = new StringBuilder();
        sb.AppendLine("AccountCode,AccountName,AccountType,OpeningDebit,OpeningCredit,PeriodDebit,PeriodCredit,EndingDebit,EndingCredit");
        foreach (var r in tb.Rows)
        {
            var safeName = r.AccountName.Replace("\"", "\"\"", StringComparison.Ordinal);
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{r.AccountCode},\"{safeName}\",{r.AccountType},{r.OpeningDebit:F2},{r.OpeningCredit:F2},{r.PeriodDebit:F2},{r.PeriodCredit:F2},{r.EndingDebit:F2},{r.EndingCredit:F2}"));
        }

        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"TOTAL,\"Total Neraca Saldo ({tb.PeriodCode})\",SUMMARY,{tb.TotalOpeningDebit:F2},{tb.TotalOpeningCredit:F2},{tb.TotalPeriodDebit:F2},{tb.TotalPeriodCredit:F2},{tb.TotalEndingDebit:F2},{tb.TotalEndingCredit:F2}"));
        return sb.ToString();
    }

    public static async Task<PeriodCloseOutcome> ClosePeriodAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid periodId,
        string? note,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        var period = await LockPeriodAsync(db, tenantId, legalEntityId, periodId, ct);
        if (period is null)
        {
            return PeriodCloseOutcome.Fail(404, "period_not_found", "Financial period not found", "The requested financial period does not exist in this entity.");
        }

        if (period.Status != FinancialPeriodStatuses.Open)
        {
            return PeriodCloseOutcome.Fail(409, "period_not_open", "Period is not open", $"Financial period '{period.PeriodCode}' is currently '{period.Status}'.");
        }

        var earlierOpen = await PeriodCloseChecklistService.EarlierOpenPeriodsAsync(db, period, ct);
        if (earlierOpen.Count > 0)
        {
            return PeriodCloseOutcome.Fail(409, "prior_period_not_closed", "Earlier period still open",
                $"Close earlier periods first: {string.Join(", ", earlierOpen.Select(p => p.PeriodCode))}.");
        }

        if (!await PeriodCloseChecklistService.ProjectionMatchesAsync(db, tenantId, legalEntityId, period.PeriodId, ct))
        {
            return PeriodCloseOutcome.Fail(409, "period_balance_projection_mismatch", "Period balance projection mismatch", "The period balance projection does not equal posted journal lines; close is blocked.");
        }

        var snap = await BuildSnapshotAsync(db, tenantId, legalEntityId, periodId, period.EndDate, ct);
        if (!snap.TrialBalance.IsBalanced)
        {
            return PeriodCloseOutcome.Fail(409, "trial_balance_unbalanced", "Trial balance is not balanced", "Cannot close a financial period while total debits do not equal total credits.");
        }

        var variances = snap.Reconciliations.Where(r => r.Status != "RECONCILED").ToList();
        var totalVar = decimal.Round(variances.Sum(v => Math.Abs(v.VarianceAmount)), 2, MidpointRounding.AwayFromZero);
        if (variances.Count > 0)
        {
            return PeriodCloseOutcome.Fail(
                409, "period_close_control_variance", "Control account variance blocks close",
                $"Found {variances.Count} control variance(s) totaling {totalVar:N2} IDR. Resolve variances before closing.");
        }

        var dispatched = await PeriodCloseChecklistService.DispatchedUninvoicedAsync(db, tenantId, legalEntityId, period.EndDate, ct);
        if (dispatched.Count > 0)
        {
            var ack = await PeriodCloseChecklistService.CurrentAcknowledgementAsync(db, period, ct);
            if (ack is null || ack.EvidenceHash != PeriodCloseChecklistService.HashLines(dispatched))
            {
                return PeriodCloseOutcome.Fail(409, "dispatched_uninvoiced_unacknowledged", "Dispatched-uninvoiced lines not acknowledged",
                    $"{dispatched.Count} dispatched line(s) are not invoiced by {period.EndDate:yyyy-MM-dd}; acknowledge the current list in the close checklist.");
            }
        }

        // S30 period-end FX revaluation close gate (OD-18): required whenever open FX monetary balances exist.
        if (period.PeriodNumber <= 12)
        {
            var fxPrev = await FxRevaluationService.PreviewAsync(db, tenantId, legalEntityId, periodId, ct);
            if (fxPrev is { Lines.Count: > 0 })
            {
                var postedRun = await db.FxRevaluationRuns.AsNoTracking()
                    .SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId
                        && r.PeriodId == periodId && r.CloseCycle == period.ReopenCount && r.Status == FxRevaluationRunStatuses.Posted, ct);
                if (postedRun is null || !string.Equals(postedRun.SnapshotHash, fxPrev.SnapshotHash, StringComparison.Ordinal))
                {
                    return PeriodCloseOutcome.Fail(409, "fx_revaluation_required", "Period-end FX revaluation required",
                        $"Period '{period.PeriodCode}' has {fxPrev.Lines.Count} open foreign-currency monetary position(s); run period-end FX revaluation before closing (OD-18).");
                }
            }
        }

        if (await StandardCostCloseReview.CheckAsync(db, period, ct) is { Status: CloseChecklistStatuses.Pending })
            return PeriodCloseOutcome.Fail(409, "standard_cost_variance_review_required", "Review standard cost variances",
                "Acknowledge the current standard cost variances before closing the period.");

        if (await FixedAssetService.HasMissingDepreciationAsync(db, period, ct))
            return PeriodCloseOutcome.Fail(409, "fixed_asset_depreciation_required", "Fixed asset depreciation required",
                "Post depreciation due through this period before closing.");

        var grniRow = snap.Reconciliations.FirstOrDefault(r => r.PurposeCode == GlMappingPurposes.GrniClearing);
        period.Close(actorUserId, note, nowUtc);
        await PeriodCloseChecklistService.AssignAuditNumbersAsync(db, period, nowUtc, ct);

        var review = PeriodCloseReview.Create(
            Guid.NewGuid(), tenantId, legalEntityId, period.PeriodId, period.PeriodCode,
            PeriodCloseActionTypes.Closed,
            snap.TrialBalance.TotalEndingDebit, snap.TrialBalance.TotalEndingCredit,
            variances.Count, totalVar, grniRow?.SubledgerBalance ?? 0m,
            JsonSerializer.Serialize(new { snap.Reconciliations }),
            note, actorUserId, nowUtc);

        db.PeriodCloseReviews.Add(review);
        db.AuditEvents.Add(AuditEvent.Append(
            Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            "GL_PERIOD_CLOSED", "FinancialPeriod", period.PeriodId.ToString("D"),
            $"Closed financial period {period.PeriodCode} (TB {snap.TrialBalance.TotalEndingDebit:0.00})",
            JsonSerializer.Serialize(new { period.PeriodCode, review.CloseReviewId, variances = variances.Count }),
            nowUtc));
        db.OutboxMessages.Add(OutboxMessage.Create(
            Guid.NewGuid(), tenantId, legalEntityId,
            "gl.period.closed", review.CloseReviewId.ToString("D"),
            JsonSerializer.Serialize(new { period.PeriodId, period.PeriodCode, review.CloseReviewId }),
            nowUtc));

        await db.SaveChangesAsync(ct);
        return PeriodCloseOutcome.Ok(period, review);
    }

    public static async Task<PeriodCloseOutcome> LockPeriodPermanentlyAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid periodId,
        string? note,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        var period = await LockPeriodAsync(db, tenantId, legalEntityId, periodId, ct);
        if (period is null)
        {
            return PeriodCloseOutcome.Fail(404, "period_not_found", "Financial period not found", "The requested financial period does not exist in this entity.");
        }

        if (period.Status != FinancialPeriodStatuses.Closed)
        {
            return PeriodCloseOutcome.Fail(409, "period_must_be_closed_before_lock", "Period must be closed first", $"Only CLOSED periods can be permanently locked (current: '{period.Status}').");
        }

        var snap = await BuildSnapshotAsync(db, tenantId, legalEntityId, periodId, period.EndDate, ct);
        var variances = snap.Reconciliations.Where(r => r.Status != "RECONCILED").ToList();
        var grniRow = snap.Reconciliations.FirstOrDefault(r => r.PurposeCode == GlMappingPurposes.GrniClearing);

        period.Lock(actorUserId, note, nowUtc);
        var review = PeriodCloseReview.Create(
            Guid.NewGuid(), tenantId, legalEntityId, period.PeriodId, period.PeriodCode,
            PeriodCloseActionTypes.Locked,
            snap.TrialBalance.TotalEndingDebit, snap.TrialBalance.TotalEndingCredit,
            variances.Count, decimal.Round(variances.Sum(v => Math.Abs(v.VarianceAmount)), 2, MidpointRounding.AwayFromZero),
            grniRow?.SubledgerBalance ?? 0m,
            JsonSerializer.Serialize(new { locked = true }),
            note, actorUserId, nowUtc);

        db.PeriodCloseReviews.Add(review);
        db.AuditEvents.Add(AuditEvent.Append(
            Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            "GL_PERIOD_LOCKED", "FinancialPeriod", period.PeriodId.ToString("D"),
            $"Permanently locked financial period {period.PeriodCode}",
            JsonSerializer.Serialize(new { period.PeriodCode, review.CloseReviewId }),
            nowUtc));

        await db.SaveChangesAsync(ct);
        return PeriodCloseOutcome.Ok(period, review);
    }

    public static async Task<PeriodCloseOutcome> ReopenPeriodAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid periodId,
        string reason,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct,
        bool viaFiscalYearReopen = false)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return PeriodCloseOutcome.Fail(400, "period_reopen_reason_required", "Reopen reason required", "A written justification is mandatory to reopen a closed financial period.");
        }

        var period = await LockPeriodAsync(db, tenantId, legalEntityId, periodId, ct);
        if (period is null)
        {
            return PeriodCloseOutcome.Fail(404, "period_not_found", "Financial period not found", "The requested financial period does not exist in this entity.");
        }

        var yearClosed = await db.FiscalYears.AsNoTracking().AnyAsync(
            y => y.TenantId == tenantId && y.LegalEntityId == legalEntityId && y.Year == period.FiscalYear && y.Status == FiscalYearStatuses.Closed, ct);
        if (yearClosed && !viaFiscalYearReopen)
        {
            return PeriodCloseOutcome.Fail(409, "fiscal_year_closed", "Fiscal year is closed", $"Fiscal year {period.FiscalYear} is closed; reopen the fiscal year instead of its periods.");
        }

        try
        {
            period.ReopenFromClosed(actorUserId, reason, nowUtc);
        }
        catch (InvalidOperationException ex)
        {
            var code = ex.Message.StartsWith("period_locked_reopen_blocked", StringComparison.Ordinal)
                ? "period_locked_reopen_blocked"
                : "period_not_closed";
            return PeriodCloseOutcome.Fail(409, code, "Cannot reopen period", ex.Message);
        }

        var snap = await BuildSnapshotAsync(db, tenantId, legalEntityId, periodId, period.EndDate, ct);
        var grniRow = snap.Reconciliations.FirstOrDefault(r => r.PurposeCode == GlMappingPurposes.GrniClearing);
        var review = PeriodCloseReview.Create(
            Guid.NewGuid(), tenantId, legalEntityId, period.PeriodId, period.PeriodCode,
            PeriodCloseActionTypes.Reopened,
            snap.TrialBalance.TotalEndingDebit, snap.TrialBalance.TotalEndingCredit,
            snap.Reconciliations.Count(r => r.Status != "RECONCILED"),
            decimal.Round(snap.Reconciliations.Where(r => r.Status != "RECONCILED").Sum(v => Math.Abs(v.VarianceAmount)), 2, MidpointRounding.AwayFromZero),
            grniRow?.SubledgerBalance ?? 0m,
            JsonSerializer.Serialize(new { reopened = true, reason = reason.Trim() }),
            reason, actorUserId, nowUtc);

        db.PeriodCloseReviews.Add(review);
        db.AuditEvents.Add(AuditEvent.Append(
            Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            "GL_PERIOD_REOPENED", "FinancialPeriod", period.PeriodId.ToString("D"),
            $"Reopened closed financial period {period.PeriodCode}: {reason.Trim()}",
            JsonSerializer.Serialize(new { period.PeriodCode, review.CloseReviewId, reason = reason.Trim() }),
            nowUtc));

        await db.SaveChangesAsync(ct);
        return PeriodCloseOutcome.Ok(period, review);
    }

    private static Task<FinancialPeriod?> LockPeriodAsync(AtheraDbContext db, Guid tenantId, Guid legalEntityId, Guid periodId, CancellationToken ct) =>
        db.FinancialPeriods
            .FromSqlInterpolated($"""
                SELECT * FROM gl.financial_periods
                WHERE tenant_id = {tenantId}
                  AND legal_entity_id = {legalEntityId}
                  AND period_id = {periodId}
                FOR UPDATE
                """)
            .SingleOrDefaultAsync(ct);

    private static AgingBucketTotals ComputeAging(IEnumerable<(DateOnly DueDate, decimal OpenAmount)> items, DateOnly asOfDate)
    {
        decimal c0 = 0m, c1 = 0m, c2 = 0m, c3 = 0m, c4 = 0m;
        int count = 0;
        foreach (var (dueDate, openAmt) in items)
        {
            if (openAmt <= 0m) continue;
            count++;
            var (bucket, _) = ArAgingBuckets.Classify(dueDate, asOfDate);
            switch (bucket)
            {
                case ArAgingBuckets.Current: c0 += openAmt; break;
                case ArAgingBuckets.Days1To30: c1 += openAmt; break;
                case ArAgingBuckets.Days31To60: c2 += openAmt; break;
                case ArAgingBuckets.Days61To90: c3 += openAmt; break;
                default: c4 += openAmt; break;
            }
        }

        return new AgingBucketTotals(
            decimal.Round(c0, 2, MidpointRounding.AwayFromZero),
            decimal.Round(c1, 2, MidpointRounding.AwayFromZero),
            decimal.Round(c2, 2, MidpointRounding.AwayFromZero),
            decimal.Round(c3, 2, MidpointRounding.AwayFromZero),
            decimal.Round(c4, 2, MidpointRounding.AwayFromZero),
            decimal.Round(c0 + c1 + c2 + c3 + c4, 2, MidpointRounding.AwayFromZero),
            count);
    }
}
