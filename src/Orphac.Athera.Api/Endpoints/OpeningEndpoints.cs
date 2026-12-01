using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Catalog;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record OpeningCreateRequest(string Area, string? Notes);
    public sealed record OpeningNoteRequest(string Note);
    public sealed record OpeningRunDetail(OpeningRun Run, IReadOnlyList<OpeningRunLine> Lines);
    public sealed record OpeningTaxCode(Guid TaxCodeId, string Code, bool Attested);
    public sealed record OpeningChoice(Guid Id, string Label);
    public sealed record OpeningChoices(IReadOnlyList<OpeningChoice> Partners, IReadOnlyList<OpeningChoice> Items,
        IReadOnlyList<OpeningChoice> Warehouses, IReadOnlyList<OpeningChoice> Receipts);
    public sealed record OpeningStatus(string OperationalStatus, OpeningBalanceService.GoLiveEvaluation Gate, IReadOnlyList<OpeningTaxCode> TaxCodes);
    public sealed record OpeningScope(Guid TenantId, Guid EntityId, [FromServices] UserManager<ApplicationUser> Users,
        [FromServices] TenantScopeExecutor Executor, [FromServices] AtheraDbContext Db, HttpContext Http, CancellationToken Ct)
    {
        internal Task<IResult> Execute(string[] permissions, Func<Guid, DateTimeOffset, Task<IResult>> action, bool write = false) =>
            ExecuteAsync(TenantId, EntityId, permissions, Users, Executor, Http, async (scope, actor, ct) =>
            {
                if (write)
                {
                    // Serialize go-live and all cutover changes for this entity before reading run state.
                    var entity = await Db.LegalEntities.FromSqlInterpolated(
                        $"SELECT * FROM platform.legal_entities WHERE tenant_id = {TenantId} AND legal_entity_id = {EntityId} FOR UPDATE").SingleAsync(ct);
                    Abort(entity.OperationalStatus == EntityOperationalStatuses.Cutover, 409, "entity_already_live", "Entity has gone live.");
                }
                return await action(actor, scope.EvaluatedAtUtc);
            }, Ct);

        internal async Task<OpeningRun> Run(Guid id)
        {
            var run = await Db.OpeningRuns.SingleOrDefaultAsync(r => r.TenantId == TenantId && r.LegalEntityId == EntityId && r.RunId == id, Ct);
            Abort(run is not null, 404, "opening_run_missing", "Opening run not found.");
            return run!;
        }
    }

    private static void CheckOpening(OpeningBalanceService.ServiceError? error)
    {
        if (error is not null) Abort(false, error.Status, error.Code, error.Message);
    }

    private static void MapOpeningEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/opening").RequireAuthorization();
        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.FinanceOpeningPrepare, PermissionCodes.FinanceOpeningApprove, PermissionCodes.FinanceTaxManage];
        string[] prepare = [PermissionCodes.FinanceOpeningPrepare];
        string[] approve = [PermissionCodes.FinanceOpeningApprove];

        group.MapGet("/status", ([AsParameters] OpeningScope s) => s.Execute(read, async (_, now) =>
        {
            var status = await s.Db.LegalEntities.Where(e => e.TenantId == s.TenantId && e.LegalEntityId == s.EntityId)
                .Select(e => e.OperationalStatus).SingleAsync(s.Ct);
            var codes = await s.Db.TaxCodes.Where(t => t.TenantId == s.TenantId && t.LegalEntityId == s.EntityId && t.Status == MasterStatuses.Active)
                .OrderBy(t => t.Code).Select(t => new OpeningTaxCode(t.TaxCodeId, t.Code, t.ReviewStatus == "REVIEWED_INTERNAL" &&
                    s.Db.TaxCodeAttestations.Any(a => a.TenantId == s.TenantId && a.LegalEntityId == s.EntityId && a.TaxCodeId == t.TaxCodeId))).ToListAsync(s.Ct);
            var gate = await OpeningBalanceService.EvaluateGoLiveAsync(s.Db, s.TenantId, s.EntityId, DateOnly.FromDateTime(now.UtcDateTime), s.Ct);
            return Results.Ok(new OpeningStatus(status, gate, codes));
        })).WithName("GetOpeningStatus").Produces<OpeningStatus>();

        group.MapGet("/choices/{area}", ([AsParameters] OpeningScope s, string area) => s.Execute(read, async (_, _) =>
        {
            Abort(OpeningRunAreas.IsValid(area), 400, "opening_area_invalid", "Unknown opening area.");
            List<OpeningChoice> partners = [], items = [], warehouses = [], receipts = [];
            if (area is OpeningRunAreas.Ar or OpeningRunAreas.Ap or OpeningRunAreas.Grni)
            {
                var rows = await (from p in s.Db.Partners where p.TenantId == s.TenantId && p.Status == MasterStatuses.Active
                    join profile in s.Db.PartnerEntityProfiles.Where(e => e.TenantId == s.TenantId && e.LegalEntityId == s.EntityId)
                        on p.PartnerId equals profile.PartnerId into profiles
                    from profile in profiles.DefaultIfEmpty() orderby p.PartnerCode select new { p, profile }).AsNoTracking().ToListAsync(s.Ct);
                partners = rows.Where(r => area == OpeningRunAreas.Ar ? PartnerEligibilityEvaluator.Evaluate(r.p, r.profile).CustomerEligible :
                    PartnerEligibilityEvaluator.Evaluate(r.p, r.profile).SupplierEligible)
                    .Select(r => new OpeningChoice(r.p.PartnerId, $"{r.p.PartnerCode} · {r.p.LegalName}")).ToList();
            }
            if (area is OpeningRunAreas.Inventory or OpeningRunAreas.Grni)
            {
                var rows = await (from i in s.Db.Items where i.TenantId == s.TenantId && i.ItemKind == ItemKinds.StockedGood && i.Status == MasterStatuses.Active
                    join policy in s.Db.ItemEntityPolicies.Where(e => e.TenantId == s.TenantId && e.LegalEntityId == s.EntityId)
                        on i.ItemId equals policy.ItemId into policies
                    from policy in policies.DefaultIfEmpty() orderby i.ItemCode select new { i, policy }).AsNoTracking().ToListAsync(s.Ct);
                items = rows.Where(r => ItemEligibilityEvaluator.Evaluate(r.i, r.policy) != (false, false))
                    .Select(r => new OpeningChoice(r.i.ItemId, $"{r.i.ItemCode} · {r.i.Name}")).ToList();
                warehouses = await s.Db.Warehouses.Where(w => w.TenantId == s.TenantId && w.LegalEntityId == s.EntityId && w.Status == MasterStatuses.Active)
                    .OrderBy(w => w.WarehouseCode).Select(w => new OpeningChoice(w.WarehouseId, w.WarehouseCode)).ToListAsync(s.Ct);
            }
            if (area == OpeningRunAreas.Grni)
                receipts = await (from l in s.Db.GoodsReceiptLines join r in s.Db.GoodsReceipts on l.GoodsReceiptId equals r.GoodsReceiptId
                    where l.TenantId == s.TenantId && l.LegalEntityId == s.EntityId && r.TenantId == s.TenantId && r.LegalEntityId == s.EntityId &&
                        l.DockReleasedBaseQuantity > l.ValuedAcceptedBaseQuantity
                    orderby r.ReceiptNumber, l.LineNumber select new OpeningChoice(l.GoodsReceiptLineId,
                        r.SupplierDeliveryNoteNumber + " · " + r.ReceiptNumber + " · " + l.ItemCodeSnapshot + " #" + l.LineNumber)).ToListAsync(s.Ct);
            return Results.Ok(new OpeningChoices(partners, items, warehouses, receipts));
        })).WithName("GetOpeningChoices").Produces<OpeningChoices>();

        group.MapGet("/runs", ([AsParameters] OpeningScope s) => s.Execute(read, async (_, _) =>
            Results.Ok(await s.Db.OpeningRuns.AsNoTracking().Where(r => r.TenantId == s.TenantId && r.LegalEntityId == s.EntityId)
                .OrderByDescending(r => r.CreatedAtUtc).ToListAsync(s.Ct)))).WithName("ListOpeningRuns").Produces<OpeningRun[]>();

        group.MapGet("/runs/{runId:guid}", ([AsParameters] OpeningScope s, Guid runId) => s.Execute(read, async (_, _) =>
            Results.Ok(new OpeningRunDetail(await s.Run(runId), await s.Db.OpeningRunLines.AsNoTracking()
                .Where(l => l.TenantId == s.TenantId && l.LegalEntityId == s.EntityId && l.RunId == runId)
                .OrderBy(l => l.LineNumber).ToListAsync(s.Ct))))).WithName("GetOpeningRun").Produces<OpeningRunDetail>();

        group.MapPost("/runs", ([AsParameters] OpeningScope s, OpeningCreateRequest body) => s.Execute(prepare, async (actor, now) =>
        {
            Abort(body.Notes?.Length is null or <= 500, 400, "opening_note_invalid", "Limit notes to 500 characters.");
            var result = await OpeningBalanceService.CreateRunAsync(s.Db, s.TenantId, s.EntityId, body.Area, body.Notes, actor, now, s.Ct);
            CheckOpening(result.Error);
            return Results.Ok(result.Run);
        }, true)).WithName("CreateOpeningRun").Produces<OpeningRun>();

        group.MapPut("/runs/{runId:guid}/lines", ([AsParameters] OpeningScope s, Guid runId, [FromBody] OpeningRunLineInput[] lines) => s.Execute(prepare, async (actor, now) =>
        {
            var run = await s.Run(runId);
            Abort(run.CreatedByUserId == actor, 403, "opening_preparer_required", "Only the preparer can edit these lines.");
            CheckOpening(await OpeningBalanceService.ReplaceLinesAsync(s.Db, run, lines, s.TenantId, s.EntityId, now, s.Ct));
            return Results.NoContent();
        }, true)).WithName("ReplaceOpeningLines").Produces(204);

        group.MapPost("/runs/{runId:guid}/submit", ([AsParameters] OpeningScope s, Guid runId) => s.Execute(prepare, async (actor, now) =>
        {
            var run = await s.Run(runId);
            Abort(run.CreatedByUserId == actor, 403, "opening_preparer_required", "Only the preparer can submit this run.");
            CheckOpening(await OpeningBalanceService.SubmitAsync(s.Db, run, actor, now, s.Ct));
            return Results.NoContent();
        }, true)).WithName("SubmitOpeningRun").Produces(204);

        group.MapPost("/runs/{runId:guid}/approve", ([AsParameters] OpeningScope s, Guid runId) => s.Execute(approve, async (actor, now) =>
        {
            var run = await s.Run(runId);
            if (run.Status != OpeningRunStatuses.Posted) CheckOpening(await OpeningBalanceService.ApproveAsync(s.Db, run, actor, now, s.Ct));
            return Results.NoContent();
        }, true)).RequireRecentAuth().WithName("ApproveOpeningRun").Produces(204);

        group.MapPost("/runs/{runId:guid}/reject", ([AsParameters] OpeningScope s, Guid runId, OpeningNoteRequest body) => s.Execute(approve, async (actor, now) =>
        {
            var run = await s.Run(runId);
            Abort(run.Status == OpeningRunStatuses.Submitted, 409, "opening_run_not_submitted", "Only a submitted run can be rejected.");
            Abort(run.CreatedByUserId != actor && run.SubmittedByUserId != actor, 403, "opening_self_decision_blocked", "Independent reviewer required.");
            ValidateOpeningNote(body.Note);
            run.Reject(actor, body.Note, now);
            await s.Db.SaveChangesAsync(s.Ct);
            return Results.NoContent();
        }, true)).RequireRecentAuth().WithName("RejectOpeningRun").Produces(204);

        group.MapPost("/runs/{runId:guid}/redraft", ([AsParameters] OpeningScope s, Guid runId) => s.Execute(prepare, async (actor, now) =>
        {
            var run = await s.Run(runId);
            Abort(run.CreatedByUserId == actor, 403, "opening_preparer_required", "Only the preparer can revise this run.");
            Abort(run.Status == OpeningRunStatuses.Rejected, 409, "opening_run_not_rejected", "Only a rejected run can return to draft.");
            run.BackToDraft(now);
            await s.Db.SaveChangesAsync(s.Ct);
            return Results.NoContent();
        }, true)).WithName("RedraftOpeningRun").Produces(204);

        group.MapPost("/tax-codes/{taxCodeId:guid}/attest", ([AsParameters] OpeningScope s, Guid taxCodeId, OpeningNoteRequest body) =>
            s.Execute([PermissionCodes.FinanceTaxManage], async (actor, now) =>
            {
                ValidateOpeningNote(body.Note);
                CheckOpening(await OpeningBalanceService.AttestTaxCodeAsync(s.Db, s.TenantId, s.EntityId, taxCodeId, body.Note, actor, now, s.Ct));
                return Results.NoContent();
            }, true)).RequireRecentAuth().WithName("AttestOpeningTaxCode").Produces(204);

        group.MapPost("/match-policy/review", ([AsParameters] OpeningScope s, OpeningNoteRequest body) =>
            s.Execute([PermissionCodes.ApApprove], async (actor, now) =>
            {
                ValidateOpeningNote(body.Note);
                var policy = await SupplierBillCoordinator.EnsureDefaultMatchPolicyAsync(s.Db, s.TenantId, s.EntityId, now, s.Ct);
                if (policy.ReviewStatus == InvoiceMatchPolicyReviewStatuses.ReviewedInternal) return Results.NoContent();
                try { policy.ReviewExactMatch(now); }
                catch (InvalidOperationException ex) { throw new ReportsProblemException(409, "opening_match_review_blocked", ex.Message); }
                s.Db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), s.TenantId, s.EntityId, actor, "OPENING_MATCH_POLICY_REVIEWED",
                    "INVOICE_MATCH_POLICY", policy.PolicyId.ToString("D"), body.Note.Trim(), "{}", now));
                await s.Db.SaveChangesAsync(s.Ct);
                return Results.NoContent();
            }, true)).RequireRecentAuth().WithName("ReviewOpeningMatchPolicy").Produces(204);

        group.MapPost("/go-live", ([AsParameters] OpeningScope s) => s.Execute(approve, async (actor, now) =>
        {
            CheckOpening(await OpeningBalanceService.GoLiveAsync(s.Db, s.TenantId, s.EntityId, actor, DateOnly.FromDateTime(now.UtcDateTime), now, s.Ct));
            return Results.NoContent();
        }, true)).RequireRecentAuth().WithName("GoLive").Produces(204);
    }

    private static void ValidateOpeningNote(string? note) =>
        Abort(!string.IsNullOrWhiteSpace(note) && note.Trim().Length <= 500, 400, "opening_note_required", "Enter an evidence or decision note (1–500 characters).");
}
