using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Inventory;

internal sealed class FifoTransitBillAdjustment(
    Guid tenantId, Guid legalEntityId, Guid transferOrderId, Guid dispatchActivityId,
    Guid supplierBillLineId, decimal coveredQuantity, decimal valueDelta)
{
    public Guid AdjustmentId { get; private set; } = Guid.NewGuid();
    public Guid TenantId { get; private set; } = tenantId;
    public Guid LegalEntityId { get; private set; } = legalEntityId;
    public Guid TransferOrderId { get; private set; } = transferOrderId;
    public Guid DispatchActivityId { get; private set; } = dispatchActivityId;
    public Guid SupplierBillLineId { get; private set; } = supplierBillLineId;
    public decimal CoveredQuantity { get; private set; } = coveredQuantity;
    public decimal ValueDelta { get; private set; } = valueDelta;
}

internal readonly record struct FifoTransitFragment(
    Guid CostLayerId, Guid TransferOrderId, Guid DispatchActivityId, decimal Quantity,
    decimal CarryingAmount, decimal UnbilledQuantity)
{
    internal FifoReceiptCoverage ToCoverage(long receiptSequence) =>
        new(new FifoLayerBalance(DispatchActivityId, receiptSequence, Quantity, CarryingAmount), UnbilledQuantity);
}

internal static class FifoTransitBilling
{
    internal static async Task<IReadOnlyList<FifoTransitFragment>> FindOpenFragmentsAsync(AtheraDbContext db,
        Guid tenantId, Guid entityId, IReadOnlyCollection<Guid> layerIds, CancellationToken ct)
    {
        if (layerIds.Count == 0) return [];
        var fragments = await (
            from transfer in db.InventoryTransferOrders.AsNoTracking()
            join dispatch in db.ValuationEntries.AsNoTracking()
                on new { transfer.TenantId, transfer.LegalEntityId, transfer.DispatchMovementId }
                equals new { dispatch.TenantId, dispatch.LegalEntityId, DispatchMovementId = dispatch.StockMovementId }
            join activity in db.FifoCostLayerActivities.AsNoTracking()
                on new { dispatch.TenantId, dispatch.LegalEntityId, EntryId = (Guid?)dispatch.ValuationEntryId }
                equals new { activity.TenantId, activity.LegalEntityId, EntryId = activity.ValuationEntryId }
            where transfer.TenantId == tenantId && transfer.LegalEntityId == entityId &&
                transfer.DispatchMovementId != null && transfer.Status == InventoryOperationStatuses.Dispatched &&
                dispatch.EntryType == ValuationEntryTypes.TransferDispatch && layerIds.Contains(activity.CostLayerId)
            select new { transfer.TransferOrderId, Activity = activity }).ToListAsync(ct);
        if (fragments.Count == 0) return [];

        var fragmentIds = fragments.Select(fragment => fragment.Activity.ActivityId).ToArray();
        var changes = await db.FifoTransitBillAdjustments.AsNoTracking()
            .Where(adjustment => adjustment.TenantId == tenantId && adjustment.LegalEntityId == entityId &&
                fragmentIds.Contains(adjustment.DispatchActivityId))
            .GroupBy(adjustment => adjustment.DispatchActivityId)
            .Select(group => new { Id = group.Key, Covered = group.Sum(row => row.CoveredQuantity), Value = group.Sum(row => row.ValueDelta) })
            .ToDictionaryAsync(change => change.Id, ct);
        var landed = await db.Set<LandedCostTransitFragment>().AsNoTracking()
            .Where(fragment => fragment.TenantId == tenantId && fragment.LegalEntityId == entityId &&
                fragmentIds.Contains(fragment.DispatchActivityId))
            .GroupBy(fragment => fragment.DispatchActivityId)
            .Select(group => new { Id = group.Key, Value = group.Sum(fragment => fragment.ValueDelta) })
            .ToDictionaryAsync(change => change.Id, change => change.Value, ct);
        return fragments.Select(fragment =>
        {
            var activity = fragment.Activity;
            var change = changes.GetValueOrDefault(activity.ActivityId);
            return new FifoTransitFragment(activity.CostLayerId, fragment.TransferOrderId, activity.ActivityId,
                -activity.QuantityDelta, -activity.ValueDelta + (change?.Value ?? 0m) + landed.GetValueOrDefault(activity.ActivityId),
                -activity.UnbilledQuantityDelta - (change?.Covered ?? 0m));
        }).ToList();
    }

    internal static FifoInvoiceDifference Quote(IEnumerable<FifoReceiptCoverage> onHand, IReadOnlyList<FifoTransitFragment> fragments,
        long receiptSequence, decimal unbilled, decimal billed, decimal priceDifference)
    {
        var quote = FifoCosting.InvoiceDifference(onHand.Concat(fragments.Select(fragment => fragment.ToCoverage(receiptSequence))),
            unbilled, billed, priceDifference);
        var fragmentIds = fragments.Select(fragment => fragment.DispatchActivityId).ToHashSet();
        var transit = quote.LayerAdjustments.Where(use => fragmentIds.Contains(use.LayerId)).Sum(use => use.Value);
        return quote with { InventoryValue = quote.InventoryValue - transit, TransitValue = transit };
    }

    internal static async Task<decimal> AdditionalTransferValueAsync(AtheraDbContext db,
        Guid tenantId, Guid entityId, Guid transferOrderId, CancellationToken ct) =>
        await db.FifoTransitBillAdjustments
            .Where(adjustment => adjustment.TenantId == tenantId && adjustment.LegalEntityId == entityId &&
                adjustment.TransferOrderId == transferOrderId)
            .SumAsync(adjustment => adjustment.ValueDelta, ct) +
        await db.Set<LandedCostTransitFragment>()
            .Where(fragment => fragment.TenantId == tenantId && fragment.LegalEntityId == entityId &&
                fragment.TransferOrderId == transferOrderId)
            .SumAsync(fragment => fragment.ValueDelta, ct);
}
