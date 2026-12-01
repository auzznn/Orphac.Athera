using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class PeriodReopenKinds
{
    public const string SourceModule = "GL";
    public const string Period = "PERIOD_REOPEN";
    public const string FiscalYear = "FISCAL_YEAR_REOPEN";
    public const string PolicyCode = "GL_PERIOD_REOPEN";
}

public sealed record PeriodReopenOutcome(bool Succeeded, int FailureHttpStatus, string? ErrorCode, string? ErrorDetail, DocumentApproval? Request, IReadOnlyList<string> ReopenedPeriodCodes)
{
    public static PeriodReopenOutcome Fail(int status, string code, string detail) => new(false, status, code, detail, null, []);
    public static PeriodReopenOutcome Ok(DocumentApproval request, IReadOnlyList<string>? reopened = null) => new(true, 200, null, null, request, reopened ?? []);
}

/// <summary>Reopen needs a reason and an independent approver (OD-16); approval reopens the target and every later CLOSED period.</summary>
public static class PeriodReopenService
{
    public static async Task<PeriodReopenOutcome> SubmitPeriodAsync(
        AtheraDbContext db, Guid tenantId, Guid legalEntityId, Guid periodId, string? reason, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return PeriodReopenOutcome.Fail(400, "period_reopen_reason_required", "A written justification is mandatory to reopen a closed financial period.");
        var period = await db.FinancialPeriods.AsNoTracking()
            .SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.PeriodId == periodId, ct);
        if (period is null)
            return PeriodReopenOutcome.Fail(404, "period_not_found", "The requested financial period does not exist in this entity.");
        var blocked = TargetBlock(period);
        if (blocked is not null) return blocked;
        if (await YearClosedAsync(db, period, ct))
            return PeriodReopenOutcome.Fail(409, "fiscal_year_closed", $"Fiscal year {period.FiscalYear} is closed; reopen the fiscal year instead of its periods.");
        return await CreateRequestAsync(db, period, PeriodReopenKinds.Period, $"{period.PeriodCode}: {reason.Trim()}", actorUserId, nowUtc, ct);
    }

    public static async Task<PeriodReopenOutcome> SubmitFiscalYearAsync(
        AtheraDbContext db, Guid tenantId, Guid legalEntityId, int fiscalYear, string? reason, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return PeriodReopenOutcome.Fail(400, "fiscal_year_reopen_reason_required", "A written reason is required to reopen a fiscal year.");
        var closed = await db.FiscalYears.AsNoTracking().AnyAsync(
            y => y.TenantId == tenantId && y.LegalEntityId == legalEntityId && y.Year == fiscalYear && y.Status == FiscalYearStatuses.Closed, ct);
        var adjustment = await db.FinancialPeriods.AsNoTracking()
            .SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.FiscalYear == fiscalYear && p.PeriodNumber == 13, ct);
        if (!closed || adjustment is null)
            return PeriodReopenOutcome.Fail(409, "fiscal_year_not_closed", $"Fiscal year {fiscalYear} is not closed.");
        if (adjustment.Status == FinancialPeriodStatuses.Locked)
            return PeriodReopenOutcome.Fail(409, "period_locked_reopen_blocked", $"Adjustment period {adjustment.PeriodCode} is permanently LOCKED.");
        return await CreateRequestAsync(db, adjustment, PeriodReopenKinds.FiscalYear, $"{fiscalYear}: {reason.Trim()}", actorUserId, nowUtc, ct);
    }

    public static async Task<PeriodReopenOutcome> DecideAsync(
        AtheraDbContext db, Guid tenantId, Guid legalEntityId, string functionalCurrency, Guid requestId, string? decision, string? reason,
        Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var request = await LoadAsync(db, tenantId, legalEntityId, requestId, ct);
        if (request is null)
            return PeriodReopenOutcome.Fail(404, "reopen_request_not_found", "Reopen request was not found in this legal entity.");
        if (request.Status != DocumentApprovalStatuses.Pending)
            return PeriodReopenOutcome.Fail(409, "reopen_request_already_decided", $"Reopen request is already {request.Status}.");
        if (request.RequestedByUserId == actorUserId)
            return PeriodReopenOutcome.Fail(403, "four_eyes_violation", "The requester cannot decide their own reopen request.");

        try
        {
            request.RecordDecision(actorUserId, decision ?? string.Empty, reason ?? string.Empty, mfaVerified: true, nowUtc);
        }
        catch (ArgumentException ex)
        {
            return PeriodReopenOutcome.Fail(400, "reopen_decision_invalid", ex.Message);
        }

        var reopened = new List<string>();
        if (request.Status == DocumentApprovalStatuses.Approved)
        {
            var target = await db.FinancialPeriods.AsNoTracking()
                .SingleAsync(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.PeriodId == request.SourceDocumentId, ct);
            var later = await db.FinancialPeriods.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId
                    && (p.FiscalYear > target.FiscalYear || (p.FiscalYear == target.FiscalYear && p.PeriodNumber > target.PeriodNumber)))
                .ToListAsync(ct);
            var lockedLater = later.Where(p => p.Status == FinancialPeriodStatuses.Locked).OrderBy(p => p.OrderKey).FirstOrDefault();
            if (lockedLater is not null)
                return PeriodReopenOutcome.Fail(409, "later_period_locked", $"Later period {lockedLater.PeriodCode} is permanently LOCKED, so {target.PeriodCode} cannot be reopened.");

            var why = request.RequestSummary;
            if (request.SourceDocumentType == PeriodReopenKinds.FiscalYear)
            {
                var fy = await FiscalYearService.ReopenAsync(db, tenantId, legalEntityId, functionalCurrency, target.FiscalYear, why, actorUserId, nowUtc, ct);
                if (!fy.Succeeded)
                    return PeriodReopenOutcome.Fail(fy.FailureHttpStatus, fy.ErrorCode!, fy.ErrorDetail!);
            }
            else
            {
                var first = await AccountingReportsService.ReopenPeriodAsync(db, tenantId, legalEntityId, target.PeriodId, why, actorUserId, nowUtc, ct);
                if (!first.Succeeded)
                    return PeriodReopenOutcome.Fail(first.StatusCode, first.ErrorCode!, first.Detail!);
            }

            reopened.Add(target.PeriodCode);
            var reopenedPeriodIds = new List<Guid> { target.PeriodId };
            foreach (var next in later.Where(p => p.Status == FinancialPeriodStatuses.Closed).OrderBy(p => p.OrderKey))
            {
                var cascade = await AccountingReportsService.ReopenPeriodAsync(db, tenantId, legalEntityId, next.PeriodId,
                    Truncate($"Cascade from {target.PeriodCode}: {why}"), actorUserId, nowUtc, ct);
                if (!cascade.Succeeded)
                    return PeriodReopenOutcome.Fail(cascade.StatusCode, cascade.ErrorCode!, cascade.Detail!);
                reopened.Add(next.PeriodCode);
                reopenedPeriodIds.Add(next.PeriodId);
            }

            // S30: supersede active FX revaluation runs on reopened & cascaded periods so fresh revaluation is required before re-close (OD-18).
            foreach (var rPid in reopenedPeriodIds)
            {
                var undoErr = await FxRevaluationService.SupersedeActiveRunForPeriodAsync(
                    db, tenantId, legalEntityId, functionalCurrency, rPid, Truncate($"Period reopened: {why}"), actorUserId, nowUtc, ct);
                if (undoErr is not null)
                    return PeriodReopenOutcome.Fail(undoErr.StatusCode, undoErr.ErrorCode!, undoErr.ErrorDetail!);
            }
        }

        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            request.Status == DocumentApprovalStatuses.Approved ? "GL_REOPEN_REQUEST_APPROVED" : "GL_REOPEN_REQUEST_REJECTED",
            "DocumentApproval", request.ApprovalId.ToString("D"),
            $"{request.Status} {request.SourceDocumentType} {request.RequestSummary}" + (reopened.Count > 0 ? $" -> reopened {string.Join(", ", reopened)}" : string.Empty),
            JsonSerializer.Serialize(new { request.ApprovalId, request.Status, reopened }), nowUtc));
        await db.SaveChangesAsync(ct);
        return PeriodReopenOutcome.Ok(request, reopened);
    }

    public static async Task<PeriodReopenOutcome> CancelAsync(
        AtheraDbContext db, Guid tenantId, Guid legalEntityId, Guid requestId, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var request = await LoadAsync(db, tenantId, legalEntityId, requestId, ct);
        if (request is null)
            return PeriodReopenOutcome.Fail(404, "reopen_request_not_found", "Reopen request was not found in this legal entity.");
        if (request.RequestedByUserId != actorUserId)
            return PeriodReopenOutcome.Fail(403, "reopen_request_cancel_forbidden", "Only the requester can cancel a reopen request.");
        if (request.Status != DocumentApprovalStatuses.Pending)
            return PeriodReopenOutcome.Fail(409, "reopen_request_already_decided", $"Reopen request is already {request.Status}.");
        request.Cancel(nowUtc);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            "GL_REOPEN_REQUEST_CANCELLED", "DocumentApproval", request.ApprovalId.ToString("D"),
            $"Cancelled {request.SourceDocumentType} {request.RequestSummary}", "{}", nowUtc));
        await db.SaveChangesAsync(ct);
        return PeriodReopenOutcome.Ok(request);
    }

    public static IQueryable<DocumentApproval> Query(AtheraDbContext db, Guid tenantId, Guid legalEntityId) =>
        db.DocumentApprovals.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LegalEntityId == legalEntityId && a.SourceModule == PeriodReopenKinds.SourceModule
                && (a.SourceDocumentType == PeriodReopenKinds.Period || a.SourceDocumentType == PeriodReopenKinds.FiscalYear));

    private static Task<DocumentApproval?> LoadAsync(AtheraDbContext db, Guid tenantId, Guid legalEntityId, Guid requestId, CancellationToken ct) =>
        db.DocumentApprovals
            .FromSqlInterpolated($"""
                SELECT * FROM approval.document_approvals
                WHERE tenant_id = {tenantId} AND legal_entity_id = {legalEntityId} AND approval_id = {requestId}
                  AND source_module = {PeriodReopenKinds.SourceModule}
                FOR UPDATE
                """)
            .SingleOrDefaultAsync(ct);

    private static PeriodReopenOutcome? TargetBlock(FinancialPeriod period) => period.Status switch
    {
        FinancialPeriodStatuses.Locked => PeriodReopenOutcome.Fail(409, "period_locked_reopen_blocked", $"Financial period '{period.PeriodCode}' is permanently LOCKED."),
        FinancialPeriodStatuses.Open => PeriodReopenOutcome.Fail(409, "period_not_closed", $"Financial period '{period.PeriodCode}' is OPEN."),
        _ => null
    };

    private static Task<bool> YearClosedAsync(AtheraDbContext db, FinancialPeriod period, CancellationToken ct) =>
        db.FiscalYears.AsNoTracking().AnyAsync(
            y => y.TenantId == period.TenantId && y.LegalEntityId == period.LegalEntityId && y.Year == period.FiscalYear && y.Status == FiscalYearStatuses.Closed, ct);

    private static async Task<PeriodReopenOutcome> CreateRequestAsync(
        AtheraDbContext db, FinancialPeriod target, string kind, string summary, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var pending = await Query(db, target.TenantId, target.LegalEntityId)
            .AnyAsync(a => a.SourceDocumentId == target.PeriodId && a.Status == DocumentApprovalStatuses.Pending, ct);
        if (pending)
            return PeriodReopenOutcome.Fail(409, "reopen_request_pending", $"A reopen request for {target.PeriodCode} is already waiting for approval.");

        var policy = await db.ApprovalPolicies.SingleOrDefaultAsync(
            p => p.TenantId == target.TenantId && p.LegalEntityId == target.LegalEntityId && p.PolicyCode == PeriodReopenKinds.PolicyCode, ct);
        if (policy is null)
        {
            policy = ApprovalPolicy.Create(Guid.NewGuid(), target.TenantId, target.LegalEntityId, PeriodReopenKinds.PolicyCode,
                "Period and fiscal-year reopen (four-eyes)", requiresFourEyes: true, requiresApproverMfa: false, nowUtc);
            db.ApprovalPolicies.Add(policy);
        }

        var revision = await Query(db, target.TenantId, target.LegalEntityId).CountAsync(a => a.SourceDocumentId == target.PeriodId, ct) + 1;
        var request = DocumentApproval.Create(Guid.NewGuid(), target.TenantId, target.LegalEntityId, policy.PolicyId,
            PeriodReopenKinds.SourceModule, kind, target.PeriodId, Guid.NewGuid(), revision, Truncate(summary), actorUserId, nowUtc);
        db.DocumentApprovals.Add(request);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), target.TenantId, target.LegalEntityId, actorUserId,
            "GL_REOPEN_REQUESTED", "DocumentApproval", request.ApprovalId.ToString("D"),
            $"Requested {kind} {request.RequestSummary}",
            JsonSerializer.Serialize(new { request.ApprovalId, kind, target.PeriodCode }), nowUtc));
        await db.SaveChangesAsync(ct);
        return PeriodReopenOutcome.Ok(request);
    }

    private static string Truncate(string value) => value.Length <= 300 ? value : value[..300];
}
