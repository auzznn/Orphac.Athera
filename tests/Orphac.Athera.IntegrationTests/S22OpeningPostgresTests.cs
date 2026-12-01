using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Tax;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S22OpeningPostgresTests
{
    [Fact]
    public async Task S22_ApproveOpenItemsRollbackAndReconcileBeforeGoLive()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        var partner = Guid.NewGuid();
        var bank = Guid.NewGuid();
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE platform.legal_entities SET operational_status = 'CUTOVER' WHERE legal_entity_id = {w.EntityA1Id}");
            var reviewer = await db.Users.Where(u => u.Email == w.ApproverEmail).Select(u => u.Id).SingleAsync();
            foreach (var (actor, permission) in new[] { (w.ControllerId, PermissionCodes.FinanceOpeningPrepare),
                (w.ControllerId, PermissionCodes.FinanceOpeningApprove), (reviewer, PermissionCodes.FinanceOpeningApprove), (reviewer, PermissionCodes.ApApprove) })
                db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, actor, permission, now, null, now));
            var clearing = await db.AccountMappings.SingleAsync(m => m.LegalEntityId == w.EntityA1Id && m.PurposeCode == GlMappingPurposes.BankOutboundClearing);
            db.BankAccounts.Add(BankAccount.Create(bank, w.TenantAId, w.EntityA1Id, "CUTOVER-BANK", "Demo Bank", null,
                "1234567890", "PT Testing", "IDR", w.CashId, clearing.AccountId, w.ControllerId, now));
            db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, GlMappingPurposes.BankMainOperating,
                await db.GlAccounts.SingleAsync(a => a.AccountId == w.CashId), "Cash", w.ControllerId, now));
            db.Partners.Add(Partner.Create(partner, w.TenantAId, "CUTOVER", "Historical partner", "Historical partner", true, true, null, "UNKNOWN", "ALL_ENTITIES", now));
            db.ApprovalPolicies.Add(ApprovalPolicy.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id,
                ApPolicyDefaults.SupplierBillApprovalPolicyCode, "Approval", true, false, now));
            await db.SaveChangesAsync();
        }
        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var reviewerClient = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(preparer, W.Password);
        await W.CreateYearAsync(preparer, w, 2026);
        var url = W.Finance(w) + "/opening";
        async Task<string> Submit(string area, object[] lines)
        {
            var create = await preparer.PostAsJsonAsync(url + "/runs", new { area });
            Assert.True(create.IsSuccessStatusCode, await create.Content.ReadAsStringAsync());
            var id = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("runId").GetGuid();
            var run = $"{url}/runs/{id}";
            var edit = await preparer.PutAsJsonAsync(run + "/lines", lines);
            Assert.True(edit.IsSuccessStatusCode, await edit.Content.ReadAsStringAsync());
            var submit = await preparer.PostAsync(run + "/submit", null);
            Assert.True(submit.IsSuccessStatusCode, await submit.Content.ReadAsStringAsync());
            return run;
        }
        var bad = await Submit("GL", [new { accountId = w.CashId, debitAmount = 733m }, new { accountId = w.A2CashId, debitAmount = 1m }]);
        Assert.Equal(HttpStatusCode.Forbidden, (await preparer.PostAsync(bad + "/approve", null)).StatusCode);
        var unverified = await reviewerClient.PostAsync(bad + "/approve", null);
        Assert.Contains("step_up_required", await unverified.Content.ReadAsStringAsync());
        await TestAuthFlow.StepUpWithPasswordAsync(reviewerClient, W.Password);
        var failed = await reviewerClient.PostAsync(bad + "/approve", null);
        Assert.Equal(HttpStatusCode.NotFound, failed.StatusCode);
        await using (var db = fx.CreateMigratorDbContext())
            Assert.False(await db.JournalEntries.AnyAsync(j => j.SourceModule == GlSourceModules.OpeningBalance));
        Assert.True((await reviewerClient.PostAsJsonAsync(bad + "/reject", new { note = "Wrong account" })).IsSuccessStatusCode);
        foreach (var area in new[] { "AR", "AP" })
        {
            var run = await Submit(area, [new { partnerId = partner, externalReference = "HIST-" + area,
                documentDate = "2025-11-01", dueDate = "2025-12-01", amount = 275.50m }]);
            var approved = await Task.WhenAll(reviewerClient.PostAsync(run + "/approve", null), reviewerClient.PostAsync(run + "/approve", null));
            foreach (var response in approved) Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        }
        Assert.Equal(HttpStatusCode.Conflict, (await reviewerClient.PostAsync(url + "/go-live", null)).StatusCode);
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(275.50m, (await db.PayableItems.SingleAsync()).RemainingOpenAmount);
            Assert.Equal(275.50m, (await db.CustomerReceivables.SingleAsync()).OpenAmount);
            Assert.Equal(2, await db.JournalEntries.CountAsync(j => j.SourceModule == GlSourceModules.OpeningBalance));
        }
        var reviewed = await reviewerClient.PostAsJsonAsync(url + "/match-policy/review", new { note = "Verified exact-match policy" });
        Assert.True(reviewed.IsSuccessStatusCode, await reviewed.Content.ReadAsStringAsync());
        var live = await reviewerClient.PostAsync(url + "/go-live", null);
        Assert.True(live.IsSuccessStatusCode, await live.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await preparer.PostAsJsonAsync(url + "/runs", new { area = "GL" })).StatusCode);
        var date = new DateOnly(2026, 1, 3);
        var entityUrl = $"/api/workspaces/{w.TenantAId}/entities/{w.EntityA1Id}";
        var ar = entityUrl + "/receivables";
        var imported = await preparer.PostAsJsonAsync(ar + "/bank-statements/import", new ImportInboundBankStatementRequest(bank,
            "CUTOVER-STMT", date, 0m, 275.50m, "ValueDate,Direction,Amount,BankReference,Counterparty,Description\n2026-01-03,CREDIT,275.50,REF-OPEN,Historical partner,Settlement"));
        Assert.True(imported.IsSuccessStatusCode, await imported.Content.ReadAsStringAsync());
        Guid payableId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            var creditLine = await db.BankStatementLines.SingleAsync();
            var receivable = await db.CustomerReceivables.SingleAsync();
            var received = await preparer.PostAsJsonAsync(ar + "/receipts", new ConfirmCustomerReceiptRequest(creditLine.BankStatementLineId,
                partner, date, "s22-inbound", null, [new ReceiptAllocationLineRequest(receivable.ReceivableId, 275.50m)]));
            Assert.True(received.IsSuccessStatusCode, await received.Content.ReadAsStringAsync());
            payableId = (await db.PayableItems.SingleAsync()).PayableItemId;
        }
        var payments = entityUrl + "/payments";
        var proposal = await preparer.PostAsJsonAsync(payments, new CreateSupplierPaymentProposalRequest(bank, partner,
            "Demo Bank", "111222333", "Historical partner", PaymentMethods.BankTransferIdr, date, "Settlement",
            [new PaymentAllocationInputRequest(payableId, 275.50m, null)]));
        Assert.True(proposal.IsSuccessStatusCode, await proposal.Content.ReadAsStringAsync());
        var payment = (await proposal.Content.ReadFromJsonAsync<SupplierPaymentDetailResponse>())!.Payment;
        var paymentUrl = $"{payments}/{payment.SupplierPaymentId}";
        Assert.True((await preparer.PostAsJsonAsync(paymentUrl + "/simulate-file", new SimulatePaymentInstructionRequest(null))).IsSuccessStatusCode);
        Assert.True((await preparer.PostAsJsonAsync(paymentUrl + "/submit", new { })).IsSuccessStatusCode);
        var released = await reviewerClient.PostAsJsonAsync(paymentUrl + "/release", new ReleaseSupplierPaymentRequest(date, "SYNTHETIC-RELEASE", "s22-release"));
        Assert.True(released.IsSuccessStatusCode, await released.Content.ReadAsStringAsync());
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(0m, (await db.CustomerReceivables.SingleAsync()).OpenAmount);
            Assert.Equal(0m, (await db.PayableItems.SingleAsync()).RemainingOpenAmount);
        }
        // Verify opening AR invoices are excluded from Posted Revenue in billing overview.
        var billingOverview = await preparer.GetFromJsonAsync<BillingOverviewResponse>(entityUrl + "/billing/overview", TestAuthFlow.JsonOptions);
        Assert.NotNull(billingOverview);
        Assert.Equal(0m, billingOverview.Stats.PostedRevenueNetTotal);
        await using var connection = new NpgsqlConnection(fx.RuntimeConnectionString);
        await connection.OpenAsync();
        await using var count = new NpgsqlCommand("SELECT count(*) FROM opening.opening_runs", connection);
        Assert.Equal(0L, await count.ExecuteScalarAsync());
    }

    [Fact]
    public async Task S22_CutoverAndOpeningEquityGuards_TaxAttestationAndRlsInsertOnly()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        var taxCodeId = Guid.NewGuid();
        Guid reviewerId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE platform.legal_entities SET operational_status = 'CUTOVER' WHERE legal_entity_id = {w.EntityA1Id}");
            reviewerId = await db.Users.Where(u => u.Email == w.ApproverEmail).Select(u => u.Id).SingleAsync();
            foreach (var (actor, perm) in new[]
            {
                (w.ControllerId, PermissionCodes.FinanceOpeningPrepare),
                (reviewerId, PermissionCodes.FinanceOpeningApprove),
                (reviewerId, PermissionCodes.FinanceTaxManage),
                (reviewerId, PermissionCodes.ApApprove)
            })
            {
                db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, actor, perm, now, null, now));
            }

            db.TaxCodes.Add(TaxCode.Create(taxCodeId, w.TenantAId, w.EntityA1Id, "PPN-11-UNATT", "PPN 11% Unattested",
                TaxFamilies.Ppn, TaxDirections.Output, TaxTreatmentClasses.StandardTaxable, 11m, 1, 1,
                false, false, null, new DateOnly(2025, 1, 1), null, TaxReviewStatuses.UnreviewedConfigurable, "Pending", now));
            db.ApprovalPolicies.Add(ApprovalPolicy.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id,
                ApPolicyDefaults.SupplierBillApprovalPolicyCode, "Approval", true, false, now));
            await db.SaveChangesAsync();
        }

        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var reviewer = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await W.CreateYearAsync(preparer, w, 2026);
        var url = W.Finance(w) + "/opening";

        // 1. Operational posting refused while entity is in CUTOVER.
        await using (var db = fx.CreateMigratorDbContext())
        {
            var outcome = await GlPostingKernel.PostJournalAsync(db,
                W.Command(w, new DateOnly(2026, 1, 5), "TEST_OPS", "s22:cutover-block",
                    (w.CashId, 100m, 0m), (w.RevenueId, 0m, 100m)), CancellationToken.None);
            Assert.False(outcome.Succeeded);
            Assert.Equal(409, outcome.FailureHttpStatus);
            Assert.Equal("entity_in_cutover", outcome.ErrorCode);
        }

        // 2. Post one GL opening run to create account 3300 and verify tax attestation blocks go-live.
        var create = await preparer.PostAsJsonAsync(url + "/runs", new { area = "GL" });
        Assert.True(create.IsSuccessStatusCode, await create.Content.ReadAsStringAsync());
        var runId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("runId").GetGuid();
        Assert.True((await preparer.PutAsJsonAsync($"{url}/runs/{runId}/lines",
            new[] { new { accountId = w.CashId, debitAmount = 500m } })).IsSuccessStatusCode);
        Assert.True((await preparer.PostAsync($"{url}/runs/{runId}/submit", null)).IsSuccessStatusCode);
        await TestAuthFlow.StepUpWithPasswordAsync(reviewer, W.Password);
        Assert.True((await reviewer.PostAsync($"{url}/runs/{runId}/approve", null)).IsSuccessStatusCode);
        Assert.True((await reviewer.PostAsJsonAsync(url + "/match-policy/review", new { note = "Exact match reviewed" })).IsSuccessStatusCode);

        var blockedGoLive = await reviewer.PostAsync(url + "/go-live", null);
        Assert.Equal(HttpStatusCode.Conflict, blockedGoLive.StatusCode);
        Assert.Contains("tax", await blockedGoLive.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        // Attest active tax code -> go-live now succeeds.
        var attest = await reviewer.PostAsJsonAsync($"{url}/tax-codes/{taxCodeId}/attest", new { note = "Advisor memo 2026-12" });
        Assert.True(attest.IsSuccessStatusCode, await attest.Content.ReadAsStringAsync());
        var goLive = await reviewer.PostAsync(url + "/go-live", null);
        Assert.True(goLive.IsSuccessStatusCode, await goLive.Content.ReadAsStringAsync());

        // 3. Account 3300 stays reserved after go-live for non-opening postings.
        await using (var db = fx.CreateMigratorDbContext())
        {
            var equity3300 = await db.GlAccounts.SingleAsync(a => a.LegalEntityId == w.EntityA1Id && a.AccountCode == OpeningBalanceService.OpeningEquityAccountCode);
            var outcome = await GlPostingKernel.PostJournalAsync(db,
                W.Command(w, new DateOnly(2026, 1, 6), "TEST_OPS", "s22:equity-3300-block",
                    (w.CashId, 100m, 0m), (equity3300.AccountId, 0m, 100m)), CancellationToken.None);
            Assert.False(outcome.Succeeded);
            Assert.Equal(409, outcome.FailureHttpStatus);
            Assert.Equal("opening_equity_reserved", outcome.ErrorCode);
        }

        // 4. RLS negative without tenant context + insert-only enforcement on tax.tax_code_attestations for athera_app.
        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        foreach (var table in new[] { "opening.opening_runs", "opening.opening_run_lines", "tax.tax_code_attestations" })
        {
            await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table}", conn);
            Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }

        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using (var setTenant = new NpgsqlCommand($"SELECT set_config('app.tenant_id', '{w.TenantAId:D}', true)", conn, tx))
                await setTenant.ExecuteNonQueryAsync();
            var updateEx = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var upd = new NpgsqlCommand("UPDATE tax.tax_code_attestations SET note = 'tampered'", conn, tx);
                await upd.ExecuteNonQueryAsync();
            });
            Assert.Equal("42501", updateEx.SqlState);
            await tx.RollbackAsync();
        }
        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using (var setTenant = new NpgsqlCommand($"SELECT set_config('app.tenant_id', '{w.TenantAId:D}', true)", conn, tx))
                await setTenant.ExecuteNonQueryAsync();
            var deleteEx = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var del = new NpgsqlCommand("DELETE FROM tax.tax_code_attestations", conn, tx);
                await del.ExecuteNonQueryAsync();
            });
            Assert.Equal("42501", deleteEx.SqlState);
            await tx.RollbackAsync();
        }
    }

    [Fact]
    public async Task S22_M26AndM27DownAndUpRoundTripPreservesLiveBackfillAndRls()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        await W.CreateYearAsync(controller, w, 2026);
        await W.PostAsync(fx, w, new DateOnly(2026, 2, 2), (w.CashId, 50_000m, 0m), (w.RevenueId, 0m, 50_000m));

        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261130162516_M25_CloseManagement");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand("SELECT to_regclass('opening.opening_runs') IS NULL AND to_regclass('tax.tax_code_attestations') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);
        }

        await db.Database.MigrateAsync();
        var entityStatus = await db.LegalEntities.Where(e => e.LegalEntityId == w.EntityA1Id).Select(e => e.OperationalStatus).SingleAsync();
        Assert.Equal("LIVE", entityStatus);
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE ((n.nspname = 'opening' AND c.relname IN ('opening_runs', 'opening_run_lines'))
                    OR (n.nspname = 'tax' AND c.relname = 'tax_code_attestations'))
                  AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(3L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
            await using var usage = new NpgsqlCommand("SELECT has_schema_privilege('athera_app', 'opening', 'USAGE')", conn);
            Assert.True((bool)(await usage.ExecuteScalarAsync())!);
        }
    }
}
