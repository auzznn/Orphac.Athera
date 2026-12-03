using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record CreateInventoryAdjustmentRequest(
        string AdjustmentKind, Guid ItemId, Guid WarehouseId, Guid LocationId,
        decimal QuantityDelta, decimal? UnitCostOverride, decimal ValueDelta,
        Guid? OffsetAccountId, Guid? DepartmentId, DateOnly PostingDate, string Reason);

    public sealed record CreateStockCountRequest(
        Guid ItemId, Guid WarehouseId, Guid LocationId, decimal CountedQuantity,
        decimal? UnitCostOverride, Guid OffsetAccountId, Guid? DepartmentId, DateOnly CountDate, string Reason);

    public sealed record CreateInventoryTransferRequest(
        Guid ItemId, Guid FromWarehouseId, Guid FromLocationId, Guid ToWarehouseId, Guid ToLocationId,
        decimal Quantity, DateOnly TransferDate, string Reason);

    public sealed record ReceiveInventoryTransferRequest(DateOnly ReceiptDate);

    private static void CheckS25(InventoryOperationsService.ServiceError? error)
    {
        if (error is not null) Abort(false, error.Status, error.Code, error.Message);
    }

    private static void MapInventoryOperationsEndpoints(IEndpointRouteBuilder app)
    {
        var inv = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/inventory").RequireAuthorization();
        string[] read = [PermissionCodes.InventoryRead, PermissionCodes.InventoryManage, PermissionCodes.FinanceRead];
        string[] manage = [PermissionCodes.InventoryManage, PermissionCodes.FinanceJournalPost];
        string[] approve = [PermissionCodes.InventoryManage, PermissionCodes.FinanceJournalApprove, PermissionCodes.FinanceConfigManage];

        MapStandardCostEndpoints(inv);
        MapLandedCostEndpoints(inv);

        // Adjustments
        inv.MapGet("/adjustments", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.InventoryAdjustments.AsNoTracking()
                    .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId)
                    .OrderByDescending(a => a.CreatedAtUtc).ToListAsync(innerCt)), ct))
            .WithName("ListInventoryAdjustments").Produces<InventoryAdjustment[]>();

        inv.MapPost("/adjustments", (
            Guid tenantId, Guid entityId, [FromBody] CreateInventoryAdjustmentRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adj, err) = await InventoryOperationsService.CreateAdjustmentAsync(
                    db, tenantId, entityId, body.AdjustmentKind, body.ItemId, body.WarehouseId, body.LocationId,
                    body.QuantityDelta, body.UnitCostOverride, body.ValueDelta, body.OffsetAccountId, body.DepartmentId,
                    body.PostingDate, body.Reason, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS25(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/inventory/adjustments/{adj!.AdjustmentId:D}", adj);
            }, ct)).WithName("CreateInventoryAdjustment").Produces<InventoryAdjustment>(StatusCodes.Status201Created);

        inv.MapPost("/adjustments/{adjustmentId:guid}/approve", (
            Guid tenantId, Guid entityId, Guid adjustmentId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, approve, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (adj, err) = await InventoryOperationsService.ApproveAdjustmentAsync(db, tenantId, entityId, adjustmentId, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS25(err);
                return Results.Ok(adj);
            }, ct)).RequireRecentAuth().WithName("ApproveInventoryAdjustment").Produces<InventoryAdjustment>();

        // Stock counts
        inv.MapGet("/counts", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.StockCounts.AsNoTracking()
                    .Where(c => c.TenantId == tenantId && c.LegalEntityId == entityId)
                    .OrderByDescending(c => c.CreatedAtUtc).ToListAsync(innerCt)), ct))
            .WithName("ListStockCounts").Produces<StockCount[]>();

        inv.MapPost("/counts", (
            Guid tenantId, Guid entityId, [FromBody] CreateStockCountRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (count, err) = await InventoryOperationsService.CreateStockCountAsync(
                    db, tenantId, entityId, body.ItemId, body.WarehouseId, body.LocationId, body.CountedQuantity,
                    body.UnitCostOverride, body.OffsetAccountId, body.DepartmentId, body.CountDate, body.Reason, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS25(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/inventory/counts/{count!.StockCountId:D}", count);
            }, ct)).WithName("CreateStockCount").Produces<StockCount>(StatusCodes.Status201Created);

        inv.MapPost("/counts/{stockCountId:guid}/approve", (
            Guid tenantId, Guid entityId, Guid stockCountId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, approve, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (count, err) = await InventoryOperationsService.ApproveStockCountAsync(db, tenantId, entityId, stockCountId, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS25(err);
                return Results.Ok(count);
            }, ct)).RequireRecentAuth().WithName("ApproveStockCount").Produces<StockCount>();

        // Inter-warehouse transfer orders (in-transit)
        inv.MapGet("/transfer-orders", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.InventoryTransferOrders.AsNoTracking()
                    .Where(t => t.TenantId == tenantId && t.LegalEntityId == entityId)
                    .OrderByDescending(t => t.CreatedAtUtc).ToListAsync(innerCt)), ct))
            .WithName("ListInventoryTransferOrders").Produces<InventoryTransferOrder[]>();

        inv.MapPost("/transfer-orders", (
            Guid tenantId, Guid entityId, [FromBody] CreateInventoryTransferRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (trf, err) = await InventoryOperationsService.CreateTransferOrderAsync(
                    db, tenantId, entityId, body.ItemId, body.FromWarehouseId, body.FromLocationId,
                    body.ToWarehouseId, body.ToLocationId, body.Quantity, body.TransferDate, body.Reason, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS25(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/inventory/transfer-orders/{trf!.TransferOrderId:D}", trf);
            }, ct)).WithName("CreateInventoryTransferOrder").Produces<InventoryTransferOrder>(StatusCodes.Status201Created);

        inv.MapPost("/transfer-orders/{transferOrderId:guid}/dispatch", (
            Guid tenantId, Guid entityId, Guid transferOrderId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (trf, err) = await InventoryOperationsService.DispatchTransferOrderAsync(db, tenantId, entityId, transferOrderId, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS25(err);
                return Results.Ok(trf);
            }, ct)).WithName("DispatchInventoryTransferOrder").Produces<InventoryTransferOrder>();

        inv.MapPost("/transfer-orders/{transferOrderId:guid}/receive", (
            Guid tenantId, Guid entityId, Guid transferOrderId, [FromBody] ReceiveInventoryTransferRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, approve, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (trf, err) = await InventoryOperationsService.ReceiveTransferOrderAsync(db, tenantId, entityId, transferOrderId, body.ReceiptDate, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS25(err);
                return Results.Ok(trf);
            }, ct)).RequireRecentAuth().WithName("ReceiveInventoryTransferOrder").Produces<InventoryTransferOrder>();
    }
}
