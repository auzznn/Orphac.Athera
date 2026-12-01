using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record CreateNonPoExpenseBillRequest(
        Guid SupplierPartnerId, string SupplierInvoiceNumber, DateOnly InvoiceDate, DateOnly DueDate,
        Guid ExpenseAccountId, Guid DepartmentId, Guid? BranchId, Guid? ProjectId,
        Guid EvidenceDocumentId, decimal ExpenseSubtotal, decimal HeaderRoundingAmount, string? Notes,
        string? CurrencyCode = null);

    public sealed record ApproveNonPoExpenseBillRequest(DateOnly PostingDate);
    public sealed record CreateAdvanceRequest(Guid PartnerId, DateOnly AdvanceDate, string Reference, decimal Amount);
    public sealed record ApplyAdvanceRequest(Guid TargetId, decimal Amount, DateOnly PostingDate, string Reference);
    public sealed record RefundAdvanceRequest(decimal Amount, DateOnly PostingDate, string Reference);
    public sealed record CreateSupplierRefundReceivableRequest(Guid PayableItemId, Guid CreditAccountId, Guid? DepartmentId, decimal Amount, DateOnly RequestDate, string Reason);
    public sealed record SettleRefundReceivableRequest(DateOnly PostingDate, string BankReference);
    public sealed record CreateReceivableWriteOffRequest(Guid ReceivableId, Guid ExpenseAccountId, Guid? DepartmentId, decimal Amount, DateOnly PostingDate, string Reason);
    public sealed record SetCustomerCreditLimitRequest(decimal? CreditLimitIdr);

    public sealed record NonPoExpenseBillResponse(SupplierBill Bill, PayableItem? Payable);

    private static void CheckS24(ApArCompletenessService.ServiceError? error)
    {
        if (error is not null) Abort(false, error.Status, error.Code, error.Message);
    }

    private static void MapApArCompletenessEndpoints(IEndpointRouteBuilder app)
    {
        var payables = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payables").RequireAuthorization();
        var receivables = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/receivables").RequireAuthorization();

        string[] apRead = [PermissionCodes.ApRead, PermissionCodes.ApManage, PermissionCodes.ApApprove, PermissionCodes.FinanceRead];
        string[] apCreate = [PermissionCodes.ApManage, PermissionCodes.ApApprove, PermissionCodes.FinanceJournalPost];
        string[] apApprove = [PermissionCodes.ApApprove, PermissionCodes.FinanceJournalApprove];
        string[] arRead = [PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage];
        string[] arManage = [PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage];
        string[] arApprove = [PermissionCodes.FinanceJournalApprove, PermissionCodes.FinanceConfigManage];

        // Non-PO expense bills (OD-08 + OD-03 rounding)
        payables.MapPost("/expense-bills", (
            Guid tenantId, Guid entityId, [FromBody] CreateNonPoExpenseBillRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apCreate, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (bill, err) = await ApArCompletenessService.CreateNonPoExpenseBillAsync(
                    db, tenantId, entityId, body.SupplierPartnerId, body.SupplierInvoiceNumber,
                    body.InvoiceDate, body.DueDate, body.ExpenseAccountId, body.DepartmentId, body.BranchId, body.ProjectId,
                    body.EvidenceDocumentId, body.ExpenseSubtotal, body.HeaderRoundingAmount, body.Notes, actor, scope.EvaluatedAtUtc, innerCt, body.CurrencyCode);
                CheckS24(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/payables/bills/{bill!.SupplierBillId:D}",
                    new NonPoExpenseBillResponse(bill, null));
            }, ct)).WithName("CreateNonPoExpenseBill").Produces<NonPoExpenseBillResponse>(StatusCodes.Status201Created);

        payables.MapPost("/expense-bills/{billId:guid}/approve-post", (
            Guid tenantId, Guid entityId, Guid billId, [FromBody] ApproveNonPoExpenseBillRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (bill, payable, err) = await ApArCompletenessService.ApproveAndPostNonPoExpenseBillAsync(
                    db, tenantId, entityId, billId, body.PostingDate, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(new NonPoExpenseBillResponse(bill!, payable));
            }, ct)).RequireRecentAuth().WithName("ApproveAndPostNonPoExpenseBill").Produces<NonPoExpenseBillResponse>();

        // Supplier advances (OD-08)
        payables.MapGet("/advances", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apRead, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.SupplierAdvances.AsNoTracking()
                    .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId)
                    .OrderByDescending(a => a.CreatedAtUtc).ToListAsync(innerCt)), ct))
            .WithName("ListSupplierAdvances").Produces<SupplierAdvance[]>();

        payables.MapPost("/advances", (
            Guid tenantId, Guid entityId, [FromBody] CreateAdvanceRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apCreate, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adv, err) = await ApArCompletenessService.CreateSupplierAdvanceAsync(
                    db, tenantId, entityId, body.PartnerId, body.AdvanceDate, body.Reference, body.Amount, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/payables/advances/{adv!.AdvanceId:D}", adv);
            }, ct)).WithName("CreateSupplierAdvance").Produces<SupplierAdvance>(StatusCodes.Status201Created);

        payables.MapPost("/advances/{advanceId:guid}/approve", (
            Guid tenantId, Guid entityId, Guid advanceId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adv, err) = await ApArCompletenessService.ApproveSupplierAdvanceAsync(db, tenantId, entityId, advanceId, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(adv);
            }, ct)).RequireRecentAuth().WithName("ApproveSupplierAdvance").Produces<SupplierAdvance>();

        payables.MapPost("/advances/{advanceId:guid}/apply", (
            Guid tenantId, Guid entityId, Guid advanceId, [FromBody] ApplyAdvanceRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adv, err) = await ApArCompletenessService.ApplySupplierAdvanceAsync(
                    db, tenantId, entityId, advanceId, body.TargetId, body.Amount, body.PostingDate, body.Reference, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(adv);
            }, ct)).WithName("ApplySupplierAdvance").Produces<SupplierAdvance>();

        payables.MapPost("/advances/{advanceId:guid}/refund", (
            Guid tenantId, Guid entityId, Guid advanceId, [FromBody] RefundAdvanceRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adv, err) = await ApArCompletenessService.RefundSupplierAdvanceAsync(
                    db, tenantId, entityId, advanceId, body.Amount, body.PostingDate, body.Reference, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(adv);
            }, ct)).RequireRecentAuth().WithName("RefundSupplierAdvance").Produces<SupplierAdvance>();

        // Post-payment supplier refund receivables (OD-05)
        payables.MapGet("/refund-receivables", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apRead, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.SupplierRefundReceivables.AsNoTracking()
                    .Where(r => r.TenantId == tenantId && r.LegalEntityId == entityId)
                    .OrderByDescending(r => r.CreatedAtUtc).ToListAsync(innerCt)), ct))
            .WithName("ListSupplierRefundReceivables").Produces<SupplierRefundReceivable[]>();

        payables.MapPost("/refund-receivables", (
            Guid tenantId, Guid entityId, [FromBody] CreateSupplierRefundReceivableRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apCreate, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (rec, err) = await ApArCompletenessService.CreateSupplierRefundReceivableAsync(
                    db, tenantId, entityId, body.PayableItemId, body.CreditAccountId, body.DepartmentId,
                    body.Amount, body.RequestDate, body.Reason, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/payables/refund-receivables/{rec!.RefundReceivableId:D}", rec);
            }, ct)).WithName("CreateSupplierRefundReceivable").Produces<SupplierRefundReceivable>(StatusCodes.Status201Created);

        payables.MapPost("/refund-receivables/{refundId:guid}/approve", (
            Guid tenantId, Guid entityId, Guid refundId, [FromBody] ApproveNonPoExpenseBillRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (rec, err) = await ApArCompletenessService.ApproveSupplierRefundReceivableAsync(
                    db, tenantId, entityId, refundId, body.PostingDate, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(rec);
            }, ct)).RequireRecentAuth().WithName("ApproveSupplierRefundReceivable").Produces<SupplierRefundReceivable>();

        payables.MapPost("/refund-receivables/{refundId:guid}/settle", (
            Guid tenantId, Guid entityId, Guid refundId, [FromBody] SettleRefundReceivableRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, apApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (rec, err) = await ApArCompletenessService.SettleSupplierRefundReceivableAsync(
                    db, tenantId, entityId, refundId, body.PostingDate, body.BankReference, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(rec);
            }, ct)).WithName("SettleSupplierRefundReceivable").Produces<SupplierRefundReceivable>();

        // Customer advances (OD-09)
        receivables.MapGet("/advances", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arRead, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.CustomerAdvances.AsNoTracking()
                    .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId)
                    .OrderByDescending(a => a.CreatedAtUtc).ToListAsync(innerCt)), ct))
            .WithName("ListCustomerAdvances").Produces<CustomerAdvance[]>();

        receivables.MapPost("/advances", (
            Guid tenantId, Guid entityId, [FromBody] CreateAdvanceRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arManage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adv, err) = await ApArCompletenessService.CreateCustomerAdvanceAsync(
                    db, tenantId, entityId, body.PartnerId, body.AdvanceDate, body.Reference, body.Amount, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/receivables/advances/{adv!.AdvanceId:D}", adv);
            }, ct)).WithName("CreateCustomerAdvance").Produces<CustomerAdvance>(StatusCodes.Status201Created);

        receivables.MapPost("/advances/{advanceId:guid}/approve", (
            Guid tenantId, Guid entityId, Guid advanceId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adv, err) = await ApArCompletenessService.ApproveCustomerAdvanceAsync(db, tenantId, entityId, advanceId, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(adv);
            }, ct)).RequireRecentAuth().WithName("ApproveCustomerAdvance").Produces<CustomerAdvance>();

        receivables.MapPost("/advances/{advanceId:guid}/apply", (
            Guid tenantId, Guid entityId, Guid advanceId, [FromBody] ApplyAdvanceRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arManage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adv, err) = await ApArCompletenessService.ApplyCustomerAdvanceAsync(
                    db, tenantId, entityId, advanceId, body.TargetId, body.Amount, body.PostingDate, body.Reference, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(adv);
            }, ct)).WithName("ApplyCustomerAdvance").Produces<CustomerAdvance>();

        receivables.MapPost("/advances/{advanceId:guid}/refund", (
            Guid tenantId, Guid entityId, Guid advanceId, [FromBody] RefundAdvanceRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adv, err) = await ApArCompletenessService.RefundCustomerAdvanceAsync(
                    db, tenantId, entityId, advanceId, body.Amount, body.PostingDate, body.Reference, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(adv);
            }, ct)).RequireRecentAuth().WithName("RefundCustomerAdvance").Produces<CustomerAdvance>();

        // AR write-offs (OD-09)
        receivables.MapGet("/write-offs", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arRead, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.ReceivableWriteOffs.AsNoTracking()
                    .Where(w => w.TenantId == tenantId && w.LegalEntityId == entityId)
                    .OrderByDescending(w => w.CreatedAtUtc).ToListAsync(innerCt)), ct))
            .WithName("ListReceivableWriteOffs").Produces<ReceivableWriteOff[]>();

        receivables.MapPost("/write-offs", (
            Guid tenantId, Guid entityId, [FromBody] CreateReceivableWriteOffRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arManage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (wo, err) = await ApArCompletenessService.CreateReceivableWriteOffAsync(
                    db, tenantId, entityId, body.ReceivableId, body.ExpenseAccountId, body.DepartmentId,
                    body.Amount, body.PostingDate, body.Reason, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/receivables/write-offs/{wo!.WriteOffId:D}", wo);
            }, ct)).WithName("CreateReceivableWriteOff").Produces<ReceivableWriteOff>(StatusCodes.Status201Created);

        receivables.MapPost("/write-offs/{writeOffId:guid}/approve", (
            Guid tenantId, Guid entityId, Guid writeOffId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arApprove, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (wo, err) = await ApArCompletenessService.ApproveReceivableWriteOffAsync(db, tenantId, entityId, writeOffId, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS24(err);
                return Results.Ok(wo);
            }, ct)).RequireRecentAuth().WithName("ApproveReceivableWriteOff").Produces<ReceivableWriteOff>();

        // Customer credit limit & exposure (OD-09)
        receivables.MapPut("/customers/{partnerId:guid}/credit-limit", (
            Guid tenantId, Guid entityId, Guid partnerId, [FromBody] SetCustomerCreditLimitRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arApprove, users, executor, http, async (scope, _, innerCt) =>
            {
                var partner = await db.Partners.SingleOrDefaultAsync(p => p.TenantId == tenantId && p.PartnerId == partnerId, innerCt);
                Abort(partner is not null, 404, "customer_not_found", "Customer not found.");
                var profile = await db.PartnerEntityProfiles.SingleOrDefaultAsync(
                    p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PartnerId == partnerId, innerCt);
                if (profile is null)
                {
                    profile = PartnerEntityProfile.CreateForPartner(Guid.NewGuid(), partner!, entityId, partner!.IsSupplier, partner.IsCustomer, 30, null, scope.EvaluatedAtUtc);
                    db.PartnerEntityProfiles.Add(profile);
                }

                try { profile.SetCreditLimit(body.CreditLimitIdr, scope.EvaluatedAtUtc); }
                catch (ArgumentException ex) { throw new ReportsProblemException(400, "credit_limit_invalid", ex.Message); }
                await db.SaveChangesAsync(innerCt);
                return Results.Ok(await ApArCompletenessService.ComputeCustomerCreditExposureAsync(db, tenantId, entityId, partnerId, innerCt));
            }, ct)).WithName("SetCustomerCreditLimit").Produces<ApArCompletenessService.CustomerCreditExposure>();

        receivables.MapGet("/customers/{partnerId:guid}/credit-exposure", (
            Guid tenantId, Guid entityId, Guid partnerId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, arRead, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await ApArCompletenessService.ComputeCustomerCreditExposureAsync(db, tenantId, entityId, partnerId, innerCt)), ct))
            .WithName("GetCustomerCreditExposure").Produces<ApArCompletenessService.CustomerCreditExposure>();
    }
}
