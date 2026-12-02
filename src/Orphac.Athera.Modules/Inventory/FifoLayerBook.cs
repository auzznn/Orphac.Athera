using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Inventory;

/// <summary>A FIFO projection for one valuation pool, held under the caller's transaction and pool lock.</summary>
internal sealed class FifoLayerBook(AtheraDbContext db, ValuationPool pool, IReadOnlyList<FifoCostLayer> currentLayers, DateOnly? latestPostingDate)
{
    private readonly Dictionary<Guid, FifoCostLayer> layers = currentLayers.ToDictionary(layer => layer.CostLayerId);

    internal static Task<Dictionary<Guid, FifoCostLayer>> FindReceiptLayersAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, IReadOnlyCollection<Guid> acceptanceLineIds, CancellationToken ct) =>
        (from layer in db.FifoCostLayers.AsNoTracking()
         join entry in db.ValuationEntries.AsNoTracking()
             on new { layer.TenantId, layer.LegalEntityId, EntryId = layer.ReceiptValuationEntryId }
             equals new { entry.TenantId, entry.LegalEntityId, EntryId = entry.ValuationEntryId }
         join movement in db.MovementLines.AsNoTracking()
             on new { entry.TenantId, entry.LegalEntityId, entry.MovementLineId }
             equals new { movement.TenantId, movement.LegalEntityId, MovementLineId = (Guid?)movement.MovementLineId }
         where layer.TenantId == tenantId && layer.LegalEntityId == entityId &&
               entry.EntryType == ValuationEntryTypes.ReceiptAcceptance && acceptanceLineIds.Contains(movement.SourceLineId)
         select new { movement.SourceLineId, Layer = layer })
        .ToDictionaryAsync(pair => pair.SourceLineId, pair => pair.Layer, ct);

    internal static FifoLayerUse QuoteSupplierReturn(FifoReceiptCoverage coverage, decimal quantity, bool unbilledReturn)
    {
        var available = unbilledReturn ? coverage.UnbilledQuantity : coverage.Balance.RemainingQuantity - coverage.UnbilledQuantity;
        if (quantity > available)
            throw new InvalidOperationException("fifo_return_source_exhausted: The matched receipt no longer has enough eligible units.");

        return FifoCosting.Consume([coverage.Balance], quantity).Single();
    }

    internal static async Task<FifoLayerBook> LoadAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid poolId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("FIFO layer operations require a PostgreSQL transaction.");
        }

        var found = await db.ValuationPools.FromSqlInterpolated($"""
            SELECT * FROM inventory.valuation_pools
            WHERE tenant_id = {tenantId} AND legal_entity_id = {entityId} AND valuation_pool_id = {poolId}
            FOR UPDATE
            """).ToListAsync(ct);
        var pool = found.SingleOrDefault()
            ?? throw new InvalidOperationException("fifo_pool_not_found: The valuation pool is unavailable in this entity.");
        var layers = await db.FifoCostLayers.Where(layer =>
            layer.TenantId == tenantId && layer.LegalEntityId == entityId &&
            layer.ValuationPoolId == poolId && layer.RemainingQuantity > 0m).ToListAsync(ct);

        var postingDate = await db.ValuationEntries.Where(entry =>
                entry.TenantId == tenantId && entry.LegalEntityId == entityId && entry.ValuationPoolId == poolId)
            .MaxAsync(entry => (DateOnly?)entry.PostingDate, ct);
        var onHandBillLines = db.FifoCostLayerActivities.Where(activity => activity.TenantId == tenantId &&
            activity.LegalEntityId == entityId && activity.ValuationPoolId == poolId && activity.SupplierBillLineId != null)
            .Select(activity => activity.SupplierBillLineId!.Value);
        var transitBillLines =
            from adjustment in db.FifoTransitBillAdjustments
            join activity in db.FifoCostLayerActivities
                on new { adjustment.TenantId, adjustment.LegalEntityId, Id = adjustment.DispatchActivityId }
                equals new { activity.TenantId, activity.LegalEntityId, Id = activity.ActivityId }
            where adjustment.TenantId == tenantId && adjustment.LegalEntityId == entityId && activity.ValuationPoolId == poolId
            select adjustment.SupplierBillLineId;
        var billingLineIds = onHandBillLines.Concat(transitBillLines);
        var latestBillDate = await (
            from line in db.SupplierBillLines
            join bill in db.SupplierBills on new { line.TenantId, line.LegalEntityId, line.SupplierBillId }
                equals new { bill.TenantId, bill.LegalEntityId, bill.SupplierBillId }
            join journal in db.JournalEntries on new { bill.TenantId, bill.LegalEntityId, bill.PostedJournalId }
                equals new { journal.TenantId, journal.LegalEntityId, PostedJournalId = (Guid?)journal.JournalId }
            where line.TenantId == tenantId && line.LegalEntityId == entityId && billingLineIds.Contains(line.SupplierBillLineId)
            select (DateOnly?)journal.PostingDate).MaxAsync(ct);
        var lastActivity = latestBillDate > postingDate || postingDate is null ? latestBillDate : postingDate;
        var landedDate = await (
            from fragment in db.Set<LandedCostTransitFragment>()
            join line in db.Set<LandedCostVoucherLine>()
                on new { fragment.TenantId, fragment.LegalEntityId, LineId = fragment.VoucherLineId }
                equals new { line.TenantId, line.LegalEntityId, line.LineId }
            join voucher in db.Set<LandedCostVoucher>()
                on new { line.TenantId, line.LegalEntityId, line.VoucherId }
                equals new { voucher.TenantId, voucher.LegalEntityId, voucher.VoucherId }
            join activity in db.FifoCostLayerActivities
                on new { fragment.TenantId, fragment.LegalEntityId, Id = fragment.DispatchActivityId }
                equals new { activity.TenantId, activity.LegalEntityId, Id = activity.ActivityId }
            where fragment.TenantId == tenantId && fragment.LegalEntityId == entityId && activity.ValuationPoolId == poolId
            select (DateOnly?)voucher.PostingDate).MaxAsync(ct);
        if (landedDate > lastActivity || lastActivity is null) lastActivity = landedDate;
        var book = new FifoLayerBook(db, pool, layers, lastActivity);
        book.Reconcile();
        return book;
    }

    internal void RecordReceipt(ValuationEntry receipt, decimal unbilledQuantity)
    {
        RequirePool(receipt);
        var layer = FifoCostLayer.Open(receipt, unbilledQuantity);
        layers.Add(layer.CostLayerId, layer);
        db.FifoCostLayers.Add(layer);
        Reconcile();
    }

    internal IReadOnlyList<FifoLayerUse> QuoteIssue(decimal quantity) => QuoteIssue(quantity, null, null);

    private IReadOnlyList<FifoLayerUse> QuoteIssue(decimal quantity, Guid? requiredReceiptEntryId, bool? unbilledReturn)
    {
        if (!unbilledReturn.HasValue) return FifoCosting.Consume(layers.Values.Select(layer => layer.Balance), quantity);
        var receipt = layers.Values.SingleOrDefault(layer => layer.ReceiptValuationEntryId == requiredReceiptEntryId)
            ?? throw new InvalidOperationException("fifo_return_source_exhausted: The matched receipt layer is unavailable.");
        return [QuoteSupplierReturn(new FifoReceiptCoverage(receipt.Balance, receipt.UnbilledQuantity), quantity, unbilledReturn.Value)];
    }

    internal OperationalIssueStepResult ApplyIssueToPool(decimal quantity, DateTimeOffset nowUtc, Guid? requiredReceiptEntryId = null,
        bool? unbilledReturn = null)
    {
        Reconcile();
        var uses = QuoteIssue(quantity, requiredReceiptEntryId, unbilledReturn);
        return pool.ApplyLayerIssue(uses.Sum(use => use.Quantity), uses.Sum(use => use.Value), nowUtc);
    }

    internal void RecordIssue(ValuationEntry issue, Guid? requiredReceiptEntryId = null, bool? unbilledReturn = null)
    {
        RequirePool(issue);
        var uses = QuoteIssue(-issue.QuantityDelta, requiredReceiptEntryId, unbilledReturn);
        if (uses.Sum(use => use.Value) != -issue.ValueDelta)
        {
            throw new InvalidOperationException("fifo_issue_value_mismatch: The valuation entry differs from the quoted FIFO issue.");
        }

        foreach (var use in uses)
        {
            db.FifoCostLayerActivities.Add(layers[use.LayerId].ApplyIssue(use, issue, unbilledReturn == true));
        }

        Reconcile();
    }

    internal async Task RecordTransferReceiptAsync(ValuationEntry receipt, Guid dispatchMovementId, CancellationToken ct)
    {
        RequirePool(receipt);
        var dispatch = await db.ValuationEntries.AsNoTracking().SingleOrDefaultAsync(entry =>
            entry.TenantId == pool.TenantId && entry.LegalEntityId == pool.LegalEntityId &&
            entry.ValuationPoolId == pool.ValuationPoolId && entry.StockMovementId == dispatchMovementId &&
            entry.SourceDocumentId == receipt.SourceDocumentId && entry.EntryType == ValuationEntryTypes.TransferDispatch, ct)
            ?? throw new InvalidOperationException("fifo_transfer_dispatch_missing: The original transfer valuation is missing.");
        var originalLayerIds = await db.FifoCostLayerActivities.AsNoTracking().Where(activity =>
            activity.TenantId == pool.TenantId && activity.LegalEntityId == pool.LegalEntityId &&
            activity.ValuationPoolId == pool.ValuationPoolId && activity.ValuationEntryId == dispatch.ValuationEntryId)
            .Select(activity => activity.CostLayerId).ToArrayAsync(ct);
        var fragments = (await FifoTransitBilling.FindOpenFragmentsAsync(db, pool.TenantId, pool.LegalEntityId, originalLayerIds, ct))
            .Where(fragment => fragment.TransferOrderId == receipt.SourceDocumentId).ToArray();
        if (fragments.Length == 0 || fragments.Sum(fragment => fragment.Quantity) != receipt.QuantityDelta ||
            fragments.Sum(fragment => fragment.CarryingAmount) != receipt.ValueDelta)
        {
            throw new InvalidOperationException("fifo_transfer_value_mismatch: Transfer fragments do not reconcile to the receipt.");
        }

        var missingIds = fragments.Select(fragment => fragment.CostLayerId).Where(id => !layers.ContainsKey(id)).ToArray();
        var depletedLayers = await db.FifoCostLayers.Where(layer =>
            layer.TenantId == pool.TenantId && layer.LegalEntityId == pool.LegalEntityId &&
            layer.ValuationPoolId == pool.ValuationPoolId && missingIds.Contains(layer.CostLayerId)).ToListAsync(ct);
        foreach (var layer in depletedLayers) layers.Add(layer.CostLayerId, layer);
        foreach (var fragment in fragments)
        {
            db.FifoCostLayerActivities.Add(layers[fragment.CostLayerId].RestoreTransfer(fragment, receipt));
        }

        Reconcile();
    }

    internal void RecordValueAdjustment(ValuationEntry entry)
    {
        RequirePool(entry);
        // Charges follow on-hand quantity. Reductions follow carrying value so no layer becomes negative.
        var basis = layers.Values.Where(layer => layer.RemainingQuantity > 0m)
            .OrderBy(layer => layer.ReceiptSequence).ThenBy(layer => layer.CostLayerId)
            .Select(layer => (Layer: layer, Weight: entry.ValueDelta > 0m ? layer.RemainingQuantity : layer.RemainingValue))
            .Where(weighted => weighted.Weight > 0m).ToArray();
        var weightLeft = basis.Sum(weighted => weighted.Weight);
        var valueLeft = entry.ValueDelta;
        foreach (var (layer, weight) in basis)
        {
            var amount = weight == weightLeft ? valueLeft : decimal.Round(valueLeft * (weight / weightLeft), 4, MidpointRounding.AwayFromZero);
            if (amount != 0m)
                db.FifoCostLayerActivities.Add(layer.ApplyValueAdjustment(entry, amount));
            weightLeft -= weight;
            valueLeft -= amount;
        }

        Reconcile();
    }

    internal void RecordReceiptValueAdjustment(ValuationEntry entry, Guid layerId)
    {
        RequirePool(entry);
        if (!layers.TryGetValue(layerId, out var layer))
            throw new InvalidOperationException("fifo_receipt_layer_missing: The receipt layer has no on-hand balance.");
        db.FifoCostLayerActivities.Add(layer.ApplyValueAdjustment(entry, entry.ValueDelta));
        Reconcile();
    }

    internal FifoInvoiceDifference QuoteInvoiceDifference(Guid receiptEntryId, IReadOnlyList<FifoTransitFragment> fragments,
        long receiptSequence, decimal unbilled, decimal billed, decimal difference) =>
        FifoTransitBilling.Quote(layers.Values.Where(layer => layer.ReceiptValuationEntryId == receiptEntryId)
            .Select(layer => new FifoReceiptCoverage(layer.Balance, layer.UnbilledQuantity)), fragments, receiptSequence, unbilled, billed, difference);

    internal void RecordInvoiceDifference(FifoInvoiceDifference quote, IReadOnlyList<FifoTransitFragment> fragments,
        Guid billLineId, DateOnly postingDate)
    {
        CheckPostingDate(postingDate);
        var inTransit = fragments.ToDictionary(fragment => fragment.DispatchActivityId);
        foreach (var adjustment in quote.LayerAdjustments)
        {
            if (inTransit.TryGetValue(adjustment.LayerId, out var fragment))
            {
                db.FifoTransitBillAdjustments.Add(new FifoTransitBillAdjustment(pool.TenantId, pool.LegalEntityId,
                    fragment.TransferOrderId, fragment.DispatchActivityId, billLineId, adjustment.Quantity, adjustment.Value));
            }
            else
            {
                db.FifoCostLayerActivities.Add(layers[adjustment.LayerId].ApplyBilling(adjustment, billLineId));
            }
        }

        Reconcile();
    }

    private void RequirePool(ValuationEntry entry)
    {
        CheckPostingDate(entry.PostingDate);

        if (entry.TenantId != pool.TenantId || entry.LegalEntityId != pool.LegalEntityId ||
            entry.ValuationPoolId != pool.ValuationPoolId || entry.ItemId != pool.ItemId ||
            entry.CurrencyCode != pool.CurrencyCode || entry.PoolSequenceNumber != pool.LastEntrySequence)
        {
            throw new InvalidOperationException("fifo_entry_pool_mismatch: The valuation entry is outside the locked pool or is out of sequence.");
        }

        latestPostingDate = entry.PostingDate;
    }

    internal void CheckPostingDate(DateOnly postingDate)
    {
        if (postingDate < latestPostingDate)
            throw new InvalidOperationException("fifo_posting_date_out_of_order: Post on or after the latest valuation date.");

        latestPostingDate = postingDate;
    }

    private void Reconcile()
    {
        if (pool.ValuedBaseQuantity != layers.Values.Sum(layer => layer.RemainingQuantity) ||
            pool.CarryingValueAmount != layers.Values.Sum(layer => layer.RemainingValue))
        {
            throw new InvalidOperationException("fifo_layer_pool_mismatch: FIFO layer balances do not reconcile with the valuation pool.");
        }
    }
}
