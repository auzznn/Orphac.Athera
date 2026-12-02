namespace Orphac.Athera.Modules.Inventory;

// The layer is a balance projection. The opening valuation entry and subsequent
// activity record the original receipt and every change to this balance.
internal sealed class FifoCostLayer
{
    public Guid CostLayerId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid ValuationPoolId { get; private set; }
    public Guid ReceiptValuationEntryId { get; private set; }
    public long ReceiptSequence { get; private set; }
    public decimal RemainingQuantity { get; private set; }
    public decimal RemainingValue { get; private set; }
    public decimal UnbilledQuantity { get; private set; }

    private FifoCostLayer()
    {
    }

    internal static FifoCostLayer Open(ValuationEntry receipt, decimal unbilledQuantity)
    {
        if (receipt.QuantityDelta <= 0m || receipt.ValueDelta < 0m ||
            unbilledQuantity < 0m || unbilledQuantity > receipt.QuantityDelta)
        {
            throw new InvalidOperationException("fifo_layer_receipt_invalid: A layer requires a valid inbound valuation entry.");
        }

        return new FifoCostLayer
        {
            CostLayerId = Guid.NewGuid(),
            TenantId = receipt.TenantId,
            LegalEntityId = receipt.LegalEntityId,
            ValuationPoolId = receipt.ValuationPoolId,
            ReceiptValuationEntryId = receipt.ValuationEntryId,
            ReceiptSequence = receipt.PoolSequenceNumber,
            RemainingQuantity = receipt.QuantityDelta,
            RemainingValue = receipt.ValueDelta,
            UnbilledQuantity = unbilledQuantity,
        };
    }

    internal FifoLayerBalance Balance => new(CostLayerId, ReceiptSequence, RemainingQuantity, RemainingValue);

    internal FifoCostLayerActivity ApplyIssue(FifoLayerUse use, ValuationEntry issue, bool unbilledReturn)
    {
        if (issue.TenantId != TenantId || issue.LegalEntityId != LegalEntityId ||
            issue.ValuationPoolId != ValuationPoolId || issue.QuantityDelta >= 0m ||
            use.Quantity <= 0m || use.Value < 0m || use.Quantity > -issue.QuantityDelta ||
            use.Value > -issue.ValueDelta)
        {
            throw new InvalidOperationException("fifo_layer_issue_invalid: The issue does not match this layer.");
        }

        // Within a layer, units already invoiced are removed first.
        var unbilledRemoved = unbilledReturn ? use.Quantity : Math.Max(0m, use.Quantity - (RemainingQuantity - UnbilledQuantity));
        return Apply(use, issue.ValuationEntryId, null, -use.Quantity, -use.Value, -unbilledRemoved);
    }

    internal FifoCostLayerActivity RestoreTransfer(FifoCostLayerActivity dispatch, ValuationEntry receipt)
    {
        if (dispatch.CostLayerId != CostLayerId || dispatch.QuantityDelta >= 0m || dispatch.ValueDelta > 0m ||
            receipt.EntryType != ValuationEntryTypes.TransferReceipt || receipt.TenantId != TenantId ||
            receipt.LegalEntityId != LegalEntityId || receipt.ValuationPoolId != ValuationPoolId)
        {
            throw new InvalidOperationException("fifo_transfer_fragment_invalid: Transfer fragment does not belong to the receiving valuation pool.");
        }

        var restored = new FifoLayerUse(CostLayerId, -dispatch.QuantityDelta, -dispatch.ValueDelta);
        return Apply(restored, receipt.ValuationEntryId, null, restored.Quantity, restored.Value, -dispatch.UnbilledQuantityDelta);
    }

    internal FifoCostLayerActivity ApplyValueAdjustment(ValuationEntry entry, decimal valueDelta)
    {
        if (entry.QuantityDelta != 0m || entry.EntryType != ValuationEntryTypes.InventoryAdjustment ||
            entry.TenantId != TenantId || entry.LegalEntityId != LegalEntityId || entry.ValuationPoolId != ValuationPoolId ||
            valueDelta == 0m || Math.Sign(valueDelta) != Math.Sign(entry.ValueDelta))
        {
            throw new InvalidOperationException("fifo_layer_value_adjustment_invalid: Value adjustment does not match this layer.");
        }

        return Apply(new FifoLayerUse(CostLayerId, 0m, valueDelta), entry.ValuationEntryId, null, 0m, valueDelta, 0m);
    }

    internal FifoCostLayerActivity ApplyBilling(FifoLayerUse adjustment, Guid supplierBillLineId)
    {
        if (supplierBillLineId == Guid.Empty || adjustment.Quantity <= 0m)
        {
            throw new InvalidOperationException("fifo_layer_billing_invalid: A bill line and positive coverage are required.");
        }

        return Apply(adjustment, null, supplierBillLineId, 0m, adjustment.Value, -adjustment.Quantity);
    }

    private FifoCostLayerActivity Apply(
        FifoLayerUse change,
        Guid? valuationEntryId,
        Guid? supplierBillLineId,
        decimal quantityDelta,
        decimal valueDelta,
        decimal unbilledQuantityDelta)
    {
        var quantity = RemainingQuantity + quantityDelta;
        var value = RemainingValue + valueDelta;
        var unbilled = UnbilledQuantity + unbilledQuantityDelta;
        if (change.LayerId != CostLayerId || quantity < 0m || value < 0m ||
            unbilled < 0m || unbilled > quantity || (quantity == 0m && value != 0m))
        {
            throw new InvalidOperationException("fifo_layer_change_invalid: The activity would breach layer balances.");
        }

        RemainingQuantity = quantity;
        RemainingValue = value;
        UnbilledQuantity = unbilled;
        return new FifoCostLayerActivity(
            TenantId, LegalEntityId, ValuationPoolId, CostLayerId,
            valuationEntryId, supplierBillLineId, quantityDelta, valueDelta, unbilledQuantityDelta);
    }
}

internal sealed class FifoCostLayerActivity(
    Guid tenantId,
    Guid legalEntityId,
    Guid valuationPoolId,
    Guid costLayerId,
    Guid? valuationEntryId,
    Guid? supplierBillLineId,
    decimal quantityDelta,
    decimal valueDelta,
    decimal unbilledQuantityDelta)
{
    public Guid ActivityId { get; private set; } = Guid.NewGuid();
    public Guid TenantId { get; private set; } = tenantId;
    public Guid LegalEntityId { get; private set; } = legalEntityId;
    public Guid ValuationPoolId { get; private set; } = valuationPoolId;
    public Guid CostLayerId { get; private set; } = costLayerId;
    public Guid? ValuationEntryId { get; private set; } = valuationEntryId;
    public Guid? SupplierBillLineId { get; private set; } = supplierBillLineId;
    public decimal QuantityDelta { get; private set; } = quantityDelta;
    public decimal ValueDelta { get; private set; } = valueDelta;
    public decimal UnbilledQuantityDelta { get; private set; } = unbilledQuantityDelta;
}
