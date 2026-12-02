using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Inventory;

public static class StandardCostService
{
    public const string SourceDocumentType = "STANDARD_COST_VERSION";

    public static async Task<StandardCostVersion> PrepareAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid itemId, DateOnly effectiveFrom, decimal unitCost, string evidence, Guid actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        await LockEligibleItemAsync(db, tenantId, entityId, itemId, ct);
        var versions = db.Set<StandardCostVersion>();
        if (await versions.AnyAsync(v => v.TenantId == tenantId && v.LegalEntityId == entityId &&
            v.ItemId == itemId && v.EffectiveFrom == effectiveFrom, ct))
            throw new InvalidOperationException("standard_cost_date_taken: A version already uses that effective date.");

        var version = StandardCostVersion.Prepare(tenantId, entityId, itemId, effectiveFrom, unitCost, evidence, actor, nowUtc);
        versions.Add(version);
        await SaveWithAuditAsync(db, version, actor, "STANDARD_COST_PREPARED", nowUtc, ct);
        return version;
    }

    public static async Task<StandardCostVersion> ApproveAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid versionId, Guid? departmentId, Guid actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var versions = db.Set<StandardCostVersion>();
        var itemId = await versions.AsNoTracking()
            .Where(v => v.TenantId == tenantId && v.LegalEntityId == entityId && v.StandardCostVersionId == versionId)
            .Select(v => (Guid?)v.ItemId).SingleOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("standard_cost_not_found: The standard cost version does not exist in this entity.");
        var item = await LockEligibleItemAsync(db, tenantId, entityId, itemId, ct);
        var version = await versions.SingleAsync(v => v.TenantId == tenantId && v.LegalEntityId == entityId &&
            v.StandardCostVersionId == versionId, ct);
        if (version.Status == StandardCostVersionStatuses.Approved) return version;
        if (version.PreparedByUserId == actor)
            throw new InvalidOperationException("four_eyes_violation: The approver must differ from the preparer.");
        if (departmentId is { } id)
        {
            var department = await db.DimensionValues.AsNoTracking().SingleOrDefaultAsync(dimension =>
                dimension.TenantId == tenantId && dimension.DimensionValueId == id &&
                dimension.DimensionType == DimensionTypes.Department && dimension.Status == MasterStatuses.Active, ct);
            var eligibility = await db.DimensionEntityEligibilities.AsNoTracking().SingleOrDefaultAsync(row =>
                row.TenantId == tenantId && row.LegalEntityId == entityId && row.DimensionValueId == id, ct);
            if (department is null || !DimensionEligibilityEvaluator.IsEligible(department, eligibility))
                throw new InvalidOperationException("standard_cost_department_ineligible: Select an active department eligible in this entity.");
        }

        if (await versions.AnyAsync(v => v.TenantId == tenantId && v.LegalEntityId == entityId && v.ItemId == itemId &&
            v.Status == StandardCostVersionStatuses.Approved && v.EffectiveFrom >= version.EffectiveFrom, ct) ||
            await db.ValuationEntries.AnyAsync(e => e.TenantId == tenantId && e.LegalEntityId == entityId &&
                e.ItemId == itemId && e.PostingDate >= version.EffectiveFrom, ct))
            throw new InvalidOperationException("standard_cost_date_out_of_order: Use a date later than prior approvals and valued postings.");

        var entity = await db.LegalEntities.Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId)
            .Select(e => new { e.FunctionalCurrencyCode, e.TimeZoneId, e.RequireDepartmentOnPnl }).SingleAsync(ct);
        if (entity.RequireDepartmentOnPnl && departmentId is null)
            throw new InvalidOperationException("standard_cost_department_required: Select the department for purchase price variance.");
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(entity.TimeZoneId, out var zone))
            throw new InvalidOperationException("standard_cost_entity_timezone_invalid: The entity timezone must be configured.");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, zone).DateTime);
        if (version.EffectiveFrom > today)
            throw new InvalidOperationException("standard_cost_future_approval: Approve a cost version on or after its effective date.");
        var currency = entity.FunctionalCurrencyCode;
        var existingPool = await db.ValuationPools.AsNoTracking().SingleOrDefaultAsync(pool =>
            pool.TenantId == tenantId && pool.LegalEntityId == entityId && pool.ItemId == itemId &&
            pool.CurrencyCode == currency && pool.ValuationGroupCode == InventoryValuationDefaults.DefaultValuationGroupCode, ct);
        var delta = StandardAndLandedCosting.Revalue(existingPool?.ValuedBaseQuantity ?? 0m,
            existingPool?.CarryingValueAmount ?? 0m, 0m, 0m, version.StandardUnitCost).OnHandDelta;
        var transfers = await db.InventoryTransferOrders.AsNoTracking().Where(order => order.TenantId == tenantId &&
            order.LegalEntityId == entityId && order.ItemId == itemId && order.Status == InventoryOperationStatuses.Dispatched)
            .OrderBy(order => order.TransferOrderId).ToListAsync(ct);
        var transferIds = transfers.Select(order => order.TransferOrderId).ToArray();
        var priorChanges = await db.StandardCostTransitAdjustments.AsNoTracking()
            .Where(change => change.TenantId == tenantId && change.LegalEntityId == entityId && transferIds.Contains(change.TransferOrderId))
            .GroupBy(change => change.TransferOrderId)
            .Select(group => new { OrderId = group.Key, Amount = group.Sum(change => change.ValueDelta) })
            .ToDictionaryAsync(change => change.OrderId, change => change.Amount, ct);
        var transitChanges = transfers.Select(order => new
        {
            order.TransferOrderId,
            Amount = StandardAndLandedCosting.Revalue(0m, 0m, order.Quantity,
                order.DispatchedCarryingAmount + priorChanges.GetValueOrDefault(order.TransferOrderId), version.StandardUnitCost).InTransitDelta
        }).Where(change => change.Amount != 0m).ToArray();

        var transitDelta = transitChanges.Sum(change => change.Amount);
        var requiresPosting = delta != 0m || transitDelta != 0m;

        var source = versionId.ToString("D");
        GlJournalLineInput[] lines = requiresPosting
            ? await BuildRevaluationLinesAsync(db, tenantId, entityId, itemId, departmentId, delta, transitDelta, ct)
            : [];
        var journalCommand = new GlPostJournalCommand(tenantId, entityId, currency, version.EffectiveFrom, currency,
            $"Standard cost version for {item.ItemCode}", "INVENTORY", SourceDocumentType, source, $"standard-cost:{source}",
            lines, actor, nowUtc);
        var result = requiresPosting ? await GlPostingKernel.PostJournalAsync(db, journalCommand, ct)
            : await GlPostingKernel.ValidateQuantityOnlyStockMovementAsync(db, journalCommand, ct);
        if (!result.Succeeded)
            throw new InvalidOperationException($"{result.ErrorCode}: {result.ErrorDetail}");

        if (delta != 0m)
        {
            var pool = await db.ValuationPools.SingleAsync(p => p.ValuationPoolId == existingPool!.ValuationPoolId &&
                p.TenantId == tenantId && p.LegalEntityId == entityId, ct);
            var step = pool.ApplyValueAdjustment(delta, nowUtc);
            db.ValuationEntries.Add(ValuationEntry.RecordValueAdjustment(Guid.NewGuid(), tenantId, entityId, pool.ValuationPoolId,
                itemId, version.EffectiveFrom, currency, versionId, source, delta, step, result.Journal!.JournalId,
                actor, nowUtc, SourceDocumentType));
        }

        db.StandardCostTransitAdjustments.AddRange(transitChanges.Select(change =>
            new StandardCostTransitAdjustment(tenantId, entityId, versionId, change.TransferOrderId, change.Amount)));
        version.Approve(actor, nowUtc, result.Journal?.JournalId, departmentId);
        await SaveWithAuditAsync(db, version, actor, "STANDARD_COST_APPROVED", nowUtc, ct);
        return version;
    }

    internal static Task<bool> HasLaterApprovalAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid itemId, DateOnly postingDate, CancellationToken ct) =>
        db.Set<StandardCostVersion>().AsNoTracking().AnyAsync(version => version.TenantId == tenantId &&
            version.LegalEntityId == entityId && version.ItemId == itemId && version.Status == StandardCostVersionStatuses.Approved &&
            version.EffectiveFrom > postingDate, ct);

    internal static Task<StandardCostVersion?> FindEffectiveAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid itemId, DateOnly postingDate, CancellationToken ct) =>
        db.Set<StandardCostVersion>().AsNoTracking().Where(version => version.TenantId == tenantId &&
            version.LegalEntityId == entityId && version.ItemId == itemId && version.Status == StandardCostVersionStatuses.Approved &&
            version.EffectiveFrom <= postingDate).OrderByDescending(version => version.EffectiveFrom).FirstOrDefaultAsync(ct);

    private static async Task<Item> LockEligibleItemAsync(AtheraDbContext db, Guid tenantId, Guid entityId, Guid itemId, CancellationToken ct)
    {
        var item = (await db.Items.FromSqlInterpolated($"""
            SELECT * FROM catalog.items WHERE tenant_id = {tenantId} AND item_id = {itemId} FOR NO KEY UPDATE
            """).ToListAsync(ct)).SingleOrDefault();
        if (item is null || item.ItemKind != ItemKinds.StockedGood || item.CostingMethod == ItemCostingMethods.Fifo ||
            (item.CostingMethodLocked && item.CostingMethod != ItemCostingMethods.Standard))
            throw new InvalidOperationException("standard_cost_item_ineligible: The item must be eligible for standard costing.");

        var policy = await db.ItemEntityPolicies.AsNoTracking().SingleOrDefaultAsync(row =>
            row.TenantId == tenantId && row.LegalEntityId == entityId && row.ItemId == itemId, ct);
        var eligible = ItemEligibilityEvaluator.Evaluate(item, policy);
        if (!eligible.PurchaseAllowed && !eligible.SalesAllowed)
            throw new InvalidOperationException("standard_cost_item_entity_ineligible: Select an item eligible for this entity.");
        return item;
    }

    private static async Task<GlJournalLineInput[]> BuildRevaluationLinesAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid itemId, Guid? departmentId, decimal onHand, decimal inTransit, CancellationToken ct)
    {
        var purposes = new[] { GlMappingPurposes.InventoryAsset, GlMappingPurposes.InventoryInTransit, GlMappingPurposes.PurchasePriceVariance };
        var mappings = await db.AccountMappings.AsNoTracking().Where(m => m.TenantId == tenantId &&
            m.LegalEntityId == entityId && purposes.Contains(m.PurposeCode)).ToDictionaryAsync(m => m.PurposeCode, ct);
        var lines = new List<GlJournalLineInput>();
        Add(GlMappingPurposes.InventoryAsset, onHand, "On-hand standard cost revaluation", null);
        Add(GlMappingPurposes.InventoryInTransit, inTransit, "In-transit standard cost revaluation", null);
        Add(GlMappingPurposes.PurchasePriceVariance, -onHand - inTransit, "Standard cost revaluation variance", departmentId);
        return lines.ToArray();

        void Add(string purpose, decimal amount, string description, Guid? department)
        {
            if (amount == 0m) return;
            if (!mappings.TryGetValue(purpose, out var mapping))
                throw new InvalidOperationException($"standard_cost_mappings_missing: Map {purpose}.");

            lines.Add(new GlJournalLineInput(mapping.AccountId, description, Math.Max(amount, 0m), Math.Max(-amount, 0m),
                ItemId: itemId, DepartmentId: department, IsStandardCostVariance: purpose == GlMappingPurposes.PurchasePriceVariance));
        }
    }

    private static async Task SaveWithAuditAsync(AtheraDbContext db, StandardCostVersion version, Guid actor,
        string eventType, DateTimeOffset nowUtc, CancellationToken ct)
    {
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), version.TenantId, version.LegalEntityId, actor,
            eventType, SourceDocumentType, version.StandardCostVersionId.ToString("D"),
            $"Standard cost effective {version.EffectiveFrom:yyyy-MM-dd}.", "{}", nowUtc));
        await db.SaveChangesAsync(ct);
    }
}
