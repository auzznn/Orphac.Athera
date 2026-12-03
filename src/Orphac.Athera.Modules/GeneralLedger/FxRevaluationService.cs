using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record FxRevaluationPreviewLine(
    string ItemCategory,
    Guid AccountId,
    string AccountCode,
    string AccountName,
    Guid? SourceDocumentId,
    string SourceReference,
    Guid? PartnerId,
    string CurrencyCode,
    decimal ForeignOpenAmount,
    decimal HistoricalFunctionalAmount,
    decimal? ClosingRate,
    decimal RevaluedFunctionalAmount,
    decimal UnrealizedGainLoss)
{
    internal Guid? DepartmentId { get; init; }
}

public sealed record FxRevaluationPreview(
    Guid PeriodId,
    string PeriodCode,
    DateOnly RevaluationDate,
    DateOnly ReversalDate,
    string FunctionalCurrencyCode,
    string SnapshotHash,
    decimal TotalUnrealizedGain,
    decimal TotalUnrealizedLoss,
    decimal NetUnrealizedAmount,
    bool CanRun,
    IReadOnlyList<string> Blockers,
    IReadOnlyList<FxRevaluationPreviewLine> Lines);

public sealed record FxRevaluationOutcome(
    bool Succeeded,
    bool IdempotentReplay,
    int StatusCode,
    string? ErrorCode,
    string? ErrorDetail,
    FxRevaluationRun? Run,
    IReadOnlyList<FxRevaluationLine> Lines)
{
    public static FxRevaluationOutcome Fail(int status, string code, string detail) =>
        new(false, false, status, code, detail, null, Array.Empty<FxRevaluationLine>());

    public static FxRevaluationOutcome Ok(FxRevaluationRun run, IReadOnlyList<FxRevaluationLine> lines, bool replay = false) =>
        new(true, replay, replay ? 200 : 201, null, null, run, lines);
}

/// <summary>
/// S30 Period-End Revaluation engine (OD-18 / IAS 21):
/// revalues open FX AR, AP, and monetary GL accounts at period-end ACCOUNTING rate,
/// posts atomic Day 1 auto-reversal in next open period, excludes non-monetary items
/// (inventory, fixed assets, advances), and supersedes runs cleanly on reopen cascade.
/// </summary>
public static class FxRevaluationService
{
    internal const string UndoDocumentType = "FX_REVALUATION_UNDO";
    internal const string UndoDayOneDocumentType = "FX_REVALUATION_UNDO_REV";

    private static readonly HashSet<string> NonMonetaryExcludedPurposes = new(StringComparer.Ordinal)
    {
        GlMappingPurposes.InventoryAsset,
        GlMappingPurposes.InventoryInTransit,
        GlMappingPurposes.GrniClearing,
        GlMappingPurposes.SupplierAdvances,
        GlMappingPurposes.CustomerAdvances,
        GlMappingPurposes.ArTradeControl,
        GlMappingPurposes.ApTradeControl
    };

    public static decimal ComputeUnrealizedGainLoss(string itemCategory, decimal historicalFunctional, decimal revaluedFunctional) =>
        itemCategory == FxRevaluationItemCategories.ApPayable
            ? decimal.Round(historicalFunctional - revaluedFunctional, 2, MidpointRounding.AwayFromZero)
            : decimal.Round(revaluedFunctional - historicalFunctional, 2, MidpointRounding.AwayFromZero);

    public static string ComputeSnapshotHash(DateOnly revalDate, IReadOnlyList<FxRevaluationPreviewLine> lines)
    {
        var sb = new StringBuilder();
        sb.Append(revalDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        foreach (var l in lines
            .OrderBy(x => x.ItemCategory, StringComparer.Ordinal)
            .ThenBy(x => x.AccountId)
            .ThenBy(x => x.SourceDocumentId ?? Guid.Empty)
            .ThenBy(x => x.CurrencyCode, StringComparer.Ordinal)
            .ThenBy(x => x.DepartmentId))
        {
            sb.Append('\n')
                .Append(l.ItemCategory).Append('|')
                .Append(l.AccountId.ToString("D")).Append('|')
                .Append(l.SourceDocumentId?.ToString("D") ?? string.Empty).Append('|')
                .Append(l.CurrencyCode).Append('|')
                .Append(l.ForeignOpenAmount.ToString("F4", CultureInfo.InvariantCulture)).Append('|')
                .Append(l.HistoricalFunctionalAmount.ToString("F4", CultureInfo.InvariantCulture)).Append('|')
                .Append(l.ClosingRate?.ToString("F8", CultureInfo.InvariantCulture) ?? "MISSING");
            if (l.DepartmentId is { } departmentId)
                sb.Append('|').Append(departmentId.ToString("D"));
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }

    public static async Task<FxRevaluationPreview?> PreviewAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid periodId,
        CancellationToken ct)
    {
        var period = await db.FinancialPeriods.AsNoTracking()
            .SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.PeriodId == periodId, ct);
        if (period is null) return null;

        var entity = await db.LegalEntities.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.LegalEntityId == legalEntityId)
            .Select(e => new { e.FunctionalCurrencyCode, e.RequireDepartmentOnPnl })
            .SingleAsync(ct);
        var funcCcy = entity.FunctionalCurrencyCode;

        var revalDate = period.EndDate;
        var reversalDate = revalDate.AddDays(1);
        var blockers = new List<string>();

        if (period.PeriodNumber > 12)
        {
            blockers.Add("fx_revaluation_adjustment_period_not_supported: Period-end FX revaluation runs on calendar periods 1..12.");
        }

        var mappings = await db.AccountMappings.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LegalEntityId == legalEntityId)
            .ToDictionaryAsync(m => m.PurposeCode, m => m.AccountId, StringComparer.Ordinal, ct);
        var accountsById = await db.GlAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LegalEntityId == legalEntityId)
            .ToDictionaryAsync(a => a.AccountId, ct);

        var rawItems = new List<(string Category, Guid AccountId, Guid? DocId, string Ref, Guid? PartnerId, string Ccy,
            decimal ForeignAmt, decimal HistFunc, Guid? DepartmentId)>();

        // 1. Open FX AR Receivables (as of period end)
        if (mappings.TryGetValue(GlMappingPurposes.ArTradeControl, out var arAccId))
        {
            var fxAr = await db.CustomerReceivables.AsNoTracking()
                .Where(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId
                    && r.CurrencyCode != funcCcy && r.InvoiceDate <= revalDate && r.OpenAmount > 0m)
                .ToListAsync(ct);
            foreach (var r in fxAr)
            {
                var histFunc = r.FunctionalOpenAmount > 0m
                    ? r.FunctionalOpenAmount
                    : FxConversion.ConvertToFunctional(r.OpenAmount, r.ExchangeRate > 0m ? r.ExchangeRate : 1m, 2);
                rawItems.Add((FxRevaluationItemCategories.ArReceivable, arAccId, r.ReceivableId, r.ReceivableNumber, r.CustomerPartnerId, r.CurrencyCode, r.OpenAmount, histFunc, null));
            }
        }

        // 2. Open FX AP Payables (as of period end)
        if (mappings.TryGetValue(GlMappingPurposes.ApTradeControl, out var apAccId))
        {
            var fxAp = await db.PayableItems.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId
                    && p.CurrencyCode != funcCcy && p.PostingDate <= revalDate && p.RemainingOpenAmount > 0m)
                .ToListAsync(ct);
            foreach (var p in fxAp)
            {
                var histFunc = p.FunctionalRemainingOpenAmount > 0m
                    ? p.FunctionalRemainingOpenAmount
                    : FxConversion.ConvertToFunctional(p.RemainingOpenAmount, p.ExchangeRate > 0m ? p.ExchangeRate : 1m, 2);
                rawItems.Add((FxRevaluationItemCategories.ApPayable, apAccId, p.PayableItemId, p.PayableNumber, p.SupplierPartnerId, p.CurrencyCode, p.RemainingOpenAmount, histFunc, null));
            }
        }

        // 3. FX Monetary GL Accounts (FX bank accounts + RevalueAtPeriodEnd accounts; strictly excluding non-monetary & AR/AP control accounts)
        var excludedAccountIds = mappings
            .Where(kv => NonMonetaryExcludedPurposes.Contains(kv.Key))
            .Select(kv => kv.Value)
            .ToHashSet();

        var fxBankAccountMap = await db.BankAccounts.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.LegalEntityId == legalEntityId && b.CurrencyCode != funcCcy)
            .Select(b => new { b.GlAccountId, b.CurrencyCode })
            .ToListAsync(ct);

        var monetaryTargets = new Dictionary<Guid, string>();
        var intercompanyTargets = accountsById.Values.Where(x => GlAccountCategories.IsIntercompanyControl(x.AccountCategory))
            .Select(x => x.AccountId).ToHashSet();
        var multiCurrencyTargets = accountsById.Values.Where(x => x.AccountCategory == GlAccountCategories.UnbilledReceivable)
            .Select(x => x.AccountId).ToHashSet();
        multiCurrencyTargets.UnionWith(intercompanyTargets);
        foreach (var b in fxBankAccountMap)
        {
            if (!excludedAccountIds.Contains(b.GlAccountId))
            {
                monetaryTargets[b.GlAccountId] = b.CurrencyCode;
            }
        }

        foreach (var acc in accountsById.Values)
        {
            if (acc.RevalueAtPeriodEnd
                && !string.IsNullOrWhiteSpace(acc.CurrencyCode)
                && !string.Equals(acc.CurrencyCode, funcCcy, StringComparison.Ordinal)
                && acc.AccountType is GlAccountTypes.Asset or GlAccountTypes.Liability
                && acc.AccountCategory is not (GlAccountCategories.InventoryAsset or GlAccountCategories.HeaderGroup)
                && !excludedAccountIds.Contains(acc.AccountId))
            {
                monetaryTargets[acc.AccountId] = acc.CurrencyCode!;
            }
        }

        if (monetaryTargets.Count > 0 || multiCurrencyTargets.Count > 0)
        {
            var targetIds = monetaryTargets.Keys.Concat(multiCurrencyTargets).Distinct().ToList();
            var monLines = await (
                from jl in db.JournalLines.AsNoTracking()
                join je in db.JournalEntries.AsNoTracking().Where(j => j.AccountingBookId == null)
                    on new { jl.TenantId, jl.LegalEntityId, jl.JournalId } equals new { je.TenantId, je.LegalEntityId, je.JournalId }
                where jl.TenantId == tenantId && jl.LegalEntityId == legalEntityId
                    && targetIds.Contains(jl.AccountId)
                    && je.PostingDate <= revalDate
                    && je.SourceModule != GlSourceModules.FxRevaluation
                select new
                {
                    jl.AccountId,
                    jl.DebitAmount,
                    jl.CreditAmount,
                    jl.TransactionCurrencyCode,
                    jl.TransactionDebitAmount,
                    jl.TransactionCreditAmount,
                    DepartmentId = je.SourceModule == GlSourceModules.Intercompany && intercompanyTargets.Contains(jl.AccountId)
                        ? db.JournalLines.Where(offset => offset.TenantId == jl.TenantId && offset.LegalEntityId == jl.LegalEntityId
                            && offset.JournalId == jl.JournalId && offset.AccountId != jl.AccountId)
                            .OrderBy(offset => offset.LineNumber).Select(offset => offset.DepartmentId).FirstOrDefault()
                        : null
                })
                .ToListAsync(ct);

            foreach (var (accId, ccy) in monetaryTargets.Where(x => !multiCurrencyTargets.Contains(x.Key)).OrderBy(kv => kv.Key))
            {
                var accLines = monLines.Where(l => l.AccountId == accId).ToList();
                var txNetDr = accLines
                    .Where(l => string.Equals(l.TransactionCurrencyCode, ccy, StringComparison.Ordinal))
                    .Sum(l => (l.TransactionDebitAmount ?? 0m) - (l.TransactionCreditAmount ?? 0m));
                var funcNetDr = accLines.Sum(l => l.DebitAmount - l.CreditAmount);
                if (txNetDr == 0m && funcNetDr == 0m) continue;
                var acc = accountsById.GetValueOrDefault(accId);
                rawItems.Add((FxRevaluationItemCategories.MonetaryAccount, accId, null, acc?.AccountCode ?? accId.ToString("D"), null, ccy, txNetDr, funcNetDr, null));
            }
            foreach (var lines in monLines.Where(x => multiCurrencyTargets.Contains(x.AccountId) &&
                         x.TransactionCurrencyCode != null && x.TransactionCurrencyCode != funcCcy)
                     .GroupBy(x => (x.AccountId, Currency: x.TransactionCurrencyCode!, x.DepartmentId)))
            {
                var foreign = lines.Sum(x => (x.TransactionDebitAmount ?? 0m) - (x.TransactionCreditAmount ?? 0m));
                var functional = lines.Sum(x => x.DebitAmount - x.CreditAmount);
                if (foreign != 0m || functional != 0m)
                    rawItems.Add((FxRevaluationItemCategories.MonetaryAccount, lines.Key.AccountId, null,
                        accountsById[lines.Key.AccountId].AccountCode, null, lines.Key.Currency, foreign, functional, lines.Key.DepartmentId));
            }
        }

        // Resolve closing ACCOUNTING rates for every distinct foreign currency present
        var ratesByCcy = new Dictionary<string, decimal?>(StringComparer.Ordinal);
        foreach (var ccy in rawItems.Select(x => x.Ccy).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal))
        {
            var (resolved, err) = await CurrencyService.ResolveApprovedRateAsync(
                db, tenantId, ccy, funcCcy, ExchangeRateTypes.Accounting, revalDate, ct);
            if (err is not null || resolved is null)
            {
                ratesByCcy[ccy] = null;
                blockers.Add($"fx_closing_rate_missing: No approved ACCOUNTING rate for {ccy}/{funcCcy} on or before {revalDate:yyyy-MM-dd}.");
            }
            else
            {
                ratesByCcy[ccy] = resolved.Rate;
            }
        }

        var previewLines = new List<FxRevaluationPreviewLine>(rawItems.Count);
        foreach (var item in rawItems)
        {
            var acc = accountsById.GetValueOrDefault(item.AccountId);
            var isIntercompany = acc is not null && GlAccountCategories.IsIntercompanyControl(acc.AccountCategory);
            var scale = isIntercompany ? 4 : 2;
            var rate = ratesByCcy.GetValueOrDefault(item.Ccy);
            var revalued = rate.HasValue
                ? FxConversion.ConvertToFunctional(item.ForeignAmt, rate.Value, scale)
                : item.HistFunc;
            var delta = rate.HasValue
                ? isIntercompany ? revalued - item.HistFunc : ComputeUnrealizedGainLoss(item.Category, item.HistFunc, revalued)
                : 0m;
            previewLines.Add(new FxRevaluationPreviewLine(
                item.Category,
                item.AccountId,
                acc?.AccountCode ?? string.Empty,
                acc?.Name ?? string.Empty,
                item.DocId,
                item.Ref,
                item.PartnerId,
                item.Ccy,
                decimal.Round(item.ForeignAmt, 4, MidpointRounding.AwayFromZero),
                decimal.Round(item.HistFunc, scale, MidpointRounding.AwayFromZero),
                rate,
                revalued,
                delta) { DepartmentId = item.DepartmentId });
        }

        var totalGain = previewLines.Where(l => l.UnrealizedGainLoss > 0m).Sum(l => l.UnrealizedGainLoss);
        var totalLoss = previewLines.Where(l => l.UnrealizedGainLoss < 0m).Sum(l => Math.Abs(l.UnrealizedGainLoss));
        var net = totalGain - totalLoss;

        if (previewLines.Any(l => l.UnrealizedGainLoss != 0m))
        {
            if (entity.RequireDepartmentOnPnl && previewLines.Any(l => l.UnrealizedGainLoss != 0m
                && intercompanyTargets.Contains(l.AccountId) && !l.DepartmentId.HasValue))
                blockers.Add("fx_intercompany_department_missing: Correct and repost the affected intercompany balance with its originating department before revaluation.");

            if (totalGain > 0m && !mappings.ContainsKey(GlMappingPurposes.FxUnrealizedGain))
                blockers.Add("fx_unrealized_mapping_missing: Configure FX_UNREALIZED_GAIN GL account mapping (OD-18).");
            if (totalLoss > 0m && !mappings.ContainsKey(GlMappingPurposes.FxUnrealizedLoss))
                blockers.Add("fx_unrealized_mapping_missing: Configure FX_UNREALIZED_LOSS GL account mapping (OD-18).");

            var nextPeriod = await db.FinancialPeriods.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId
                    && p.PeriodNumber <= 12 && p.StartDate <= reversalDate && p.EndDate >= reversalDate)
                .FirstOrDefaultAsync(ct);
            if (nextPeriod is null || nextPeriod.Status != FinancialPeriodStatuses.Open)
            {
                blockers.Add($"next_period_not_open_for_reversal: Open calendar period covering {reversalDate:yyyy-MM-dd} is required for Day 1 auto-reversal (OD-18).");
            }
        }

        if (period.Status != FinancialPeriodStatuses.Open)
        {
            blockers.Add($"period_not_open: Financial period '{period.PeriodCode}' is '{period.Status}'.");
        }

        var hash = ComputeSnapshotHash(revalDate, previewLines);
        return new FxRevaluationPreview(
            period.PeriodId,
            period.PeriodCode,
            revalDate,
            reversalDate,
            funcCcy,
            hash,
            totalGain,
            totalLoss,
            net,
            blockers.Count == 0,
            blockers,
            previewLines);
    }

    public static async Task<FxRevaluationOutcome> RunAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid periodId,
        string? idempotencyKey,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        var period = (await db.FinancialPeriods
            .FromSqlInterpolated($"""
                SELECT * FROM gl.financial_periods
                WHERE tenant_id = {tenantId} AND legal_entity_id = {legalEntityId} AND period_id = {periodId}
                FOR UPDATE
                """)
            .ToListAsync(ct))
            .SingleOrDefault();
        if (period is null) return FxRevaluationOutcome.Fail(404, "period_not_found", "Financial period was not found.");
        if (period.Status != FinancialPeriodStatuses.Open)
            return FxRevaluationOutcome.Fail(409, "period_not_open", $"Period '{period.PeriodCode}' is '{period.Status}'.");
        if (period.PeriodNumber > 12)
            return FxRevaluationOutcome.Fail(400, "fx_revaluation_adjustment_period_not_supported", "Period-end FX revaluation runs on calendar periods 1..12.");

        var preview = await PreviewAsync(db, tenantId, legalEntityId, periodId, ct);
        if (preview is null) return FxRevaluationOutcome.Fail(404, "period_not_found", "Financial period was not found.");
        if (!preview.CanRun)
        {
            var first = preview.Blockers[0];
            var idx = first.IndexOf(':', StringComparison.Ordinal);
            var code = idx > 0 ? first[..idx].Trim() : "fx_revaluation_blocked";
            var detail = idx > 0 ? first[(idx + 1)..].Trim() : first;
            return FxRevaluationOutcome.Fail(409, code, detail);
        }

        // Idempotent replay check for current (period, close_cycle)
        var existingPosted = await db.FxRevaluationRuns
            .SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId
                && r.PeriodId == periodId && r.CloseCycle == period.ReopenCount && r.Status == FxRevaluationRunStatuses.Posted, ct);
        if (existingPosted is not null)
        {
            if (string.Equals(existingPosted.SnapshotHash, preview.SnapshotHash, StringComparison.Ordinal))
            {
                var existingLines = await db.FxRevaluationLines.AsNoTracking()
                    .Where(l => l.TenantId == tenantId && l.LegalEntityId == legalEntityId && l.RunId == existingPosted.RunId)
                    .ToListAsync(ct);
                return FxRevaluationOutcome.Ok(existingPosted, existingLines, replay: true);
            }

            // Balances or closing rate changed while period is still OPEN -> supersede prior run cleanly before posting fresh run
            var undoErr = await SupersedeRunInternalAsync(db, existingPosted, preview.FunctionalCurrencyCode, "Superseded by updated FX revaluation run", actorUserId, nowUtc, ct);
            if (undoErr is not null) return undoErr;
        }

        var runId = Guid.NewGuid();
        var cleanKey = string.IsNullOrWhiteSpace(idempotencyKey) ? $"fx-reval:{period.PeriodCode}:c{period.ReopenCount}:{preview.SnapshotHash[..12]}" : idempotencyKey.Trim();
        Guid? revalJournalId = null;
        Guid? reversalJournalId = null;

        var nonZeroLines = preview.Lines.Where(l => l.UnrealizedGainLoss != 0m).ToList();
        if (nonZeroLines.Count > 0)
        {
            var mappings = await db.AccountMappings.AsNoTracking()
                .Where(m => m.TenantId == tenantId && m.LegalEntityId == legalEntityId)
                .ToDictionaryAsync(m => m.PurposeCode, m => m.AccountId, StringComparer.Ordinal, ct);

            var glLines = new List<GlJournalLineInput>();
            foreach (var grp in nonZeroLines.GroupBy(l => new { l.AccountId, l.ItemCategory, l.CurrencyCode, l.ClosingRate, l.DepartmentId }))
            {
                var sumGainLoss = grp.Sum(x => x.UnrealizedGainLoss);
                if (sumGainLoss == 0m) continue;

                // Asset / Monetary account: gain = Dr account; AP Liability: gain = Dr AP (liability decreased), loss = Cr AP (liability increased)!
                // In BOTH cases: gain > 0 => Debit the balance-sheet account; loss < 0 => Credit the balance-sheet account!
                var isDebitBs = sumGainLoss > 0m;
                var absAmt = Math.Abs(sumGainLoss);
                glLines.Add(new GlJournalLineInput(
                    grp.Key.AccountId,
                    $"FX Revaluation {period.PeriodCode} ({grp.Key.CurrencyCode} @ {grp.Key.ClosingRate:F4})",
                    DebitAmount: isDebitBs ? absAmt : 0m,
                    CreditAmount: isDebitBs ? 0m : absAmt,
                    TransactionCurrencyCode: grp.Key.CurrencyCode,
                    ExchangeRate: grp.Key.ClosingRate,
                    TransactionDebitAmount: 0m,
                    TransactionCreditAmount: 0m));

                if (sumGainLoss > 0m)
                {
                    var gainAcc = mappings[GlMappingPurposes.FxUnrealizedGain];
                    glLines.Add(new GlJournalLineInput(gainAcc, $"Unrealized FX Gain {period.PeriodCode} ({grp.Key.CurrencyCode})", 0m, absAmt,
                        DepartmentId: grp.Key.DepartmentId));
                }
                else
                {
                    var lossAcc = mappings[GlMappingPurposes.FxUnrealizedLoss];
                    glLines.Add(new GlJournalLineInput(lossAcc, $"Unrealized FX Loss {period.PeriodCode} ({grp.Key.CurrencyCode})", absAmt, 0m,
                        DepartmentId: grp.Key.DepartmentId));
                }
            }

            if (glLines.Count >= 2)
            {
                var revalPost = await GlPostingKernel.PostJournalAsync(
                    db,
                    new GlPostJournalCommand(
                        tenantId,
                        legalEntityId,
                        preview.FunctionalCurrencyCode,
                        preview.RevaluationDate,
                        preview.FunctionalCurrencyCode,
                        $"Period-End FX Revaluation {period.PeriodCode} (OD-18)",
                        GlSourceModules.FxRevaluation,
                        "FX_REVALUATION",
                        runId.ToString("D"),
                        $"fx-reval:{runId:D}",
                        glLines,
                        actorUserId,
                        nowUtc),
                    ct);
                if (!revalPost.Succeeded || revalPost.Journal is null)
                {
                    return FxRevaluationOutcome.Fail(revalPost.FailureHttpStatus, revalPost.ErrorCode ?? "gl_posting_failed", revalPost.ErrorDetail ?? "FX revaluation journal posting failed.");
                }

                revalJournalId = revalPost.Journal.JournalId;

                var revPost = await GlPostingKernel.ReverseJournalAsync(
                    db,
                    new GlReverseJournalCommand(
                        tenantId,
                        legalEntityId,
                        preview.FunctionalCurrencyCode,
                        revalJournalId.Value,
                        preview.ReversalDate,
                        $"Day 1 auto-reversal of FX revaluation {period.PeriodCode} (OD-18)",
                        actorUserId,
                        nowUtc,
                        GlSourceModules.FxRevaluation),
                    ct);
                if (!revPost.Succeeded || revPost.Journal is null)
                {
                    return FxRevaluationOutcome.Fail(revPost.FailureHttpStatus, revPost.ErrorCode ?? "fx_reversal_failed", revPost.ErrorDetail ?? "Day 1 auto-reversal posting failed.");
                }

                reversalJournalId = revPost.Journal.JournalId;
            }
        }

        var run = FxRevaluationRun.CreatePosted(
            runId, tenantId, legalEntityId, periodId, period.ReopenCount,
            preview.RevaluationDate, preview.ReversalDate, preview.SnapshotHash,
            revalJournalId, reversalJournalId, preview.TotalUnrealizedGain, preview.TotalUnrealizedLoss,
            cleanKey, actorUserId, nowUtc);
        var entityLines = preview.Lines.Select(l => FxRevaluationLine.Create(
            Guid.NewGuid(), tenantId, legalEntityId, runId, l.ItemCategory, l.AccountId, l.SourceDocumentId, l.PartnerId,
            l.CurrencyCode, l.ForeignOpenAmount, l.HistoricalFunctionalAmount, l.ClosingRate ?? 1m, l.RevaluedFunctionalAmount, l.UnrealizedGainLoss)).ToList();

        db.FxRevaluationRuns.Add(run);
        db.FxRevaluationLines.AddRange(entityLines);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            "GL_FX_REVALUATION_POSTED", "FxRevaluationRun", runId.ToString("D"),
            $"Posted period-end FX revaluation {period.PeriodCode} (gain {run.TotalUnrealizedGain:N2}, loss {run.TotalUnrealizedLoss:N2})",
            JsonSerializer.Serialize(new { run.RunId, period.PeriodCode, run.CloseCycle, run.RevaluationJournalId, run.ReversalJournalId, run.NetUnrealizedAmount }),
            nowUtc));
        await db.SaveChangesAsync(ct);

        return FxRevaluationOutcome.Ok(run, entityLines, replay: false);
    }

    public static async Task<FxRevaluationOutcome?> SupersedeActiveRunForPeriodAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        string functionalCurrencyCode,
        Guid periodId,
        string reason,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        var activeRuns = await db.FxRevaluationRuns
            .Where(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId
                && r.PeriodId == periodId && r.Status == FxRevaluationRunStatuses.Posted)
            .ToListAsync(ct);
        foreach (var run in activeRuns)
        {
            var err = await SupersedeRunInternalAsync(db, run, functionalCurrencyCode, reason, actorUserId, nowUtc, ct);
            if (err is not null) return err;
        }

        return null;
    }

    private static async Task<FxRevaluationOutcome?> SupersedeRunInternalAsync(
        AtheraDbContext db,
        FxRevaluationRun run,
        string functionalCurrencyCode,
        string reason,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        Guid? undoRevalId = null;
        Guid? undoRevId = null;

        if (run.RevaluationJournalId is { } revalJrnId)
        {
            var origLines = await db.JournalLines.AsNoTracking()
                .Where(l => l.TenantId == run.TenantId && l.LegalEntityId == run.LegalEntityId && l.JournalId == revalJrnId)
                .OrderBy(l => l.LineNumber)
                .ToListAsync(ct);
            var invLines = origLines.Select(l => new GlJournalLineInput(
                l.AccountId, $"Undo FX Reval: {l.Description}", l.CreditAmount, l.DebitAmount,
                l.PartnerId, l.ItemId, l.TaxCodeId, l.DepartmentId, l.BranchId, l.ProjectId,
                l.TransactionCurrencyCode, l.ExchangeRate, l.TransactionCreditAmount, l.TransactionDebitAmount)).ToList();

            var undo1 = await GlPostingKernel.PostJournalAsync(
                db,
                new GlPostJournalCommand(
                    run.TenantId, run.LegalEntityId, functionalCurrencyCode, run.RevaluationDate, functionalCurrencyCode,
                    $"Undo superseded FX revaluation ({reason})",
                    GlSourceModules.FxRevaluation, UndoDocumentType, run.RunId.ToString("D"),
                    $"fx-reval-undo:{run.RunId:D}:p", invLines, actorUserId, nowUtc),
                ct);
            if (!undo1.Succeeded || undo1.Journal is null)
            {
                return FxRevaluationOutcome.Fail(undo1.FailureHttpStatus, undo1.ErrorCode ?? "fx_undo_failed", undo1.ErrorDetail ?? "Failed undoing superseded FX revaluation journal.");
            }

            undoRevalId = undo1.Journal.JournalId;
        }

        if (run.ReversalJournalId is { } revJrnId)
        {
            var revLines = await db.JournalLines.AsNoTracking()
                .Where(l => l.TenantId == run.TenantId && l.LegalEntityId == run.LegalEntityId && l.JournalId == revJrnId)
                .OrderBy(l => l.LineNumber)
                .ToListAsync(ct);
            var invRevLines = revLines.Select(l => new GlJournalLineInput(
                l.AccountId, $"Undo Day 1 FX Reversal: {l.Description}", l.CreditAmount, l.DebitAmount,
                l.PartnerId, l.ItemId, l.TaxCodeId, l.DepartmentId, l.BranchId, l.ProjectId,
                l.TransactionCurrencyCode, l.ExchangeRate, l.TransactionCreditAmount, l.TransactionDebitAmount)).ToList();

            var undo2 = await GlPostingKernel.PostJournalAsync(
                db,
                new GlPostJournalCommand(
                    run.TenantId, run.LegalEntityId, functionalCurrencyCode, run.ReversalDate, functionalCurrencyCode,
                    $"Undo Day 1 auto-reversal of superseded FX revaluation ({reason})",
                    GlSourceModules.FxRevaluation, UndoDayOneDocumentType, run.RunId.ToString("D"),
                    $"fx-reval-undo:{run.RunId:D}:r", invRevLines, actorUserId, nowUtc),
                ct);
            if (!undo2.Succeeded || undo2.Journal is null)
            {
                return FxRevaluationOutcome.Fail(undo2.FailureHttpStatus, undo2.ErrorCode ?? "fx_undo_failed", undo2.ErrorDetail ?? "Failed undoing Day 1 FX auto-reversal journal.");
            }

            undoRevId = undo2.Journal.JournalId;
        }

        run.MarkSuperseded(undoRevalId, undoRevId, reason, actorUserId, nowUtc);
        await db.SaveChangesAsync(ct);
        return null;
    }
}
