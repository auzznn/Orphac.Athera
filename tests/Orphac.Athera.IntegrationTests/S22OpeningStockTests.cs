using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Inventory;

namespace Orphac.Athera.IntegrationTests;

public sealed partial class S09SupplierInvoicePostgresTests
{
    [Fact]
    public async Task S22_OpeningInventoryAndGrniFeedCostingAndActualSupplierBillMatching()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await SeedWorldAsync(fx, false);
        var tid = w.TenantAId;
        var eid = w.EntityA1Id;
        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        Guid warehouse;
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE platform.legal_entities SET operational_status = 'CUTOVER' WHERE legal_entity_id = {eid}");
            foreach (var (actor, perm) in new[] { (w.ProcurementOnlyId, PermissionCodes.FinanceOpeningPrepare), (w.ControllerId, PermissionCodes.FinanceOpeningApprove) })
                db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tid, eid, actor, perm, now, null, now));
            warehouse = (await InventoryAvailabilityService.EnsureDefaultWarehouseAndLocationsAsync(db, tid, eid, now, default)).DefaultWarehouse.WarehouseId;
            await db.SaveChangesAsync();
        }
        await using var factory = fx.CreateApiFactory();
        using var buyer = await TestAuthFlow.SignInAsync(factory, w.ProcurementOnlyEmail, w.Password);
        using var reviewer = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, w.Password);
        using var clerk = await TestAuthFlow.SignInAsync(factory, w.ApClerkEmail, w.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(reviewer, w.Password);
        var date = new DateOnly(2026, 11, 1);
        var (po, _, receipt) = await ReleaseDockStockAsync(buyer, reviewer, tid, eid, w.SupplierPkpId, w.ItemValveId,
            w.PcsUomId, 10, 100, date, "HIST-SJ", "s22-history");
        var scope = $"/api/workspaces/{tid}/entities/{eid}";
        var baseUrl = scope + "/finance/opening/runs";
        async Task PostOpening(string area, object line)
        {
            var create = await buyer.PostAsJsonAsync(baseUrl, new { area });
            Assert.True(create.IsSuccessStatusCode, await create.Content.ReadAsStringAsync());
            var runId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("runId").GetGuid();
            var url = $"{baseUrl}/{runId}";
            Assert.True((await buyer.PutAsJsonAsync(url + "/lines", new[] { line })).IsSuccessStatusCode);
            Assert.True((await buyer.PostAsync(url + "/submit", null)).IsSuccessStatusCode);
            var approved = await reviewer.PostAsync(url + "/approve", null);
            Assert.True(approved.IsSuccessStatusCode, await approved.Content.ReadAsStringAsync());
        }
        await PostOpening("INVENTORY", new { itemId = w.ItemValveId, warehouseId = warehouse, quantity = 5, amount = 650 });
        await PostOpening("GRNI", new { partnerId = w.SupplierPkpId, itemId = w.ItemValveId, warehouseId = warehouse,
            quantity = 10, amount = 1000, externalReference = "HIST-SJ", goodsReceiptLineId = receipt.Lines[0].GoodsReceiptLineId });
        Guid accrual;
        await using (var db = fx.CreateMigratorDbContext())
        {
            var pool = await db.ValuationPools.SingleAsync();
            Assert.Equal(1650m, pool.CarryingValueAmount);
            Assert.Equal(110m, pool.MovingAverageUnitCost);
            Assert.Equal(15m, (await db.StockPositions.SingleAsync()).TotalValuedOnHandBaseQuantity);
            var accrued = await db.ReceiptAccrualLines.SingleAsync();
            Assert.Equal(1000m, accrued.RemainingOpenLineAmount);
            accrual = accrued.ReceiptAccrualLineId;
            // The separate S22 gate test covers activation. Isolate post-cutover operational consumption here.
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE platform.legal_entities SET operational_status = 'LIVE' WHERE legal_entity_id = {eid}");
        }
        var issue = await reviewer.PostAsJsonAsync(scope + "/inventory/issues", new CreateOperationalIssueRequest(w.ItemValveId,
            null, null, 1m, date, "S22-ISSUE", "s22-issue", null));
        Assert.True(issue.IsSuccessStatusCode, await issue.Content.ReadAsStringAsync());
        Assert.Equal(110m, (await issue.Content.ReadFromJsonAsync<OperationalIssueOutcomeDto>())!.IssuedCarryingAmount);
        var bills = scope + "/payables/bills";
        var createBill = await clerk.PostAsJsonAsync(bills, new CreateSupplierBillRequest(SupplierBillTypes.PoThreeWayMatch,
            po.PurchaseOrderId, "HIST-BILL", "010.001-26.00000099", null, date, date, "IDR", 1110m, null,
            [new BillLineInputRequest(accrual, 10m, 100m, w.PpnInputId, null, null)]));
        Assert.True(createBill.IsSuccessStatusCode, await createBill.Content.ReadAsStringAsync());
        var bill = (await createBill.Content.ReadFromJsonAsync<SupplierBillDetailResponse>())!.Bill;
        var billUrl = $"{bills}/{bill.SupplierBillId}";
        Assert.True((await clerk.PostAsJsonAsync(billUrl + "/submit", new { })).IsSuccessStatusCode);
        Assert.True((await reviewer.PostAsJsonAsync(billUrl + "/decision", new DecideSupplierBillRequest("APPROVED", "Exact match", false, false, null))).IsSuccessStatusCode);
        var post = await reviewer.PostAsJsonAsync(billUrl + "/post", new PostSupplierBillRequest(date, "s22-post-bill"));
        Assert.True(post.IsSuccessStatusCode, await post.Content.ReadAsStringAsync());
        await using var verify = fx.CreateMigratorDbContext();
        Assert.Equal(0m, (await verify.ReceiptAccrualLines.SingleAsync()).RemainingOpenLineAmount);
    }
}
