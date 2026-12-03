using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Recognition;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.FixedAssets;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Procurement;

namespace Orphac.Athera.Modules.Inventory;

public sealed record LandedCostReceiptInput(Guid ReceiptLineId, decimal? VerifiedWeight);
public sealed record LandedCostDetail(LandedCostVoucher Voucher, IReadOnlyList<LandedCostVoucherLine> Lines);

public static class LandedCostService
{
    public const string SourceDocumentType = "LANDED_COST_VOUCHER";

    private sealed record SourceCharge(SupplierBill Bill, decimal Amount, DateOnly PostingDate);
    private sealed record EligibleReceipt(ValuedAcceptanceLine Line, DateOnly PostingDate);
    private sealed record PostingLine(LandedCostVoucherLine Target, ValuationPool Pool, FifoCostLayer? Layer,
        IReadOnlyList<FifoTransitFragment> Transit, LandedCostReceipt Basis);

    public static async Task<LandedCostDetail> PrepareAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid sourceBillId, DateOnly postingDate, string basis, string evidence, IReadOnlyList<LandedCostReceiptInput> selections,
        Guid actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(selections);
        var ids = selections.Select(selection => selection.ReceiptLineId).Distinct().ToArray();
        if (ids.Length == 0 || ids.Length != selections.Count || ids.Length > 100)
            throw new ArgumentException("Select between one and 100 distinct valued receipt lines.", nameof(selections));
        var charge = await LoadChargeAsync(db, tenantId, entityId, sourceBillId, ct);
        if (postingDate < charge.PostingDate)
            throw new InvalidOperationException("landed_cost_before_source: Post on or after the source charge date.");
        if (await db.Set<LandedCostVoucher>().AnyAsync(voucher => voucher.TenantId == tenantId &&
            voucher.LegalEntityId == entityId && voucher.SourceBillId == sourceBillId, ct))
            throw new InvalidOperationException("landed_cost_source_already_used: The bill already has an allocation voucher.");

        var receipts = await LoadReceiptsAsync(db, tenantId, entityId, ids, ct);
        if (receipts.Count != ids.Length || receipts.Values.Any(receipt => receipt.PostingDate > postingDate))
            throw new InvalidOperationException("landed_cost_receipt_not_eligible: Select valued receipts within this entity and posting date.");
        var voucher = LandedCostVoucher.Prepare(tenantId, entityId, sourceBillId, postingDate, basis, evidence, charge.Amount, actor, nowUtc);
        if (voucher.Basis == "QUANTITY" && receipts.Values.Select(receipt => receipt.Line.BaseUomId).Distinct().Skip(1).Any())
            throw new ArgumentException("Quantity allocation requires receipt lines with the same base unit. Use value or verified weight for mixed units.", nameof(basis));
        if (voucher.Basis == "WEIGHT" && selections.Any(selection => selection.VerifiedWeight is null or <= 0m))
            throw new ArgumentException("Every receipt requires a verified positive weight.", nameof(selections));
        if (selections.Any(selection => selection.VerifiedWeight is { } weight &&
            (weight <= 0m || decimal.Round(weight, 6) != weight || weight >= 1_000_000_000_000m)))
            throw new ArgumentException("Verified weight must fit the supported precision.", nameof(selections));

        var lines = selections.Select(selection => new LandedCostVoucherLine(
            tenantId, entityId, voucher.VoucherId, selection.ReceiptLineId, selection.VerifiedWeight)).ToList();
        db.Set<LandedCostVoucher>().Add(voucher);
        db.Set<LandedCostVoucherLine>().AddRange(lines);
        await SaveAuditAsync(db, voucher, actor, nowUtc, "LANDED_COST_PREPARED", ct);
        return new LandedCostDetail(voucher, lines);
    }

    public static async Task<LandedCostDetail> PrepareCorrectionAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid originalId, DateOnly postingDate, string evidence, Guid actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var original = await db.Set<LandedCostVoucher>().AsNoTracking().SingleOrDefaultAsync(voucher =>
            voucher.TenantId == tenantId && voucher.LegalEntityId == entityId && voucher.VoucherId == originalId, ct)
            ?? throw new InvalidOperationException("landed_cost_not_found: Landed cost voucher not found.");
        if (original.Status != "POSTED" || original.CorrectsVoucherId is not null || postingDate < original.PostingDate)
            throw new InvalidOperationException("landed_cost_correction_invalid: Correct an original posted voucher on or after its posting date.");
        if (await db.Set<LandedCostVoucher>().AnyAsync(voucher => voucher.TenantId == tenantId &&
            voucher.LegalEntityId == entityId && voucher.CorrectsVoucherId == originalId, ct))
            throw new InvalidOperationException("landed_cost_correction_exists: The voucher already has a correction.");

        var correction = LandedCostVoucher.Prepare(tenantId, entityId, original.SourceBillId, postingDate, original.Basis,
            evidence, -original.Amount, actor, nowUtc, originalId);
        var originalLines = await ReadLinesAsync(db, tenantId, entityId, originalId, ct);
        var lines = originalLines.Select(line => new LandedCostVoucherLine(tenantId, entityId, correction.VoucherId,
            line.ReceiptLineId, line.VerifiedWeight)).ToArray();
        db.Set<LandedCostVoucher>().Add(correction);
        db.Set<LandedCostVoucherLine>().AddRange(lines);
        await SaveAuditAsync(db, correction, actor, nowUtc, "LANDED_COST_CORRECTION_PREPARED", ct);
        return new LandedCostDetail(correction, lines);
    }

    public static Task<List<LandedCostVoucherLine>> ReadLinesAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid voucherId, CancellationToken ct) =>
        db.Set<LandedCostVoucherLine>().Where(line => line.TenantId == tenantId && line.LegalEntityId == entityId &&
            line.VoucherId == voucherId).OrderBy(line => line.ReceiptLineId).ToListAsync(ct);

    public static async Task<LandedCostDetail> ApproveAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid voucherId, Guid actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var voucher = (await db.Set<LandedCostVoucher>().FromSqlInterpolated($"""
            SELECT * FROM inventory.landed_cost_vouchers
            WHERE tenant_id = {tenantId} AND legal_entity_id = {entityId} AND voucher_id = {voucherId}
            FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault()
            ?? throw new InvalidOperationException("landed_cost_not_found: Landed cost voucher not found.");
        var lines = await ReadLinesAsync(db, tenantId, entityId, voucherId, ct);
        if (voucher.Status == "POSTED") return new LandedCostDetail(voucher, lines);
        if (actor == voucher.PreparedByUserId)
            throw new InvalidOperationException("four_eyes_violation: The approver must differ from the preparer.");

        var charge = await LoadChargeAsync(db, tenantId, entityId, voucher.SourceBillId, ct);
        await FixedAssetService.LockSourceJournalAsync(db, charge.Bill.PostedJournalId!.Value, ct);
        await EnsureSourceNotCapitalizedAsync(db, tenantId, entityId, voucher.SourceBillId, ct);
        if (charge.Amount != Math.Abs(voucher.Amount))
            throw new InvalidOperationException("landed_cost_source_amount_changed: Source charge differs from the recorded amount.");
        var receipts = await LoadReceiptsAsync(db, tenantId, entityId, lines.Select(line => line.ReceiptLineId).ToArray(), ct);
        var currency = await db.LegalEntities.Where(entity => entity.TenantId == tenantId && entity.LegalEntityId == entityId)
            .Select(entity => entity.FunctionalCurrencyCode).SingleAsync(ct);
        var targets = await InventoryValuationService.EnsureAndLockItemTargetsAsync(db, tenantId, entityId, currency,
            receipts.Values.Select(receipt => (receipt.Line.ItemId, receipt.Line.BaseUomId)), nowUtc, ct, voucher.PostingDate);
        var postingLines = await BuildAllocationAsync(db, voucher, lines, receipts, targets.PoolsByItem, ct);
        var allocations = StandardAndLandedCosting.AllocateLandedCost(voucher.Amount, postingLines.Select(line => line.Basis))
            .ToDictionary(allocation => allocation.ReceiptLineId);
        if (voucher.CorrectsVoucherId is { } originalId)
        {
            var originals = await ReadLinesAsync(db, tenantId, entityId, originalId, ct);
            foreach (var original in originals)
            {
                var allocation = allocations[original.ReceiptLineId];
                var originalCapitalized = original.OnHandAmount!.Value + original.InTransitAmount!.Value;
                var proposedCapitalized = -allocation.OnHand - allocation.InTransit;
                if (proposedCapitalized > originalCapitalized)
                {
                    var onHand = decimal.Round(-originalCapitalized * (-allocation.OnHand / proposedCapitalized), 4, MidpointRounding.AwayFromZero);
                    allocations[original.ReceiptLineId] = new(original.ReceiptLineId, onHand, -originalCapitalized - onHand,
                        allocation.Total + originalCapitalized);
                }
            }
        }

        var posting = await BuildJournalAsync(db, voucher, charge, postingLines, allocations, ct);
        var sourceId = voucher.VoucherId.ToString("D");
        var journal = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(tenantId, entityId, currency,
            voucher.PostingDate, currency, "Landed cost allocation", "INVENTORY", SourceDocumentType, sourceId,
            $"landed:{sourceId}", posting, actor, nowUtc), ct);
        if (!journal.Succeeded || journal.Journal is null)
            throw new InvalidOperationException($"{journal.ErrorCode}: {journal.ErrorDetail}");

        foreach (var line in postingLines)
        {
            var allocation = allocations[line.Target.ReceiptLineId];
            line.Target.Allocate(allocation, line.Pool.StandardCost is not null);
            if (line.Target.OnHandAmount is { } onHand && onHand != 0m)
            {
                var amount = onHand;
                var step = line.Pool.ApplyValueAdjustment(amount, nowUtc);
                var entry = ValuationEntry.RecordValueAdjustment(Guid.NewGuid(), tenantId, entityId, line.Pool.ValuationPoolId,
                    line.Pool.ItemId, voucher.PostingDate, currency, voucherId, sourceId, amount, step,
                    journal.Journal.JournalId, actor, nowUtc, SourceDocumentType);
                if (line.Layer is { } fifo)
                    line.Pool.FifoBook!.RecordReceiptValueAdjustment(entry, fifo.CostLayerId);
                db.ValuationEntries.Add(entry);
            }

            if (line.Target.InTransitAmount is { } inTransit && inTransit != 0m)
                RecordTransitAllocations(db, voucher, line, inTransit);
        }

        voucher.MarkPosted(journal.Journal.JournalId, actor, nowUtc);
        await SaveAuditAsync(db, voucher, actor, nowUtc, "LANDED_COST_POSTED", ct);
        return new LandedCostDetail(voucher, lines);
    }

    private static async Task<SourceCharge> LoadChargeAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid billId, CancellationToken ct)
    {
        var bill = await db.SupplierBills.AsNoTracking().SingleOrDefaultAsync(bill => bill.TenantId == tenantId &&
            bill.LegalEntityId == entityId && bill.SupplierBillId == billId && bill.Status == SupplierBillStatuses.Posted &&
            bill.BillType == SupplierBillTypes.NonPoExpense, ct);
        if (bill?.PostedJournalId is not { } journalId || bill.ExpenseAccountId is null || bill.OpeningRunLineId is not null)
            throw new InvalidOperationException("landed_cost_source_invalid: Use a posted non-PO expense bill in this entity.");

        await EnsureSourceNotCapitalizedAsync(db, tenantId, entityId, billId, ct);
        var journalDate = await db.JournalEntries.Where(journal => journal.TenantId == tenantId &&
            journal.LegalEntityId == entityId && journal.JournalId == journalId).Select(journal => journal.PostingDate).SingleAsync(ct);
        var amount = await db.JournalLines.Where(line => line.TenantId == tenantId && line.LegalEntityId == entityId &&
            line.JournalId == journalId && line.LineNumber == 1 && line.AccountId == bill.ExpenseAccountId)
            .Select(line => line.DebitAmount - line.CreditAmount).SingleOrDefaultAsync(ct);
        if (amount <= 0m) throw new InvalidOperationException("landed_cost_source_amount_invalid: The posted charge does not have a positive expense amount.");
        return new SourceCharge(bill, amount, journalDate);
    }

    private static async Task EnsureSourceNotCapitalizedAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid billId, CancellationToken ct)
    {
        if (await db.Set<FixedAsset>().AnyAsync(asset => asset.TenantId == tenantId && asset.LegalEntityId == entityId &&
            asset.SourceBillId == billId && asset.Status == FixedAssetStatuses.Posted, ct))
            throw new InvalidOperationException("landed_cost_source_capitalized: The source charge already belongs to a fixed asset.");
        if (await db.Set<RecognitionRequest>().AnyAsync(row => row.TenantId == tenantId && row.LegalEntityId == entityId &&
            row.SourceBillId == billId && row.Status == RecognitionStatuses.Posted, ct))
            throw new InvalidOperationException("landed_cost_source_deferred: The source charge already belongs to a recognition arrangement.");
    }

    private static Task<Dictionary<Guid, EligibleReceipt>> LoadReceiptsAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid[] ids, CancellationToken ct) =>
        (from line in db.ValuedAcceptanceLines.AsNoTracking()
         join receipt in db.ValuedAcceptances.AsNoTracking()
             on new { line.TenantId, line.LegalEntityId, line.ValuedAcceptanceId }
             equals new { receipt.TenantId, receipt.LegalEntityId, receipt.ValuedAcceptanceId }
         where line.TenantId == tenantId && line.LegalEntityId == entityId && ids.Contains(line.ValuedAcceptanceLineId)
         select new EligibleReceipt(line, receipt.AcceptanceDate)).ToDictionaryAsync(receipt => receipt.Line.ValuedAcceptanceLineId, ct);

    private static async Task<IReadOnlyList<PostingLine>> BuildAllocationAsync(AtheraDbContext db, LandedCostVoucher voucher,
        IReadOnlyList<LandedCostVoucherLine> lines, IReadOnlyDictionary<Guid, EligibleReceipt> receipts,
        IReadOnlyDictionary<Guid, ValuationPool> pools, CancellationToken ct)
    {
        var fifoIds = lines.Where(line => pools[receipts[line.ReceiptLineId].Line.ItemId].FifoBook is not null)
            .Select(line => line.ReceiptLineId).ToArray();
        var layers = await FifoLayerBook.FindReceiptLayersAsync(db, voucher.TenantId, voucher.LegalEntityId, fifoIds, ct);
        var fragments = (await FifoTransitBilling.FindOpenFragmentsAsync(db, voucher.TenantId, voucher.LegalEntityId,
            layers.Values.Select(layer => layer.CostLayerId).ToArray(), ct)).ToLookup(fragment => fragment.CostLayerId);
        var movingItems = pools.Values.Where(pool => pool.FifoBook is null && pool.StandardCost is null)
            .Select(pool => pool.ItemId).ToArray();
        var movingTransfers = await db.InventoryTransferOrders.AsNoTracking().Where(order => order.TenantId == voucher.TenantId &&
            order.LegalEntityId == voucher.LegalEntityId && movingItems.Contains(order.ItemId) &&
            order.Status == InventoryOperationStatuses.Dispatched).Select(order => order.ItemId).Distinct().ToArrayAsync(ct);
        if (movingTransfers.Length != 0)
            throw new InvalidOperationException("landed_cost_moving_average_in_transit: Receive the open moving-average transfers before allocating the charge.");

        var latestValuations = await db.ValuationEntries.AsNoTracking().Where(entry => entry.TenantId == voucher.TenantId &&
            entry.LegalEntityId == voucher.LegalEntityId && movingItems.Contains(entry.ItemId) && entry.PostingDate > voucher.PostingDate)
            .AnyAsync(ct);
        if (latestValuations)
            throw new InvalidOperationException("landed_cost_before_latest_valuation: Post on or after the latest valuation date.");

        var available = pools.ToDictionary(pair => pair.Key, pair => pair.Value.ValuedBaseQuantity);
        var result = new List<PostingLine>();
        foreach (var line in lines.OrderByDescending(line => receipts[line.ReceiptLineId].PostingDate).ThenBy(line => line.ReceiptLineId))
        {
            var receipt = receipts[line.ReceiptLineId].Line;
            var pool = pools[receipt.ItemId];
            var layer = layers.GetValueOrDefault(line.ReceiptLineId);
            pool.FifoBook?.CheckPostingDate(voucher.PostingDate);
            if (pool.FifoBook is not null && layer is null)
                throw new InvalidOperationException("landed_cost_fifo_layer_missing: The selected FIFO receipt has no original layer.");
            var transit = layer is null ? [] : fragments[layer.CostLayerId].OrderBy(fragment => fragment.DispatchActivityId).ToArray();
            var qty = receipt.AcceptedBaseQuantity;
            var onHand = pool.StandardCost is not null ? 0m : layer?.RemainingQuantity ?? Math.Min(qty, available[receipt.ItemId]);
            if (layer is null && pool.StandardCost is null)
                available[receipt.ItemId] -= onHand;

            var basis = voucher.Basis switch
            {
                "QUANTITY" => qty,
                "VALUE" => receipt.AcceptedLineAmount,
                "WEIGHT" => line.VerifiedWeight!.Value,
                _ => throw new InvalidOperationException("landed_cost_basis_invalid: Invalid allocation basis."),
            };
            result.Add(new PostingLine(line, pool, layer, transit,
                new LandedCostReceipt(line.ReceiptLineId, basis, qty, onHand, transit.Sum(fragment => fragment.Quantity))));
        }
        return result;
    }

    private static async Task<IReadOnlyList<GlJournalLineInput>> BuildJournalAsync(AtheraDbContext db, LandedCostVoucher voucher,
        SourceCharge charge, IReadOnlyList<PostingLine> lines, IReadOnlyDictionary<Guid, LandedCostAllocation> allocations, CancellationToken ct)
    {
        var purposes = new[] { GlMappingPurposes.InventoryAsset, GlMappingPurposes.InventoryInTransit, GlMappingPurposes.PurchasePriceVariance };
        var mappings = await db.AccountMappings.AsNoTracking().Where(m => m.TenantId == voucher.TenantId &&
            m.LegalEntityId == voucher.LegalEntityId && purposes.Contains(m.PurposeCode))
            .ToDictionaryAsync(m => m.PurposeCode, m => m.AccountId, ct);
        var posting = new List<GlJournalLineInput>();
        var bill = charge.Bill;
        posting.Add(ExpenseLine("Reclassify landed cost from source charge", -voucher.Amount));
        foreach (var line in lines)
        {
            var amounts = allocations[line.Target.ReceiptLineId];
            if (line.Pool.StandardCost is { } standard)
            {
                AddMapped(GlMappingPurposes.PurchasePriceVariance, "Landed cost variance at standard", amounts.Total, line.Pool.ItemId,
                    standard.VarianceDepartmentId ?? bill.DepartmentId);
                continue;
            }
            AddMapped(GlMappingPurposes.InventoryAsset, "Landed cost on hand", amounts.OnHand, line.Pool.ItemId, null);
            AddMapped(GlMappingPurposes.InventoryInTransit, "Landed cost in transit", amounts.InTransit, line.Pool.ItemId, null);
            if (amounts.Expense != 0m)
                posting.Add(ExpenseLine("Landed cost for issued stock", amounts.Expense));
        }
        return posting;

        GlJournalLineInput ExpenseLine(string description, decimal amount) =>
            new(bill.ExpenseAccountId!.Value, description, Math.Max(amount, 0m), Math.Max(-amount, 0m),
                PartnerId: bill.SupplierPartnerId, DepartmentId: bill.DepartmentId, BranchId: bill.BranchId, ProjectId: bill.ProjectId);

        void AddMapped(string purpose, string description, decimal amount, Guid itemId, Guid? department)
        {
            if (amount == 0m) return;
            if (!mappings.TryGetValue(purpose, out var account))
                throw new InvalidOperationException($"landed_cost_mappings_missing: Map {purpose}.");
            posting.Add(new(account, description, Math.Max(amount, 0m), Math.Max(-amount, 0m), ItemId: itemId,
                DepartmentId: department, BranchId: bill.BranchId, ProjectId: bill.ProjectId,
                IsStandardCostVariance: purpose == GlMappingPurposes.PurchasePriceVariance));
        }
    }

    private static void RecordTransitAllocations(AtheraDbContext db, LandedCostVoucher voucher, PostingLine line, decimal amount)
    {
        var remaining = line.Transit.Sum(fragment => fragment.Quantity);
        foreach (var fragment in line.Transit)
        {
            var delta = fragment.Quantity == remaining ? amount :
                decimal.Round(amount * (fragment.Quantity / remaining), 4, MidpointRounding.AwayFromZero);
            if (fragment.CarryingAmount + delta < 0m)
                throw new InvalidOperationException("landed_cost_transit_floor: Correction would leave a negative carrying amount.");
            if (delta != 0m)
                db.Set<LandedCostTransitFragment>().Add(new(voucher.TenantId, voucher.LegalEntityId, line.Target.LineId,
                    fragment.TransferOrderId, fragment.DispatchActivityId, delta));
            amount -= delta;
            remaining -= fragment.Quantity;
        }
    }

    private static async Task SaveAuditAsync(AtheraDbContext db, LandedCostVoucher voucher, Guid actor,
        DateTimeOffset nowUtc, string eventType, CancellationToken ct)
    {
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), voucher.TenantId, voucher.LegalEntityId, actor, eventType,
            SourceDocumentType, voucher.VoucherId.ToString("D"), $"Landed cost allocation by {voucher.Basis}.", "{}", nowUtc));
        await db.SaveChangesAsync(ct);
    }
}
