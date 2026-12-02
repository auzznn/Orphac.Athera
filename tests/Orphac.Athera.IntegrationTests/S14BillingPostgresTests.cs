using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.Fulfillment;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Recognition;
using Orphac.Athera.Modules.Sales;
using Orphac.Athera.Modules.Tax;

namespace Orphac.Athera.IntegrationTests;

public sealed class S14BillingPostgresTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record S14SeedWorld(
        Guid TenantAId,
        Guid EntityA1Id,
        Guid EntityA2Id,
        Guid TenantBId,
        Guid EntityB1Id,
        Guid SalesOfficerId,
        string SalesOfficerEmail,
        Guid FinanceControllerId,
        string FinanceControllerEmail,
        Guid ProcurementOnlyId,
        string ProcurementOnlyEmail,
        Guid ForeignUserB1Id,
        string ForeignUserB1Email,
        Guid PpnOut11Id,
        Guid PpnOutExemptId,
        Guid ApprovedSoId,
        Guid DispatchedShipmentId,
        Guid DispatchedShipmentLineId,
        string Password);

    [Fact]
    public async Task S14_PG_01_ForcedRlsCrossTenantIsolationAndPostedInvoiceImmutabilityTriggers()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx);

        // Verify ENABLE + FORCE ROW LEVEL SECURITY on all 6 billing/ar tables
        await using var appConn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await appConn.OpenAsync();

        await using (var rlsCmd = appConn.CreateCommand())
        {
            rlsCmd.CommandText = """
                SELECT count(*)
                FROM pg_class c
                JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE ((n.nspname = 'billing' AND c.relname IN ('invoice_sequences', 'credit_note_sequences', 'customer_invoices', 'customer_invoice_lines'))
                    OR (n.nspname = 'ar' AND c.relname IN ('receivable_sequences', 'customer_receivables')))
                  AND c.relrowsecurity
                  AND c.relforcerowsecurity;
                """;
            Assert.Equal(6L, Convert.ToInt64(await rlsCmd.ExecuteScalarAsync()));
        }

        // Create and post one invoice in Tenant A via coordinator
        Guid postedInvoiceId;
        Guid postedLineId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var draftRes = await BillingAndReceivablesCoordinator.CreateDraftInvoiceAsync(
                db,
                new CreateCustomerInvoiceCommand(
                    world.TenantAId,
                    world.EntityA1Id,
                    world.ApprovedSoId,
                    world.PpnOut11Id,
                    new DateOnly(2026, 11, 19),
                    new DateOnly(2026, 12, 19),
                    "FP-010.001-26.00000001",
                    "s14-pg01-inv-1",
                    "Initial invoice",
                    [new BillingLineInput(world.DispatchedShipmentLineId, 2m)],
                    world.FinanceControllerId,
                    DateTimeOffset.UtcNow),
                CancellationToken.None);
            Assert.True(draftRes.Succeeded);

            var postRes = await BillingAndReceivablesCoordinator.PostInvoiceAsync(
                db,
                new PostCustomerInvoiceCommand(
                    world.TenantAId,
                    world.EntityA1Id,
                    draftRes.Value.Invoice.InvoiceId,
                    null,
                    world.FinanceControllerId,
                    DateTimeOffset.UtcNow),
                CancellationToken.None);
            Assert.True(postRes.Succeeded);
            postedInvoiceId = postRes.Value!.Invoice.InvoiceId;
            postedLineId = postRes.Value.Lines[0].InvoiceLineId;
            await tx.CommitAsync();
        }

        // 1. Missing tenant GUC sees 0 rows; Tenant B sees 0 rows
        await using (var cmdNoCtx = new NpgsqlCommand("SELECT COUNT(*) FROM billing.customer_invoices", appConn))
        {
            Assert.Equal(0L, (long)(await cmdNoCtx.ExecuteScalarAsync())!);
        }

        await using (var txB = await appConn.BeginTransactionAsync())
        {
            await using (var setB = new NpgsqlCommand("SELECT set_config('app.tenant_id', @tid, true)", appConn, txB))
            {
                setB.Parameters.AddWithValue("tid", world.TenantBId.ToString("D"));
                await setB.ExecuteNonQueryAsync();
            }

            await using (var countInvB = new NpgsqlCommand("SELECT COUNT(*) FROM billing.customer_invoices", appConn, txB))
            {
                Assert.Equal(0L, (long)(await countInvB.ExecuteScalarAsync())!);
            }

            await using (var countArB = new NpgsqlCommand("SELECT COUNT(*) FROM ar.customer_receivables", appConn, txB))
            {
                Assert.Equal(0L, (long)(await countArB.ExecuteScalarAsync())!);
            }

            await txB.RollbackAsync();
        }

        // 2. Under Tenant A as athera_app:
        //    - Updating POSTED customer_invoices fails with SQLSTATE 55000 (immutability trigger)
        //    - Updating customer_invoice_lines fails with SQLSTATE 42501 (athera_app lacks UPDATE privilege)
        await using (var txA = await appConn.BeginTransactionAsync())
        {
            await using (var setA = new NpgsqlCommand("SELECT set_config('app.tenant_id', @tid, true)", appConn, txA))
            {
                setA.Parameters.AddWithValue("tid", world.TenantAId.ToString("D"));
                await setA.ExecuteNonQueryAsync();
            }

            var pgExInv = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var upd = new NpgsqlCommand(
                    "UPDATE billing.customer_invoices SET notes = 'tampered' WHERE invoice_id = @id", appConn, txA);
                upd.Parameters.AddWithValue("id", postedInvoiceId);
                await upd.ExecuteNonQueryAsync();
            });
            Assert.Equal("55000", pgExInv.SqlState);
            await txA.RollbackAsync();
        }

        await using (var txALine = await appConn.BeginTransactionAsync())
        {
            await using (var setA = new NpgsqlCommand("SELECT set_config('app.tenant_id', @tid, true)", appConn, txALine))
            {
                setA.Parameters.AddWithValue("tid", world.TenantAId.ToString("D"));
                await setA.ExecuteNonQueryAsync();
            }

            var pgExLine = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var upd = new NpgsqlCommand(
                    "UPDATE billing.customer_invoice_lines SET billed_base_quantity = 99 WHERE invoice_line_id = @id", appConn, txALine);
                upd.Parameters.AddWithValue("id", postedLineId);
                await upd.ExecuteNonQueryAsync();
            });
            Assert.Equal("42501", pgExLine.SqlState);
            await txALine.RollbackAsync();
        }

        // 3. Even as athera_migrator, updating a posted invoice line is blocked by trigger (SQLSTATE 55000)
        await using var migConn = new NpgsqlConnection(fx.MigratorConnectionString);
        await migConn.OpenAsync();
        await using (var txMig = await migConn.BeginTransactionAsync())
        {
            var pgExMigLine = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var upd = new NpgsqlCommand(
                    "UPDATE billing.customer_invoice_lines SET billed_base_quantity = 99 WHERE invoice_line_id = @id", migConn, txMig);
                upd.Parameters.AddWithValue("id", postedLineId);
                await upd.ExecuteNonQueryAsync();
            });
            Assert.Equal("55000", pgExMigLine.SqlState);
            await txMig.RollbackAsync();
        }
    }

    [Fact]
    public async Task S14_PG_02_ConcurrentInvoicingOnSameShipmentSerializesAndPreventsDoubleBilling()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx);

        // Seeded shipment line has 4 PCS dispatched. Launch two concurrent drafts each requesting 3 PCS (total 6 > 4).
        // FOR UPDATE lock on fulfillment.shipment_lines must serialize them so exactly 1 succeeds and 1 fails with 409 billing_exceeds_shipped_capacity.
        var t1 = Task.Run(async () =>
        {
            await using var db = fx.CreateMigratorDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var res = await BillingAndReceivablesCoordinator.CreateDraftInvoiceAsync(
                db,
                new CreateCustomerInvoiceCommand(
                    world.TenantAId, world.EntityA1Id, world.ApprovedSoId, world.PpnOut11Id,
                    new DateOnly(2026, 11, 19), new DateOnly(2026, 12, 19), "FP-CONC-1", "conc-inv-1", null,
                    [new BillingLineInput(world.DispatchedShipmentLineId, 3m)],
                    world.SalesOfficerId, DateTimeOffset.UtcNow),
                CancellationToken.None);
            if (res.Succeeded) await tx.CommitAsync();
            else await tx.RollbackAsync();
            return res;
        });

        var t2 = Task.Run(async () =>
        {
            await using var db = fx.CreateMigratorDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var res = await BillingAndReceivablesCoordinator.CreateDraftInvoiceAsync(
                db,
                new CreateCustomerInvoiceCommand(
                    world.TenantAId, world.EntityA1Id, world.ApprovedSoId, world.PpnOut11Id,
                    new DateOnly(2026, 11, 19), new DateOnly(2026, 12, 19), "FP-CONC-2", "conc-inv-2", null,
                    [new BillingLineInput(world.DispatchedShipmentLineId, 3m)],
                    world.SalesOfficerId, DateTimeOffset.UtcNow),
                CancellationToken.None);
            if (res.Succeeded) await tx.CommitAsync();
            else await tx.RollbackAsync();
            return res;
        });

        var results = await Task.WhenAll(t1, t2);
        Assert.Equal(1, results.Count(r => r.Succeeded));
        Assert.Equal(1, results.Count(r => !r.Succeeded && r.StatusCode == 409 && r.ErrorCode == "billing_exceeds_shipped_capacity"));
    }

    [Fact]
    public async Task S14_API_01_PartialBillingTaxVariantsIdempotencyClosedPeriodAndAtomicRollback()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx);

        using var factory = fx.CreateApiFactory();
        using var salesClient = await SignInAndGetCsrfAsync(factory, world.SalesOfficerEmail, world.Password);
        using var financeClient = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);

        var baseUrl = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/billing";

        // 1. Sales drafts partial invoice (2 of 4 PCS) with PPN-OUT-11 (unit price 150,000 => subtotal 300,000, tax 33,000, grand 333,000)
        var draftReq = new CreateCustomerInvoiceRequest(
            world.ApprovedSoId,
            world.PpnOut11Id,
            new DateOnly(2026, 11, 19),
            new DateOnly(2026, 12, 19),
            null,
            "api-inv-part-1",
            "Partial billing 2 PCS",
            [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 2m)]);

        var draftResp = await salesClient.PostAsJsonAsync($"{baseUrl}/invoices", draftReq);
        Assert.Equal(HttpStatusCode.Created, draftResp.StatusCode);
        var inv1 = (await draftResp.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal("DRAFT", inv1.Status);
        Assert.Equal(300_000m, inv1.SubtotalAmount);
        Assert.Equal(33_000m, inv1.TaxAmount);
        Assert.Equal(333_000m, inv1.GrandTotalAmount);

        // 2. Duplicate idempotent submit returns same invoice without double billing
        var replayResp = await salesClient.PostAsJsonAsync($"{baseUrl}/invoices", draftReq);
        Assert.Equal(HttpStatusCode.OK, replayResp.StatusCode);
        var replayInv = (await replayResp.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal(inv1.InvoiceId, replayInv.InvoiceId);

        // 3. Sales submits draft -> SUBMITTED, and cannot post (403)
        var submitResp = await salesClient.PostAsync($"{baseUrl}/invoices/{inv1.InvoiceId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

        var salesPostDenied = await salesClient.PostAsJsonAsync($"{baseUrl}/invoices/{inv1.InvoiceId}/post", new PostCustomerInvoiceRequest("FP-010.001-26.00000010"));
        Assert.Equal(HttpStatusCode.Forbidden, salesPostDenied.StatusCode);

        // 4. Finance posting WITHOUT Faktur Pajak evidence fails (409 OD-07)
        var postNoEvidence = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices/{inv1.InvoiceId}/post", new PostCustomerInvoiceRequest(null));
        Assert.Equal(HttpStatusCode.Conflict, postNoEvidence.StatusCode);

        // 5. Finance posts WITH Faktur Pajak evidence -> 200 OK, Dr 1200 / Cr 4100 / Cr 2210 + AR Receivable created
        var postOk = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices/{inv1.InvoiceId}/post", new PostCustomerInvoiceRequest("FP-010.001-26.00000010"));
        Assert.Equal(HttpStatusCode.OK, postOk.StatusCode);
        var postedInv1 = (await postOk.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal("POSTED", postedInv1.Status);
        Assert.NotNull(postedInv1.GlJournalNumber);
        Assert.NotNull(postedInv1.ArReceivableId);
        Assert.Equal(world.PpnOut11Id, postedInv1.TaxCodeId);

        var taxPath = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/finance/tax-codes";
        await TestAuthFlow.StepUpWithPasswordAsync(financeClient, world.Password);
        var replacement = new CreateTaxCodeRequest("PPN-OUT-11", "Synthetic replacement",
            TaxFamilies.Ppn, TaxDirections.Output, TaxTreatmentClasses.StandardTaxable,
            1m, 1, 1, false, false, null, draftReq.InvoiceDate, null, null);
        using var retroactive = await salesClient.PostAsJsonAsync(taxPath, replacement);
        Assert.Equal(HttpStatusCode.Created, retroactive.StatusCode);
        var retroactiveId = (await retroactive.Content.ReadFromJsonAsync<TaxCodeDto>(JsonOptions))!.TaxCodeId;
        var approveTax = new DecideTaxCodeRequest(true, "Checked synthetic test configuration");
        using var denied = await financeClient.PostAsJsonAsync($"{taxPath}/{retroactiveId:D}/decision", approveTax);
        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode);
        Assert.Contains("tax_code_rollover_posted_conflict", await denied.Content.ReadAsStringAsync());

        var nextDate = draftReq.InvoiceDate.AddDays(1);
        using var successor = await salesClient.PostAsJsonAsync(taxPath, replacement with { EffectiveFrom = nextDate });
        Assert.Equal(HttpStatusCode.Created, successor.StatusCode);
        var successorId = (await successor.Content.ReadFromJsonAsync<TaxCodeDto>(JsonOptions))!.TaxCodeId;
        using var rollover = await financeClient.PostAsJsonAsync($"{taxPath}/{successorId:D}/decision", approveTax);
        Assert.Equal(HttpStatusCode.OK, rollover.StatusCode);
        using var newDraft = await salesClient.PostAsJsonAsync($"{baseUrl}/invoices",
            draftReq with { InvoiceDate = nextDate, IdempotencyKey = "rollover-test-draft" });
        Assert.Equal(HttpStatusCode.Created, newDraft.StatusCode);
        var selected = (await newDraft.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal(successorId, selected.TaxCodeId);
        Assert.Equal(3_000m, selected.TaxAmount);
        Assert.Equal(HttpStatusCode.OK,
            (await salesClient.PostAsync($"{baseUrl}/invoices/{selected.InvoiceId}/cancel", null)).StatusCode);

        // 6. Second partial invoice (remaining 2 PCS) using PPN-OUT-EXEMPT (0% tax) in CLOSED period (2026-10-15) -> post blocked with atomic rollback
        var exemptClosedDraft = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices", new CreateCustomerInvoiceRequest(
            world.ApprovedSoId,
            world.PpnOutExemptId,
            new DateOnly(2026, 10, 15),
            new DateOnly(2026, 11, 14),
            "SKB-PPN-2026-009",
            "api-inv-closed-1",
            "Closed period test",
            [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 2m)]));
        Assert.Equal(HttpStatusCode.Created, exemptClosedDraft.StatusCode);
        var closedInv = (await exemptClosedDraft.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal(0m, closedInv.TaxAmount);
        Assert.Equal(300_000m, closedInv.GrandTotalAmount);

        var postClosed = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices/{closedInv.InvoiceId}/post", new PostCustomerInvoiceRequest("SKB-PPN-2026-009"));
        Assert.Equal(HttpStatusCode.Conflict, postClosed.StatusCode);

        // Verify rollback: closedInv is still DRAFT and only 1 AR receivable exists
        var overview = (await financeClient.GetFromJsonAsync<BillingOverviewResponse>($"{baseUrl}/overview", JsonOptions))!;
        Assert.Single(overview.Receivables);
        Assert.Equal(333_000m, overview.Receivables[0].OpenAmount);
        Assert.Equal("DRAFT", overview.Invoices.Single(i => i.InvoiceId == closedInv.InvoiceId).Status);

        // Cancel closed-period draft -> releases 2 PCS capacity -> re-bill with PPN-OUT-EXEMPT in OPEN period (2026-11-19)
        var cancelResp = await financeClient.PostAsync($"{baseUrl}/invoices/{closedInv.InvoiceId}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);

        var exemptOpenDraft = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices", new CreateCustomerInvoiceRequest(
            world.ApprovedSoId,
            world.PpnOutExemptId,
            new DateOnly(2026, 11, 19),
            new DateOnly(2026, 12, 19),
            null,
            "api-inv-exempt-open",
            "Exempt open period",
            [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 2m)]));
        Assert.Equal(HttpStatusCode.Created, exemptOpenDraft.StatusCode);
        var exemptInv = (await exemptOpenDraft.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;

        // Missing facility evidence blocked even at 0% (OD-07)
        var exemptPostBlocked = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices/{exemptInv.InvoiceId}/post", new PostCustomerInvoiceRequest(null));
        Assert.Equal(HttpStatusCode.Conflict, exemptPostBlocked.StatusCode);

        // With SKB facility evidence succeeds
        var exemptPostOk = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices/{exemptInv.InvoiceId}/post", new PostCustomerInvoiceRequest("SKB-PPN-2026-009"));
        Assert.Equal(HttpStatusCode.OK, exemptPostOk.StatusCode);

        var finalOverview = (await financeClient.GetFromJsonAsync<BillingOverviewResponse>($"{baseUrl}/overview", JsonOptions))!;
        Assert.Equal(world.PpnOut11Id, finalOverview.Invoices.Single(i => i.InvoiceId == inv1.InvoiceId).TaxCodeId);
        Assert.Equal(33_000m, finalOverview.Invoices.Single(i => i.InvoiceId == inv1.InvoiceId).TaxAmount);
        Assert.Empty(finalOverview.BillableShipmentLines);
        Assert.Equal(2, finalOverview.Receivables.Count);
        Assert.Equal(633_000m, finalOverview.Stats.OpenReceivablesTotal);
    }

    [Fact]
    public async Task S38_PG_IndependentTaxPeriodBlocksPostingAndRoutesLinkedCorrection()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using (var migrations = fx.CreateMigratorDbContext())
        {
            await migrations.Database.MigrateAsync("20261202120002_M47_TaxEvidenceSnapshots");
            await migrations.Database.MigrateAsync();
        }
        var world = await SeedS14WorldAsync(fx);
        using var factory = fx.CreateApiFactory();
        using var maker = await SignInAndGetCsrfAsync(factory, world.SalesOfficerEmail, world.Password);
        using var checker = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(checker, world.Password);
        var root = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}";
        var periods = $"{root}/finance/tax-periods";
        var date = new DateOnly(2026, 11, 19);

        async Task<TaxPeriodDto> Propose(string code, DateOnly periodDate)
        {
            using var response = await maker.PostAsJsonAsync(periods, new PrepareTaxPeriodRequest(code, periodDate, periodDate, "Prepare calendar"));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<TaxPeriodDto>(JsonOptions))!;
        }
        async Task<TaxPeriodDto> Decide(TaxPeriodDto period, HttpStatusCode expected = HttpStatusCode.OK)
        {
            using var response = await checker.PostAsJsonAsync($"{periods}/{period.TaxPeriodId:D}/decision",
                new DecideTaxPeriodRequest(true, period.Version, "Reviewed calendar"));
            Assert.Equal(expected, response.StatusCode);
            return expected == HttpStatusCode.OK ? (await response.Content.ReadFromJsonAsync<TaxPeriodDto>(JsonOptions))! : period;
        }
        async Task<TaxPeriodDto> Request(TaxPeriodDto period, string status)
        {
            using var response = await maker.PostAsJsonAsync($"{periods}/{period.TaxPeriodId:D}/request", new RequestTaxPeriodStatus(status, "Period control"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<TaxPeriodDto>(JsonOptions))!;
        }

        var period = await Propose("TAX-LOCKED", date);
        Assert.Equal("DRAFT", period.Status);
        using var uncheckedSession = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);
        using var recentAuth = await uncheckedSession.PostAsJsonAsync($"{periods}/{period.TaxPeriodId:D}/decision",
            new DecideTaxPeriodRequest(true, period.Version, "Cannot approve without reauthentication"));
        Assert.Equal(HttpStatusCode.Forbidden, recentAuth.StatusCode);
        Assert.Contains("step_up_required", await recentAuth.Content.ReadAsStringAsync());
        period = await Decide(period);
        Assert.Equal("OPEN", period.Status);
        await Decide(await Propose("OVERLAP", date), HttpStatusCode.Conflict);
        var correctionDate = date.AddDays(3);
        await Decide(await Propose("TAX-CURRENT", correctionDate));

        var invoiceReq = new CreateCustomerInvoiceRequest(world.ApprovedSoId, world.PpnOut11Id, date, date.AddDays(30),
            "Test evidence", "tax-lock-original", null, [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 1m)]);
        async Task<CustomerInvoiceDto> Draft(CreateCustomerInvoiceRequest request)
        {
            using var response = await maker.PostAsJsonAsync($"{root}/billing/invoices", request);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        }
        Task<HttpResponseMessage> Post(Guid id) => checker.PostAsJsonAsync($"{root}/billing/invoices/{id:D}/post", new PostCustomerInvoiceRequest(null));

        period = await Request(period, "LOCKED");
        var original = await Draft(invoiceReq);
        using var beforeApproval = await Post(original.InvoiceId);
        Assert.Equal(HttpStatusCode.OK, beforeApproval.StatusCode);
        period = await Decide(period);
        Assert.Equal("LOCKED", period.Status);
        var blockedInvoice = await Draft(invoiceReq with { IdempotencyKey = "tax-lock-blocked" });
        using var blocked = await Post(blockedInvoice.InvoiceId);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("tax_period_locked", await blocked.Content.ReadAsStringAsync());

        var creditRequest = new CreateCreditNoteRequest(original.InvoiceId, date.AddDays(1), "Test correction evidence",
            "tax-lock-correction", null, [new CreateCreditNoteLineRequest(original.Lines[0].InvoiceLineId, 1m)]);
        using var incorrect = await checker.PostAsJsonAsync($"{root}/billing/credit-notes", creditRequest);
        Assert.Equal(HttpStatusCode.Conflict, incorrect.StatusCode);
        Assert.Contains("tax_correction_requires_current_open_period", await incorrect.Content.ReadAsStringAsync());
        await using var db = fx.CreateMigratorDbContext();
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var correction = await BillingAndReceivablesCoordinator.CreateAndPostCreditNoteAsync(db,
                new CreateAndPostCreditNoteCommand(world.TenantAId, world.EntityA1Id, original.InvoiceId, correctionDate,
                    creditRequest.TaxEvidenceReference, creditRequest.IdempotencyKey, null,
                    [new CreditNoteLineInput(original.Lines[0].InvoiceLineId, 1m)], world.FinanceControllerId,
                    new DateTimeOffset(2026, 11, 22, 1, 0, 0, TimeSpan.Zero)), CancellationToken.None);
            Assert.True(correction.Succeeded, correction.Detail);
            Assert.Equal(original.InvoiceId, correction.Value!.Invoice.OriginalInvoiceId);
            Assert.Equal(original.TaxCodeId, correction.Value!.Invoice.TaxCodeId);
            await tx.CommitAsync();
        }
        Assert.Equal(16_500m, (await db.CustomerInvoices.AsNoTracking().SingleAsync(i => i.InvoiceId == original.InvoiceId)).TaxAmount);

        await using var runtime = new NpgsqlConnection(fx.RuntimeConnectionString);
        await runtime.OpenAsync();
        await using (var forcedRls = new NpgsqlCommand("""
            SELECT c.relrowsecurity AND c.relforcerowsecurity AND c.relowner <> r.oid AND NOT (r.rolsuper OR r.rolbypassrls)
            FROM pg_class c CROSS JOIN pg_roles r
            WHERE c.oid = 'tax.tax_periods'::regclass AND r.rolname = current_user AND r.rolname = 'athera_app'
            """, runtime))
            Assert.Equal(true, await forcedRls.ExecuteScalarAsync());
        await using (var absent = new NpgsqlCommand("SELECT count(*) FROM tax.tax_periods", runtime))
            Assert.Equal(0L, await absent.ExecuteScalarAsync());
        await using (var tx = await runtime.BeginTransactionAsync())
        {
            await using var scope = new NpgsqlCommand("SELECT set_config('app.tenant_id', @tenant, true)", runtime, tx);
            scope.Parameters.AddWithValue("tenant", world.TenantAId.ToString("D"));
            await scope.ExecuteNonQueryAsync();
            await using var raw = new NpgsqlCommand("UPDATE billing.customer_invoices SET status = 'POSTED' WHERE invoice_id = @id", runtime, tx);
            raw.Parameters.AddWithValue("id", blockedInvoice.InvoiceId);
            var rejected = await Assert.ThrowsAsync<PostgresException>(() => raw.ExecuteNonQueryAsync());
            Assert.Contains("tax_period_locked", rejected.MessageText);
            await tx.RollbackAsync();
        }

        using var gl = await checker.GetAsync($"{root}/finance/periods");
        Assert.Equal(HttpStatusCode.OK, gl.StatusCode);
        Assert.Contains("OPEN", await gl.Content.ReadAsStringAsync());
        period = await Decide(await Request(period, "OPEN"));
        Assert.Equal("OPEN", period.Status);
        using var afterReopen = await Post(blockedInvoice.InvoiceId);
        Assert.Equal(HttpStatusCode.OK, afterReopen.StatusCode);
        var periodAudit = db.AuditEvents.Where(a => a.SubjectType == "TAX_PERIOD" && a.SubjectId == period.TaxPeriodId.ToString("D"));
        Assert.Equal(3, await periodAudit.CountAsync(a => a.EventType == "TAX_PERIOD_APPROVED"));
        Assert.Equal(3, await periodAudit.CountAsync(a => a.EventType == "TAX_PERIOD_REQUESTED"));
        var sourcePrefix = $"tax:period:{period.TaxPeriodId:D}:";
        Assert.Equal(6, await db.OutboxMessages.CountAsync(m => m.Topic == "finance.tax_period.changed.v1" && m.SourceKey.StartsWith(sourcePrefix)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task S38_PG_TaxVersionApprovalAndInvoicePostingSerialize(bool approvalFirst)
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx);
        using var factory = fx.CreateApiFactory();
        using var maker = await SignInAndGetCsrfAsync(factory, world.SalesOfficerEmail, world.Password);
        using var checker = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(checker, world.Password);

        var root = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}";
        var date = new DateOnly(2026, 11, 19);
        var draft = new CreateCustomerInvoiceRequest(world.ApprovedSoId, world.PpnOut11Id, date,
            date.AddDays(30), null, "race-predecessor", null, [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 1m)]);
        using var created = await maker.PostAsJsonAsync($"{root}/billing/invoices", draft);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var invoice = (await created.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal(world.PpnOut11Id, invoice.TaxCodeId);
        using var proposed = await maker.PostAsJsonAsync($"{root}/finance/tax-codes",
            new CreateTaxCodeRequest("PPN-OUT-11", "Synthetic successor", TaxFamilies.Ppn, TaxDirections.Output,
                TaxTreatmentClasses.StandardTaxable, 1m, 1, 1, false, false, null, date, null, null));
        Assert.Equal(HttpStatusCode.Created, proposed.StatusCode);
        var successor = (await proposed.Content.ReadFromJsonAsync<TaxCodeDto>(JsonOptions))!;

        Task<HttpResponseMessage> Post(Guid invoiceId) => checker.PostAsJsonAsync(
            $"{root}/billing/invoices/{invoiceId:D}/post", new PostCustomerInvoiceRequest("Race test evidence"));
        Task<HttpResponseMessage> Approve() => checker.PostAsJsonAsync(
            $"{root}/finance/tax-codes/{successor.TaxCodeId:D}/decision", new DecideTaxCodeRequest(true, "Synthetic successor"));

        await using var gate = fx.CreateMigratorDbContext();
        await using var gateTx = await gate.Database.BeginTransactionAsync();
        var gatePid = await gate.Database.SqlQuery<int>($"""SELECT pg_backend_pid() AS "Value" """).SingleAsync();
        await TaxVersionResolver.LockEntityAsync(gate, world.EntityA1Id, CancellationToken.None);
        await using var probe = fx.CreateMigratorDbContext();
        var first = approvalFirst ? Approve() : Post(invoice.InvoiceId);
        Task<HttpResponseMessage> second;
        try
        {
            await WaitForWaitersAsync(1);
            second = approvalFirst ? Post(invoice.InvoiceId) : Approve();
            await WaitForWaitersAsync(2);
        }
        finally
        {
            await gateTx.CommitAsync();
        }

        using var firstResponse = await first;
        using var secondResponse = await second;
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Contains(approvalFirst ? "billing_tax_version_changed" : "tax_code_rollover_posted_conflict",
            await secondResponse.Content.ReadAsStringAsync());

        var postedId = invoice.InvoiceId;
        if (approvalFirst)
        {
            Assert.Equal(HttpStatusCode.OK, (await maker.PostAsync($"{root}/billing/invoices/{postedId:D}/cancel", null)).StatusCode);
            using var refreshed = await maker.PostAsJsonAsync($"{root}/billing/invoices", draft with { IdempotencyKey = "race-successor" });
            Assert.Equal(HttpStatusCode.Created, refreshed.StatusCode);
            postedId = (await refreshed.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!.InvoiceId;
            using var posted = await Post(postedId);
            Assert.Equal(HttpStatusCode.OK, posted.StatusCode);
        }

        var postedInvoice = await probe.CustomerInvoices.SingleAsync(i => i.LegalEntityId == world.EntityA1Id && i.Status == "POSTED");
        var expectedVersion = approvalFirst ? successor.TaxCodeId : world.PpnOut11Id;
        Assert.Equal(postedId, postedInvoice.InvoiceId);
        Assert.Equal(expectedVersion, postedInvoice.TaxCodeId);
        Assert.Equal(approvalFirst ? 1_500m : 16_500m, postedInvoice.TaxAmount);
        var line = await probe.CustomerInvoiceLines.SingleAsync(l => l.InvoiceId == postedId);
        Assert.Equal(expectedVersion, line.TaxCodeId);
        Assert.Equal(postedInvoice.TaxAmount, line.LineTaxAmount);
        var taxLine = await probe.JournalLines.SingleAsync(l => l.JournalId == postedInvoice.GlJournalId && l.TaxCodeId != null);
        Assert.Equal(expectedVersion, taxLine.TaxCodeId);
        Assert.Equal(postedInvoice.TaxAmount, taxLine.CreditAmount);
        var predecessor = await probe.TaxCodes.SingleAsync(t => t.TaxCodeId == world.PpnOut11Id);
        Assert.Equal(approvalFirst ? date : (DateOnly?)null, predecessor.SupersededOn);

        async Task WaitForWaitersAsync(int count)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (await probe.Database.SqlQuery<int>($"""
                SELECT count(*)::int AS "Value"
                FROM pg_locks held JOIN pg_locks waiter
                    ON (held.database, held.classid, held.objid, held.objsubid) =
                       (waiter.database, waiter.classid, waiter.objid, waiter.objsubid)
                WHERE held.locktype = 'advisory' AND waiter.locktype = 'advisory'
                    AND held.pid = {gatePid} AND held.granted AND NOT waiter.granted
                """).SingleAsync(timeout.Token) < count)
            {
                await Task.Delay(20, timeout.Token);
            }
        }
    }

    [Fact]
    public async Task S14_API_02_CreditNoteCompensatesGlAndArAndEnforcesPermissionsAndCrossTenantDenial()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx);

        using var factory = fx.CreateApiFactory();
        using var financeClient = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);
        using var procClient = await SignInAndGetCsrfAsync(factory, world.ProcurementOnlyEmail, world.Password);
        using var foreignClient = await SignInAndGetCsrfAsync(factory, world.ForeignUserB1Email, world.Password);

        var baseUrl = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/billing";

        // 1. Permission boundary: Procurement-only user gets 403; Foreign tenant user gets 404; Finance on Entity A2 (read-only) gets CanDraft=false, CanPost=false
        var procDenied = await procClient.GetAsync($"{baseUrl}/overview");
        Assert.Equal(HttpStatusCode.Forbidden, procDenied.StatusCode);

        var foreignDenied = await foreignClient.GetAsync($"{baseUrl}/overview");
        Assert.Equal(HttpStatusCode.NotFound, foreignDenied.StatusCode);

        var sbyOverview = (await financeClient.GetFromJsonAsync<BillingOverviewResponse>(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA2Id}/billing/overview", JsonOptions))!;
        Assert.False(sbyOverview.CanDraft);
        Assert.False(sbyOverview.CanPost);

        // 2. Post a 4 PCS invoice (subtotal 600,000, tax 66,000, grand 666,000)
        var draftResp = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices", new CreateCustomerInvoiceRequest(
            world.ApprovedSoId, world.PpnOut11Id, new DateOnly(2026, 11, 19), new DateOnly(2026, 12, 19),
            "FP-010.001-26.00000099", "cn-test-inv-1", null,
            [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 4m)]));
        var inv = (await draftResp.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        var postResp = await financeClient.PostAsJsonAsync($"{baseUrl}/invoices/{inv.InvoiceId}/post", new PostCustomerInvoiceRequest(null));
        Assert.Equal(HttpStatusCode.OK, postResp.StatusCode);

        // 3. Credit note WITHOUT Nota Retur evidence fails (409)
        var cnNoEvidence = await financeClient.PostAsJsonAsync($"{baseUrl}/credit-notes", new CreateCreditNoteRequest(
            inv.InvoiceId, new DateOnly(2026, 11, 19), null, "cn-no-ev", "Missing Nota Retur",
            [new CreateCreditNoteLineRequest(inv.Lines[0].InvoiceLineId, 1m)]));
        Assert.Equal(HttpStatusCode.Conflict, cnNoEvidence.StatusCode);

        // 4. Credit note for 1 PCS WITH Nota Retur succeeds -> reduces AR open balance by 166,500 (from 666,000 to 499,500)
        var cnOk = await financeClient.PostAsJsonAsync($"{baseUrl}/credit-notes", new CreateCreditNoteRequest(
            inv.InvoiceId, new DateOnly(2026, 11, 19), "NR-2026-0001", "cn-ok-1", "Price/quantity credit",
            [new CreateCreditNoteLineRequest(inv.Lines[0].InvoiceLineId, 1m)]));
        Assert.Equal(HttpStatusCode.Created, cnOk.StatusCode);
        var cnDto = (await cnOk.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal("CREDIT_NOTE", cnDto.DocumentType);
        Assert.Equal("POSTED", cnDto.Status);
        Assert.Equal(150_000m, cnDto.SubtotalAmount);
        Assert.Equal(16_500m, cnDto.TaxAmount);
        Assert.Equal(166_500m, cnDto.GrandTotalAmount);
        Assert.NotNull(cnDto.GlJournalNumber);

        var detail = (await financeClient.GetFromJsonAsync<CustomerInvoiceDto>($"{baseUrl}/invoices/{inv.InvoiceId}", JsonOptions))!;
        var creditedLine = Assert.Single(detail.Lines);
        Assert.Equal(1m, creditedLine.AlreadyCreditedBaseQuantity);
        Assert.Equal(3m, creditedLine.RemainingCreditableBaseQuantity);

        var register = baseUrl.Replace("/billing", "/finance/tax-registers/PPN_OUTPUT", StringComparison.Ordinal);
        const string dates = "From=2026-11-19&To=2026-11-19";
        var firstPage = (await financeClient.GetFromJsonAsync<TaxRegisterPage>($"{register}?{dates}&pageSize=1", JsonOptions))!;
        var secondPage = (await financeClient.GetFromJsonAsync<TaxRegisterPage>($"{register}?{dates}&pageSize=1&page=2", JsonOptions))!;
        Assert.Equal(2, firstPage.TotalCount);
        var creditRow = Assert.Single(firstPage.Items.Concat(secondPage.Items), r => r.SourceId == cnDto.InvoiceId);
        Assert.Equal(inv.InvoiceId, creditRow.OriginalSourceId);
        Assert.Equal(cnDto.GlJournalId, creditRow.JournalId);
        Assert.Equal(cnDto.TaxCodeId, creditRow.TaxVersionId);
        Assert.Equal(-16_500m, decimal.Parse(creditRow.TaxAmount, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("SUPPLIED", creditRow.EvidenceStatus);
        Assert.Equal("NR-2026-0001", creditRow.EvidenceReference);
        var csv = await financeClient.GetStringAsync($"{register}/export.csv?{dates}&pageSize=1");
        Assert.Contains(inv.InvoiceId.ToString("D"), csv);
        Assert.Contains(cnDto.InvoiceId.ToString("D"), csv);
        Assert.Equal(HttpStatusCode.Forbidden, (await procClient.GetAsync($"{register}/export.csv?{dates}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreignClient.GetAsync($"{register}?{dates}")).StatusCode);

        // 5. Over-crediting (requesting 4 more PCS when only 3 remain) is rejected (409)
        var cnOver = await financeClient.PostAsJsonAsync($"{baseUrl}/credit-notes", new CreateCreditNoteRequest(
            inv.InvoiceId, new DateOnly(2026, 11, 19), "NR-2026-0002", "cn-over-1", "Over credit",
            [new CreateCreditNoteLineRequest(inv.Lines[0].InvoiceLineId, 4m)]));
        Assert.Equal(HttpStatusCode.Conflict, cnOver.StatusCode);

        var overviewAfter = (await financeClient.GetFromJsonAsync<BillingOverviewResponse>($"{baseUrl}/overview", JsonOptions))!;
        Assert.Single(overviewAfter.Receivables);
        Assert.Equal(666_000m, overviewAfter.Receivables[0].OriginalAmount);
        Assert.Equal(166_500m, overviewAfter.Receivables[0].CreditedAmount);
        Assert.Equal(499_500m, overviewAfter.Receivables[0].OpenAmount);
        Assert.Equal("PARTIALLY_SETTLED", overviewAfter.Receivables[0].Status);
        Assert.Equal(450_000m, overviewAfter.Stats.PostedRevenueNetTotal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task S34_PG_01_DispatchRecognitionBlocksCloseAndInvoiceClearsExactlyOnce(bool foreignCurrency)
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx, foreignCurrency);
        using var factory = fx.CreateApiFactory();
        using var salesClient = await SignInAndGetCsrfAsync(factory, world.SalesOfficerEmail, world.Password);
        using var financeClient = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);

        Guid novId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            novId = await db.FinancialPeriods.Where(p => p.LegalEntityId == world.EntityA1Id && p.PeriodCode == "2026-11").Select(p => p.PeriodId).SingleAsync();
            var seedTime = DateTimeOffset.UtcNow.AddMinutes(-1);
            db.EntityAccessGrants.AddRange(
                EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, world.SalesOfficerId, PermissionCodes.FinanceJournalPost, seedTime, null, seedTime),
                EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, world.FinanceControllerId, PermissionCodes.FinanceJournalApprove, seedTime, null, seedTime));
            db.FinancialPeriods.Add(FinancialPeriod.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, "2026-12", 2026, 12,
                new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), FinancialPeriodStatuses.Open, seedTime));
            var unbilled = GlAccount.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, "1250", "Unbilled receivable",
                GlAccountTypes.Asset, GlAccountCategories.UnbilledReceivable, null, true, true, seedTime);
            db.GlAccounts.Add(unbilled);
            db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id,
                GlMappingPurposes.UnbilledReceivable, unbilled, null, world.FinanceControllerId, seedTime));
            // Map the remaining controls to empty accounts so the close gate reaches the dispatched-uninvoiced rule.
            foreach (var (purpose, code, type, category) in new[]
            {
                (GlMappingPurposes.GrniClearing, "2110", GlAccountTypes.Liability, GlAccountCategories.GrniAccrual),
                (GlMappingPurposes.ApTradeControl, "2100", GlAccountTypes.Liability, GlAccountCategories.AccountsPayable),
                (GlMappingPurposes.BankOutboundClearing, "1120", GlAccountTypes.Liability, GlAccountCategories.BankOutboundClearing)
            })
            {
                var acct = GlAccount.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, code, $"S21 {code}", type, category, null, true, true, DateTimeOffset.UtcNow);
                db.GlAccounts.Add(acct);
                db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, purpose, acct, "S21", world.FinanceControllerId, DateTimeOffset.UtcNow));
            }

            await db.SaveChangesAsync();
        }

        var reports = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/reports";

        // The seeded stock pool has no GL entry; tie inventory GL to the pool so only the S21 rule can block close.
        var overview = (await financeClient.GetFromJsonAsync<AccountingReportsOverviewResponse>($"{reports}/overview?periodId={novId:D}", JsonOptions))!;
        var inventory = overview.Reconciliations.Single(r => r.PurposeCode == GlMappingPurposes.InventoryAsset);
        if (inventory.VarianceAmount != 0m)
        {
            await using var db = fx.CreateMigratorDbContext();
            var equity = GlAccount.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, "3100", "S21 Modal", GlAccountTypes.Equity, GlAccountCategories.EquityCapital, null, true, false, DateTimeOffset.UtcNow);
            db.GlAccounts.Add(equity);
            await db.SaveChangesAsync();
            await using var tx = await db.Database.BeginTransactionAsync();
            var gap = -inventory.VarianceAmount;
            var tie = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
                world.TenantAId, world.EntityA1Id, "IDR", new DateOnly(2026, 11, 1), "IDR", "S21 opening stock", "S21_TEST", "S21_DOC", "tie", "s21:tie",
                [new GlJournalLineInput(inventory.AccountId!.Value, null, gap > 0 ? gap : 0m, gap < 0 ? -gap : 0m),
                 new GlJournalLineInput(equity.AccountId, null, gap < 0 ? -gap : 0m, gap > 0 ? gap : 0m)],
                world.FinanceControllerId, DateTimeOffset.UtcNow), CancellationToken.None);
            Assert.True(tie.Succeeded, tie.ErrorDetail);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        var recognition = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/finance/recognition";
        var checklist = (await financeClient.GetFromJsonAsync<CloseChecklistDto>($"{reports}/periods/{novId:D}/checklist", JsonOptions))!;
        Assert.Equal("DONE", checklist.Items.Single(i => i.Code == "CONTROL_RECONCILIATIONS").Status);
        var line = Assert.Single(checklist.DispatchedUninvoicedLines);
        Assert.Equal(world.DispatchedShipmentLineId, line.ShipmentLineId);
        Assert.Equal(0m, line.InvoicedQuantity);
        Assert.Equal("PENDING", checklist.Items.Single(i => i.Code == "RECOGNITION_POSTED").Status);
        Assert.False(checklist.CanClose);

        using var blocked = await financeClient.PostAsJsonAsync($"{reports}/periods/{novId:D}/close", new ClosePeriodRequest("Nov"));
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("recognition_required", await blocked.Content.ReadAsStringAsync());
        using var obsolete = await financeClient.PostAsJsonAsync($"{reports}/periods/{novId:D}/checklist/dispatched-uninvoiced",
            new AcknowledgeCloseTaskRequest("Invoice follows in December"));
        Assert.Equal(HttpStatusCode.Conflict, obsolete.StatusCode);

        await TestAuthFlow.StepUpWithPasswordAsync(financeClient, world.Password);
        var approval = new ReportsEndpoints.RecognitionDecisionInput(true, null);
        var stale = await Prepare("Initial dispatch estimate");
        await PostInvoice(new DateOnly(2026, 11, 19), 2m, "same-month");
        using var staleResponse = await financeClient.PostAsJsonAsync($"{recognition}/{stale.RequestId:D}/decision", approval);
        Assert.Equal(HttpStatusCode.Conflict, staleResponse.StatusCode);
        Assert.Contains("recognition_snapshot_changed", await staleResponse.Content.ReadAsStringAsync());

        // One December invoice has already posted when November finance approves the accrual.
        await PostInvoice(new DateOnly(2026, 12, 1), 1m, "already-billed");
        var run = await Prepare("November dispatch cutoff");
        var approvalResponses = await Task.WhenAll(
            financeClient.PostAsJsonAsync($"{recognition}/{run.RequestId:D}/decision", approval),
            financeClient.PostAsJsonAsync($"{recognition}/{run.RequestId:D}/decision", approval));
        foreach (var response in approvalResponses)
        {
            using (response)
            {
                Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
                Assert.Equal("POSTED", (await response.Content.ReadFromJsonAsync<ReportsEndpoints.RecognitionRegisterDto>(JsonOptions))!.Status);
            }
        }

        var done = (await financeClient.GetFromJsonAsync<CloseChecklistDto>($"{reports}/periods/{novId:D}/checklist", JsonOptions))!;
        Assert.Equal("DONE", done.Items.Single(i => i.Code == "RECOGNITION_POSTED").Status);
        using var close = await financeClient.PostAsJsonAsync($"{reports}/periods/{novId:D}/close", new ClosePeriodRequest("Nov"));
        if (foreignCurrency)
        {
            Assert.Equal(HttpStatusCode.Conflict, close.StatusCode);
            Assert.Contains("fx_revaluation_required", await close.Content.ReadAsStringAsync());
            await using var db = fx.CreateMigratorDbContext();
            var preview = await FxRevaluationService.PreviewAsync(db, world.TenantAId, world.EntityA1Id, novId, CancellationToken.None);
            var unbilled = Assert.Single(preview!.Lines, x => x.AccountCode == "1250");
            Assert.Equal("USD", unbilled.CurrencyCode);
            Assert.Equal(300_000m, unbilled.ForeignOpenAmount);
            Assert.Equal(60_000_000m, unbilled.UnrealizedGainLoss);
        }
        else
        {
            Assert.True(close.IsSuccessStatusCode, await close.Content.ReadAsStringAsync());
        }

        var finalInvoice = await PostInvoice(new DateOnly(2026, 12, 2), 1m, "last-invoice");
        using var replay = await financeClient.PostAsJsonAsync($"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/billing/invoices/{finalInvoice.InvoiceId:D}/post",
            new PostCustomerInvoiceRequest("FP-S34-last-invoice"));
        Assert.True(replay.IsSuccessStatusCode, await replay.Content.ReadAsStringAsync());

        await using (var verification = fx.CreateMigratorDbContext())
        {
            var accrual = await verification.Set<DispatchAccrual>().SingleAsync(a => a.RequestId == run.RequestId);
            Assert.Equal(2m, accrual.Quantity);
            var posted = await verification.Set<InvoiceAccrualClearance>().Where(c => c.AccrualId == accrual.AccrualId).ToListAsync();
            Assert.Equal(2, posted.Count);
            Assert.Equal(accrual.FunctionalAmount, posted.Sum(x => x.FunctionalAmount));
            Assert.Equal(2m, posted.Sum(x => x.Quantity));
            var movements = await verification.JournalLines.Where(j => j.AccountId == accrual.UnbilledAccountId).ToListAsync();
            Assert.Equal(accrual.FunctionalAmount, movements.Sum(x => x.DebitAmount));
            Assert.Equal(accrual.FunctionalAmount, movements.Sum(x => x.CreditAmount));
            Assert.Equal(foreignCurrency ? "USD" : "IDR", accrual.Currency);
            if (foreignCurrency)
            {
                var gains = await (from movement in verification.JournalLines
                    join account in verification.GlAccounts on movement.AccountId equals account.AccountId
                    where account.LegalEntityId == world.EntityA1Id && account.AccountCode == "4151"
                    select movement.CreditAmount).SumAsync();
                Assert.Equal(195_000_000m, gains);
            }
        }

        async Task<ReportsEndpoints.RecognitionRegisterDto> Prepare(string note)
        {
            using var response = await salesClient.PostAsJsonAsync(recognition, new RecognitionInput(Guid.NewGuid(), RecognitionKinds.PeriodRun,
                null, novId, null, null, null, null, note));
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<ReportsEndpoints.RecognitionRegisterDto>(JsonOptions))!;
        }

        async Task<CustomerInvoiceDto> PostInvoice(DateOnly invoiceDate, decimal qty, string reference)
        {
            var billing = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/billing";
            using var draft = await salesClient.PostAsJsonAsync($"{billing}/invoices", new CreateCustomerInvoiceRequest(
                world.ApprovedSoId, world.PpnOut11Id, invoiceDate, invoiceDate.AddDays(30), null, $"s34-{reference}", "Dispatch recognition test",
                [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, qty)]));
            Assert.True(draft.IsSuccessStatusCode, await draft.Content.ReadAsStringAsync());
            var invoice = (await draft.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
            using var submitted = await salesClient.PostAsync($"{billing}/invoices/{invoice.InvoiceId:D}/submit", null);
            Assert.True(submitted.IsSuccessStatusCode, await submitted.Content.ReadAsStringAsync());
            using var post = await financeClient.PostAsJsonAsync($"{billing}/invoices/{invoice.InvoiceId:D}/post", new PostCustomerInvoiceRequest($"FP-S34-{reference}"));
            Assert.True(post.IsSuccessStatusCode, await post.Content.ReadAsStringAsync());
            return invoice;
        }
    }

    private static async Task<HttpClient> SignInAndGetCsrfAsync(WebApplicationFactory<Program> factory, string email, string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrfPayload = await (await client.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new LoginRequest(email, password, false)) };
        loginReq.Headers.Add(csrfPayload!.HeaderName, csrfPayload.RequestToken);
        var loginRes = await client.SendAsync(loginReq);
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var session = await loginRes.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
        client.DefaultRequestHeaders.Add("X-CSRF-Token", session!.CsrfToken);
        return client;
    }

    [Fact]
    public async Task S38_PG_OutputRegisterUsesPostedBaseAtHalfCentBoundary()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx, requiresOutputEvidence: false, unitPrice: 7.07m, outputBaseDenominator: 14);
        using var factory = fx.CreateApiFactory();
        using var client = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);
        var root = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}";
        var date = new DateOnly(2026, 11, 19);
        using var draft = await client.PostAsJsonAsync($"{root}/billing/invoices", new CreateCustomerInvoiceRequest(
            world.ApprovedSoId, world.PpnOut11Id, date, date.AddDays(30), null, "s38-output-base", null,
            [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 1m)]));
        Assert.True(draft.IsSuccessStatusCode, await draft.Content.ReadAsStringAsync());
        var invoice = (await draft.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"{root}/billing/invoices/{invoice.InvoiceId}/post", new PostCustomerInvoiceRequest(null))).StatusCode);
        await using var db = fx.CreateMigratorDbContext();
        var posted = await db.CustomerInvoices.SingleAsync(i => i.InvoiceId == invoice.InvoiceId);
        Assert.Equal(0.50m, posted.TaxableBaseAmountSnapshot);
        var page = (await client.GetFromJsonAsync<TaxRegisterPage>(
            $"{root}/finance/tax-registers/PPN_OUTPUT?From=2026-11-19&To=2026-11-19", JsonOptions))!;
        Assert.Equal(0.50m, decimal.Parse(Assert.Single(page.Items).BaseAmount, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("0", "0.51")]
    [InlineData("0.1", "0.46")]
    [InlineData("0.25", "0.38")]
    public async Task S38_PG_FullCreditOfLegacyInvoiceUsesSameRegisterBase(string firstQuantity, string expectedFinalBase)
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx, requiresOutputEvidence: false, unitPrice: 7.07m, outputBaseDenominator: 14);
        using var factory = fx.CreateApiFactory();
        using var client = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);
        var root = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}";
        var date = new DateOnly(2026, 11, 19);
        using var draft = await client.PostAsJsonAsync($"{root}/billing/invoices", new CreateCustomerInvoiceRequest(
            world.ApprovedSoId, world.PpnOut11Id, date, date.AddDays(30), null, "s38-legacy-base", null,
            [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 1m)]));
        Assert.True(draft.IsSuccessStatusCode, await draft.Content.ReadAsStringAsync());
        var invoice = (await draft.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"{root}/billing/invoices/{invoice.InvoiceId}/post", new PostCustomerInvoiceRequest(null))).StatusCode);
        await using (var migrations = fx.CreateMigratorDbContext())
        {
            await migrations.Database.MigrateAsync("20261202120839_M48_TaxPeriods");
            await migrations.Database.MigrateAsync();
        }
        var firstQty = decimal.Parse(firstQuantity, System.Globalization.CultureInfo.InvariantCulture);
        var splitCredit = firstQty > 0m;
        CustomerInvoiceDto? partial = null;
        if (splitCredit)
        {
            using var first = await client.PostAsJsonAsync($"{root}/billing/credit-notes", new CreateCreditNoteRequest(
                invoice.InvoiceId, date, "NR-LEGACY-PARTIAL", "s38-partial-legacy-credit", null,
                [new CreateCreditNoteLineRequest(invoice.Lines[0].InvoiceLineId, firstQty)]));
            Assert.True(first.IsSuccessStatusCode, await first.Content.ReadAsStringAsync());
            partial = (await first.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        }
        using var issued = await client.PostAsJsonAsync($"{root}/billing/credit-notes", new CreateCreditNoteRequest(
            invoice.InvoiceId, date, "NR-LEGACY-S38", "s38-full-legacy-credit", null,
            [new CreateCreditNoteLineRequest(invoice.Lines[0].InvoiceLineId, 1m - firstQty)]));
        Assert.True(issued.IsSuccessStatusCode, await issued.Content.ReadAsStringAsync());
        var credit = (await issued.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        await using var db = fx.CreateMigratorDbContext();
        var finalBase = decimal.Parse(expectedFinalBase, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(finalBase, (await db.CustomerInvoices.SingleAsync(i => i.InvoiceId == credit.InvoiceId)).TaxableBaseAmountSnapshot);
        var page = (await client.GetFromJsonAsync<TaxRegisterPage>(
            $"{root}/finance/tax-registers/PPN_OUTPUT?From=2026-11-19&To=2026-11-19", JsonOptions))!;
        Assert.Equal(splitCredit ? 3 : 2, page.TotalCount);
        Assert.Equal(-finalBase, decimal.Parse(Assert.Single(page.Items, r => r.SourceId == credit.InvoiceId).BaseAmount, System.Globalization.CultureInfo.InvariantCulture));
        if (partial is not null)
            Assert.Equal(finalBase - 0.51m, decimal.Parse(Assert.Single(page.Items, r => r.SourceId == partial.InvoiceId).BaseAmount, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(0m, page.Items.Sum(row => decimal.Parse(row.BaseAmount, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(0m, page.Items.Sum(row => decimal.Parse(row.TaxAmount, System.Globalization.CultureInfo.InvariantCulture)));
        var pinnedRate = await db.TaxCodes.Where(t => t.TaxCodeId == world.PpnOut11Id).Select(t => t.NominalRatePercent).SingleAsync();
        Assert.InRange(Math.Abs(credit.TaxAmount - finalBase * pinnedRate / 100m), 0m, 0.01m);
        Assert.Equal(credit.TaxAmount, Assert.Single(credit.Lines).LineTaxAmount);
    }

    [Theory]
    [InlineData(25, 353)]
    [InlineData(20, 424)]
    public async Task S38_PG_ThreeCreditsFullyReverseInvoiceDespiteSubtotalRounding(int partialPercent, int finalSubtotalCents)
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx, requiresOutputEvidence: false, unitPrice: 7.07m, outputBaseDenominator: 14);
        using var factory = fx.CreateApiFactory();
        using var client = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);
        var root = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}";
        var date = new DateOnly(2026, 11, 19);
        using var draft = await client.PostAsJsonAsync($"{root}/billing/invoices", new CreateCustomerInvoiceRequest(
            world.ApprovedSoId, world.PpnOut11Id, date, date.AddDays(30), null, "s38-split-subtotal", null,
            [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 1m)]));
        Assert.True(draft.IsSuccessStatusCode, await draft.Content.ReadAsStringAsync());
        var invoice = (await draft.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        using var posted = await client.PostAsJsonAsync($"{root}/billing/invoices/{invoice.InvoiceId}/post", new PostCustomerInvoiceRequest(null));
        Assert.True(posted.IsSuccessStatusCode, await posted.Content.ReadAsStringAsync());

        var partialQty = partialPercent / 100m;
        var credits = new List<CustomerInvoiceDto>();
        foreach (var qty in new[] { partialQty, partialQty, 1m - 2m * partialQty })
        {
            using var result = await client.PostAsJsonAsync($"{root}/billing/credit-notes", new CreateCreditNoteRequest(
                invoice.InvoiceId, date, $"NR-SPLIT-{credits.Count}", $"s38-split-credit-{credits.Count}", null,
                [new CreateCreditNoteLineRequest(invoice.Lines[0].InvoiceLineId, qty)]));
            Assert.True(result.IsSuccessStatusCode, await result.Content.ReadAsStringAsync());
            credits.Add((await result.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!);
        }

        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(0m, (await db.CustomerReceivables.SingleAsync(r => r.InvoiceId == invoice.InvoiceId)).OpenAmount);
        Assert.Equal(invoice.SubtotalAmount, credits.Sum(c => c.SubtotalAmount));
        Assert.Equal(finalSubtotalCents / 100m, Assert.Single(credits[^1].Lines).LineSubtotalAmount);
        var page = (await client.GetFromJsonAsync<TaxRegisterPage>(
            $"{root}/finance/tax-registers/PPN_OUTPUT?From=2026-11-19&To=2026-11-19", JsonOptions))!;
        Assert.Equal(4, page.TotalCount);
        Assert.Equal(0m, page.Items.Sum(row => decimal.Parse(row.BaseAmount, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(0m, page.Items.Sum(row => decimal.Parse(row.TaxAmount, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public async Task S38_PG_ZeroTaxCustomerCreditReportsRequiredEvidenceAsSupplied()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedS14WorldAsync(fx, requiresOutputEvidence: false, unitPrice: 3m);
        using var factory = fx.CreateApiFactory();
        using var client = await SignInAndGetCsrfAsync(factory, world.FinanceControllerEmail, world.Password);
        var root = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}";
        var date = new DateOnly(2026, 11, 19);
        using var draft = await client.PostAsJsonAsync($"{root}/billing/invoices", new CreateCustomerInvoiceRequest(
            world.ApprovedSoId, world.PpnOut11Id, date, date.AddDays(30), null, "s38-credit-evidence-invoice", null,
            [new CreateCustomerInvoiceLineRequest(world.DispatchedShipmentLineId, 4m)]));
        Assert.True(draft.IsSuccessStatusCode, await draft.Content.ReadAsStringAsync());
        var inv = (await draft.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.True(inv.TaxAmount > 0m);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"{root}/billing/invoices/{inv.InvoiceId}/post", new PostCustomerInvoiceRequest(null))).StatusCode);
        var request = new CreateCreditNoteRequest(inv.InvoiceId, date, null, "s38-credit-evidence", null,
            [new CreateCreditNoteLineRequest(inv.Lines[0].InvoiceLineId, 0.01m)]);
        using var blocked = await client.PostAsJsonAsync($"{root}/billing/credit-notes", request);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("billing_credit_tax_evidence_required", await blocked.Content.ReadAsStringAsync());
        using var issued = await client.PostAsJsonAsync($"{root}/billing/credit-notes", request with { TaxEvidenceReference = "NR-S38" });
        Assert.True(issued.IsSuccessStatusCode, await issued.Content.ReadAsStringAsync());
        var credit = (await issued.Content.ReadFromJsonAsync<CustomerInvoiceDto>(JsonOptions))!;
        Assert.Equal(0m, credit.TaxAmount);
        var page = (await client.GetFromJsonAsync<TaxRegisterPage>(
            $"{root}/finance/tax-registers/EVIDENCE?From=2026-11-19&To=2026-11-19&EvidenceStatus=SUPPLIED", JsonOptions))!;
        Assert.Equal("NR-S38", Assert.Single(page.Items, r => r.SourceId == credit.InvoiceId).EvidenceReference);
    }

    private static async Task<S14SeedWorld> SeedS14WorldAsync(PostgresTestDatabaseFixture fx, bool foreignCurrency = false,
        bool requiresOutputEvidence = true, decimal unitPrice = 150_000m, int outputBaseDenominator = 1)
    {
        const string pw = "Pass!word1234";
        var (salesId, salesEmail, _) = await fx.CreateTestUserAsync("sales.a1.s14@test.local", "Nadia Sales", pw);
        var (financeId, financeEmail, _) = await fx.CreateTestUserAsync("fin.a1.s14@test.local", "Budi Finance", pw);
        var (procId, procEmail, _) = await fx.CreateTestUserAsync("proc.a1.s14@test.local", "Rina Proc", pw);
        var (foreignId, foreignEmail, _) = await fx.CreateTestUserAsync("for.b1.s14@test.local", "Samudra Staff", pw);

        var now = DateTimeOffset.UtcNow.AddMinutes(-30);
        var tenantAId = Guid.NewGuid();
        var entityA1Id = Guid.NewGuid();
        var entityA2Id = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var entityB1Id = Guid.NewGuid();

        await using var db = fx.CreateMigratorDbContext();
        db.Tenants.AddRange(
            Tenant.Create(tenantAId, "NUSA", "PT Nusantara Niaga Utama", now),
            Tenant.Create(tenantBId, "SMDR", "CV Samudra Teknik Mandiri", now));

        db.LegalEntities.AddRange(
            LegalEntity.Create(entityA1Id, tenantAId, "NUSA-JKT", "PT Nusantara Distribusi Jakarta", "01.111.111.1-011.000", "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityA2Id, tenantAId, "NUSA-SBY", "PT Nusantara Niaga Surabaya", "01.111.111.1-601.000", "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityB1Id, tenantBId, "SMDR-BDG", "CV Samudra Teknik Bandung", "02.222.222.2-421.000", "IDR", "ID", "Asia/Jakarta", now));

        db.TenantMemberships.AddRange(
            TenantMembership.Create(Guid.NewGuid(), tenantAId, salesId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantAId, financeId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantAId, procId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantBId, foreignId, now));

        foreach (var p in new[] { PermissionCodes.WorkspaceView, PermissionCodes.SalesRead, PermissionCodes.SalesManage, PermissionCodes.InventoryRead, PermissionCodes.InventoryManage, PermissionCodes.FinanceConfigManage })
        {
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, salesId, p, now, null, now));
        }

        foreach (var p in new[] { PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.SalesRead, PermissionCodes.SalesApprove, PermissionCodes.InventoryRead, PermissionCodes.InventoryManage, PermissionCodes.FinancePeriodApprove })
        {
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, financeId, p, now, null, now));
        }

        foreach (var p in new[] { PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.SalesRead })
        {
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA2Id, financeId, p, now, null, now));
        }

        foreach (var p in new[] { PermissionCodes.WorkspaceView, PermissionCodes.ProcurementRead, PermissionCodes.ProcurementManage })
        {
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, procId, p, now, null, now));
        }

        foreach (var p in new[] { PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost })
        {
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantBId, entityB1Id, foreignId, p, now, null, now));
        }

        db.ApprovalPolicies.Add(
            ApprovalPolicy.Create(Guid.NewGuid(), tenantAId, entityA1Id, SalesPolicyDefaults.SalesOrderApprovalPolicyCode, "SO Approval", true, false, now));

        var arAcct = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "1200", "Piutang Usaha", GlAccountTypes.Asset, GlAccountCategories.AccountsReceivable, null, true, true, now);
        var invAcct = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "1300", "Persediaan", GlAccountTypes.Asset, GlAccountCategories.InventoryAsset, null, true, true, now);
        var ppnOutAcct = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "2210", "PPN Keluaran", GlAccountTypes.Liability, GlAccountCategories.TaxPayable, null, true, false, now);
        var revAcct = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "4100", "Pendapatan Penjualan", GlAccountTypes.Revenue, GlAccountCategories.SalesRevenue, null, true, false, now);
        var cogsAcct = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "5100", "HPP", GlAccountTypes.Expense, GlAccountCategories.CogsExpense, null, true, false, now);
        db.GlAccounts.AddRange(arAcct, invAcct, ppnOutAcct, revAcct, cogsAcct);

        db.AccountMappings.AddRange(
            AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, GlMappingPurposes.ArTradeControl, arAcct, "AR 1200", financeId, now),
            AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, GlMappingPurposes.InventoryAsset, invAcct, "Inv 1300", financeId, now),
            AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, GlMappingPurposes.PpnOutputTax, ppnOutAcct, "PPN Out 2210", financeId, now),
            AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, GlMappingPurposes.SalesRevenueDefault, revAcct, "Sales Rev 4100", financeId, now),
            AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, GlMappingPurposes.CogsDefault, cogsAcct, "COGS 5100", financeId, now));

        if (foreignCurrency)
        {
            db.Currencies.AddRange(CurrencyRecord.Create(tenantAId, "IDR", "Indonesian Rupiah", "Rp", 2, now),
                CurrencyRecord.Create(tenantAId, "USD", "US Dollar", "$", 2, now));
            foreach (var (rateDay, rate) in new[] { (new DateOnly(2026, 11, 18), 15_000m), (new DateOnly(2026, 11, 19), 15_000m),
                         (new DateOnly(2026, 11, 30), 15_200m), (new DateOnly(2026, 12, 1), 15_500m), (new DateOnly(2026, 12, 2), 15_800m) })
            {
                foreach (var category in new[] { ExchangeRateTypes.Accounting, ExchangeRateTypes.Tax })
                {
                    var quote = ExchangeRate.CreateDraft(Guid.NewGuid(), tenantAId, "USD", "IDR", category, rateDay,
                        rate, "Synthetic approved rate", salesId, now);
                    quote.Approve(financeId, now.AddSeconds(1));
                    db.ExchangeRates.Add(quote);
                }
            }

            foreach (var (code, type, purpose) in new[]
            {
                ("4151", GlAccountTypes.Revenue, GlMappingPurposes.FxRealizedGain),
                ("5350", GlAccountTypes.Expense, GlMappingPurposes.FxRealizedLoss),
                ("4152", GlAccountTypes.Revenue, GlMappingPurposes.FxUnrealizedGain),
                ("5351", GlAccountTypes.Expense, GlMappingPurposes.FxUnrealizedLoss)
            })
            {
                var account = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, code, purpose, type,
                    GlAccountCategories.General, null, true, false, now);
                db.GlAccounts.Add(account);
                db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, purpose, account, null, financeId, now));
            }
        }

        db.FinancialPeriods.AddRange(
            FinancialPeriod.Create(Guid.NewGuid(), tenantAId, entityA1Id, "2026-10", 2026, 10, new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), FinancialPeriodStatuses.Closed, now),
            FinancialPeriod.Create(Guid.NewGuid(), tenantAId, entityA1Id, "2026-11", 2026, 11, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), FinancialPeriodStatuses.Open, now));

        var ppnOut11 = TaxCode.Create(
            Guid.NewGuid(), tenantAId, entityA1Id, "PPN-OUT-11", "PPN Keluaran 11%",
            TaxFamilies.Ppn, TaxDirections.Output, TaxTreatmentClasses.StandardTaxable,
            11m, 1, outputBaseDenominator, requiresOutputEvidence, false, ppnOutAcct.AccountId, new DateOnly(2025, 1, 1), null,
            TaxReviewStatuses.UnreviewedConfigurable, "OD-07", now);
        var ppnOutExempt = TaxCode.Create(
            Guid.NewGuid(), tenantAId, entityA1Id, "PPN-OUT-EXEMPT", "PPN Dibebaskan 0%",
            TaxFamilies.Ppn, TaxDirections.Output, TaxTreatmentClasses.Exempt,
            0m, 1, 1, true, false, null, new DateOnly(2025, 1, 1), null,
            TaxReviewStatuses.UnreviewedConfigurable, "OD-07", now);
        db.TaxCodes.AddRange(ppnOut11, ppnOutExempt);

        var cust = Partner.Create(Guid.NewGuid(), tenantAId, "PT-CUST-001", "PT Graha Ritel Nusantara", "Graha Ritel", false, true, "01.777.332.1-011.000", TaxPkpStatuses.Pkp, EntityScopeModes.AllEntities, now);
        var pcs = UnitOfMeasure.Create(Guid.NewGuid(), tenantAId, "PCS", "Pieces", 0, now);
        var itemValve = Item.Create(Guid.NewGuid(), tenantAId, "ITM-VALVE-01", "Katup Industri PN16", ItemKinds.StockedGood, pcs.UomId, pcs.UomId, pcs.UomId, EntityScopeModes.AllEntities, now);
        db.Partners.Add(cust);
        db.UnitsOfMeasure.Add(pcs);
        db.Items.Add(itemValve);
        await db.SaveChangesAsync();

        var layout = await InventoryAvailabilityService.EnsureDefaultWarehouseAndLocationsAsync(db, tenantAId, entityA1Id, now, CancellationToken.None);
        var locMain = layout.LocationsByCode[InventoryAvailabilityDefaults.DefaultMainLocationCode];

        var pos = StockPosition.CreateInitial(Guid.NewGuid(), tenantAId, entityA1Id, itemValve.ItemId, pcs.UomId, now);
        pos.ApplyInboundReceipt(20m, StockStatuses.Unrestricted, now);
        var pool = ValuationPool.CreateInitial(Guid.NewGuid(), tenantAId, entityA1Id, itemValve.ItemId, "IDR", pcs.UomId, now);
        pool.ApplyReceiptValuation(20m, 1_000_000m, now); // Rp 50.000/PCS
        var bal = StockLocationBalance.CreateInitial(Guid.NewGuid(), tenantAId, entityA1Id, pos.StockPositionId, itemValve.ItemId, pcs.UomId, layout.DefaultWarehouse.WarehouseId, locMain.LocationId, null, StockStatuses.Unrestricted, now);
        bal.AdjustOnHand(20m, now);
        db.StockPositions.Add(pos);
        db.ValuationPools.Add(pool);
        db.StockLocationBalances.Add(bal);
        await db.SaveChangesAsync();

        // Create & approve SO (10 PCS @ Rp 150.000/PCS) via S12 SalesOrderCoordinator
        Guid soId;
        Guid soLineId;
        await using (var txSo = await db.Database.BeginTransactionAsync())
        {
            var draft = await SalesOrderCoordinator.CreateDraftAsync(
                db,
                new CreateSoDraftCommand(
                    tenantAId, entityA1Id, "IDR", foreignCurrency ? "USD" : "IDR", cust.PartnerId,
                    new DateOnly(2026, 11, 18), new DateOnly(2026, 11, 25),
                    "Gudang Bekasi Timur", 30, "PO-CUST-S14", false, null,
                    [new SoLineInput("SO-L001", itemValve.ItemId, pcs.UomId, 10m, unitPrice, 0m, ppnOut11.TaxCodeId, null, null)],
                    salesId, now),
                CancellationToken.None);
            Assert.True(draft.Succeeded);

            var sub = await SalesOrderCoordinator.SubmitRevisionAsync(
                db,
                new SubmitSoRevisionCommand(tenantAId, entityA1Id, draft.SalesOrder!.SalesOrderId, draft.Revision!.RevisionId, salesId, now.AddMinutes(1)),
                CancellationToken.None);
            Assert.True(sub.Succeeded);

            var dec = await SalesOrderCoordinator.DecideRevisionAsync(
                db,
                new DecideSoRevisionCommand(tenantAId, entityA1Id, draft.SalesOrder.SalesOrderId, draft.Revision.RevisionId, ApprovalDecisions.Approved, "Approved for S14", null, financeId, now.AddMinutes(2)),
                CancellationToken.None);
            Assert.True(dec.Succeeded);
            await txSo.CommitAsync();

            soId = draft.SalesOrder.SalesOrderId;
            soLineId = await db.SalesOrderLines.AsNoTracking()
                .Where(l => l.TenantId == tenantAId && l.LegalEntityId == entityA1Id && l.RevisionId == draft.Revision.RevisionId)
                .Select(l => l.SoLineId)
                .SingleAsync();
        }

        // Reserve 4, Pick 4, Dispatch 4 via S13 SalesFulfillmentCoordinator
        Guid shpId;
        Guid shpLineId;
        await using (var txFul = await db.Database.BeginTransactionAsync())
        {
            var rsv = await SalesFulfillmentCoordinator.ReserveSalesOrderLineAsync(
                db,
                new ReserveSalesOrderLineCommand(tenantAId, entityA1Id, soId, soLineId, locMain.LocationId, null, 4m, "s14-seed-rsv", null, salesId, now),
                CancellationToken.None);
            Assert.True(rsv.Succeeded);

            var pck = await SalesFulfillmentCoordinator.CreatePickOrderAsync(
                db,
                new CreatePickOrderCommand(tenantAId, entityA1Id, soId, true, "s14-seed-pck", null, [new PickLineInput(rsv.Reservation!.StockReservationId, 4m, 4m)], salesId, now),
                CancellationToken.None);
            Assert.True(pck.Succeeded);

            var shp = await SalesFulfillmentCoordinator.DispatchShipmentAsync(
                db,
                new DispatchSalesShipmentCommand(
                    tenantAId, entityA1Id, "IDR", pck.PickOrder!.PickOrderId,
                    new DateOnly(2026, 11, 19), "SJ-S14-SEED-001", "Internal Fleet", "B 1234 XY", "s14-seed-shp", null,
                    null, salesId, now),
                CancellationToken.None);
            Assert.True(shp.Succeeded);
            await txFul.CommitAsync();

            shpId = shp.Shipment!.ShipmentId;
            shpLineId = shp.Lines[0].ShipmentLineId;
        }

        return new S14SeedWorld(
            tenantAId, entityA1Id, entityA2Id, tenantBId, entityB1Id,
            salesId, salesEmail, financeId, financeEmail, procId, procEmail, foreignId, foreignEmail,
            ppnOut11.TaxCodeId, ppnOutExempt.TaxCodeId, soId, shpId, shpLineId, pw);
    }
}
