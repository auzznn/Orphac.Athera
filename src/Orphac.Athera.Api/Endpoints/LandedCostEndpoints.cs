using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.FixedAssets;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record PrepareLandedCostRequest(Guid SourceBillId, DateOnly PostingDate, string Basis,
        string Evidence, IReadOnlyList<LandedCostReceiptInput> Receipts);
    public sealed record PrepareLandedCostCorrectionRequest(DateOnly PostingDate, string Evidence);
    public sealed record LandedCostBillChoice(Guid BillId, string BillNumber, string SupplierInvoiceNumber, DateOnly BillDate);
    public sealed record LandedCostReceiptChoice(Guid ReceiptLineId, string ReceiptNumber, string ItemCode,
        DateOnly ReceiptDate, decimal BaseQuantity, string BaseUom);
    public sealed record LandedCostChoices(IReadOnlyList<LandedCostBillChoice> Bills, IReadOnlyList<LandedCostReceiptChoice> Receipts);
    public sealed record LandedCostVoucherDto(Guid VoucherId, Guid SourceBillId, Guid? CorrectsVoucherId,
        DateOnly PostingDate, string Basis, string Evidence, string Status, decimal Amount, Guid PreparedByUserId,
        Guid? ApprovedByUserId, Guid? JournalId);
    public sealed record LandedCostLineDto(Guid LineId, Guid ReceiptLineId, string ReceiptNumber, string ItemCode,
        decimal? VerifiedWeight, decimal? OnHandAmount, decimal? InTransitAmount, decimal? ExpenseAmount, decimal? StandardVarianceAmount);
    public sealed record LandedCostDetailDto(LandedCostVoucherDto Voucher, IReadOnlyList<LandedCostLineDto> Lines,
        string SourceBillNumber, string SupplierInvoiceNumber, Guid? SourceEvidenceDocumentId);

    private static LandedCostVoucherDto ToLandedCostDto(LandedCostVoucher voucher) => new(
        voucher.VoucherId, voucher.SourceBillId, voucher.CorrectsVoucherId, voucher.PostingDate, voucher.Basis, voucher.Evidence,
        voucher.Status, voucher.Amount, voucher.PreparedByUserId, voucher.ApprovedByUserId, voucher.JournalId);

    private static async Task<LandedCostDetailDto> ToLandedCostDetailDtoAsync(AtheraDbContext db, LandedCostDetail detail, CancellationToken ct)
    {
        var voucher = detail.Voucher;
        var bill = await db.SupplierBills.AsNoTracking().Where(row => row.TenantId == voucher.TenantId &&
            row.LegalEntityId == voucher.LegalEntityId && row.SupplierBillId == voucher.SourceBillId)
            .Select(row => new { row.BillNumber, row.SupplierInvoiceNumber, row.EvidenceDocumentId }).SingleAsync(ct);
        var ids = detail.Lines.Select(line => line.ReceiptLineId).ToArray();
        var receipts = await (
            from line in db.ValuedAcceptanceLines.AsNoTracking()
            join receipt in db.ValuedAcceptances.AsNoTracking()
                on new { line.TenantId, line.LegalEntityId, line.ValuedAcceptanceId } equals new { receipt.TenantId, receipt.LegalEntityId, receipt.ValuedAcceptanceId }
            join item in db.Items.AsNoTracking() on new { line.TenantId, line.ItemId } equals new { item.TenantId, item.ItemId }
            where line.TenantId == voucher.TenantId && line.LegalEntityId == voucher.LegalEntityId && ids.Contains(line.ValuedAcceptanceLineId)
            select new { line.ValuedAcceptanceLineId, receipt.AcceptanceNumber, item.ItemCode })
            .ToDictionaryAsync(row => row.ValuedAcceptanceLineId, ct);
        var lines = detail.Lines.Select(line => new LandedCostLineDto(line.LineId, line.ReceiptLineId,
            receipts[line.ReceiptLineId].AcceptanceNumber, receipts[line.ReceiptLineId].ItemCode,
            line.VerifiedWeight, line.OnHandAmount, line.InTransitAmount, line.ExpenseAmount, line.StandardVarianceAmount)).ToArray();
        return new(ToLandedCostDto(voucher), lines, bill.BillNumber!, bill.SupplierInvoiceNumber, bill.EvidenceDocumentId);
    }

    private static void MapLandedCostEndpoints(RouteGroupBuilder inventory)
    {
        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.InventoryRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalApprove];
        string[] prepare = [PermissionCodes.FinanceConfigManage];
        string[] approve = [PermissionCodes.FinanceJournalApprove];

        inventory.MapGet("/landed-costs", (Guid tenantId, Guid entityId, [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor, [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok((await db.Set<LandedCostVoucher>().AsNoTracking().Where(voucher => voucher.TenantId == tenantId &&
                    voucher.LegalEntityId == entityId).OrderByDescending(voucher => voucher.PreparedAtUtc)
                    .ThenBy(voucher => voucher.VoucherId).Take(100).ToListAsync(innerCt)).Select(ToLandedCostDto)), ct))
            .WithName("ListLandedCostVouchers").Produces<LandedCostVoucherDto[]>();

        inventory.MapGet("/landed-costs/choices", (Guid tenantId, Guid entityId, string? billSearch, string? receiptSearch,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, prepare, users, executor, http, async (_, _, innerCt) =>
            {
                var billTerm = billSearch?.Trim().ToUpperInvariant() ?? "";
                var receiptTerm = receiptSearch?.Trim().ToUpperInvariant() ?? "";
                var bills = await db.SupplierBills.AsNoTracking().Where(bill => bill.TenantId == tenantId &&
                    bill.LegalEntityId == entityId && bill.BillType == SupplierBillTypes.NonPoExpense &&
                    bill.Status == SupplierBillStatuses.Posted && bill.ExpenseAccountId != null && bill.OpeningRunLineId == null &&
                    (billTerm == "" || bill.BillNumber!.ToUpper().Contains(billTerm) || bill.SupplierInvoiceNumber.ToUpper().Contains(billTerm)) &&
                    !db.Set<LandedCostVoucher>().Any(voucher => voucher.TenantId == tenantId &&
                        voucher.LegalEntityId == entityId && voucher.SourceBillId == bill.SupplierBillId) &&
                    !db.Set<FixedAsset>().Any(asset => asset.TenantId == tenantId && asset.LegalEntityId == entityId &&
                        asset.SourceBillId == bill.SupplierBillId && asset.Status == FixedAssetStatuses.Posted))
                    .OrderByDescending(bill => bill.InvoiceDate).ThenBy(bill => bill.SupplierBillId).Take(100)
                    .Select(bill => new LandedCostBillChoice(bill.SupplierBillId, bill.BillNumber!, bill.SupplierInvoiceNumber, bill.InvoiceDate))
                    .ToListAsync(innerCt);
                var receipts = await (
                    from line in db.ValuedAcceptanceLines.AsNoTracking()
                    join receipt in db.ValuedAcceptances.AsNoTracking()
                        on new { line.TenantId, line.LegalEntityId, line.ValuedAcceptanceId }
                        equals new { receipt.TenantId, receipt.LegalEntityId, receipt.ValuedAcceptanceId }
                    join item in db.Items.AsNoTracking() on new { line.TenantId, line.ItemId } equals new { item.TenantId, item.ItemId }
                    where line.TenantId == tenantId && line.LegalEntityId == entityId &&
                          (receiptTerm == "" || receipt.AcceptanceNumber.ToUpper().Contains(receiptTerm) || item.ItemCode.ToUpper().Contains(receiptTerm))
                    orderby receipt.AcceptanceDate descending, receipt.AcceptanceNumber descending, line.LineNumber
                    select new LandedCostReceiptChoice(line.ValuedAcceptanceLineId, receipt.AcceptanceNumber, item.ItemCode,
                        receipt.AcceptanceDate, line.AcceptedBaseQuantity, line.BaseUomCodeSnapshot)).Take(100).ToListAsync(innerCt);
                return Results.Ok(new LandedCostChoices(bills, receipts));
            }, ct)).WithName("ListLandedCostChoices").Produces<LandedCostChoices>();

        inventory.MapGet("/landed-costs/{voucherId:guid}", (Guid tenantId, Guid entityId, Guid voucherId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
            {
                var voucher = await db.Set<LandedCostVoucher>().AsNoTracking().SingleOrDefaultAsync(v => v.TenantId == tenantId &&
                    v.LegalEntityId == entityId && v.VoucherId == voucherId, innerCt);
                if (voucher is null) return Results.NotFound();
                var lines = await LandedCostService.ReadLinesAsync(db, tenantId, entityId, voucherId, innerCt);
                return Results.Ok(await ToLandedCostDetailDtoAsync(db, new LandedCostDetail(voucher, lines), innerCt));
            }, ct)).WithName("GetLandedCostVoucher").Produces<LandedCostDetailDto>().Produces(StatusCodes.Status404NotFound);

        inventory.MapPost("/landed-costs", (Guid tenantId, Guid entityId, [FromBody] PrepareLandedCostRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, prepare, users, executor, http, async (scope, actor, innerCt) =>
            {
                var detail = await ExecuteLandedCostAsync(() => LandedCostService.PrepareAsync(db, tenantId, entityId,
                    body.SourceBillId, body.PostingDate, body.Basis, body.Evidence, body.Receipts, actor, scope.EvaluatedAtUtc, innerCt));
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/inventory/landed-costs/{detail.Voucher.VoucherId:D}",
                    await ToLandedCostDetailDtoAsync(db, detail, innerCt));
            }, ct)).WithName("PrepareLandedCost").Produces<LandedCostDetailDto>(StatusCodes.Status201Created);

        inventory.MapPost("/landed-costs/{voucherId:guid}/correction", (Guid tenantId, Guid entityId, Guid voucherId,
            [FromBody] PrepareLandedCostCorrectionRequest body, [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor, [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, prepare, users, executor, http, async (scope, actor, innerCt) =>
            {
                var detail = await ExecuteLandedCostAsync(() => LandedCostService.PrepareCorrectionAsync(db, tenantId, entityId,
                    voucherId, body.PostingDate, body.Evidence, actor, scope.EvaluatedAtUtc, innerCt));
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/inventory/landed-costs/{detail.Voucher.VoucherId:D}",
                    await ToLandedCostDetailDtoAsync(db, detail, innerCt));
            }, ct)).WithName("PrepareLandedCostCorrection").Produces<LandedCostDetailDto>(StatusCodes.Status201Created);

        inventory.MapPost("/landed-costs/{voucherId:guid}/approve", (Guid tenantId, Guid entityId, Guid voucherId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, approve, users, executor, http, async (scope, actor, innerCt) =>
            {
                var detail = await ExecuteLandedCostAsync(() => LandedCostService.ApproveAsync(db, tenantId, entityId,
                    voucherId, actor, scope.EvaluatedAtUtc, innerCt));
                return Results.Ok(await ToLandedCostDetailDtoAsync(db, detail, innerCt));
            }, ct))
            .RequireRecentAuth().WithName("ApproveLandedCost").Produces<LandedCostDetailDto>();
    }

    private static async Task<LandedCostDetail> ExecuteLandedCostAsync(Func<Task<LandedCostDetail>> action)
    {
        try
        {
            return await action();
        }
        catch (ArgumentException ex)
        {
            Abort(false, 400, "invalid_landed_cost", ex.Message);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            var separator = ex.Message.IndexOf(':', StringComparison.Ordinal);
            var code = separator < 0 ? "landed_cost_blocked" : ex.Message[..separator];
            var detail = separator < 0 ? ex.Message : ex.Message[(separator + 1)..].Trim();
            Abort(false, code switch { "landed_cost_not_found" => 404, "four_eyes_violation" => 403, _ => 409 }, code, detail);
            throw;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_landed_cost_source" or "ux_landed_cost_correction" })
        {
            Abort(false, 409, "landed_cost_duplicate", "An allocation with this source or correction already exists.");
            throw;
        }
    }
}
