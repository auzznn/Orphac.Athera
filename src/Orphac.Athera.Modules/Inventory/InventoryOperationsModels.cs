using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Inventory;

public static class InventoryAdjustmentKinds
{
    public const string QtyIncrease = "QTY_INCREASE";
    public const string QtyDecrease = "QTY_DECREASE";
    public const string ValueAdjustment = "VALUE_ADJUSTMENT";
    public const string BonusGoods = "BONUS_GOODS";

    public static readonly IReadOnlyList<string> All = [QtyIncrease, QtyDecrease, ValueAdjustment, BonusGoods];

    public static string Normalize(string? raw)
    {
        var v = raw?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!All.Contains(v, StringComparer.Ordinal)) throw new ArgumentException($"Unsupported adjustment kind '{raw}'.", nameof(raw));
        return v;
    }
}

public static class InventoryOperationStatuses
{
    public const string Submitted = "SUBMITTED";
    public const string Posted = "POSTED";
    public const string Dispatched = "DISPATCHED";
    public const string Received = "RECEIVED";
}

/// <summary>S25: Four-eyes approved inventory adjustment (qty increase/decrease, value adjustment, or OD-04 bonus goods).</summary>
public sealed class InventoryAdjustment
{
    public Guid AdjustmentId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string AdjustmentNumber { get; private set; } = string.Empty;
    public string AdjustmentKind { get; private set; } = InventoryAdjustmentKinds.QtyIncrease;
    public Guid ItemId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid LocationId { get; private set; }
    public decimal QuantityDelta { get; private set; }
    public decimal? UnitCostOverride { get; private set; }
    public decimal ValueDelta { get; private set; }
    public Guid? OffsetAccountId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public DateOnly PostingDate { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Status { get; private set; } = InventoryOperationStatuses.Submitted;
    public Guid? PostedMovementId { get; private set; }
    public Guid? PostedValuationEntryId { get; private set; }
    public Guid? PostedJournalId { get; private set; }
    public Guid PreparedByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public long Version { get; private set; }

    private InventoryAdjustment() { }

    public static InventoryAdjustment CreateSubmitted(
        Guid id, Guid tenantId, Guid entityId, string number, string kind, Guid itemId, Guid warehouseId, Guid locationId,
        decimal quantityDelta, decimal? unitCostOverride, decimal valueDelta, Guid? offsetAccountId, Guid? departmentId,
        DateOnly postingDate, string reason, Guid actorUserId, DateTimeOffset nowUtc)
    {
        var k = InventoryAdjustmentKinds.Normalize(kind);
        var qty = decimal.Round(quantityDelta, 6, MidpointRounding.AwayFromZero);
        var val = decimal.Round(valueDelta, 4, MidpointRounding.AwayFromZero);

        switch (k)
        {
            case InventoryAdjustmentKinds.QtyIncrease:
                if (qty <= 0m) throw new ArgumentException("QTY_INCREASE requires positive quantityDelta.");
                if (offsetAccountId is null) throw new ArgumentException("QTY_INCREASE requires offsetAccountId.");
                break;
            case InventoryAdjustmentKinds.QtyDecrease:
                if (qty >= 0m) throw new ArgumentException("QTY_DECREASE requires negative quantityDelta.");
                if (offsetAccountId is null) throw new ArgumentException("QTY_DECREASE requires offsetAccountId.");
                break;
            case InventoryAdjustmentKinds.ValueAdjustment:
                if (qty != 0m || val == 0m) throw new ArgumentException("VALUE_ADJUSTMENT requires zero quantityDelta and non-zero valueDelta.");
                if (offsetAccountId is null) throw new ArgumentException("VALUE_ADJUSTMENT requires offsetAccountId.");
                break;
            case InventoryAdjustmentKinds.BonusGoods:
                if (qty <= 0m || val != 0m) throw new ArgumentException("BONUS_GOODS requires positive quantityDelta and zero valueDelta.");
                break;
        }

        return new InventoryAdjustment
        {
            AdjustmentId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            AdjustmentNumber = GuardValidation.RequireCode(number, nameof(number), 40),
            AdjustmentKind = k,
            ItemId = GuardValidation.RequireNonEmptyGuid(itemId, nameof(itemId)),
            WarehouseId = GuardValidation.RequireNonEmptyGuid(warehouseId, nameof(warehouseId)),
            LocationId = GuardValidation.RequireNonEmptyGuid(locationId, nameof(locationId)),
            QuantityDelta = qty,
            UnitCostOverride = unitCostOverride.HasValue ? decimal.Round(unitCostOverride.Value, 6, MidpointRounding.AwayFromZero) : null,
            ValueDelta = val,
            OffsetAccountId = offsetAccountId,
            DepartmentId = departmentId,
            PostingDate = postingDate,
            Reason = GuardValidation.RequireName(reason, nameof(reason), 300),
            Status = InventoryOperationStatuses.Submitted,
            PreparedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void MarkPosted(Guid approverUserId, decimal postedValueDelta, Guid? movementId, Guid? valEntryId, Guid? journalId, DateTimeOffset nowUtc)
    {
        if (Status != InventoryOperationStatuses.Submitted) throw new InvalidOperationException($"adjustment_not_submitted: Status is '{Status}'.");
        if (approverUserId == PreparedByUserId) throw new InvalidOperationException("four_eyes_violation: Approver must differ from preparer.");
        Status = InventoryOperationStatuses.Posted;
        ValueDelta = decimal.Round(postedValueDelta, 4, MidpointRounding.AwayFromZero);
        PostedMovementId = movementId;
        PostedValuationEntryId = valEntryId;
        PostedJournalId = journalId;
        ApprovedByUserId = approverUserId;
        ApprovedAtUtc = nowUtc;
        Version++;
    }
}

/// <summary>S25: Physical stock count sheet; four-eyes approval posts variance atomically against locked on-hand stock.</summary>
public sealed class StockCount
{
    public Guid StockCountId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string CountNumber { get; private set; } = string.Empty;
    public Guid ItemId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid LocationId { get; private set; }
    public decimal SystemQuantitySnapshot { get; private set; }
    public decimal CountedQuantity { get; private set; }
    public decimal VarianceQuantity { get; private set; }
    public decimal? UnitCostOverride { get; private set; }
    public decimal PostedVarianceValue { get; private set; }
    public Guid OffsetAccountId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public DateOnly CountDate { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Status { get; private set; } = InventoryOperationStatuses.Submitted;
    public Guid? PostedMovementId { get; private set; }
    public Guid? PostedValuationEntryId { get; private set; }
    public Guid? PostedJournalId { get; private set; }
    public Guid PreparedByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public long Version { get; private set; }

    private StockCount() { }

    public static StockCount CreateSubmitted(
        Guid id, Guid tenantId, Guid entityId, string number, Guid itemId, Guid warehouseId, Guid locationId,
        decimal systemQty, decimal countedQty, decimal? unitCostOverride, Guid offsetAccountId, Guid? departmentId,
        DateOnly countDate, string reason, Guid actorUserId, DateTimeOffset nowUtc)
    {
        var sys = decimal.Round(systemQty, 6, MidpointRounding.AwayFromZero);
        var cnt = decimal.Round(countedQty, 6, MidpointRounding.AwayFromZero);
        if (cnt < 0m) throw new ArgumentOutOfRangeException(nameof(countedQty), "Counted quantity cannot be negative.");
        return new StockCount
        {
            StockCountId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            CountNumber = GuardValidation.RequireCode(number, nameof(number), 40),
            ItemId = GuardValidation.RequireNonEmptyGuid(itemId, nameof(itemId)),
            WarehouseId = GuardValidation.RequireNonEmptyGuid(warehouseId, nameof(warehouseId)),
            LocationId = GuardValidation.RequireNonEmptyGuid(locationId, nameof(locationId)),
            SystemQuantitySnapshot = sys,
            CountedQuantity = cnt,
            VarianceQuantity = decimal.Round(cnt - sys, 6, MidpointRounding.AwayFromZero),
            UnitCostOverride = unitCostOverride.HasValue ? decimal.Round(unitCostOverride.Value, 6, MidpointRounding.AwayFromZero) : null,
            PostedVarianceValue = 0m,
            OffsetAccountId = GuardValidation.RequireNonEmptyGuid(offsetAccountId, nameof(offsetAccountId)),
            DepartmentId = departmentId,
            CountDate = countDate,
            Reason = GuardValidation.RequireName(reason, nameof(reason), 300),
            Status = InventoryOperationStatuses.Submitted,
            PreparedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void MarkPosted(Guid approverUserId, decimal actualSystemQty, decimal varianceQty, decimal varianceValue, Guid? movementId, Guid? valEntryId, Guid? journalId, DateTimeOffset nowUtc)
    {
        if (Status != InventoryOperationStatuses.Submitted) throw new InvalidOperationException($"count_not_submitted: Status is '{Status}'.");
        if (approverUserId == PreparedByUserId) throw new InvalidOperationException("four_eyes_violation: Approver must differ from preparer.");
        Status = InventoryOperationStatuses.Posted;
        SystemQuantitySnapshot = decimal.Round(actualSystemQty, 6, MidpointRounding.AwayFromZero);
        VarianceQuantity = decimal.Round(varianceQty, 6, MidpointRounding.AwayFromZero);
        PostedVarianceValue = decimal.Round(varianceValue, 4, MidpointRounding.AwayFromZero);
        PostedMovementId = movementId;
        PostedValuationEntryId = valEntryId;
        PostedJournalId = journalId;
        ApprovedByUserId = approverUserId;
        ApprovedAtUtc = nowUtc;
        Version++;
    }
}

/// <summary>S25: Inter-warehouse transfer order moving stock through INVENTORY_IN_TRANSIT control account.</summary>
public sealed class InventoryTransferOrder
{
    public Guid TransferOrderId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string TransferNumber { get; private set; } = string.Empty;
    public Guid ItemId { get; private set; }
    public Guid FromWarehouseId { get; private set; }
    public Guid FromLocationId { get; private set; }
    public Guid ToWarehouseId { get; private set; }
    public Guid ToLocationId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal DispatchedCarryingAmount { get; private set; }
    public DateOnly TransferDate { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Status { get; private set; } = InventoryOperationStatuses.Submitted;
    public Guid? DispatchMovementId { get; private set; }
    public Guid? DispatchJournalId { get; private set; }
    public Guid? ReceiptMovementId { get; private set; }
    public Guid? ReceiptJournalId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public Guid? DispatchedByUserId { get; private set; }
    public Guid? ReceivedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? DispatchedAtUtc { get; private set; }
    public DateTimeOffset? ReceivedAtUtc { get; private set; }
    public long Version { get; private set; }

    private InventoryTransferOrder() { }

    public static InventoryTransferOrder CreateSubmitted(
        Guid id, Guid tenantId, Guid entityId, string number, Guid itemId,
        Guid fromWhId, Guid fromLocId, Guid toWhId, Guid toLocId, decimal quantity,
        DateOnly transferDate, string reason, Guid actorUserId, DateTimeOffset nowUtc)
    {
        if (fromWhId == toWhId) throw new ArgumentException("transfer_same_warehouse: Inter-warehouse transfer requires distinct source and destination warehouses.");
        var qty = decimal.Round(quantity, 6, MidpointRounding.AwayFromZero);
        if (qty <= 0m) throw new ArgumentOutOfRangeException(nameof(quantity), "Transfer quantity must be positive.");
        return new InventoryTransferOrder
        {
            TransferOrderId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            TransferNumber = GuardValidation.RequireCode(number, nameof(number), 40),
            ItemId = GuardValidation.RequireNonEmptyGuid(itemId, nameof(itemId)),
            FromWarehouseId = GuardValidation.RequireNonEmptyGuid(fromWhId, nameof(fromWhId)),
            FromLocationId = GuardValidation.RequireNonEmptyGuid(fromLocId, nameof(fromLocId)),
            ToWarehouseId = GuardValidation.RequireNonEmptyGuid(toWhId, nameof(toWhId)),
            ToLocationId = GuardValidation.RequireNonEmptyGuid(toLocId, nameof(toLocId)),
            Quantity = qty,
            DispatchedCarryingAmount = 0m,
            TransferDate = transferDate,
            Reason = GuardValidation.RequireName(reason, nameof(reason), 300),
            Status = InventoryOperationStatuses.Submitted,
            CreatedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void MarkDispatched(Guid dispatcherUserId, decimal carryingAmount, Guid movementId, Guid? journalId, DateTimeOffset nowUtc)
    {
        if (Status != InventoryOperationStatuses.Submitted) throw new InvalidOperationException($"transfer_not_submitted: Status is '{Status}'.");
        Status = InventoryOperationStatuses.Dispatched;
        DispatchedCarryingAmount = decimal.Round(carryingAmount, 4, MidpointRounding.AwayFromZero);
        DispatchMovementId = GuardValidation.RequireNonEmptyGuid(movementId, nameof(movementId));
        DispatchJournalId = RequireTransferJournal(DispatchedCarryingAmount, journalId);
        DispatchedByUserId = GuardValidation.RequireNonEmptyGuid(dispatcherUserId, nameof(dispatcherUserId));
        DispatchedAtUtc = nowUtc;
        Version++;
    }

    public void MarkReceived(Guid receiverUserId, Guid movementId, Guid? journalId, DateTimeOffset nowUtc, decimal? receivedCarryingAmount = null)
    {
        if (Status != InventoryOperationStatuses.Dispatched) throw new InvalidOperationException($"transfer_not_dispatched: Status is '{Status}'.");
        if (receiverUserId == DispatchedByUserId) throw new InvalidOperationException("four_eyes_violation: Transfer receiver must differ from dispatcher.");
        Status = InventoryOperationStatuses.Received;
        ReceiptMovementId = GuardValidation.RequireNonEmptyGuid(movementId, nameof(movementId));
        ReceiptJournalId = RequireTransferJournal(receivedCarryingAmount ?? DispatchedCarryingAmount, journalId);
        ReceivedByUserId = GuardValidation.RequireNonEmptyGuid(receiverUserId, nameof(receiverUserId));
        ReceivedAtUtc = nowUtc;
        Version++;
    }
    private static Guid? RequireTransferJournal(decimal carryingAmount, Guid? journalId) =>
        carryingAmount == 0m && journalId is null
            ? null
            : GuardValidation.RequireNonEmptyGuid(journalId ?? Guid.Empty, nameof(journalId));

}
