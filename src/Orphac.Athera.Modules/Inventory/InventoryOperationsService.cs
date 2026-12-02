using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Inventory;

public static class InventoryOperationsService
{
    public sealed record ServiceError(int Status, string Code, string Message);

    private static async Task<(Guid? AccountId, ServiceError? Error)> RequireMappedAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, string purpose, CancellationToken ct)
    {
        var accId = await db.AccountMappings.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LegalEntityId == entityId && m.PurposeCode == purpose)
            .Select(m => (Guid?)m.AccountId).SingleOrDefaultAsync(ct);
        return accId.HasValue ? (accId, null) : (null, new ServiceError(409, "gl_mapping_missing", $"GL mapping '{purpose}' is required."));
    }

    private static Task<string> GetFunctionalCurrencyAsync(AtheraDbContext db, Guid tenantId, Guid entityId, CancellationToken ct) =>
        db.LegalEntities.Where(entity => entity.TenantId == tenantId && entity.LegalEntityId == entityId)
            .Select(entity => entity.FunctionalCurrencyCode).SingleAsync(ct);

    public static async Task<(InventoryAdjustment? Adjustment, ServiceError? Error)> CreateAdjustmentAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, string kind, Guid itemId, Guid warehouseId, Guid locationId,
        decimal quantityDelta, decimal? unitCostOverride, decimal valueDelta, Guid? offsetAccountId, Guid? departmentId,
        DateOnly postingDate, string reason, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (!await db.Items.AsNoTracking().AnyAsync(i => i.TenantId == tenantId && i.ItemId == itemId, ct))
            return (null, new ServiceError(404, "item_not_found", "Item not found."));
        if (!await db.WarehouseLocations.AsNoTracking().AnyAsync(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.WarehouseId == warehouseId && l.LocationId == locationId, ct))
            return (null, new ServiceError(404, "location_not_found", "Warehouse location not found."));
        try
        {
            var adj = InventoryAdjustment.CreateSubmitted(Guid.NewGuid(), tenantId, entityId,
                $"ADJ-{postingDate.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}", kind, itemId, warehouseId, locationId,
                quantityDelta, unitCostOverride, valueDelta, offsetAccountId, departmentId, postingDate, reason, actorUserId, nowUtc);
            db.InventoryAdjustments.Add(adj);
            await db.SaveChangesAsync(ct);
            return (adj, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "inventory_adjustment_invalid", ex.Message)); }
    }

    public static async Task<(InventoryAdjustment? Adjustment, ServiceError? Error)> ApproveAdjustmentAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid adjustmentId, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var adj = await db.InventoryAdjustments.SingleOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AdjustmentId == adjustmentId, ct);
        if (adj is null) return (null, new ServiceError(404, "adjustment_not_found", "Inventory adjustment not found."));
        if (adj.Status == InventoryOperationStatuses.Posted) return (adj, null);
        if (actorUserId == adj.PreparedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Approver must differ from preparer."));

        var item = await db.Items.AsNoTracking().SingleAsync(i => i.TenantId == tenantId && i.ItemId == adj.ItemId, ct);
        var currency = await GetFunctionalCurrencyAsync(db, tenantId, entityId, ct);
        var locked = await InventoryValuationService.EnsureAndLockItemTargetsAsync(db, tenantId, entityId, currency, [(item.ItemId, item.BaseUomId)], nowUtc, ct, adj.PostingDate);
        var pos = locked.PositionsByItem[item.ItemId];
        var pool = locked.PoolsByItem[item.ItemId];
        var loc = await InventoryAvailabilityService.EnsureAndLockLocationBalanceAsync(
            db, tenantId, entityId, pos.StockPositionId, item.ItemId, item.BaseUomId, adj.WarehouseId, adj.LocationId, null, StockStatuses.Unrestricted, nowUtc, ct);

        Guid? movId = null;
        Guid? valId = null;
        Guid? jrnId = null;
        decimal postedVal = 0m;

        try
        {
            if (adj.AdjustmentKind == InventoryAdjustmentKinds.BonusGoods && pool.StandardCost is null)
            {
                var step = pool.ApplyBonusGoodsReceipt(adj.QuantityDelta, nowUtc);
                pos.ApplyInboundReceipt(adj.QuantityDelta, StockStatuses.Unrestricted, nowUtc);
                loc.AdjustOnHand(adj.QuantityDelta, nowUtc);

                var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(db, "inventory.movement_sequences", tenantId, entityId, adj.PostingDate.Year, ct);
                var movNo = $"MOV-{adj.PostingDate.Year}-{seq.ToString("D5", CultureInfo.InvariantCulture)}";
                movId = Guid.NewGuid();
                var movLineId = Guid.NewGuid();
                db.StockMovements.Add(StockMovement.Create(movId.Value, tenantId, entityId, movNo, StockMovementTypes.BonusGoodsReceipt,
                    adj.PostingDate, "INVENTORY", "INVENTORY_ADJUSTMENT", adj.AdjustmentId, adj.AdjustmentNumber, $"inv:adj:{adj.AdjustmentId:D}", adj.Reason, actorUserId, nowUtc));
                db.MovementLines.Add(MovementLine.CreateInternalLeg(movLineId, tenantId, entityId, movId.Value, 1, pos.StockPositionId,
                    item.ItemId, item.BaseUomId, adj.AdjustmentId, StockStatuses.Unrestricted, adj.QuantityDelta, 0m, adj.WarehouseId, adj.LocationId, null));
                valId = Guid.NewGuid();
                StageReceipt(db, pool, ValuationEntry.Record(valId.Value, tenantId, entityId, pool.ValuationPoolId, item.ItemId,
                    ValuationEntryTypes.BonusGoodsReceipt, adj.PostingDate, currency, movId.Value, movLineId, "INVENTORY_ADJUSTMENT", adj.AdjustmentId,
                    adj.AdjustmentNumber, adj.QuantityDelta, 0m, 0m, step, null, actorUserId, nowUtc));
            }
            else if (adj.AdjustmentKind == InventoryAdjustmentKinds.ValueAdjustment)
            {
                if (pool.StandardCost is not null)
                    return (null, new ServiceError(409, "standard_cost_version_required", "Use an approved standard cost version to change the carrying value."));

                var (invAcc, err) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.InventoryAsset, ct);
                if (err is not null) return (null, err);
                var step = pool.ApplyValueAdjustment(adj.ValueDelta, nowUtc);
                postedVal = adj.ValueDelta;
                var absVal = Math.Abs(postedVal);
                GlJournalLineInput[] lines = postedVal > 0m
                    ? [new(invAcc!.Value, $"Inv Value Adj {adj.AdjustmentNumber}", absVal, 0m, ItemId: item.ItemId), new(adj.OffsetAccountId!.Value, adj.Reason, 0m, absVal, ItemId: item.ItemId, DepartmentId: adj.DepartmentId)]
                    : [new(adj.OffsetAccountId!.Value, adj.Reason, absVal, 0m, ItemId: item.ItemId, DepartmentId: adj.DepartmentId), new(invAcc!.Value, $"Inv Value Adj {adj.AdjustmentNumber}", 0m, absVal, ItemId: item.ItemId)];
                var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
                    tenantId, entityId, currency, adj.PostingDate, currency, $"Inventory Value Adjustment {adj.AdjustmentNumber}",
                    "INVENTORY", "INVENTORY_ADJUSTMENT", adj.AdjustmentId.ToString("D"), $"inv:adj:{adj.AdjustmentId:D}", lines, actorUserId, nowUtc), ct);
                if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));
                jrnId = jrn.Journal.JournalId;
                valId = Guid.NewGuid();
                var entry = ValuationEntry.RecordValueAdjustment(valId.Value, tenantId, entityId, pool.ValuationPoolId, item.ItemId,
                    adj.PostingDate, currency, adj.AdjustmentId, adj.AdjustmentNumber, postedVal, step, jrnId.Value, actorUserId, nowUtc);
                pool.FifoBook?.RecordValueAdjustment(entry);
                db.ValuationEntries.Add(entry);
            }
            else if (adj.AdjustmentKind is InventoryAdjustmentKinds.QtyIncrease or InventoryAdjustmentKinds.BonusGoods)
            {
                var bonusAtStandard = adj.AdjustmentKind == InventoryAdjustmentKinds.BonusGoods;
                var (invAcc, err) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.InventoryAsset, ct);
                if (err is not null) return (null, err);
                var offsetAccount = adj.OffsetAccountId;
                if (bonusAtStandard)
                {
                    var (variance, varianceError) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.PurchasePriceVariance, ct);
                    if (varianceError is not null) return (null, varianceError);
                    offsetAccount = variance;
                }
                var unitCost = pool.StandardCost?.StandardUnitCost ?? adj.UnitCostOverride ?? pool.MovingAverageUnitCost;
                if (unitCost <= 0m) return (null, new ServiceError(400, "unit_cost_required", "Positive unit cost is required for quantity increase on an empty pool."));
                postedVal = decimal.Round(adj.QuantityDelta * unitCost, pool.StandardCost is null ? 2 : 4, MidpointRounding.AwayFromZero);
                var step = pool.ApplyReceiptValuation(adj.QuantityDelta, postedVal, nowUtc);
                pos.ApplyInboundReceipt(adj.QuantityDelta, StockStatuses.Unrestricted, nowUtc);
                loc.AdjustOnHand(adj.QuantityDelta, nowUtc);

                var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
                    tenantId, entityId, currency, adj.PostingDate, currency, $"Inventory Qty Increase {adj.AdjustmentNumber}",
                    "INVENTORY", "INVENTORY_ADJUSTMENT", adj.AdjustmentId.ToString("D"), $"inv:adj:{adj.AdjustmentId:D}",
                    [new(invAcc!.Value, $"Inv Adj+ {adj.AdjustmentNumber}", postedVal, 0m, ItemId: item.ItemId),
                     new(offsetAccount!.Value, adj.Reason, 0m, postedVal, ItemId: item.ItemId,
                         DepartmentId: bonusAtStandard ? pool.StandardCost!.VarianceDepartmentId : adj.DepartmentId,
                         IsStandardCostVariance: bonusAtStandard)],
                    actorUserId, nowUtc), ct);
                if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));
                jrnId = jrn.Journal.JournalId;

                var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(db, "inventory.movement_sequences", tenantId, entityId, adj.PostingDate.Year, ct);
                var movNo = $"MOV-{adj.PostingDate.Year}-{seq.ToString("D5", CultureInfo.InvariantCulture)}";
                movId = Guid.NewGuid();
                var movLineId = Guid.NewGuid();
                db.StockMovements.Add(StockMovement.Create(movId.Value, tenantId, entityId, movNo, StockMovementTypes.InventoryAdjustment,
                    adj.PostingDate, "INVENTORY", "INVENTORY_ADJUSTMENT", adj.AdjustmentId, adj.AdjustmentNumber, $"inv:adj:{adj.AdjustmentId:D}", adj.Reason, actorUserId, nowUtc));
                db.MovementLines.Add(MovementLine.Create(movLineId, tenantId, entityId, movId.Value, 1, pos.StockPositionId,
                    item.ItemId, item.BaseUomId, adj.AdjustmentId, StockStatuses.Unrestricted, adj.QuantityDelta, unitCost, postedVal, adj.WarehouseId, adj.LocationId, null));
                valId = Guid.NewGuid();
                StageReceipt(db, pool, ValuationEntry.Record(valId.Value, tenantId, entityId, pool.ValuationPoolId, item.ItemId,
                    ValuationEntryTypes.InventoryAdjustment, adj.PostingDate, currency, movId.Value, movLineId, "INVENTORY_ADJUSTMENT", adj.AdjustmentId,
                    adj.AdjustmentNumber, adj.QuantityDelta, postedVal, unitCost, step, jrnId.Value, actorUserId, nowUtc));
            }
            else // QTY_DECREASE
            {
                var absQty = Math.Abs(adj.QuantityDelta);
                if (loc.AvailableBaseQuantity < absQty)
                    return (null, new ServiceError(409, "od10_insufficient_available_stock", $"Location has only {loc.AvailableBaseQuantity:0.######} available units (OD-10)."));
                var (invAcc, err) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.InventoryAsset, ct);
                if (err is not null) return (null, err);
                var issue = pool.ApplyOperationalIssue(absQty, nowUtc);
                pos.ApplyOutboundIssue(absQty, nowUtc);
                loc.AdjustOnHand(-absQty, nowUtc);
                postedVal = -issue.IssuedCarryingAmount;

                var quantityOnly = pool.FifoBook is not null && issue.IssuedCarryingAmount == 0m;
                var jrn = await PostInventoryJournalAsync(db, new GlPostJournalCommand(
                    tenantId, entityId, currency, adj.PostingDate, currency, $"Inventory Qty Decrease {adj.AdjustmentNumber}",
                    "INVENTORY", "INVENTORY_ADJUSTMENT", adj.AdjustmentId.ToString("D"), $"inv:adj:{adj.AdjustmentId:D}",
                    [new(adj.OffsetAccountId!.Value, adj.Reason, issue.IssuedCarryingAmount, 0m, ItemId: item.ItemId, DepartmentId: adj.DepartmentId),
                     new(invAcc!.Value, $"Inv Adj- {adj.AdjustmentNumber}", 0m, issue.IssuedCarryingAmount, ItemId: item.ItemId)],
                    actorUserId, nowUtc), quantityOnly, ct);
                if (!jrn.Succeeded || (!quantityOnly && jrn.Journal is null)) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));
                jrnId = jrn.Journal?.JournalId;

                var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(db, "inventory.movement_sequences", tenantId, entityId, adj.PostingDate.Year, ct);
                var movNo = $"MOV-{adj.PostingDate.Year}-{seq.ToString("D5", CultureInfo.InvariantCulture)}";
                movId = Guid.NewGuid();
                var movLineId = Guid.NewGuid();
                db.StockMovements.Add(StockMovement.Create(movId.Value, tenantId, entityId, movNo, StockMovementTypes.InventoryAdjustment,
                    adj.PostingDate, "INVENTORY", "INVENTORY_ADJUSTMENT", adj.AdjustmentId, adj.AdjustmentNumber, $"inv:adj:{adj.AdjustmentId:D}", adj.Reason, actorUserId, nowUtc));
                db.MovementLines.Add(MovementLine.CreateOutboundIssue(movLineId, tenantId, entityId, movId.Value, 1, pos.StockPositionId,
                    item.ItemId, item.BaseUomId, adj.AdjustmentId, absQty, issue.AppliedUnitCost, issue.IssuedCarryingAmount, adj.WarehouseId, adj.LocationId, null, allowZeroCost: pool.FifoBook is not null));
                valId = Guid.NewGuid();
                StageIssue(db, pool, ValuationEntry.Record(valId.Value, tenantId, entityId, pool.ValuationPoolId, item.ItemId,
                    ValuationEntryTypes.InventoryAdjustment, adj.PostingDate, currency, movId.Value, movLineId, "INVENTORY_ADJUSTMENT", adj.AdjustmentId,
                    adj.AdjustmentNumber, -absQty, -issue.IssuedCarryingAmount, issue.AppliedUnitCost, issue.ValuationStep, jrnId, actorUserId, nowUtc));
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return (null, new ServiceError(409, "inventory_adjustment_blocked", ex.Message));
        }

        adj.MarkPosted(actorUserId, postedVal, movId, valId, jrnId, nowUtc);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actorUserId,
            "INVENTORY_ADJUSTMENT_POSTED", "INVENTORY_ADJUSTMENT", adj.AdjustmentId.ToString("D"),
            $"Posted {adj.AdjustmentKind} {adj.AdjustmentNumber}", "{}", nowUtc));
        await db.SaveChangesAsync(ct);
        return (adj, null);
    }

    public static async Task<(StockCount? Count, ServiceError? Error)> CreateStockCountAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid itemId, Guid warehouseId, Guid locationId,
        decimal countedQty, decimal? unitCostOverride, Guid offsetAccountId, Guid? departmentId,
        DateOnly countDate, string reason, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (!await db.Items.AsNoTracking().AnyAsync(i => i.TenantId == tenantId && i.ItemId == itemId, ct))
            return (null, new ServiceError(404, "item_not_found", "Item not found."));
        var currentOnHand = await db.StockLocationBalances.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.LegalEntityId == entityId && b.ItemId == itemId && b.WarehouseId == warehouseId && b.LocationId == locationId && b.StockStatus == StockStatuses.Unrestricted)
            .SumAsync(b => (decimal?)b.OnHandBaseQuantity, ct) ?? 0m;
        try
        {
            var count = StockCount.CreateSubmitted(Guid.NewGuid(), tenantId, entityId,
                $"CNT-{countDate.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}", itemId, warehouseId, locationId,
                currentOnHand, countedQty, unitCostOverride, offsetAccountId, departmentId, countDate, reason, actorUserId, nowUtc);
            db.StockCounts.Add(count);
            await db.SaveChangesAsync(ct);
            return (count, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "stock_count_invalid", ex.Message)); }
    }

    public static async Task<(StockCount? Count, ServiceError? Error)> ApproveStockCountAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid stockCountId, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var count = await db.StockCounts.SingleOrDefaultAsync(c => c.TenantId == tenantId && c.LegalEntityId == entityId && c.StockCountId == stockCountId, ct);
        if (count is null) return (null, new ServiceError(404, "stock_count_not_found", "Stock count not found."));
        if (count.Status == InventoryOperationStatuses.Posted) return (count, null);
        if (actorUserId == count.PreparedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Approver must differ from preparer."));

        var item = await db.Items.AsNoTracking().SingleAsync(i => i.TenantId == tenantId && i.ItemId == count.ItemId, ct);
        var currency = await GetFunctionalCurrencyAsync(db, tenantId, entityId, ct);
        var locked = await InventoryValuationService.EnsureAndLockItemTargetsAsync(db, tenantId, entityId, currency, [(item.ItemId, item.BaseUomId)], nowUtc, ct, count.CountDate);
        var pos = locked.PositionsByItem[item.ItemId];
        var pool = locked.PoolsByItem[item.ItemId];
        var loc = await InventoryAvailabilityService.EnsureAndLockLocationBalanceAsync(
            db, tenantId, entityId, pos.StockPositionId, item.ItemId, item.BaseUomId, count.WarehouseId, count.LocationId, null, StockStatuses.Unrestricted, nowUtc, ct);

        var actualSys = loc.OnHandBaseQuantity;
        var variance = decimal.Round(count.CountedQuantity - actualSys, 6, MidpointRounding.AwayFromZero);
        if (variance == 0m)
        {
            count.MarkPosted(actorUserId, actualSys, 0m, 0m, null, null, null, nowUtc);
            await db.SaveChangesAsync(ct);
            return (count, null);
        }

        var (invAcc, err) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.InventoryAsset, ct);
        if (err is not null) return (null, err);

        Guid movId = Guid.NewGuid();
        Guid movLineId = Guid.NewGuid();
        Guid valId = Guid.NewGuid();
        Guid? jrnId;
        decimal varVal;

        try
        {
            var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(db, "inventory.movement_sequences", tenantId, entityId, count.CountDate.Year, ct);
            var movNo = $"MOV-{count.CountDate.Year}-{seq.ToString("D5", CultureInfo.InvariantCulture)}";

            if (variance > 0m)
            {
                var unitCost = pool.StandardCost?.StandardUnitCost ?? count.UnitCostOverride ?? pool.MovingAverageUnitCost;
                if (unitCost <= 0m) return (null, new ServiceError(400, "unit_cost_required", "Positive unit cost required for count overage on empty pool."));
                varVal = decimal.Round(variance * unitCost, pool.StandardCost is null ? 2 : 4, MidpointRounding.AwayFromZero);
                var step = pool.ApplyReceiptValuation(variance, varVal, nowUtc);
                pos.ApplyInboundReceipt(variance, StockStatuses.Unrestricted, nowUtc);
                loc.AdjustOnHand(variance, nowUtc);

                var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
                    tenantId, entityId, currency, count.CountDate, currency, $"Stock Count Overage {count.CountNumber}",
                    "INVENTORY", "STOCK_COUNT", count.StockCountId.ToString("D"), $"inv:cnt:{count.StockCountId:D}",
                    [new(invAcc!.Value, $"Count+ {count.CountNumber}", varVal, 0m, ItemId: item.ItemId),
                     new(count.OffsetAccountId, count.Reason, 0m, varVal, ItemId: item.ItemId, DepartmentId: count.DepartmentId)],
                    actorUserId, nowUtc), ct);
                if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));
                jrnId = jrn.Journal.JournalId;

                db.StockMovements.Add(StockMovement.Create(movId, tenantId, entityId, movNo, StockMovementTypes.StockCountVariance,
                    count.CountDate, "INVENTORY", "STOCK_COUNT", count.StockCountId, count.CountNumber, $"inv:cnt:{count.StockCountId:D}", count.Reason, actorUserId, nowUtc));
                db.MovementLines.Add(MovementLine.Create(movLineId, tenantId, entityId, movId, 1, pos.StockPositionId,
                    item.ItemId, item.BaseUomId, count.StockCountId, StockStatuses.Unrestricted, variance, unitCost, varVal, count.WarehouseId, count.LocationId, null));
                StageReceipt(db, pool, ValuationEntry.Record(valId, tenantId, entityId, pool.ValuationPoolId, item.ItemId,
                    ValuationEntryTypes.StockCountVariance, count.CountDate, currency, movId, movLineId, "STOCK_COUNT", count.StockCountId,
                    count.CountNumber, variance, varVal, unitCost, step, jrnId, actorUserId, nowUtc));
            }
            else
            {
                var shortage = Math.Abs(variance);
                if (loc.AvailableBaseQuantity < shortage)
                    return (null, new ServiceError(409, "od10_insufficient_available_stock", $"Shortage ({shortage:0.######}) exceeds unreserved available stock ({loc.AvailableBaseQuantity:0.######})."));
                var issue = pool.ApplyOperationalIssue(shortage, nowUtc);
                pos.ApplyOutboundIssue(shortage, nowUtc);
                loc.AdjustOnHand(-shortage, nowUtc);
                varVal = -issue.IssuedCarryingAmount;

                var quantityOnly = pool.FifoBook is not null && issue.IssuedCarryingAmount == 0m;
                var jrn = await PostInventoryJournalAsync(db, new GlPostJournalCommand(
                    tenantId, entityId, currency, count.CountDate, currency, $"Stock Count Shortage {count.CountNumber}",
                    "INVENTORY", "STOCK_COUNT", count.StockCountId.ToString("D"), $"inv:cnt:{count.StockCountId:D}",
                    [new(count.OffsetAccountId, count.Reason, issue.IssuedCarryingAmount, 0m, ItemId: item.ItemId, DepartmentId: count.DepartmentId),
                     new(invAcc!.Value, $"Count- {count.CountNumber}", 0m, issue.IssuedCarryingAmount, ItemId: item.ItemId)],
                    actorUserId, nowUtc), quantityOnly, ct);
                if (!jrn.Succeeded || (!quantityOnly && jrn.Journal is null)) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));
                jrnId = jrn.Journal?.JournalId;

                db.StockMovements.Add(StockMovement.Create(movId, tenantId, entityId, movNo, StockMovementTypes.StockCountVariance,
                    count.CountDate, "INVENTORY", "STOCK_COUNT", count.StockCountId, count.CountNumber, $"inv:cnt:{count.StockCountId:D}", count.Reason, actorUserId, nowUtc));
                db.MovementLines.Add(MovementLine.CreateOutboundIssue(movLineId, tenantId, entityId, movId, 1, pos.StockPositionId,
                    item.ItemId, item.BaseUomId, count.StockCountId, shortage, issue.AppliedUnitCost, issue.IssuedCarryingAmount, count.WarehouseId, count.LocationId, null, allowZeroCost: pool.FifoBook is not null));
                StageIssue(db, pool, ValuationEntry.Record(valId, tenantId, entityId, pool.ValuationPoolId, item.ItemId,
                    ValuationEntryTypes.StockCountVariance, count.CountDate, currency, movId, movLineId, "STOCK_COUNT", count.StockCountId,
                    count.CountNumber, -shortage, -issue.IssuedCarryingAmount, issue.AppliedUnitCost, issue.ValuationStep, jrnId, actorUserId, nowUtc));
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return (null, new ServiceError(409, "stock_count_post_blocked", ex.Message));
        }

        count.MarkPosted(actorUserId, actualSys, variance, varVal, movId, valId, jrnId, nowUtc);
        await db.SaveChangesAsync(ct);
        return (count, null);
    }

    public static async Task<(InventoryTransferOrder? Transfer, ServiceError? Error)> CreateTransferOrderAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid itemId, Guid fromWhId, Guid fromLocId, Guid toWhId, Guid toLocId,
        decimal quantity, DateOnly transferDate, string reason, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (!await db.Items.AsNoTracking().AnyAsync(i => i.TenantId == tenantId && i.ItemId == itemId, ct))
            return (null, new ServiceError(404, "item_not_found", "Item not found."));
        if (!await db.WarehouseLocations.AsNoTracking().AnyAsync(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.WarehouseId == fromWhId && l.LocationId == fromLocId, ct)
            || !await db.WarehouseLocations.AsNoTracking().AnyAsync(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.WarehouseId == toWhId && l.LocationId == toLocId, ct))
            return (null, new ServiceError(404, "location_not_found", "Source or destination warehouse location not found."));
        try
        {
            var order = InventoryTransferOrder.CreateSubmitted(Guid.NewGuid(), tenantId, entityId,
                $"TRF-{transferDate.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}", itemId,
                fromWhId, fromLocId, toWhId, toLocId, quantity, transferDate, reason, actorUserId, nowUtc);
            db.InventoryTransferOrders.Add(order);
            await db.SaveChangesAsync(ct);
            return (order, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "transfer_order_invalid", ex.Message)); }
    }

    public static async Task<(InventoryTransferOrder? Transfer, ServiceError? Error)> DispatchTransferOrderAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid transferOrderId, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var order = (await db.InventoryTransferOrders.FromSqlInterpolated($"""
            SELECT * FROM inventory.inventory_transfer_orders
            WHERE tenant_id = {tenantId} AND legal_entity_id = {entityId} AND transfer_order_id = {transferOrderId}
            FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();
        if (order is null) return (null, new ServiceError(404, "transfer_not_found", "Transfer order not found."));
        if (order.Status != InventoryOperationStatuses.Submitted) return (order, null);

        var (invAcc, e1) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.InventoryAsset, ct);
        if (e1 is not null) return (null, e1);
        var (transitAcc, e2) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.InventoryInTransit, ct);
        if (e2 is not null) return (null, e2);

        var item = await db.Items.AsNoTracking().SingleAsync(i => i.TenantId == tenantId && i.ItemId == order.ItemId, ct);
        var currency = await GetFunctionalCurrencyAsync(db, tenantId, entityId, ct);
        var locked = await InventoryValuationService.EnsureAndLockItemTargetsAsync(db, tenantId, entityId, currency, [(item.ItemId, item.BaseUomId)], nowUtc, ct, order.TransferDate);
        var pos = locked.PositionsByItem[item.ItemId];
        var pool = locked.PoolsByItem[item.ItemId];
        var fromLoc = await InventoryAvailabilityService.EnsureAndLockLocationBalanceAsync(
            db, tenantId, entityId, pos.StockPositionId, item.ItemId, item.BaseUomId, order.FromWarehouseId, order.FromLocationId, null, StockStatuses.Unrestricted, nowUtc, ct);

        if (fromLoc.AvailableBaseQuantity < order.Quantity)
            return (null, new ServiceError(409, "od10_insufficient_available_stock", $"Source location has only {fromLoc.AvailableBaseQuantity:0.######} available units."));

        var issue = pool.ApplyOperationalIssue(order.Quantity, nowUtc);
        pos.ApplyOutboundIssue(order.Quantity, nowUtc);
        fromLoc.AdjustOnHand(-order.Quantity, nowUtc);

        var quantityOnly = pool.FifoBook is not null && issue.IssuedCarryingAmount == 0m;
        var jrn = await PostInventoryJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, currency, order.TransferDate, currency, $"Transfer Dispatch {order.TransferNumber}",
            "INVENTORY", "TRANSFER_ORDER", order.TransferOrderId.ToString("D"), $"inv:xfer-out:{order.TransferOrderId:D}",
            [new(transitAcc!.Value, $"In-Transit {order.TransferNumber}", issue.IssuedCarryingAmount, 0m, ItemId: item.ItemId),
             new(invAcc!.Value, $"Dispatch {order.TransferNumber}", 0m, issue.IssuedCarryingAmount, ItemId: item.ItemId)],
            actorUserId, nowUtc), quantityOnly, ct);
        if (!jrn.Succeeded || (!quantityOnly && jrn.Journal is null)) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(db, "inventory.movement_sequences", tenantId, entityId, order.TransferDate.Year, ct);
        var movNo = $"MOV-{order.TransferDate.Year}-{seq.ToString("D5", CultureInfo.InvariantCulture)}";
        var movId = Guid.NewGuid();
        var movLineId = Guid.NewGuid();
        db.StockMovements.Add(StockMovement.Create(movId, tenantId, entityId, movNo, StockMovementTypes.TransferDispatch,
            order.TransferDate, "INVENTORY", "TRANSFER_ORDER", order.TransferOrderId, order.TransferNumber, $"inv:xfer-out:{order.TransferOrderId:D}", order.Reason, actorUserId, nowUtc));
        db.MovementLines.Add(MovementLine.CreateOutboundIssue(movLineId, tenantId, entityId, movId, 1, pos.StockPositionId,
            item.ItemId, item.BaseUomId, order.TransferOrderId, order.Quantity, issue.AppliedUnitCost, issue.IssuedCarryingAmount, order.FromWarehouseId, order.FromLocationId, null, allowZeroCost: pool.FifoBook is not null));
        StageIssue(db, pool, ValuationEntry.Record(Guid.NewGuid(), tenantId, entityId, pool.ValuationPoolId, item.ItemId,
            ValuationEntryTypes.TransferDispatch, order.TransferDate, currency, movId, movLineId, "TRANSFER_ORDER", order.TransferOrderId,
            order.TransferNumber, -order.Quantity, -issue.IssuedCarryingAmount, issue.AppliedUnitCost, issue.ValuationStep, jrn.Journal?.JournalId, actorUserId, nowUtc));

        order.MarkDispatched(actorUserId, issue.IssuedCarryingAmount, movId, jrn.Journal?.JournalId, nowUtc);
        await db.SaveChangesAsync(ct);
        return (order, null);
    }

    public static async Task<(InventoryTransferOrder? Transfer, ServiceError? Error)> ReceiveTransferOrderAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid transferOrderId, DateOnly receiptDate, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var order = (await db.InventoryTransferOrders.FromSqlInterpolated($"""
            SELECT * FROM inventory.inventory_transfer_orders
            WHERE tenant_id = {tenantId} AND legal_entity_id = {entityId} AND transfer_order_id = {transferOrderId}
            FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();
        if (order is null) return (null, new ServiceError(404, "transfer_not_found", "Transfer order not found."));
        if (order.Status == InventoryOperationStatuses.Received) return (order, null);
        if (order.Status != InventoryOperationStatuses.Dispatched) return (null, new ServiceError(409, "transfer_not_dispatched", "Transfer order must be DISPATCHED before receipt."));
        if (actorUserId == order.DispatchedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Transfer receiver must differ from dispatcher."));

        var (invAcc, e1) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.InventoryAsset, ct);
        if (e1 is not null) return (null, e1);
        var (transitAcc, e2) = await RequireMappedAsync(db, tenantId, entityId, GlMappingPurposes.InventoryInTransit, ct);
        if (e2 is not null) return (null, e2);

        var item = await db.Items.AsNoTracking().SingleAsync(i => i.TenantId == tenantId && i.ItemId == order.ItemId, ct);
        var currency = await GetFunctionalCurrencyAsync(db, tenantId, entityId, ct);
        var locked = await InventoryValuationService.EnsureAndLockItemTargetsAsync(db, tenantId, entityId, currency, [(item.ItemId, item.BaseUomId)], nowUtc, ct, receiptDate);
        var pos = locked.PositionsByItem[item.ItemId];
        var pool = locked.PoolsByItem[item.ItemId];
        var toLoc = await InventoryAvailabilityService.EnsureAndLockLocationBalanceAsync(
            db, tenantId, entityId, pos.StockPositionId, item.ItemId, item.BaseUomId, order.ToWarehouseId, order.ToLocationId, null, StockStatuses.Unrestricted, nowUtc, ct);

        var carryingAmount = order.DispatchedCarryingAmount;
        if (pool.FifoBook is not null)
            carryingAmount += await FifoTransitBilling.AdditionalTransferValueAsync(db, tenantId, entityId, order.TransferOrderId, ct);
        if (pool.StandardCost is not null)
            carryingAmount += await db.StandardCostTransitAdjustments.Where(adjustment => adjustment.TenantId == tenantId &&
                adjustment.LegalEntityId == entityId && adjustment.TransferOrderId == order.TransferOrderId).SumAsync(adjustment => adjustment.ValueDelta, ct);

        var zeroCostReceipt = pool.FifoBook is not null && carryingAmount == 0m;
        var step = zeroCostReceipt ? pool.ApplyBonusGoodsReceipt(order.Quantity, nowUtc)
            : pool.ApplyReceiptValuation(order.Quantity, carryingAmount, nowUtc);
        pos.ApplyInboundReceipt(order.Quantity, StockStatuses.Unrestricted, nowUtc);
        toLoc.AdjustOnHand(order.Quantity, nowUtc);
        var unitCost = decimal.Round(carryingAmount / order.Quantity, 6, MidpointRounding.AwayFromZero);

        var quantityOnly = zeroCostReceipt;
        var jrn = await PostInventoryJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, currency, receiptDate, currency, $"Transfer Receipt {order.TransferNumber}",
            "INVENTORY", "TRANSFER_ORDER", order.TransferOrderId.ToString("D"), $"inv:xfer-in:{order.TransferOrderId:D}",
            [new(invAcc!.Value, $"Receive {order.TransferNumber}", carryingAmount, 0m, ItemId: item.ItemId),
             new(transitAcc!.Value, $"Clear In-Transit {order.TransferNumber}", 0m, carryingAmount, ItemId: item.ItemId)],
            actorUserId, nowUtc), quantityOnly, ct);
        if (!jrn.Succeeded || (!quantityOnly && jrn.Journal is null)) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(db, "inventory.movement_sequences", tenantId, entityId, receiptDate.Year, ct);
        var movNo = $"MOV-{receiptDate.Year}-{seq.ToString("D5", CultureInfo.InvariantCulture)}";
        var movId = Guid.NewGuid();
        var movLineId = Guid.NewGuid();
        db.StockMovements.Add(StockMovement.Create(movId, tenantId, entityId, movNo, StockMovementTypes.TransferReceipt,
            receiptDate, "INVENTORY", "TRANSFER_ORDER", order.TransferOrderId, order.TransferNumber, $"inv:xfer-in:{order.TransferOrderId:D}", order.Reason, actorUserId, nowUtc));
        db.MovementLines.Add(zeroCostReceipt
            ? MovementLine.CreateInternalLeg(movLineId, tenantId, entityId, movId, 1, pos.StockPositionId,
                item.ItemId, item.BaseUomId, order.TransferOrderId, StockStatuses.Unrestricted, order.Quantity, 0m,
                order.ToWarehouseId, order.ToLocationId, null)
            : MovementLine.Create(movLineId, tenantId, entityId, movId, 1, pos.StockPositionId,
                item.ItemId, item.BaseUomId, order.TransferOrderId, StockStatuses.Unrestricted, order.Quantity, unitCost,
                carryingAmount, order.ToWarehouseId, order.ToLocationId, null));
        var receipt = ValuationEntry.Record(Guid.NewGuid(), tenantId, entityId, pool.ValuationPoolId, item.ItemId,
            ValuationEntryTypes.TransferReceipt, receiptDate, currency, movId, movLineId, "TRANSFER_ORDER", order.TransferOrderId,
            order.TransferNumber, order.Quantity, carryingAmount, unitCost, step, jrn.Journal?.JournalId, actorUserId, nowUtc);
        if (pool.FifoBook is { } book)
            await book.RecordTransferReceiptAsync(receipt, order.DispatchMovementId!.Value, ct);
        db.ValuationEntries.Add(receipt);

        order.MarkReceived(actorUserId, movId, jrn.Journal?.JournalId, nowUtc, carryingAmount);
        await db.SaveChangesAsync(ct);
        return (order, null);
    }
    private static Task<GlPostingOutcome> PostInventoryJournalAsync(
        AtheraDbContext db, GlPostJournalCommand command, bool quantityOnly, CancellationToken ct) =>
        quantityOnly ? GlPostingKernel.ValidateQuantityOnlyStockMovementAsync(db, command, ct)
            : GlPostingKernel.PostJournalAsync(db, command, ct);

    private static void StageReceipt(AtheraDbContext db, ValuationPool pool, ValuationEntry receipt)
    {
        pool.FifoBook?.RecordReceipt(receipt, 0m);
        db.ValuationEntries.Add(receipt);
    }

    private static void StageIssue(AtheraDbContext db, ValuationPool pool, ValuationEntry issue)
    {
        pool.FifoBook?.RecordIssue(issue);
        db.ValuationEntries.Add(issue);
    }

}
