using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

/// <summary>
/// S22 opening-balance cutover service. Runs inside the entity-scoped transaction like all posting paths.
/// </summary>
public static class OpeningBalanceService
{
    public const string OpeningEquityAccountCode = "3300";
    public const string OpeningEquityAccountName = "Ekuitas Saldo Awal (Opening Balance Equity)";

    public sealed record ServiceError(int Status, string Code, string Message);

    public static async Task<(OpeningRun? Run, ServiceError? Error)> CreateRunAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, string area, string? notes, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (!OpeningRunAreas.IsValid(area))
        {
            return (null, new ServiceError(400, "opening_area_invalid", $"'{area}' is not a valid opening area."));
        }

        var entity = await db.LegalEntities.SingleAsync(e => e.TenantId == tenantId && e.LegalEntityId == entityId, ct);
        if (entity.OperationalStatus != EntityOperationalStatuses.Cutover)
        {
            return (null, new ServiceError(409, "entity_already_live", "Opening runs can only be created while the entity is in cutover."));
        }

        var run = OpeningRun.Create(Guid.NewGuid(), tenantId, entityId, area.Trim().ToUpperInvariant(), notes, actorUserId, nowUtc);
        db.OpeningRuns.Add(run);
        await db.SaveChangesAsync(ct);
        return (run, null);
    }

    public static async Task<ServiceError?> ReplaceLinesAsync(
        AtheraDbContext db, OpeningRun run, IReadOnlyList<OpeningRunLineInput> inputs, Guid tenantId, Guid entityId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (run.Status != OpeningRunStatuses.Draft)
        {
            return new ServiceError(409, "opening_run_not_draft", $"Lines can only be edited while the run is DRAFT (now {run.Status}).");
        }

        if (inputs.Count == 0)
        {
            return new ServiceError(400, "opening_lines_empty", "An opening run needs at least one line.");
        }

        foreach (var (input, index) in inputs.Select((x, i) => (x, i + 1)))
        {
            var error = ValidateLine(run.Area, input, index);
            if (error is not null)
            {
                return error;
            }
        }

        var existing = await db.OpeningRunLines.Where(l => l.RunId == run.RunId).ToListAsync(ct);
        db.OpeningRunLines.RemoveRange(existing);
        var lineNumber = 0;
        foreach (var input in inputs)
        {
            lineNumber++;
            db.OpeningRunLines.Add(OpeningRunLine.Create(
                Guid.NewGuid(), tenantId, entityId, run.RunId, lineNumber,
                input.PartnerId, input.ItemId, input.WarehouseId, input.AccountId,
                input.ExternalReference, input.DocumentDate, input.DueDate,
                input.Quantity ?? 0m, input.Amount ?? 0m, input.DebitAmount, input.CreditAmount,
                input.Description, nowUtc));
        }

        await db.SaveChangesAsync(ct);
        return null;
    }

    private static ServiceError? ValidateLine(string area, OpeningRunLineInput input, int index)
    {
        switch (area)
        {
            case OpeningRunAreas.Gl:
                if (input.AccountId is null)
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: GL lines need an account.");
                }

                var debit = input.DebitAmount ?? 0m;
                var credit = input.CreditAmount ?? 0m;
                if ((debit > 0m) == (credit > 0m))
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: exactly one of debit or credit must be positive.");
                }

                break;
            case OpeningRunAreas.Ar:
            case OpeningRunAreas.Ap:
                if (input.PartnerId is null || string.IsNullOrWhiteSpace(input.ExternalReference) || input.DocumentDate is null || input.Amount is null or <= 0m)
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: needs partner, external reference, document date and positive amount.");
                }

                break;
            case OpeningRunAreas.Inventory:
            case OpeningRunAreas.Grni:
                if (input.ItemId is null || input.WarehouseId is null || input.Quantity is null or <= 0m || input.Amount is null or < 0m)
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: needs item, warehouse, positive quantity and non-negative value.");
                }

                if (area == OpeningRunAreas.Grni && input.PartnerId is null)
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: GRNI lines need the supplier.");
                }

                break;
        }

        return null;
    }

    public static async Task<ServiceError?> SubmitAsync(AtheraDbContext db, OpeningRun run, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var hasLines = await db.OpeningRunLines.AnyAsync(l => l.RunId == run.RunId, ct);
        if (!hasLines)
        {
            return new ServiceError(400, "opening_lines_empty", "Cannot submit a run without lines.");
        }

        try
        {
            run.Submit(actorUserId, nowUtc);
        }
        catch (InvalidOperationException ex)
        {
            return new ServiceError(409, "opening_run_not_submittable", ex.Message);
        }

        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>Four-eyes approval: posts every line through the kernel in this transaction. Approver must differ from the preparer.</summary>
    public static async Task<ServiceError?> ApproveAsync(AtheraDbContext db, OpeningRun run, Guid approverUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (run.Status != OpeningRunStatuses.Submitted)
        {
            return new ServiceError(409, "opening_run_not_approvable", $"Run is {run.Status}.");
        }

        if (run.CreatedByUserId == approverUserId || run.SubmittedByUserId == approverUserId)
        {
            return new ServiceError(403, "opening_self_approval_blocked", "The preparer cannot approve their own opening run.");
        }

        var lines = await db.OpeningRunLines
            .Where(l => l.RunId == run.RunId)
            .OrderBy(l => l.LineNumber)
            .ToListAsync(ct);

        var entity = await db.LegalEntities.SingleAsync(e => e.TenantId == run.TenantId && e.LegalEntityId == run.LegalEntityId, ct);
        var openingEquity = await EnsureOpeningEquityAccountAsync(db, run.TenantId, run.LegalEntityId, nowUtc, ct);
        var period = await CutoverPeriodAsync(db, run.TenantId, run.LegalEntityId, ct);
        if (period is null)
        {
            return new ServiceError(409, "opening_no_open_period", "The entity has no open fiscal period to receive opening postings.");
        }

        foreach (var line in lines)
        {
            ServiceError? error = run.Area switch
            {
                OpeningRunAreas.Gl => await PostGlLineAsync(db, run, line, openingEquity, period, entity, approverUserId, nowUtc, ct),
                _ => new ServiceError(400, "opening_area_not_implemented", $"Area {run.Area} posting is not implemented yet."),
            };
            if (error is not null)
            {
                return error;
            }
        }

        run.MarkPosted(approverUserId, nowUtc);
        await db.SaveChangesAsync(ct);
        return null;
    }

    private static async Task<ServiceError?> PostGlLineAsync(
        AtheraDbContext db, OpeningRun run, OpeningRunLine line, GlAccount openingEquity,
        FinancialPeriod period, LegalEntity entity, Guid approverUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var account = await db.GlAccounts.SingleOrDefaultAsync(
            a => a.TenantId == run.TenantId && a.LegalEntityId == run.LegalEntityId && a.AccountId == line.AccountId, ct);
        if (account is null)
        {
            return new ServiceError(404, "foreign_or_missing_account", $"Line {line.LineNumber}: account not found in this entity.");
        }

        if (account.IsControlAccount)
        {
            return new ServiceError(409, "opening_control_account_blocked", $"Line {line.LineNumber}: control account '{account.AccountCode}' must be opened through its own area run, not the GL area.");
        }

        var debit = line.DebitAmount ?? 0m;
        var credit = line.CreditAmount ?? 0m;
        var lines = new List<GlJournalLineInput>
        {
            new(account.AccountId, line.Description ?? "Saldo awal / Opening balance", debit, credit),
            new(openingEquity.AccountId, "Lawan saldo awal / Opening balance offset", credit, debit)
        };

        return await PostOpeningJournalAsync(db, run, line, period, entity, lines, approverUserId, nowUtc, null, ct);
    }

    internal static async Task<ServiceError?> PostOpeningJournalAsync(
        AtheraDbContext db, OpeningRun run, OpeningRunLine line, FinancialPeriod period, LegalEntity entity,
        IReadOnlyList<GlJournalLineInput> journalLines, Guid approverUserId, DateTimeOffset nowUtc, Guid? documentId, CancellationToken ct)
    {
        var outcome = await GlPostingKernel.PostJournalAsync(
            db,
            new GlPostJournalCommand(
                run.TenantId,
                run.LegalEntityId,
                entity.FunctionalCurrencyCode,
                period.StartDate,
                entity.FunctionalCurrencyCode,
                $"Saldo awal {run.Area} / Opening balance {run.Area} — {line.ExternalReference ?? line.Description ?? $"line {line.LineNumber}"}",
                GlSourceModules.OpeningBalance,
                $"OPENING_{run.Area}",
                line.LineId.ToString("D"),
                $"opening:{run.RunId:D}:{line.LineId:D}",
                journalLines,
                approverUserId,
                nowUtc),
            ct);

        if (!outcome.Succeeded || outcome.Journal is null)
        {
            return new ServiceError(outcome.FailureHttpStatus, outcome.ErrorCode ?? "opening_posting_failed", outcome.ErrorDetail ?? "Opening posting failed.");
        }

        line.MarkPosted(outcome.Journal.JournalId, documentId);
        return null;
    }

    public sealed record GoLiveEvaluation(
        bool CanGoLive,
        bool ReconciliationsTie,
        bool NoOpenRuns,
        bool TaxReviewed,
        IReadOnlyList<string> BlockingReasons,
        IReadOnlyList<ControlReconciliationRow> Reconciliations);

    /// <summary>OD-07 attestation: insert-only evidence plus flips the code to REVIEWED_INTERNAL. Idempotent per code.</summary>
    public static async Task<ServiceError?> AttestTaxCodeAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid taxCodeId, string note, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var code = await db.TaxCodes.SingleOrDefaultAsync(
            t => t.TenantId == tenantId && t.LegalEntityId == entityId && t.TaxCodeId == taxCodeId, ct);
        if (code is null)
        {
            return new ServiceError(404, "tax_code_not_found", "Tax code not found in this entity.");
        }

        db.TaxCodeAttestations.Add(TaxCodeAttestation.Create(
            Guid.NewGuid(), tenantId, entityId, taxCodeId, note, actorUserId, nowUtc));
        code.MarkReviewedInternal(nowUtc);
        await db.SaveChangesAsync(ct);
        return null;
    }

    public static async Task<GoLiveEvaluation> EvaluateGoLiveAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, DateOnly asOfDate, CancellationToken ct)
    {
        var blocking = new List<string>();

        var openRuns = await db.OpeningRuns.CountAsync(
            r => r.TenantId == tenantId && r.LegalEntityId == entityId
                && r.Status != OpeningRunStatuses.Posted && r.Status != OpeningRunStatuses.Rejected, ct);
        var noOpenRuns = openRuns == 0;
        if (!noOpenRuns)
        {
            blocking.Add($"Masih ada {openRuns} run saldo awal berstatus draft/menunggu persetujuan. / {openRuns} opening runs are still draft or awaiting approval.");
        }

        var unreviewedTax = await db.TaxCodes
            .Where(t => t.TenantId == tenantId && t.LegalEntityId == entityId
                && t.Status == MasterStatuses.Active && t.ReviewStatus != Orphac.Athera.Modules.Tax.TaxReviewStatuses.ReviewedInternal)
            .Select(t => t.Code)
            .ToListAsync(ct);
        var taxReviewed = unreviewedTax.Count == 0;
        if (!taxReviewed)
        {
            blocking.Add($"Kode pajak belum diatestasi: {string.Join(", ", unreviewedTax)}. / Tax codes not attested: {string.Join(", ", unreviewedTax)}.");
        }

        var snapshot = await AccountingReportsService.BuildSnapshotAsync(db, tenantId, entityId, null, asOfDate, ct);
        var untied = snapshot.Reconciliations.Where(r => r.Status != "RECONCILED").ToList();
        var reconciliationsTie = untied.Count == 0;
        if (!reconciliationsTie)
        {
            blocking.Add($"Rekonsiliasi kontrol belum tie: {string.Join(", ", untied.Select(u => u.ControlLabel))}. / Control reconciliations do not tie: {string.Join(", ", untied.Select(u => u.ControlLabel))}.");
        }

        return new GoLiveEvaluation(
            noOpenRuns && taxReviewed && reconciliationsTie,
            reconciliationsTie,
            noOpenRuns,
            taxReviewed,
            blocking,
            snapshot.Reconciliations);
    }

    public static async Task<ServiceError?> GoLiveAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid actorUserId, DateOnly asOfDate, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var entity = await db.LegalEntities.SingleAsync(e => e.TenantId == tenantId && e.LegalEntityId == entityId, ct);
        if (entity.OperationalStatus != EntityOperationalStatuses.Cutover)
        {
            return new ServiceError(409, "entity_already_live", "Entity has already gone live.");
        }

        var evaluation = await EvaluateGoLiveAsync(db, tenantId, entityId, asOfDate, ct);
        if (!evaluation.CanGoLive)
        {
            return new ServiceError(409, "go_live_blocked", string.Join(" | ", evaluation.BlockingReasons));
        }

        entity.GoLive(actorUserId, nowUtc);
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>First OPEN period of the entity: the cutover period. Refuses reuse once operational (non-opening) journals exist in it.</summary>
    public static async Task<FinancialPeriod?> CutoverPeriodAsync(AtheraDbContext db, Guid tenantId, Guid entityId, CancellationToken ct)
    {
        var period = await db.FinancialPeriods
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.Status == FinancialPeriodStatuses.Open)
            .OrderBy(p => p.StartDate)
            .FirstOrDefaultAsync(ct);
        if (period is null)
        {
            return null;
        }

        var hasOperational = await db.JournalEntries.AnyAsync(
            j => j.TenantId == tenantId && j.LegalEntityId == entityId && j.PeriodId == period.PeriodId
                && j.SourceModule != GlSourceModules.OpeningBalance
                && !(j.SourceModule == GlSourceModules.Reversal && db.JournalEntries.Any(o => o.JournalId == j.ReversalOfJournalId && o.SourceModule == GlSourceModules.OpeningBalance)),
            ct);
        return hasOperational ? null : period;
    }

    private static async Task<GlAccount> EnsureOpeningEquityAccountAsync(AtheraDbContext db, Guid tenantId, Guid entityId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var existing = await db.GlAccounts.SingleOrDefaultAsync(
            a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountCode == OpeningEquityAccountCode, ct);
        if (existing is not null)
        {
            if (!existing.IsControlAccount)
            {
                throw new InvalidOperationException($"opening_equity_not_control: Account {OpeningEquityAccountCode} exists but is not flagged as a control account; fix the chart before opening postings.");
            }

            return existing;
        }

        var account = GlAccount.Create(
            Guid.NewGuid(), tenantId, entityId, OpeningEquityAccountCode, OpeningEquityAccountName,
            GlAccountTypes.Equity, GlAccountCategories.EquityCapital, null, true, true, nowUtc);
        db.GlAccounts.Add(account);
        await db.SaveChangesAsync(ct);
        return account;
    }
}

public sealed record OpeningRunLineInput(
    Guid? PartnerId,
    Guid? ItemId,
    Guid? WarehouseId,
    Guid? AccountId,
    string? ExternalReference,
    DateOnly? DocumentDate,
    DateOnly? DueDate,
    decimal? Quantity,
    decimal? Amount,
    decimal? DebitAmount,
    decimal? CreditAmount,
    string? Description);
