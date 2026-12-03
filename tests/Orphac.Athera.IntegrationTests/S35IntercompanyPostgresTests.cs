using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Procurement;
using Orphac.Athera.Modules.Sales;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S35IntercompanyPostgresTests
{
    [Fact]
    public async Task S35_PG_01_PostingRollsBackBothSidesOnSecondSideFailureAndReplaysOnlyOnce()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var w = await W.SeedWorldAsync(fixture);
        var (date, latestEntity) = await SeedControls(fixture, w);
        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, w.ControllerEmail, W.Password);
        using var reviewer = await TestAuthFlow.SignInAsync(api, w.ApproverEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(maker, W.Password);
        var route = W.Finance(w) + "/intercompany";
        var departmentId = Guid.NewGuid();
        await using (var db = fixture.CreateMigratorDbContext())
        {
            db.DimensionValues.Add(DimensionValue.Create(departmentId, w.TenantAId, DimensionTypes.Department,
                "S35", "Shared operations", null, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
        }
        var input = new IntercompanyJournalInput(Guid.NewGuid(), w.EntityA1Id, w.EntityA2Id, w.RevenueId, w.A2RevenueId,
            date, "IDR", 125.2301m, "Shared operating allocation", departmentId, null);
        using var created = await maker.PostAsJsonAsync(route + "/journals", input);
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var approval = $"{route}/journals/{input.RequestId:D}/approve";
        using var staleAuth = await reviewer.PostAsync(approval, null);
        Assert.Contains("step_up_required", await staleAuth.Content.ReadAsStringAsync());
        await TestAuthFlow.StepUpWithPasswordAsync(reviewer, W.Password);
        using var oneGrant = await reviewer.PostAsync(approval, null);
        Assert.True(oneGrant.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);
        using var own = await maker.PostAsync(approval, null);
        Assert.Equal(HttpStatusCode.Forbidden, own.StatusCode);
        Assert.Contains("intercompany_independent_approver_required", await own.Content.ReadAsStringAsync());

        await using (var db = fixture.CreateMigratorDbContext())
        {
            var now = DateTimeOffset.UtcNow.AddMinutes(-1);
            var reviewerId = await db.EntityAccessGrants.Where(g => g.TenantId == w.TenantAId
                && g.LegalEntityId == w.EntityA1Id && g.PermissionCode == PermissionCodes.FinanceJournalApprove
                && g.UserId != w.ControllerId).Select(g => g.UserId).SingleAsync();
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, w.EntityA2Id, reviewerId,
                PermissionCodes.FinanceJournalApprove, now, null, now));
            var last = await db.FinancialPeriods.SingleAsync(p => p.LegalEntityId == latestEntity);
            last.SetSoftLocks(false, false, true, now);
            await db.SaveChangesAsync();
        }

        using var failed = await reviewer.PostAsync(approval, null);
        Assert.Equal(HttpStatusCode.Conflict, failed.StatusCode);
        Assert.Contains("period_soft_locked", await failed.Content.ReadAsStringAsync());
        await using (var db = fixture.CreateMigratorDbContext())
        {
            Assert.Equal(0, await db.JournalEntries.CountAsync(j => j.SourceModule == GlSourceModules.Intercompany));
            Assert.Equal(0, await db.OutboxMessages.CountAsync(x => x.Topic == "finance.intercompany.journal_posted.v1"));
            var last = await db.FinancialPeriods.SingleAsync(p => p.LegalEntityId == latestEntity);
            last.SetSoftLocks(false, false, false, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        var replays = await Task.WhenAll(reviewer.PostAsync(approval, null), reviewer.PostAsync(approval, null));
        foreach (var response in replays)
        {
            using (response) Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        }
        await using (var db = fixture.CreateMigratorDbContext())
        {
            var journals = await db.JournalEntries.Where(j => j.SourceModule == GlSourceModules.Intercompany).ToArrayAsync();
            Assert.Equal(2, journals.Length);
            Assert.Equal(2, journals.Select(j => j.LegalEntityId).Distinct().Count());
            Assert.All(journals, j =>
            {
                Assert.Equal(125.2301m, j.TotalDebit);
                Assert.Equal(j.TotalDebit, j.TotalCredit);
            });
            Assert.Equal(2, await db.OutboxMessages.CountAsync(x => x.Topic == "finance.intercompany.journal_posted.v1"));
            var department = await db.DimensionValues.SingleAsync(d => d.DimensionValueId == departmentId);
            department.Update(department.Name, null, "INACTIVE", DateTimeOffset.UtcNow);
            var entity = await db.LegalEntities.SingleAsync(e => e.LegalEntityId == w.EntityA2Id);
            entity.SetRequireDepartmentOnPnl(true, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        var correctionId = Guid.NewGuid();
        using var correction = await maker.PostAsJsonAsync($"{route}/journals/{input.RequestId:D}/corrections",
            new ReportsEndpoints.IntercompanyCorrectionInput(correctionId, date.AddDays(1), "Reverse erroneous allocation"));
        Assert.True(correction.IsSuccessStatusCode, await correction.Content.ReadAsStringAsync());
        using var corrected = await reviewer.PostAsync($"{route}/journals/{correctionId:D}/approve", null);
        Assert.True(corrected.IsSuccessStatusCode, await corrected.Content.ReadAsStringAsync());
        await using var final = fixture.CreateMigratorDbContext();
        Assert.Equal(2, await final.JournalEntries.CountAsync(j => j.SourceModule == GlSourceModules.Intercompany && j.ReversalOfJournalId != null));
        Assert.Equal(2, await final.JournalLines.CountAsync(l => l.DepartmentId == departmentId));
        Assert.Equal(0, await W.ProjectionMismatchCountAsync(fixture));
        using var missingDepartment = await maker.PostAsJsonAsync(route + "/journals", input with { RequestId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, missingDepartment.StatusCode);
        Assert.Contains("department_required_on_pnl", await missingDepartment.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task S35_PG_02_HierarchyRejectsCyclesAndTenantSelectorsAndUsesForcedRls()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var w = await W.SeedWorldAsync(fixture);
        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, w.ControllerEmail, W.Password);
        using var reviewer = await TestAuthFlow.SignInAsync(api, w.ApproverEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(maker, W.Password);
        var child = W.Finance(w, w.EntityA2Id) + "/intercompany";
        var parent = W.Finance(w) + "/intercompany";
        using var linked = await maker.PostAsJsonAsync(child + "/hierarchy", new ReportsEndpoints.IntercompanyHierarchyInput(w.EntityA1Id));
        Assert.True(linked.IsSuccessStatusCode, await linked.Content.ReadAsStringAsync());
        using var cycle = await maker.PostAsJsonAsync(parent + "/hierarchy", new ReportsEndpoints.IntercompanyHierarchyInput(w.EntityA2Id));
        Assert.Equal(HttpStatusCode.Conflict, cycle.StatusCode);
        using var hostile = await maker.PostAsJsonAsync(parent + "/hierarchy", new ReportsEndpoints.IntercompanyHierarchyInput(w.EntityB1Id));
        Assert.Equal(HttpStatusCode.NotFound, hostile.StatusCode);
        var limited = await reviewer.GetFromJsonAsync<IntercompanyRegister>(parent, TestAuthFlow.JsonOptions);
        Assert.Empty(limited!.Hierarchy);
        var visible = await maker.GetFromJsonAsync<IntercompanyRegister>(parent, TestAuthFlow.JsonOptions);
        Assert.Single(visible!.Hierarchy);

        await using var runtime = new NpgsqlConnection(fixture.RuntimeConnectionString);
        await runtime.OpenAsync();
        await using (var count = new NpgsqlCommand("SELECT count(*) FROM intercompany.entity_hierarchy", runtime))
            Assert.Equal(0L, await count.ExecuteScalarAsync());
        await using var tx = await runtime.BeginTransactionAsync();
        await using (var scope = new NpgsqlCommand("SELECT set_config('app.tenant_id', $1, true), set_config('app.actor_user_id', $2, true)", runtime, tx))
        {
            scope.Parameters.AddWithValue(w.TenantBId.ToString("D"));
            scope.Parameters.AddWithValue(w.ControllerId.ToString("D"));
            await scope.ExecuteNonQueryAsync();
        }
        await using (var count = new NpgsqlCommand("SELECT count(*) FROM intercompany.entity_hierarchy", runtime, tx))
            Assert.Equal(0L, await count.ExecuteScalarAsync());
        await using var insert = new NpgsqlCommand("""
            INSERT INTO intercompany.entity_hierarchy (tenant_id, child_entity_id, parent_entity_id, created_by_user_id, created_at_utc)
            VALUES ($1, $2, $3, $4, now())
            """, runtime, tx);
        insert.Parameters.AddWithValue(w.TenantAId);
        insert.Parameters.AddWithValue(w.EntityA1Id);
        insert.Parameters.AddWithValue(w.EntityA2Id);
        insert.Parameters.AddWithValue(w.ControllerId);
        var refused = await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, refused.SqlState);
    }

    [Fact]
    public async Task S35_PG_06_RegisterCanReachOlderJournalPairs()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var w = await W.SeedWorldAsync(fixture);
        var (date, _) = await SeedControls(fixture, w);
        var oldest = Guid.NewGuid();
        await using (var db = fixture.CreateMigratorDbContext())
        {
            var mappings = await db.AccountMappings.Where(m => m.TenantId == w.TenantAId
                && (m.PurposeCode == GlMappingPurposes.IntercompanyDueFrom || m.PurposeCode == GlMappingPurposes.IntercompanyDueTo))
                .ToDictionaryAsync(m => m.PurposeCode);
            var now = DateTimeOffset.UtcNow;
            db.AddRange(Enumerable.Range(0, 101).Select(i => new IntercompanyJournalRequest
            {
                TenantId = w.TenantAId, RequestId = i == 0 ? oldest : Guid.NewGuid(),
                ReceivableEntityId = w.EntityA1Id, PayableEntityId = w.EntityA2Id,
                ReceivableOffsetAccountId = w.RevenueId, PayableOffsetAccountId = w.A2RevenueId,
                DueFromAccountId = mappings[GlMappingPurposes.IntercompanyDueFrom].AccountId,
                DueToAccountId = mappings[GlMappingPurposes.IntercompanyDueTo].AccountId,
                PostingDate = date, TransactionCurrency = "IDR", TransactionAmount = 25m,
                ReceivableFunctionalCurrency = "IDR", PayableFunctionalCurrency = "IDR", ReceivableRate = 1m, PayableRate = 1m,
                Reason = "Allocation", PreparedByUserId = w.ControllerId, PreparedAtUtc = now.AddSeconds(i)
            }));
            await db.SaveChangesAsync();
        }
        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, w.ControllerEmail, W.Password);
        var route = W.Finance(w) + "/intercompany";
        var first = await maker.GetFromJsonAsync<IntercompanyRegister>(route + "?page=1&pageSize=100", TestAuthFlow.JsonOptions);
        Assert.Equal(100, first!.Journals.Length);
        Assert.DoesNotContain(first.Journals, j => j.RequestId == oldest);
        var second = await maker.GetFromJsonAsync<IntercompanyRegister>(route + "?page=2&pageSize=100", TestAuthFlow.JsonOptions);
        Assert.Equal(oldest, Assert.Single(second!.Journals).RequestId);
    }

    [Fact]
    public async Task S35_PG_05_InactiveMappingReturnsConflictAtPreparation()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var w = await W.SeedWorldAsync(fixture);
        var (date, _) = await SeedControls(fixture, w);
        await using (var db = fixture.CreateMigratorDbContext())
        {
            var account = await db.GlAccounts.SingleAsync(a => a.LegalEntityId == w.EntityA2Id
                && a.AccountCategory == GlAccountCategories.IntercompanyDueTo);
            account.Deactivate(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }
        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, w.ControllerEmail, W.Password);
        using var response = await maker.PostAsJsonAsync(W.Finance(w) + "/intercompany/journals",
            new IntercompanyJournalInput(Guid.NewGuid(), w.EntityA1Id, w.EntityA2Id, w.RevenueId, w.A2RevenueId,
                date, "IDR", 125m, "Shared allocation", null, null));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("intercompany_mapping_invalid", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task S35_PG_03_EmptyMigrationRoundTripPreservesPreviousSchema()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        await using var db = fixture.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261202054130_M39_Recognition");
        Assert.DoesNotContain(await db.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_M40_Intercompany", StringComparison.Ordinal));
        await db.Database.MigrateAsync();
        Assert.Contains(await db.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_M40_Intercompany", StringComparison.Ordinal));
    }

    private static async Task<(DateOnly Date, Guid LatestEntity)> SeedControls(PostgresTestDatabaseFixture fixture, W.World w)
    {
        await using var db = fixture.CreateMigratorDbContext();
        var when = DateTimeOffset.UtcNow.AddMinutes(-1);
        var date = new DateOnly(2026, 1, 7);
        foreach (var entity in new[] { w.EntityA1Id, w.EntityA2Id })
        {
            db.FinancialPeriods.Add(FinancialPeriod.Create(Guid.NewGuid(), w.TenantAId, entity, "2026-01", 2026, 1,
                new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), FinancialPeriodStatuses.Open, when));
            var receivable = entity == w.EntityA1Id;
            var category = receivable ? GlAccountCategories.IntercompanyDueFrom : GlAccountCategories.IntercompanyDueTo;
            var account = GlAccount.Create(Guid.NewGuid(), w.TenantAId, entity, receivable ? "1495" : "2495",
                "Intercompany control", receivable ? GlAccountTypes.Asset : GlAccountTypes.Liability, category, null, true, true, when);
            db.GlAccounts.Add(account);
            db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), w.TenantAId, entity, category, account, null, w.ControllerId, when));
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, entity, w.ControllerId,
                PermissionCodes.FinanceJournalApprove, when, null, when));
        }
        await db.SaveChangesAsync();
        return (date, new[] { w.EntityA1Id, w.EntityA2Id }.Max());
    }

    [Fact]
    public async Task S35_PG_04_OrdersLinkOnlyMatchingApprovedRevisionsOnce()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var w = await W.SeedWorldAsync(fixture);
        var tenant = w.TenantAId;
        var buyer = w.EntityA1Id;
        var seller = w.EntityA2Id;
        var makerId = w.ControllerId;
        var now = DateTimeOffset.UtcNow.AddMinutes(-1);
        var date = new DateOnly(2026, 1, 7);
        IntercompanyOrderInput input;
        await using (var db = fixture.CreateMigratorDbContext())
        {
            var buyerRegistration = await db.LegalEntities.Where(e => e.LegalEntityId == buyer).Select(e => e.TaxRegistrationNpwp).SingleAsync();
            var sellerRegistration = await db.LegalEntities.Where(e => e.LegalEntityId == seller).Select(e => e.TaxRegistrationNpwp).SingleAsync();
            var approver = await db.EntityAccessGrants.Where(g => g.TenantId == tenant && g.PermissionCode == PermissionCodes.FinanceJournalApprove)
                .Select(g => g.UserId).SingleAsync();
            var supplier = Partner.Create(Guid.NewGuid(), tenant, "IC-SUP", "Intercompany seller", "Seller", true, false,
                sellerRegistration, TaxPkpStatuses.NonPkp, EntityScopeModes.AllEntities, now);
            var customer = Partner.Create(Guid.NewGuid(), tenant, "IC-CUST", "Intercompany buyer", "Buyer", false, true,
                buyerRegistration, TaxPkpStatuses.NonPkp, EntityScopeModes.AllEntities, now);
            var uom = UnitOfMeasure.Create(Guid.NewGuid(), tenant, "PCS", "Pieces", 0, now);
            var item = Item.Create(Guid.NewGuid(), tenant, "IC-ITEM", "Matched item", ItemKinds.StockedGood,
                uom.UomId, uom.UomId, uom.UomId, EntityScopeModes.AllEntities, now);
            db.AddRange(supplier, customer, uom, item,
                ApprovalPolicy.Create(Guid.NewGuid(), tenant, buyer, PurchaseOrderWorkflowService.PoApprovalPolicyCode, "PO", true, false, now),
                ApprovalPolicy.Create(Guid.NewGuid(), tenant, seller, SalesPolicyDefaults.SalesOrderApprovalPolicyCode, "SO", true, false, now),
                DeliveryTolerancePolicy.CreateSafeDefault(Guid.NewGuid(), tenant, buyer, "EXACT_SAFE", "Exact quantity", 0m, 0m, false, true, now),
                EntityAccessGrant.Create(Guid.NewGuid(), tenant, buyer, makerId, PermissionCodes.ProcurementRead, now, null, now),
                EntityAccessGrant.Create(Guid.NewGuid(), tenant, seller, makerId, PermissionCodes.SalesRead, now, null, now));
            await db.SaveChangesAsync();
            await using var tx = await db.Database.BeginTransactionAsync();
            var po = await PurchaseOrderWorkflowService.CreateDraftAsync(db, new(tenant, buyer, "IDR", "IDR", supplier.PartnerId,
                date, null, "Buyer depot", 30, null, null, [new(null, item.ItemId, uom.UomId, 2m, 25m, null)], makerId, now), default);
            Assert.True(po.Succeeded, po.ErrorDetail);
            var so = await SalesOrderCoordinator.CreateDraftAsync(db, new(tenant, seller, "IDR", "IDR", customer.PartnerId,
                date, null, "Buyer depot", 30, null, false, null, [new(null, item.ItemId, uom.UomId, 2m, 25m)], makerId, now), default);
            Assert.True(so.Succeeded, so.ErrorDetail);
            input = new(Guid.NewGuid(), buyer, seller, po.PurchaseOrder!.PurchaseOrderId, po.Revision!.RevisionId,
                so.SalesOrder!.SalesOrderId, so.Revision!.RevisionId);
            var poSubmitted = await PurchaseOrderWorkflowService.SubmitRevisionAsync(db, new(tenant, buyer, input.PurchaseOrderId,
                input.PurchaseRevisionId, null, makerId, now), default);
            Assert.True(poSubmitted.Succeeded, poSubmitted.ErrorDetail);
            var poApproved = await PurchaseOrderWorkflowService.DecideRevisionAsync(db, new(tenant, buyer, input.PurchaseOrderId,
                input.PurchaseRevisionId, ApprovalDecisions.Approved, "Accepted", approver, now), default);
            Assert.True(poApproved.Succeeded, poApproved.ErrorDetail);
            await tx.CommitAsync();
        }
        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, w.ControllerEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(maker, W.Password);
        var route = W.Finance(w) + "/intercompany/orders";
        using var notApproved = await maker.PostAsJsonAsync(route, input);
        Assert.Equal(HttpStatusCode.NotFound, notApproved.StatusCode);

        await using (var db = fixture.CreateMigratorDbContext())
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var approver = await db.EntityAccessGrants.Where(g => g.TenantId == tenant && g.PermissionCode == PermissionCodes.FinanceJournalApprove)
                .Select(g => g.UserId).SingleAsync();
            var submitted = await SalesOrderCoordinator.SubmitRevisionAsync(db, new(tenant, seller, input.SalesOrderId,
                input.SalesRevisionId, makerId, now), default);
            Assert.True(submitted.Succeeded, submitted.ErrorDetail);
            var approved = await SalesOrderCoordinator.DecideRevisionAsync(db, new(tenant, seller, input.SalesOrderId,
                input.SalesRevisionId, ApprovalDecisions.Approved, "Accepted", null, approver, now), default);
            Assert.True(approved.Succeeded, approved.ErrorDetail);
            var pinned = await db.SalesOrders.SingleAsync(o => o.SalesOrderId == input.SalesOrderId);
            for (var i = 0; i < 100; i++)
            {
                var newer = SalesOrder.CreateDraft(Guid.NewGuid(), tenant, seller, $"NEWER-{i:D3}", pinned.CustomerPartnerId,
                    "IDR", "IDR", date, null, "Buyer depot", 30, null, makerId, now.AddMinutes(1));
                newer.ApplyRevisionDecision(Guid.NewGuid(), 1, true, $"SO-NEWER-{i:D3}", pinned.CustomerPartnerId,
                    date, null, "Buyer depot", 30, null, now.AddMinutes(1));
                db.SalesOrders.Add(newer);
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        var salesRoute = $"/api/workspaces/{tenant:D}/entities/{seller:D}/sales-orders?status=APPROVED";
        var newest = await maker.GetFromJsonAsync<Orphac.Athera.Api.Contracts.SalesOrderListResponse>(salesRoute, TestAuthFlow.JsonOptions);
        Assert.Equal(100, newest!.Items.Count);
        Assert.DoesNotContain(newest.Items, x => x.SalesOrderId == input.SalesOrderId);
        var orderNumber = await usingOrderNumber();
        var found = await maker.GetFromJsonAsync<Orphac.Athera.Api.Contracts.SalesOrderListResponse>(
            salesRoute + $"&search={Uri.EscapeDataString(orderNumber)}", TestAuthFlow.JsonOptions);
        Assert.Equal(input.SalesOrderId, Assert.Single(found!.Items).SalesOrderId);
        using var linked = await maker.PostAsJsonAsync(route, input);
        Assert.True(linked.IsSuccessStatusCode, await linked.Content.ReadAsStringAsync());
        using var replayed = await maker.PostAsJsonAsync(route, input);
        Assert.True(replayed.IsSuccessStatusCode, await replayed.Content.ReadAsStringAsync());
        using var duplicate = await maker.PostAsJsonAsync(route, input with { PairId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var register = await maker.GetFromJsonAsync<IntercompanyRegister>(W.Finance(w) + "/intercompany", TestAuthFlow.JsonOptions);
        var pair = Assert.Single(register!.Orders);
        Assert.Equal(input.PurchaseRevisionId, pair.PurchaseRevisionId);
        Assert.Equal(input.SalesRevisionId, pair.SalesRevisionId);
        Assert.Equal(1, pair.PurchaseRevisionNumber);
        Assert.Equal(1, pair.SalesRevisionNumber);
        Assert.False(string.IsNullOrWhiteSpace(pair.PurchaseOrderNumber));
        Assert.Equal(orderNumber, pair.SalesOrderNumber);

        await RevokeReadAsync(seller, PermissionCodes.SalesRead);
        var buyerOnly = Assert.Single((await maker.GetFromJsonAsync<IntercompanyRegister>(
            W.Finance(w) + "/intercompany", TestAuthFlow.JsonOptions))!.Orders);
        Assert.Equal(pair.PurchaseOrderNumber, buyerOnly.PurchaseOrderNumber);
        Assert.Null(buyerOnly.SalesOrderNumber);
        Assert.Null(buyerOnly.SalesRevisionNumber);
        Assert.Equal(pair.SalesRevisionId, buyerOnly.SalesRevisionId);

        await RevokeReadAsync(buyer, PermissionCodes.ProcurementRead);
        var financeOnly = Assert.Single((await maker.GetFromJsonAsync<IntercompanyRegister>(
            W.Finance(w) + "/intercompany", TestAuthFlow.JsonOptions))!.Orders);
        Assert.Null(financeOnly.PurchaseOrderNumber);
        Assert.Null(financeOnly.PurchaseRevisionNumber);
        Assert.Equal(pair.PurchaseRevisionId, financeOnly.PurchaseRevisionId);

        async Task RevokeReadAsync(Guid entity, string permission)
        {
            await using var db = fixture.CreateMigratorDbContext();
            var grant = await db.EntityAccessGrants.SingleAsync(g => g.TenantId == tenant && g.LegalEntityId == entity
                && g.UserId == makerId && g.PermissionCode == permission);
            grant.Revoke(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        async Task<string> usingOrderNumber()
        {
            await using var db = fixture.CreateMigratorDbContext();
            return (await db.SalesOrders.SingleAsync(o => o.SalesOrderId == input.SalesOrderId)).SoNumber!;
        }
    }
}
