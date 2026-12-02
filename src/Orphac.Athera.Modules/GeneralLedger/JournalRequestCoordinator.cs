using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record SubmitJournalRequestCommand(
    Guid TenantId,
    Guid LegalEntityId,
    string ExpectedFunctionalCurrencyCode,
    string Reference,
    DateOnly PostingDate,
    string CurrencyCode,
    string Description,
    DateOnly? AutoReverseOn,
    IReadOnlyList<GlJournalLineInput> Lines,
    Guid ActorUserId,
    DateTimeOffset NowUtc,
    bool UseAdjustmentPeriod = false,
    Guid? AccountingBookId = null);

public sealed record SubmitJournalReversalCommand(
    Guid TenantId,
    Guid LegalEntityId,
    string ExpectedFunctionalCurrencyCode,
    Guid TargetJournalId,
    DateOnly ReversalPostingDate,
    string Reason,
    Guid ActorUserId,
    DateTimeOffset NowUtc);

public sealed record DecideJournalRequestCommand(
    Guid TenantId,
    Guid LegalEntityId,
    string ExpectedFunctionalCurrencyCode,
    Guid JournalRequestId,
    string Decision,
    string? Reason,
    Guid ActorUserId,
    DateTimeOffset NowUtc);

public sealed record CancelJournalRequestCommand(
    Guid TenantId,
    Guid LegalEntityId,
    Guid JournalRequestId,
    Guid ActorUserId,
    DateTimeOffset NowUtc);

public sealed record JournalRequestOutcome(
    bool Succeeded,
    bool IdempotentReplay,
    int FailureHttpStatus,
    string? ErrorCode,
    string? ErrorDetail,
    JournalRequest? Request,
    IReadOnlyList<JournalRequestLine> Lines,
    JournalEntry? PostedJournal,
    JournalEntry? AutoReversalJournal)
{
    public static JournalRequestOutcome Fail(int statusCode, string errorCode, string detail) =>
        new(false, false, statusCode, errorCode, detail, null, Array.Empty<JournalRequestLine>(), null, null);

    public static JournalRequestOutcome Success(
        JournalRequest request,
        IReadOnlyList<JournalRequestLine> lines,
        JournalEntry? postedJournal = null,
        JournalEntry? autoReversalJournal = null,
        bool replay = false) =>
        new(true, replay, 0, null, null, request, lines, postedJournal, autoReversalJournal);
}

/// <summary>
/// General Ledger coordinator enforcing OD-02/OD-14 controlled manual journals:
/// prepare, independent approve/reject, preparer cancel, and atomic auto-reversal.
/// </summary>
public static class JournalRequestCoordinator
{
    public static async Task<JournalRequestOutcome> SubmitStandardAsync(
        AtheraDbContext db,
        SubmitJournalRequestCommand cmd,
        CancellationToken ct)
    {
        try
        {
            var reference = GuardValidation.RequireName(cmd.Reference, nameof(cmd.Reference), 100);
            var description = GuardValidation.RequireName(cmd.Description, nameof(cmd.Description), 300);
            if (cmd.AutoReverseOn is not null && cmd.AutoReverseOn <= cmd.PostingDate)
            {
                return JournalRequestOutcome.Fail(400, "invalid_auto_reversal_date", "Auto-reversal date must be after the posting date.");
            }

            var expectedFunc = GuardValidation.RequireExactIsoCode(cmd.ExpectedFunctionalCurrencyCode, "IDR", 3, nameof(cmd.ExpectedFunctionalCurrencyCode));
            var requestCurrency = GuardValidation.RequireExactIsoCode(cmd.CurrencyCode, expectedFunc, 3, nameof(cmd.CurrencyCode));
            var effectiveLines = cmd.Lines;
            if (!string.Equals(requestCurrency, expectedFunc, StringComparison.Ordinal)
                && cmd.Lines is { Count: > 0 }
                && cmd.Lines.All(l => string.IsNullOrWhiteSpace(l.TransactionCurrencyCode)))
            {
                var (resolvedRate, rateErr) = await CurrencyService.ResolveApprovedRateAsync(
                    db, cmd.TenantId, requestCurrency, expectedFunc, ExchangeRateTypes.Accounting, cmd.PostingDate, ct);
                if (rateErr is not null || resolvedRate is null)
                {
                    return JournalRequestOutcome.Fail(rateErr?.Status ?? 409, rateErr?.Code ?? "fx_rate_not_found",
                        rateErr?.Message ?? $"No approved ACCOUNTING rate found for {requestCurrency}/{expectedFunc}.");
                }

                effectiveLines = cmd.Lines.Select(l => new GlJournalLineInput(
                    l.AccountId,
                    l.Description,
                    l.DebitAmount > 0m ? FxConversion.ConvertToFunctional(l.DebitAmount, resolvedRate.Rate, 4) : 0m,
                    l.CreditAmount > 0m ? FxConversion.ConvertToFunctional(l.CreditAmount, resolvedRate.Rate, 4) : 0m,
                    l.PartnerId,
                    l.ItemId,
                    l.TaxCodeId,
                    l.DepartmentId,
                    l.BranchId,
                    l.ProjectId,
                    requestCurrency,
                    resolvedRate.Rate,
                    l.DebitAmount,
                    l.CreditAmount)).ToList();
            }

            var validation = await ValidateManualJournalAsync(
                db,
                cmd.TenantId,
                cmd.LegalEntityId,
                expectedFunc,
                reference,
                cmd.PostingDate,
                requestCurrency,
                description,
                effectiveLines,
                cmd.ActorUserId,
                cmd.NowUtc,
                cmd.UseAdjustmentPeriod,
                cmd.AccountingBookId,
                ct);
            if (!validation.Succeeded)
            {
                return JournalRequestOutcome.Fail(validation.FailureHttpStatus, validation.ErrorCode!, validation.ErrorDetail!);
            }

            var totalDebit = effectiveLines.Sum(l => l.DebitAmount);
            var payloadHash = JournalRequestPayloadHash.Compute(
                reference,
                JournalRequestKinds.Standard,
                cmd.PostingDate,
                requestCurrency,
                description,
                cmd.AutoReverseOn,
                null,
                effectiveLines,
                cmd.UseAdjustmentPeriod,
                cmd.AccountingBookId);

            var existing = await db.JournalRequests
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    r => r.TenantId == cmd.TenantId
                        && r.LegalEntityId == cmd.LegalEntityId
                        && r.Reference == reference
                        && (r.Status == JournalRequestStatuses.Pending || r.Status == JournalRequestStatuses.Approved),
                    ct);
            if (existing is not null)
            {
                if (existing.RequestedByUserId == cmd.ActorUserId && existing.PayloadHash == payloadHash)
                {
                    var existingLines = await LoadLinesAsync(db, cmd.TenantId, cmd.LegalEntityId, existing.JournalRequestId, ct);
                    return JournalRequestOutcome.Success(existing, existingLines, replay: true);
                }

                return JournalRequestOutcome.Fail(
                    409,
                    "journal_request_reference_conflict",
                    $"A live journal request with reference '{reference}' already exists.");
            }

            var requestId = Guid.NewGuid();
            var request = JournalRequest.CreateStandard(
                requestId,
                cmd.TenantId,
                cmd.LegalEntityId,
                reference,
                cmd.PostingDate,
                requestCurrency,
                description,
                totalDebit,
                cmd.AutoReverseOn,
                cmd.UseAdjustmentPeriod,
                payloadHash,
                cmd.ActorUserId,
                cmd.NowUtc,
                cmd.AccountingBookId);
            var lines = CreateLines(cmd.TenantId, cmd.LegalEntityId, requestId, effectiveLines);

            db.JournalRequests.Add(request);
            db.JournalRequestLines.AddRange(lines);
            AppendAudit(db, cmd.TenantId, cmd.LegalEntityId, cmd.ActorUserId, "GL_JOURNAL_REQUEST_SUBMITTED", request, $"Submitted journal request {reference}", cmd.NowUtc);
            await db.SaveChangesAsync(ct);

            return JournalRequestOutcome.Success(request, lines);
        }
        catch (ArgumentException ex)
        {
            return JournalRequestOutcome.Fail(400, "journal_request_validation_failed", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return MapDomainFailure(ex);
        }
    }

    public static async Task<JournalRequestOutcome> SubmitReversalAsync(
        AtheraDbContext db,
        SubmitJournalReversalCommand cmd,
        CancellationToken ct)
    {
        try
        {
            var reason = GuardValidation.RequireName(cmd.Reason, nameof(cmd.Reason), 300);
            var target = await db.JournalEntries
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    j => j.TenantId == cmd.TenantId && j.LegalEntityId == cmd.LegalEntityId && j.JournalId == cmd.TargetJournalId,
                    ct);
            if (target is null)
            {
                return JournalRequestOutcome.Fail(404, "journal_not_found", "Journal entry was not found in this legal entity.");
            }

            if (target.SourceModule != GlSourceModules.Manual || target.EntryKind != JournalEntryKinds.Standard)
            {
                return JournalRequestOutcome.Fail(
                    409,
                    "subledger_journal_reversal_blocked",
                    "Only standard manual journals can be reversed through a journal request; subledger journals must be reversed by their owning document.");
            }

            var alreadyReversed = await db.JournalEntries
                .AsNoTracking()
                .AnyAsync(
                    j => j.TenantId == cmd.TenantId && j.LegalEntityId == cmd.LegalEntityId && j.ReversalOfJournalId == target.JournalId,
                    ct);
            if (alreadyReversed)
            {
                return JournalRequestOutcome.Fail(409, "journal_already_reversed", $"Journal '{target.JournalNumber}' has already been reversed.");
            }

            var reference = $"REV-{target.JournalNumber}";
            var pendingExists = await db.JournalRequests
                .AsNoTracking()
                .AnyAsync(
                    r => r.TenantId == cmd.TenantId
                        && r.LegalEntityId == cmd.LegalEntityId
                        && r.Reference == reference
                        && (r.Status == JournalRequestStatuses.Pending || r.Status == JournalRequestStatuses.Approved),
                    ct);
            if (pendingExists)
            {
                return JournalRequestOutcome.Fail(409, "journal_reversal_request_pending", $"A live reversal request already exists for journal '{target.JournalNumber}'.");
            }

            var originalLines = await db.JournalLines
                .AsNoTracking()
                .Where(l => l.TenantId == cmd.TenantId && l.LegalEntityId == cmd.LegalEntityId && l.JournalId == target.JournalId)
                .OrderBy(l => l.LineNumber)
                .ToListAsync(ct);
            var invertedLines = originalLines
                .Select(l => new GlJournalLineInput(
                    l.AccountId,
                    string.IsNullOrWhiteSpace(l.Description) ? $"Reversal of {target.JournalNumber}" : $"Reversal: {l.Description}",
                    l.CreditAmount,
                    l.DebitAmount,
                    l.PartnerId,
                    l.ItemId,
                    l.TaxCodeId,
                    l.DepartmentId,
                    l.BranchId,
                    l.ProjectId,
                    l.TransactionCurrencyCode,
                    l.ExchangeRate,
                    l.TransactionCreditAmount,
                    l.TransactionDebitAmount))
                .ToList();

            var validation = await GlPostingKernel.PostJournalAsync(
                db,
                new GlPostJournalCommand(
                    cmd.TenantId,
                    cmd.LegalEntityId,
                    cmd.ExpectedFunctionalCurrencyCode,
                    cmd.ReversalPostingDate,
                    target.CurrencyCode,
                    $"Reversal of {target.JournalNumber}: {reason}",
                    GlSourceModules.Reversal,
                    "JOURNAL_REVERSAL",
                    target.JournalId.ToString("D"),
                    $"reversal:{target.JournalId:D}",
                    invertedLines,
                    cmd.ActorUserId,
                    cmd.NowUtc,
                    JournalEntryKinds.Reversal,
                    target.JournalId,
                    UseAdjustmentPeriod: cmd.ReversalPostingDate == target.PostingDate && await db.FinancialPeriods.AsNoTracking()
                        .AnyAsync(p => p.TenantId == cmd.TenantId && p.LegalEntityId == cmd.LegalEntityId && p.PeriodId == target.PeriodId && p.PeriodNumber == 13, ct),
                    AccountingBookId: target.AccountingBookId),
                ct,
                validateOnly: true);
            if (!validation.Succeeded)
            {
                return JournalRequestOutcome.Fail(validation.FailureHttpStatus, validation.ErrorCode!, validation.ErrorDetail!);
            }

            var payloadHash = JournalRequestPayloadHash.Compute(
                reference,
                JournalRequestKinds.Reversal,
                cmd.ReversalPostingDate,
                target.CurrencyCode,
                reason,
                null,
                target.JournalId,
                invertedLines,
                accountingBookId: target.AccountingBookId);

            var requestId = Guid.NewGuid();
            var request = JournalRequest.CreateReversal(
                requestId,
                cmd.TenantId,
                cmd.LegalEntityId,
                reference,
                cmd.ReversalPostingDate,
                target.CurrencyCode,
                reason,
                target.TotalDebit,
                target.JournalId,
                payloadHash,
                cmd.ActorUserId,
                cmd.NowUtc,
                target.AccountingBookId);
            var lines = CreateLines(cmd.TenantId, cmd.LegalEntityId, requestId, invertedLines);

            db.JournalRequests.Add(request);
            db.JournalRequestLines.AddRange(lines);
            AppendAudit(db, cmd.TenantId, cmd.LegalEntityId, cmd.ActorUserId, "GL_JOURNAL_REQUEST_SUBMITTED", request, $"Submitted reversal request {reference}", cmd.NowUtc);
            await db.SaveChangesAsync(ct);

            return JournalRequestOutcome.Success(request, lines);
        }
        catch (ArgumentException ex)
        {
            return JournalRequestOutcome.Fail(400, "journal_request_validation_failed", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return MapDomainFailure(ex);
        }
    }

    public static async Task<JournalRequestOutcome> DecideAsync(
        AtheraDbContext db,
        DecideJournalRequestCommand cmd,
        CancellationToken ct)
    {
        try
        {
            var decision = cmd.Decision?.Trim().ToUpperInvariant() ?? string.Empty;
            if (decision is not (ApprovalDecisions.Approved or ApprovalDecisions.Rejected))
            {
                return JournalRequestOutcome.Fail(400, "invalid_journal_decision", "Decision must be APPROVED or REJECTED.");
            }

            var request = await LockRequestAsync(db, cmd.TenantId, cmd.LegalEntityId, cmd.JournalRequestId, ct);
            if (request is null)
            {
                return JournalRequestOutcome.Fail(404, "journal_request_not_found", "Journal request was not found in this legal entity.");
            }

            try
            {
                request.EnsureCanDecide(cmd.ActorUserId);
            }
            catch (InvalidOperationException ex)
            {
                return MapDomainFailure(ex);
            }

            if (decision == ApprovalDecisions.Rejected)
            {
                if (string.IsNullOrWhiteSpace(cmd.Reason))
                {
                    return JournalRequestOutcome.Fail(400, "journal_decision_reason_required", "A written reason is required to reject a journal request.");
                }

                request.MarkRejected(cmd.ActorUserId, cmd.NowUtc, cmd.Reason);
                AppendAudit(db, cmd.TenantId, cmd.LegalEntityId, cmd.ActorUserId, "GL_JOURNAL_REQUEST_REJECTED", request, $"Rejected journal request {request.Reference}", cmd.NowUtc);
                await db.SaveChangesAsync(ct);
                var rejectedLines = await LoadLinesAsync(db, cmd.TenantId, cmd.LegalEntityId, request.JournalRequestId, ct);
                return JournalRequestOutcome.Success(request, rejectedLines);
            }

            var lines = await LoadLinesAsync(db, cmd.TenantId, cmd.LegalEntityId, request.JournalRequestId, ct);
            JournalEntry posted;
            JournalEntry? autoReversal = null;

            if (request.Kind == JournalRequestKinds.Standard)
            {
                var postOutcome = await GlPostingKernel.PostJournalAsync(
                    db,
                    new GlPostJournalCommand(
                        cmd.TenantId,
                        cmd.LegalEntityId,
                        cmd.ExpectedFunctionalCurrencyCode,
                        request.PostingDate,
                        request.CurrencyCode,
                        request.Description,
                        GlSourceModules.Manual,
                        "MANUAL_JOURNAL",
                        request.Reference,
                        $"jrq:{request.JournalRequestId:N}",
                        lines.Select(ToLineInput).ToList(),
                        cmd.ActorUserId,
                        cmd.NowUtc,
                        UseAdjustmentPeriod: request.UseAdjustmentPeriod,
                        AccountingBookId: request.AccountingBookId),
                    ct);
                if (!postOutcome.Succeeded || postOutcome.Journal is null)
                {
                    return JournalRequestOutcome.Fail(postOutcome.FailureHttpStatus, postOutcome.ErrorCode!, postOutcome.ErrorDetail!);
                }

                posted = postOutcome.Journal;
                if (request.AutoReverseOn is { } autoReverseOn)
                {
                    var reversalOutcome = await GlPostingKernel.ReverseJournalAsync(
                        db,
                        new GlReverseJournalCommand(
                            cmd.TenantId,
                            cmd.LegalEntityId,
                            cmd.ExpectedFunctionalCurrencyCode,
                            posted.JournalId,
                            autoReverseOn,
                            $"Auto-reversal of {request.Reference}",
                            cmd.ActorUserId,
                            cmd.NowUtc),
                        ct);
                    if (!reversalOutcome.Succeeded || reversalOutcome.Journal is null)
                    {
                        return JournalRequestOutcome.Fail(reversalOutcome.FailureHttpStatus, reversalOutcome.ErrorCode!, reversalOutcome.ErrorDetail!);
                    }

                    autoReversal = reversalOutcome.Journal;
                }
            }
            else
            {
                var reversalOutcome = await GlPostingKernel.ReverseJournalAsync(
                    db,
                    new GlReverseJournalCommand(
                        cmd.TenantId,
                        cmd.LegalEntityId,
                        cmd.ExpectedFunctionalCurrencyCode,
                        request.ReversalOfJournalId!.Value,
                        request.PostingDate,
                        request.Description,
                        cmd.ActorUserId,
                        cmd.NowUtc),
                    ct);
                if (!reversalOutcome.Succeeded || reversalOutcome.Journal is null)
                {
                    return JournalRequestOutcome.Fail(reversalOutcome.FailureHttpStatus, reversalOutcome.ErrorCode!, reversalOutcome.ErrorDetail!);
                }

                posted = reversalOutcome.Journal;
            }

            request.MarkApproved(cmd.ActorUserId, cmd.NowUtc, posted.JournalId, autoReversal?.JournalId, cmd.Reason);
            AppendAudit(db, cmd.TenantId, cmd.LegalEntityId, cmd.ActorUserId, "GL_JOURNAL_REQUEST_APPROVED", request, $"Approved journal request {request.Reference}; posted {posted.JournalNumber}", cmd.NowUtc);
            await db.SaveChangesAsync(ct);

            return JournalRequestOutcome.Success(request, lines, posted, autoReversal);
        }
        catch (ArgumentException ex)
        {
            return JournalRequestOutcome.Fail(400, "journal_request_validation_failed", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return MapDomainFailure(ex);
        }
    }

    public static async Task<JournalRequestOutcome> CancelAsync(
        AtheraDbContext db,
        CancelJournalRequestCommand cmd,
        CancellationToken ct)
    {
        try
        {
            var request = await LockRequestAsync(db, cmd.TenantId, cmd.LegalEntityId, cmd.JournalRequestId, ct);
            if (request is null)
            {
                return JournalRequestOutcome.Fail(404, "journal_request_not_found", "Journal request was not found in this legal entity.");
            }

            try
            {
                request.Cancel(cmd.ActorUserId);
            }
            catch (InvalidOperationException ex)
            {
                return MapDomainFailure(ex);
            }

            AppendAudit(db, cmd.TenantId, cmd.LegalEntityId, cmd.ActorUserId, "GL_JOURNAL_REQUEST_CANCELLED", request, $"Cancelled journal request {request.Reference}", cmd.NowUtc);
            await db.SaveChangesAsync(ct);
            var lines = await LoadLinesAsync(db, cmd.TenantId, cmd.LegalEntityId, request.JournalRequestId, ct);
            return JournalRequestOutcome.Success(request, lines);
        }
        catch (InvalidOperationException ex)
        {
            return MapDomainFailure(ex);
        }
    }

    private static async Task<GlPostingOutcome> ValidateManualJournalAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid entityId,
        string expectedCurrency,
        string reference,
        DateOnly postingDate,
        string currencyCode,
        string description,
        IReadOnlyList<GlJournalLineInput> lines,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        bool useAdjustmentPeriod,
        Guid? accountingBookId,
        CancellationToken ct) =>
        await GlPostingKernel.PostJournalAsync(
            db,
            new GlPostJournalCommand(
                tenantId,
                entityId,
                expectedCurrency,
                postingDate,
                currencyCode,
                description,
                GlSourceModules.Manual,
                "MANUAL_JOURNAL",
                reference,
                "jrq:validation",
                lines,
                actorUserId,
                nowUtc,
                UseAdjustmentPeriod: useAdjustmentPeriod,
                AccountingBookId: accountingBookId),
            ct,
            validateOnly: true);

    private static async Task<JournalRequest?> LockRequestAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid entityId,
        Guid requestId,
        CancellationToken ct) =>
        (await db.JournalRequests
            .FromSqlInterpolated(
                $"""
                SELECT * FROM gl.journal_requests
                WHERE tenant_id = {tenantId}
                  AND legal_entity_id = {entityId}
                  AND journal_request_id = {requestId}
                FOR UPDATE
                """)
            .ToListAsync(ct))
        .SingleOrDefault();

    private static async Task<List<JournalRequestLine>> LoadLinesAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid entityId,
        Guid requestId,
        CancellationToken ct) =>
        await db.JournalRequestLines
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.JournalRequestId == requestId)
            .OrderBy(l => l.LineNumber)
            .ToListAsync(ct);

    private static List<JournalRequestLine> CreateLines(
        Guid tenantId,
        Guid entityId,
        Guid requestId,
        IReadOnlyList<GlJournalLineInput> inputs)
    {
        var lines = new List<JournalRequestLine>(inputs.Count);
        for (var i = 0; i < inputs.Count; i++)
        {
            var input = inputs[i];
            lines.Add(JournalRequestLine.Create(
                Guid.NewGuid(),
                tenantId,
                entityId,
                requestId,
                i + 1,
                input.AccountId,
                input.Description,
                input.DebitAmount,
                input.CreditAmount,
                input.PartnerId,
                input.ItemId,
                input.TaxCodeId,
                input.DepartmentId,
                input.BranchId,
                input.ProjectId,
                input.TransactionCurrencyCode,
                input.ExchangeRate,
                input.TransactionDebitAmount,
                input.TransactionCreditAmount));
        }

        return lines;
    }

    private static GlJournalLineInput ToLineInput(JournalRequestLine line) =>
        new(line.AccountId, line.Description, line.DebitAmount, line.CreditAmount, line.PartnerId, line.ItemId, line.TaxCodeId,
            line.DepartmentId, line.BranchId, line.ProjectId,
            line.TransactionCurrencyCode, line.ExchangeRate, line.TransactionDebitAmount, line.TransactionCreditAmount);

    private static void AppendAudit(
        AtheraDbContext db,
        Guid tenantId,
        Guid entityId,
        Guid actorUserId,
        string eventType,
        JournalRequest request,
        string summary,
        DateTimeOffset nowUtc)
    {
        db.AuditEvents.Add(AuditEvent.Append(
            Guid.NewGuid(),
            tenantId,
            entityId,
            actorUserId,
            eventType,
            "JOURNAL_REQUEST",
            request.JournalRequestId.ToString("D"),
            summary,
            JsonSerializer.Serialize(new
            {
                request.JournalRequestId,
                request.Reference,
                request.Kind,
                request.AccountingBookId,
                request.Status,
                request.TotalDebit,
                request.PostedJournalId,
                request.AutoReversalJournalId
            }),
            nowUtc));
    }

    private static JournalRequestOutcome MapDomainFailure(InvalidOperationException ex)
    {
        var msg = ex.Message ?? "journal_request_conflict";
        var colon = msg.IndexOf(':');
        var code = colon > 0 ? msg[..colon] : "journal_request_conflict";
        var detail = colon > 0 ? msg[(colon + 1)..].Trim() : msg;
        var status = code switch
        {
            "four_eyes_violation" or "journal_request_not_owner" => 403,
            "journal_request_not_found" => 404,
            _ => 409
        };
        return JournalRequestOutcome.Fail(status, code, detail);
    }
}
