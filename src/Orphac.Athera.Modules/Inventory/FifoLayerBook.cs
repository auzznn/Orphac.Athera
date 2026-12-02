using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Inventory;

/// <summary>A FIFO projection for one valuation pool, held under the caller's transaction and pool lock.</summary>
internal sealed class FifoLayerBook(AtheraDbContext db, ValuationPool pool, IReadOnlyList<FifoCostLayer> currentLayers)
{
    private readonly Dictionary<Guid, FifoCostLayer> layers = currentLayers.ToDictionary(layer => layer.CostLayerId);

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

        var book = new FifoLayerBook(db, pool, layers);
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

    internal IReadOnlyList<FifoLayerUse> QuoteIssue(decimal quantity, Guid? requiredReceiptEntryId = null) =>
        FifoCosting.Consume(layers.Values
            .Where(layer => requiredReceiptEntryId is null || layer.ReceiptValuationEntryId == requiredReceiptEntryId)
            .Select(layer => layer.Balance), quantity);

    internal OperationalIssueStepResult ApplyIssueToPool(decimal quantity, DateTimeOffset nowUtc, Guid? requiredReceiptEntryId = null)
    {
        Reconcile();
        var uses = QuoteIssue(quantity, requiredReceiptEntryId);
        return pool.ApplyLayerIssue(uses.Sum(use => use.Quantity), uses.Sum(use => use.Value), nowUtc);
    }

    internal void RecordIssue(ValuationEntry issue, Guid? requiredReceiptEntryId = null)
    {
        RequirePool(issue);
        var uses = QuoteIssue(-issue.QuantityDelta, requiredReceiptEntryId);
        if (uses.Sum(use => use.Value) != -issue.ValueDelta)
        {
            throw new InvalidOperationException("fifo_issue_value_mismatch: The valuation entry differs from the quoted FIFO issue.");
        }

        foreach (var use in uses)
        {
            db.FifoCostLayerActivities.Add(layers[use.LayerId].ApplyIssue(use, issue));
        }

        Reconcile();
    }

    internal FifoInvoiceDifference QuoteInvoiceDifference(Guid receiptEntryId, decimal unbilled, decimal billed, decimal difference) =>
        FifoCosting.InvoiceDifference(layers.Values
            .Where(layer => layer.ReceiptValuationEntryId == receiptEntryId)
            .Select(layer => new FifoReceiptCoverage(layer.Balance, layer.UnbilledQuantity)), unbilled, billed, difference);

    internal void RecordInvoiceDifference(FifoInvoiceDifference quote, Guid billLineId)
    {
        foreach (var adjustment in quote.LayerAdjustments)
        {
            db.FifoCostLayerActivities.Add(layers[adjustment.LayerId].ApplyBilling(adjustment, billLineId));
        }

        Reconcile();
    }

    private void RequirePool(ValuationEntry entry)
    {
        if (entry.TenantId != pool.TenantId || entry.LegalEntityId != pool.LegalEntityId ||
            entry.ValuationPoolId != pool.ValuationPoolId || entry.ItemId != pool.ItemId ||
            entry.CurrencyCode != pool.CurrencyCode || entry.PoolSequenceNumber != pool.LastEntrySequence)
        {
            throw new InvalidOperationException("fifo_entry_pool_mismatch: The valuation entry is outside the locked pool or is out of sequence.");
        }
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
