using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Inventory;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S25InventoryOperationsPostgresTests
{
    [Fact]
    public async Task S25_API_01_AdjustmentsBonusGoodsStockCountsTransfersInTransitReconcileRlsAndM30RoundTrip()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        var itemId = Guid.NewGuid();
        var uomId = Guid.NewGuid();
        var transitAccId = Guid.NewGuid();
        Guid wh1Id, loc1Id, wh2Id, loc2Id;

        await using (var db = fx.CreateMigratorDbContext())
        {
            var approverId = await db.Users.Where(u => u.Email == w.ApproverEmail).Select(u => u.Id).SingleAsync();
            foreach (var (actor, perm) in new[]
            {
                (w.ControllerId, PermissionCodes.InventoryRead),
                (w.ControllerId, PermissionCodes.InventoryManage),
                (approverId, PermissionCodes.InventoryRead),
                (approverId, PermissionCodes.InventoryManage),
                (approverId, PermissionCodes.FinanceJournalApprove)
            })
            {
                if (!await db.EntityAccessGrants.AnyAsync(g => g.TenantId == w.TenantAId && g.LegalEntityId == w.EntityA1Id && g.UserId == actor && g.PermissionCode == perm))
                    db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, actor, perm, now, null, now));
            }

            var transitAcc = GlAccount.Create(transitAccId, w.TenantAId, w.EntityA1Id, "1310", "Persediaan Dalam Perjalanan",
                GlAccountTypes.Asset, GlAccountCategories.InventoryAsset, null, true, true, now);
            db.GlAccounts.Add(transitAcc);
            db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, GlMappingPurposes.InventoryInTransit, transitAcc, "In transit", w.ControllerId, now));

            var uom = UnitOfMeasure.Create(uomId, w.TenantAId, "PCS", "Pieces", 0, now);
            db.UnitsOfMeasure.Add(uom);
            db.Items.Add(Item.Create(itemId, w.TenantAId, "VALVE-S25", "Valve S25", ItemKinds.StockedGood, uomId, uomId, uomId, "ALL_ENTITIES", now));

            var def = await InventoryAvailabilityService.EnsureDefaultWarehouseAndLocationsAsync(db, w.TenantAId, w.EntityA1Id, now, CancellationToken.None);
            wh1Id = def.DefaultWarehouse.WarehouseId;
            loc1Id = def.ResolveForStatus(StockStatuses.Unrestricted).LocationId;

            wh2Id = Guid.NewGuid();
            loc2Id = Guid.NewGuid();
            db.Warehouses.Add(Warehouse.Create(wh2Id, w.TenantAId, w.EntityA1Id, "WH-SBY", "Surabaya Branch WH", false, now));
            db.WarehouseLocations.Add(WarehouseLocation.Create(loc2Id, w.TenantAId, w.EntityA1Id, wh2Id, "LOC-SBY-MAIN", "Surabaya Storage", LocationZoneTypes.Storage, true, now));
            await db.SaveChangesAsync();
        }

        await using var factory = fx.CreateApiFactory();
        using var userA = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var userB = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await W.CreateYearAsync(userA, w, 2026);
        await TestAuthFlow.StepUpWithPasswordAsync(userA, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(userB, W.Password);

        var scope = $"/api/workspaces/{w.TenantAId}/entities/{w.EntityA1Id}";
        var date = new DateOnly(2026, 7, 10);

        // 0. Manual journal to INVENTORY_IN_TRANSIT blocked.
        var ctrlManual = await userA.PostAsJsonAsync($"{W.Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S25-CTRL", date, "IDR", "Blocked",
            [new(transitAccId, null, 1_000m, 0m, null, null, null), new(w.CashId, null, 0m, 1_000m, null, null, null)], null));
        Assert.Equal(HttpStatusCode.Conflict, ctrlManual.StatusCode);

        // 1. QTY_INCREASE: +10 @ 100 = 1,000 carrying value (four-eyes + step-up + idempotent replay).
        var inc = await userA.PostAsJsonAsync($"{scope}/inventory/adjustments", new
        {
            adjustmentKind = InventoryAdjustmentKinds.QtyIncrease, itemId, warehouseId = wh1Id, locationId = loc1Id,
            quantityDelta = 10m, unitCostOverride = 100m, valueDelta = 0m, offsetAccountId = w.ExpenseId, postingDate = date, reason = "Found stock"
        });
        Assert.Equal(HttpStatusCode.Created, inc.StatusCode);
        var incId = (await inc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("adjustmentId").GetGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await userA.PostAsync($"{scope}/inventory/adjustments/{incId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await userB.PostAsync($"{scope}/inventory/adjustments/{incId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await userB.PostAsync($"{scope}/inventory/adjustments/{incId}/approve", null)).StatusCode);

        // 2. OD-04 BONUS_GOODS: +10 @ 0 -> pool qty=20, carrying=1,000, moving avg=50.
        var bonus = await userA.PostAsJsonAsync($"{scope}/inventory/adjustments", new
        {
            adjustmentKind = InventoryAdjustmentKinds.BonusGoods, itemId, warehouseId = wh1Id, locationId = loc1Id,
            quantityDelta = 10m, valueDelta = 0m, postingDate = date, reason = "Supplier bonus goods"
        });
        Assert.Equal(HttpStatusCode.Created, bonus.StatusCode);
        var bonusId = (await bonus.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("adjustmentId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await userB.PostAsync($"{scope}/inventory/adjustments/{bonusId}/approve", null)).StatusCode);

        // 3. VALUE_ADJUSTMENT: -200 -> pool qty=20, carrying=800, moving avg=40.
        var valAdj = await userA.PostAsJsonAsync($"{scope}/inventory/adjustments", new
        {
            adjustmentKind = InventoryAdjustmentKinds.ValueAdjustment, itemId, warehouseId = wh1Id, locationId = loc1Id,
            quantityDelta = 0m, valueDelta = -200m, offsetAccountId = w.ExpenseId, postingDate = date, reason = "NRV write-down"
        });
        Assert.Equal(HttpStatusCode.Created, valAdj.StatusCode);
        var valAdjId = (await valAdj.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("adjustmentId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await userB.PostAsync($"{scope}/inventory/adjustments/{valAdjId}/approve", null)).StatusCode);

        // 4. Negative stock forbidden (OD-10): attempting QTY_DECREASE -25 on 20 units -> 409.
        var negAdj = await userA.PostAsJsonAsync($"{scope}/inventory/adjustments", new
        {
            adjustmentKind = InventoryAdjustmentKinds.QtyDecrease, itemId, warehouseId = wh1Id, locationId = loc1Id,
            quantityDelta = -25m, valueDelta = 0m, offsetAccountId = w.ExpenseId, postingDate = date, reason = "Too much"
        });
        Assert.Equal(HttpStatusCode.Created, negAdj.StatusCode);
        var negAdjId = (await negAdj.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("adjustmentId").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await userB.PostAsync($"{scope}/inventory/adjustments/{negAdjId}/approve", null)).StatusCode);

        // 5. Stock Count shortage: counted 15 (on-hand 20 -> -5 units @ 40 = -200 -> pool qty=15, carrying=600).
        var cnt = await userA.PostAsJsonAsync($"{scope}/inventory/counts", new
        {
            itemId, warehouseId = wh1Id, locationId = loc1Id, countedQuantity = 15m,
            offsetAccountId = w.ExpenseId, countDate = date, reason = "July cycle count"
        });
        Assert.Equal(HttpStatusCode.Created, cnt.StatusCode);
        var cntId = (await cnt.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stockCountId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await userB.PostAsync($"{scope}/inventory/counts/{cntId}/approve", null)).StatusCode);

        // 6. Inter-warehouse Transfer Order: move 5 units WH1 -> WH2 (carrying 200 through INVENTORY_IN_TRANSIT).
        var trf = await userA.PostAsJsonAsync($"{scope}/inventory/transfer-orders", new
        {
            itemId, fromWarehouseId = wh1Id, fromLocationId = loc1Id, toWarehouseId = wh2Id, toLocationId = loc2Id,
            quantity = 5m, transferDate = date, reason = "Branch replenishment"
        });
        Assert.Equal(HttpStatusCode.Created, trf.StatusCode);
        var trfId = (await trf.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("transferOrderId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await userA.PostAsync($"{scope}/inventory/transfer-orders/{trfId}/dispatch", null)).StatusCode);

        // While in-transit: INVENTORY_IN_TRANSIT = 200 reconciled, INVENTORY_ASSET = 400 reconciled!
        var repTransit = await userA.GetFromJsonAsync<AccountingReportsOverviewResponse>($"{W.Reports(w)}/overview", TestAuthFlow.JsonOptions);
        var inTransitRecon = Assert.Single(repTransit!.Reconciliations, r => r.PurposeCode == GlMappingPurposes.InventoryInTransit);
        Assert.Equal("RECONCILED", inTransitRecon.Status);
        Assert.Equal(200m, inTransitRecon.GlBalance);
        var invReconMid = Assert.Single(repTransit.Reconciliations, r => r.PurposeCode == GlMappingPurposes.InventoryAsset);
        Assert.Equal("RECONCILED", invReconMid.Status);
        Assert.Equal(400m, invReconMid.GlBalance);

        // Self-receive blocked (four-eyes), independent userB receives -> INVENTORY_IN_TRANSIT = 0, INVENTORY_ASSET = 600!
        Assert.Equal(HttpStatusCode.Forbidden, (await userA.PostAsJsonAsync($"{scope}/inventory/transfer-orders/{trfId}/receive", new { receiptDate = date })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await userB.PostAsJsonAsync($"{scope}/inventory/transfer-orders/{trfId}/receive", new { receiptDate = date })).StatusCode);

        var repDone = await userA.GetFromJsonAsync<AccountingReportsOverviewResponse>($"{W.Reports(w)}/overview", TestAuthFlow.JsonOptions);
        Assert.All(repDone!.Reconciliations, r => Assert.Equal("RECONCILED", r.Status));
        Assert.Equal(0m, Assert.Single(repDone.Reconciliations, r => r.PurposeCode == GlMappingPurposes.InventoryInTransit).GlBalance);
        Assert.Equal(600m, Assert.Single(repDone.Reconciliations, r => r.PurposeCode == GlMappingPurposes.InventoryAsset).GlBalance);

        // 7. RLS negative under athera_app without tenant context.
        await using (var conn = new NpgsqlConnection(fx.RuntimeConnectionString))
        {
            await conn.OpenAsync();
            foreach (var table in new[] { "inventory.inventory_adjustments", "inventory.stock_counts", "inventory.inventory_transfer_orders" })
            {
                await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table}", conn);
                Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
            }
        }

        // 8. M30 down/up round-trip on clean DB (after deleting S25 rows so down check constraints apply cleanly).
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlRawAsync("DELETE FROM inventory.valuation_entries; DELETE FROM inventory.movement_lines; DELETE FROM inventory.stock_movements;");
            await db.Database.MigrateAsync("20261201125657_M29_ApArCompleteness");
            await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand("SELECT to_regclass('inventory.inventory_adjustments') IS NULL AND to_regclass('inventory.inventory_transfer_orders') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);

            await db.Database.MigrateAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = 'inventory'
                  AND c.relname IN ('inventory_adjustments', 'stock_counts', 'inventory_transfer_orders')
                  AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(3L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
        }
    }
}
