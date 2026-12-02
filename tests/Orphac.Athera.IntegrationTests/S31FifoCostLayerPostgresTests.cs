using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.IntegrationTests;

public sealed class S31FifoCostLayerPostgresTests
{
    [Fact]
    public async Task S31_PG_01_CostLayerStorageUsesSourceForeignKeysAndRuntimeTenantIsolation()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var world = await S20FiscalYearsPostgresTests.SeedWorldAsync(fixture);
        var now = DateTimeOffset.UtcNow;
        var uomId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        Guid approverId;
        var adjustmentIds = new List<Guid>();
        Guid locationId;
        var postingDate = new DateOnly(2026, 7, 1);
        Guid poolId;
        Guid receiptId;

        await using (var db = fixture.CreateMigratorDbContext())
        {
            approverId = await db.Users.Where(user => user.Email == world.ApproverEmail).Select(user => user.Id).SingleAsync();
            db.UnitsOfMeasure.Add(UnitOfMeasure.Create(uomId, world.TenantAId, "EA", "Each", 0, now));
            var item = Item.Create(itemId, world.TenantAId, "S31-EA", "S31 Test Item",
                ItemKinds.StockedGood, uomId, null, null, EntityScopeModes.AllEntities, now);
            item.SelectCostingMethod(ItemCostingMethods.Fifo, now);
            db.Items.Add(item);
            db.FinancialPeriods.Add(FinancialPeriod.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id,
                "2026-07", 2026, 7, postingDate, postingDate.AddMonths(1).AddDays(-1), FinancialPeriodStatuses.Open, now));
            var expense = await db.GlAccounts.SingleAsync(account => account.AccountId == world.ExpenseId);
            db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id,
                GlMappingPurposes.CogsDefault, expense, "S31 cost of goods sold", world.ControllerId, now));

            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.SaveChangesAsync();
            var layout = await InventoryAvailabilityService.EnsureDefaultWarehouseAndLocationsAsync(
                db, world.TenantAId, world.EntityA1Id, now, CancellationToken.None);
            var inventory = await InventoryValuationService.EnsureAndLockItemTargetsAsync(db, world.TenantAId,
                world.EntityA1Id, "IDR", [(itemId, uomId)], now, CancellationToken.None);
            poolId = inventory.PoolsByItem[itemId].ValuationPoolId;
            var location = layout.ResolveForStatus(StockStatuses.Unrestricted);
            locationId = location.LocationId;
            foreach (var unitCost in new[] { 100m, 300m })
            {
                var created = await InventoryOperationsService.CreateAdjustmentAsync(db, world.TenantAId, world.EntityA1Id,
                    InventoryAdjustmentKinds.QtyIncrease, itemId, location.WarehouseId, locationId, 2m, unitCost, 0m,
                    world.ExpenseId, null, postingDate, "S31 test receipt", world.ControllerId, now, CancellationToken.None);
                Assert.Null(created.Error);
                adjustmentIds.Add(created.Adjustment!.AdjustmentId);
            }
            await transaction.CommitAsync();
        }

        var runtimeOptions = new DbContextOptionsBuilder<AtheraDbContext>().UseAtheraNpgsql(fixture.RuntimeConnectionString).Options;
        await using (var db = new AtheraDbContext(runtimeOptions))
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.tenant_id', {world.TenantAId.ToString()}, true)");
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.actor_user_id', {approverId.ToString()}, true)");
            await InventoryValuationService.EnsureAndLockItemTargetsAsync(db, world.TenantAId,
                world.EntityA1Id, "IDR", [(itemId, uomId)], now, CancellationToken.None);
            await using (var competingDb = new AtheraDbContext(runtimeOptions))
            {
                await using var competingTransaction = await competingDb.Database.BeginTransactionAsync();
                await competingDb.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.tenant_id', {world.TenantAId.ToString()}, true)");
                var lockError = await Assert.ThrowsAsync<PostgresException>(() => competingDb.Database.ExecuteSqlInterpolatedAsync($"""
                    SELECT valuation_pool_id FROM inventory.valuation_pools
                    WHERE tenant_id = {world.TenantAId} AND legal_entity_id = {world.EntityA1Id} AND valuation_pool_id = {poolId}
                    FOR UPDATE NOWAIT
                    """));
                Assert.Equal(PostgresErrorCodes.LockNotAvailable, lockError.SqlState);
                await competingTransaction.RollbackAsync();
            }

            var receiptIds = new List<Guid>();
            foreach (var adjustmentId in adjustmentIds)
            {
                var posted = await InventoryOperationsService.ApproveAdjustmentAsync(db, world.TenantAId, world.EntityA1Id,
                    adjustmentId, approverId, now, CancellationToken.None);
                Assert.Null(posted.Error);
                receiptIds.Add(posted.Adjustment!.PostedValuationEntryId!.Value);
            }
            receiptId = receiptIds[0];
            var receipt = await db.ValuationEntries.SingleAsync(entry => entry.ValuationEntryId == receiptId);
            await transaction.CreateSavepointAsync("before_invalid_receipt");
            var invalid = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO inventory.cost_layers (cost_layer_id, tenant_id, legal_entity_id, valuation_pool_id,
                    receipt_valuation_entry_id, receipt_sequence, remaining_quantity, remaining_value, unbilled_quantity)
                VALUES ({Guid.NewGuid()}, {receipt.TenantId}, {receipt.LegalEntityId}, {receipt.ValuationPoolId},
                    {receiptId}, {receipt.PoolSequenceNumber + 1}, 2, 0, 0)
                """));
            Assert.Equal(PostgresErrorCodes.CheckViolation, invalid.SqlState);
            await transaction.RollbackToSavepointAsync("before_invalid_receipt");

            await transaction.CreateSavepointAsync("before_method_change");
            var locked = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE catalog.items SET costing_method = 'MOVING_AVERAGE', costing_method_locked = false
                WHERE tenant_id = {world.TenantAId} AND item_id = {itemId}
                """));
            Assert.Equal("55000", locked.SqlState);
            await transaction.RollbackToSavepointAsync("before_method_change");
            Assert.True(await db.Items.Where(item => item.ItemId == itemId).Select(item => item.CostingMethodLocked).SingleAsync());

            var command = new PostOperationalIssueCommand(world.TenantAId, world.EntityA1Id, "IDR", itemId,
                locationId, null, 3m, postingDate, "S31-ISSUE", "s31-fifo-issue", null, approverId, now);
            var issue = await InventoryValuationService.PostOperationalIssueAsync(db, command, CancellationToken.None);
            Assert.True(issue.Succeeded, issue.ErrorDetail);
            Assert.Equal(-500m, issue.ValuationEntry!.ValueDelta);
            Assert.Equal(500m, issue.GlJournalLines.Sum(line => line.CreditAmount));
            Assert.Equal(300m, issue.UpdatedPool!.CarryingValueAmount);
            Assert.Equal(1m, issue.UpdatedPool.ValuedBaseQuantity);
            var remaining = await db.FifoCostLayers.SingleAsync(layer => layer.RemainingQuantity > 0m);
            Assert.Equal(receiptIds[1], remaining.ReceiptValuationEntryId);
            Assert.Equal(300m, remaining.RemainingValue);
            Assert.Equal(2, await db.FifoCostLayerActivities.CountAsync());
            var replay = await InventoryValuationService.PostOperationalIssueAsync(db, command, CancellationToken.None);
            Assert.True(replay.IdempotentReplay);
            Assert.Equal(issue.Movement!.StockMovementId, replay.Movement!.StockMovementId);
            Assert.Equal(2, await db.FifoCostLayerActivities.CountAsync());
            var stockLocation = await db.WarehouseLocations.SingleAsync(location => location.LocationId == locationId);
            var bonus = await InventoryOperationsService.CreateAdjustmentAsync(db, world.TenantAId, world.EntityA1Id,
                InventoryAdjustmentKinds.BonusGoods, itemId, stockLocation.WarehouseId, locationId, 2m, null, 0m,
                null, null, postingDate, "Zero-cost FIFO stock", world.ControllerId, now, CancellationToken.None);
            Assert.Null(bonus.Error);
            var bonusPosted = await InventoryOperationsService.ApproveAdjustmentAsync(db, world.TenantAId, world.EntityA1Id,
                bonus.Adjustment!.AdjustmentId, approverId, now, CancellationToken.None);
            Assert.Null(bonusPosted.Error);
            var lastPaid = await InventoryValuationService.PostOperationalIssueAsync(db,
                command with { Quantity = 1m, IdempotencyKey = "s31-last-paid" }, CancellationToken.None);
            Assert.True(lastPaid.Succeeded, lastPaid.ErrorDetail);
            Assert.Equal(-300m, lastPaid.ValuationEntry!.ValueDelta);
            var freeIssue = await InventoryValuationService.PostOperationalIssueAsync(db,
                command with { Quantity = 1m, IdempotencyKey = "s31-free" }, CancellationToken.None);
            Assert.True(freeIssue.Succeeded, freeIssue.ErrorDetail);
            Assert.Equal(0m, freeIssue.ValuationEntry!.ValueDelta);
            Assert.Null(freeIssue.GlJournal);
            Assert.Equal(1m, freeIssue.UpdatedPool!.ValuedBaseQuantity);
            Assert.Equal(0m, freeIssue.UpdatedPool.CarryingValueAmount);
            await transaction.CommitAsync();
        }

        await using (var db = new AtheraDbContext(runtimeOptions))
        {
            Assert.Empty(await db.FifoCostLayers.ToListAsync());
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.tenant_id', {world.TenantBId.ToString()}, true)");
            Assert.Empty(await db.FifoCostLayers.ToListAsync());
            Assert.Equal(0, await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE inventory.cost_layers SET remaining_quantity = 1 WHERE receipt_valuation_entry_id = {receiptId}
                """));
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    public async Task S31_PG_02_EmptyLayerMigrationRoundTripsWithForcedRlsAndImmutableActivity()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        await using var db = fixture.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261201152919_M35_PeriodEndRevaluation");

        await using var conn = new NpgsqlConnection(fixture.MigratorConnectionString);
        await conn.OpenAsync();
        await using var absent = new NpgsqlCommand("""
            SELECT to_regclass('inventory.cost_layers') IS NULL
                AND to_regclass('inventory.cost_layer_activity') IS NULL
                AND to_regclass('inventory.fifo_transit_bill_adjustments') IS NULL
                AND to_regclass('inventory.standard_cost_versions') IS NULL
                AND to_regclass('inventory.landed_cost_vouchers') IS NULL
            """, conn);
        Assert.True((bool)(await absent.ExecuteScalarAsync())!);

        await db.Database.MigrateAsync();
        await using var controls = new NpgsqlCommand("""
            SELECT count(*) = 8
              AND NOT has_table_privilege('athera_app', 'inventory.landed_cost_transit_fragments', 'UPDATE')
              AND NOT has_table_privilege('athera_app', 'inventory.standard_cost_transit_adjustments', 'DELETE')
              AND NOT has_column_privilege('athera_app', 'inventory.standard_cost_versions', 'standard_unit_cost', 'UPDATE')
              AND NOT has_column_privilege('athera_app', 'inventory.landed_cost_vouchers', 'amount', 'UPDATE')
              AND NOT has_table_privilege('athera_app', 'inventory.cost_layer_activity', 'UPDATE')
              AND NOT has_table_privilege('athera_app', 'inventory.cost_layer_activity', 'DELETE')
              AND NOT has_column_privilege('athera_app', 'inventory.cost_layers', 'receipt_valuation_entry_id', 'UPDATE')
              AND has_column_privilege('athera_app', 'inventory.cost_layers', 'remaining_value', 'UPDATE')
            FROM pg_class AS table_metadata
            JOIN pg_namespace AS schema_metadata ON schema_metadata.oid = table_metadata.relnamespace
            WHERE schema_metadata.nspname = 'inventory'
              AND table_metadata.relname IN ('cost_layers', 'cost_layer_activity', 'fifo_transit_bill_adjustments',
                  'standard_cost_versions', 'standard_cost_transit_adjustments', 'landed_cost_vouchers',
                  'landed_cost_voucher_lines', 'landed_cost_transit_fragments')
              AND table_metadata.relrowsecurity AND table_metadata.relforcerowsecurity
            """, conn);
        Assert.True((bool)(await controls.ExecuteScalarAsync())!);
    }
}
