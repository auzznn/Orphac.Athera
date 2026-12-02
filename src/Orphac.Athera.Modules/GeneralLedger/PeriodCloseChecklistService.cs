using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.FixedAssets;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record DispatchedUninvoicedLine(
    Guid ShipmentLineId,
    string ShipmentNumber,
    DateOnly DispatchDate,
    string CustomerName,
    string ItemCode,
    string ItemName,
    decimal DispatchedQuantity,
    decimal InvoicedQuantity,
    decimal UninvoicedQuantity,
    decimal UninvoicedCogsAmount);

public static class CloseChecklistItemCodes
{
    public const string PriorPeriodsClosed = "PRIOR_PERIODS_CLOSED";
    public const string ArLocked = "AR_LOCKED";
    public const string ApLocked = "AP_LOCKED";
    public const string DispatchedUninvoiced = PeriodCloseTaskCodes.DispatchedUninvoicedReviewed;
    public const string FxRevaluation = "FX_REVALUATION";
    public const string BalanceProjection = "BALANCE_PROJECTION";
    public const string TrialBalance = "TRIAL_BALANCE";
    public const string ControlReconciliations = "CONTROL_RECONCILIATIONS";
}

public static class CloseChecklistStatuses
{
    public const string Done = "DONE";
    public const string Pending = "PENDING";
    public const string Blocked = "BLOCKED";
    public const string NotApplicable = "NOT_APPLICABLE";
    public const string Optional = "OPTIONAL";
}

public sealed record CloseChecklistItem(string Code, bool Required, string Status, string Detail, Guid? CompletedByUserId, DateTimeOffset? CompletedAtUtc);

public sealed record CloseChecklist(
    FinancialPeriod Period,
    IReadOnlyList<CloseChecklistItem> Items,
    IReadOnlyList<DispatchedUninvoicedLine> DispatchedUninvoicedLines,
    string DispatchedUninvoicedHash,
    bool CanClose);

/// <summary>Owns the close-checklist rules; ClosePeriodAsync and the checklist endpoint both read them from here.</summary>
public static class PeriodCloseChecklistService
{
    public static async Task<IReadOnlyList<FinancialPeriod>> EarlierOpenPeriodsAsync(AtheraDbContext db, FinancialPeriod period, CancellationToken ct) =>
        (await db.FinancialPeriods.AsNoTracking()
            .Where(p => p.TenantId == period.TenantId && p.LegalEntityId == period.LegalEntityId && p.Status == FinancialPeriodStatuses.Open
                && (p.FiscalYear < period.FiscalYear || (p.FiscalYear == period.FiscalYear && p.PeriodNumber < period.PeriodNumber)))
            .ToListAsync(ct))
        .OrderBy(p => p.OrderKey).ToList();

    public static async Task<bool> ProjectionMatchesAsync(AtheraDbContext db, Guid tenantId, Guid legalEntityId, Guid periodId, CancellationToken ct)
    {
        var lineTotals = await db.JournalLines.AsNoTracking()
            .Join(db.JournalEntries.AsNoTracking(),
                l => new { l.TenantId, l.LegalEntityId, l.JournalId },
                j => new { j.TenantId, j.LegalEntityId, j.JournalId },
                (l, j) => new { l, j })
            .Where(x => x.l.TenantId == tenantId && x.l.LegalEntityId == legalEntityId && x.j.PeriodId == periodId)
            .GroupBy(x => new { x.l.AccountId, IsYearEnd = x.j.SourceModule == GlSourceModules.YearEnd })
            .Select(g => new { g.Key.AccountId, g.Key.IsYearEnd, Debit = g.Sum(x => x.l.DebitAmount), Credit = g.Sum(x => x.l.CreditAmount) })
            .ToListAsync(ct);
        var projectionTotals = await db.PeriodAccountBalances.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.LegalEntityId == legalEntityId && b.PeriodId == periodId)
            .Select(b => new { b.AccountId, b.IsYearEnd, Debit = b.DebitTotal, Credit = b.CreditTotal })
            .ToListAsync(ct);
        return lineTotals.Count == projectionTotals.Count && lineTotals.All(l =>
            projectionTotals.Any(p => p.AccountId == l.AccountId && p.IsYearEnd == l.IsYearEnd && p.Debit == l.Debit && p.Credit == l.Credit));
    }

    /// <summary>Shipment lines dispatched on or before the period end with quantity not yet covered by posted invoices dated on or before it (OD-21).</summary>
    public static async Task<IReadOnlyList<DispatchedUninvoicedLine>> DispatchedUninvoicedAsync(AtheraDbContext db, Guid tenantId, Guid legalEntityId, DateOnly asOf, CancellationToken ct)
    {
        var dispatched = await (
            from l in db.SalesShipmentLines.AsNoTracking()
            join s in db.SalesShipments.AsNoTracking()
                on new { l.TenantId, l.LegalEntityId, l.ShipmentId } equals new { s.TenantId, s.LegalEntityId, s.ShipmentId }
            where l.TenantId == tenantId && l.LegalEntityId == legalEntityId && s.DispatchDate <= asOf
            select new
            {
                l.ShipmentLineId, s.ShipmentNumber, s.DispatchDate, s.CustomerNameSnapshot,
                l.ItemCodeSnapshot, l.ItemNameSnapshot, l.DispatchedBaseQuantity, l.LineCogsAmount
            })
            .ToListAsync(ct);
        if (dispatched.Count == 0) return [];

        var invoiced = await (
            from il in db.CustomerInvoiceLines.AsNoTracking()
            join i in db.CustomerInvoices.AsNoTracking()
                on new { il.TenantId, il.LegalEntityId, il.InvoiceId } equals new { i.TenantId, i.LegalEntityId, i.InvoiceId }
            where il.TenantId == tenantId && il.LegalEntityId == legalEntityId
                && i.Status == CustomerInvoiceStatuses.Posted && i.DocumentType == InvoiceDocumentTypes.Invoice && i.InvoiceDate <= asOf
            group il by il.ShipmentLineId into g
            select new { ShipmentLineId = g.Key, Quantity = g.Sum(x => x.BilledBaseQuantity) })
            .ToDictionaryAsync(x => x.ShipmentLineId, x => x.Quantity, ct);

        return dispatched
            .Select(d =>
            {
                var billed = invoiced.GetValueOrDefault(d.ShipmentLineId);
                var open = d.DispatchedBaseQuantity - billed;
                var cogs = d.DispatchedBaseQuantity == 0m ? 0m
                    : decimal.Round(d.LineCogsAmount * open / d.DispatchedBaseQuantity, 2, MidpointRounding.AwayFromZero);
                return new DispatchedUninvoicedLine(d.ShipmentLineId, d.ShipmentNumber, d.DispatchDate, d.CustomerNameSnapshot,
                    d.ItemCodeSnapshot, d.ItemNameSnapshot, d.DispatchedBaseQuantity, billed, open, cogs);
            })
            .Where(x => x.UninvoicedQuantity > 0m)
            .OrderBy(x => x.DispatchDate).ThenBy(x => x.ShipmentNumber).ThenBy(x => x.ShipmentLineId)
            .ToList();
    }

    /// <summary>Stable evidence hash: changes whenever a line or its open quantity changes.</summary>
    public static string HashLines(IReadOnlyList<DispatchedUninvoicedLine> lines)
    {
        var text = string.Join("|", lines.OrderBy(l => l.ShipmentLineId)
            .Select(l => string.Create(CultureInfo.InvariantCulture, $"{l.ShipmentLineId:N}:{l.UninvoicedQuantity:0.######}")));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    public static async Task<PeriodCloseTask?> CurrentAcknowledgementAsync(AtheraDbContext db, FinancialPeriod period, CancellationToken ct) =>
        await db.PeriodCloseTasks.AsNoTracking()
            .Where(t => t.TenantId == period.TenantId && t.LegalEntityId == period.LegalEntityId && t.PeriodId == period.PeriodId
                && t.CloseCycle == period.ReopenCount && t.TaskCode == PeriodCloseTaskCodes.DispatchedUninvoicedReviewed)
            .OrderByDescending(t => t.CompletedAtUtc)
            .FirstOrDefaultAsync(ct);

    public static async Task<CloseChecklist?> BuildAsync(AtheraDbContext db, Guid tenantId, Guid legalEntityId, Guid periodId, CancellationToken ct)
    {
        var period = await db.FinancialPeriods.AsNoTracking()
            .SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.PeriodId == periodId, ct);
        if (period is null) return null;

        var earlierOpen = await EarlierOpenPeriodsAsync(db, period, ct);
        var dispatched = await DispatchedUninvoicedAsync(db, tenantId, legalEntityId, period.EndDate, ct);
        var hash = HashLines(dispatched);
        var ack = await CurrentAcknowledgementAsync(db, period, ct);
        var projectionOk = await ProjectionMatchesAsync(db, tenantId, legalEntityId, periodId, ct);
        var snap = await AccountingReportsService.BuildSnapshotAsync(db, tenantId, legalEntityId, periodId, period.EndDate, ct);
        var variances = snap.Reconciliations.Count(r => r.Status != "RECONCILED");

        // S30 period-end FX revaluation checklist task (OD-18): NOT_APPLICABLE when no open FX monetary items exist.
        CloseChecklistItem fxRevalItem;
        if (period.PeriodNumber > 12)
        {
            fxRevalItem = new(CloseChecklistItemCodes.FxRevaluation, true, CloseChecklistStatuses.NotApplicable, string.Empty, null, null);
        }
        else
        {
            var fxPrev = await FxRevaluationService.PreviewAsync(db, tenantId, legalEntityId, periodId, ct);
            if (fxPrev is null || fxPrev.Lines.Count == 0)
            {
                fxRevalItem = new(CloseChecklistItemCodes.FxRevaluation, true, CloseChecklistStatuses.NotApplicable, string.Empty, null, null);
            }
            else
            {
                var postedRun = await db.FxRevaluationRuns.AsNoTracking()
                    .SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == legalEntityId
                        && r.PeriodId == periodId && r.CloseCycle == period.ReopenCount && r.Status == FxRevaluationRunStatuses.Posted, ct);
                fxRevalItem = postedRun is not null && string.Equals(postedRun.SnapshotHash, fxPrev.SnapshotHash, StringComparison.Ordinal)
                    ? new(CloseChecklistItemCodes.FxRevaluation, true, CloseChecklistStatuses.Done,
                        $"Net unrealized FX {postedRun.NetUnrealizedAmount:N2}", postedRun.CreatedByUserId, postedRun.CreatedAtUtc)
                    : new(CloseChecklistItemCodes.FxRevaluation, true, CloseChecklistStatuses.Pending,
                        postedRun is null ? "fx_revaluation_required" : "changed_since_revaluation", null, null);
            }
        }

        string Gate(bool ok) => ok ? CloseChecklistStatuses.Done : CloseChecklistStatuses.Blocked;
        var items = new List<CloseChecklistItem>
        {
            new(CloseChecklistItemCodes.PriorPeriodsClosed, true, Gate(earlierOpen.Count == 0),
                earlierOpen.Count == 0 ? string.Empty : string.Join(", ", earlierOpen.Select(p => p.PeriodCode)), null, null),
            new(CloseChecklistItemCodes.ArLocked, false, period.ArLocked || period.AllLocked ? CloseChecklistStatuses.Done : CloseChecklistStatuses.Optional, string.Empty, null, null),
            new(CloseChecklistItemCodes.ApLocked, false, period.ApLocked || period.AllLocked ? CloseChecklistStatuses.Done : CloseChecklistStatuses.Optional, string.Empty, null, null),
            dispatched.Count == 0
                ? new(CloseChecklistItemCodes.DispatchedUninvoiced, true, CloseChecklistStatuses.NotApplicable, string.Empty, null, null)
                : ack is not null && ack.EvidenceHash == hash
                    ? new(CloseChecklistItemCodes.DispatchedUninvoiced, true, CloseChecklistStatuses.Done, ack.Note, ack.CompletedByUserId, ack.CompletedAtUtc)
                    : new(CloseChecklistItemCodes.DispatchedUninvoiced, true, CloseChecklistStatuses.Pending,
                        ack is null ? string.Empty : "changed_since_acknowledgement", null, null),
            fxRevalItem,
            new(CloseChecklistItemCodes.BalanceProjection, true, Gate(projectionOk), string.Empty, null, null),
            new(CloseChecklistItemCodes.TrialBalance, true, Gate(snap.TrialBalance.IsBalanced), string.Empty, null, null),
            new(CloseChecklistItemCodes.ControlReconciliations, true, Gate(variances == 0),
                variances == 0 ? string.Empty : variances.ToString(CultureInfo.InvariantCulture), null, null)
        };

        var standardCostReview = await StandardCostCloseReview.CheckAsync(db, period, ct);
        if (standardCostReview is not null) items.Insert(5, standardCostReview);
        if (await FixedAssetService.HasMissingDepreciationAsync(db, period, ct))
            items.Insert(5, new CloseChecklistItem("FIXED_ASSET_DEPRECIATION", true, CloseChecklistStatuses.Pending,
                "Post depreciation due through this period.", null, null));

        var canClose = period.Status == FinancialPeriodStatuses.Open
            && items.Where(i => i.Required).All(i => i.Status is CloseChecklistStatuses.Done or CloseChecklistStatuses.NotApplicable);
        return new CloseChecklist(period, items, dispatched, hash, canClose);
    }

    public static async Task<(bool Ok, int Status, string Code, string Detail)> AcknowledgeDispatchedUninvoicedAsync(
        AtheraDbContext db, Guid tenantId, Guid legalEntityId, Guid periodId, string? note, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(note))
            return (false, 400, "close_task_note_required", "A note is required to acknowledge dispatched-but-uninvoiced lines.");
        var period = await db.FinancialPeriods.AsNoTracking()
            .SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.PeriodId == periodId, ct);
        if (period is null) return (false, 404, "period_not_found", "The requested financial period does not exist in this entity.");
        if (period.Status != FinancialPeriodStatuses.Open)
            return (false, 409, "period_not_open", $"Financial period '{period.PeriodCode}' is '{period.Status}'.");

        var lines = await DispatchedUninvoicedAsync(db, tenantId, legalEntityId, period.EndDate, ct);
        if (lines.Count == 0)
            return (false, 409, "close_task_not_applicable", "There are no dispatched-but-uninvoiced lines to acknowledge for this period.");

        var hash = HashLines(lines);
        var evidence = JsonSerializer.Serialize(new
        {
            asOf = period.EndDate,
            lineCount = lines.Count,
            totalUninvoicedCogs = lines.Sum(l => l.UninvoicedCogsAmount),
            lines
        });
        var task = PeriodCloseTask.Create(tenantId, legalEntityId, periodId, period.ReopenCount,
            PeriodCloseTaskCodes.DispatchedUninvoicedReviewed, hash, evidence, note.Trim(), actorUserId, nowUtc);
        db.PeriodCloseTasks.Add(task);
        db.AuditEvents.Add(Audit.AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            "GL_CLOSE_TASK_COMPLETED", "FinancialPeriod", periodId.ToString("D"),
            $"Acknowledged {lines.Count} dispatched-but-uninvoiced line(s) for {period.PeriodCode}: {note.Trim()}",
            JsonSerializer.Serialize(new { period.PeriodCode, task.TaskId, task.TaskCode, task.EvidenceHash, task.CloseCycle }), nowUtc));
        await db.SaveChangesAsync(ct);
        return (true, 200, string.Empty, string.Empty);
    }

    /// <summary>Gapless per entity and fiscal year: journals of the period without a number continue the year's sequence.</summary>
    public static async Task AssignAuditNumbersAsync(AtheraDbContext db, FinancialPeriod period, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var numbered = db.JournalAuditNumbers.AsNoTracking()
            .Where(a => a.TenantId == period.TenantId && a.LegalEntityId == period.LegalEntityId);
        var pending = await db.JournalEntries.AsNoTracking()
            .Where(j => j.TenantId == period.TenantId && j.LegalEntityId == period.LegalEntityId && j.PeriodId == period.PeriodId
                && !numbered.Any(a => a.JournalId == j.JournalId))
            .OrderBy(j => j.PostedAtUtc).ThenBy(j => j.JournalNumber)
            .Select(j => j.JournalId)
            .ToListAsync(ct);
        if (pending.Count == 0) return;

        var last = await numbered.Where(a => a.FiscalYear == period.FiscalYear).MaxAsync(a => (int?)a.AuditNumber, ct) ?? 0;
        foreach (var journalId in pending)
        {
            db.JournalAuditNumbers.Add(JournalAuditNumber.Create(period.TenantId, period.LegalEntityId, journalId, period.FiscalYear, ++last, period.PeriodId, nowUtc));
        }
    }
}
