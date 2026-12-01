using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.Documents;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Partners;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S24ApArCompletenessPostgresTests
{
    private static async Task<(Guid SupplierId, Guid CustomerId, Guid DeptId, Guid DocId, Guid BankId, Guid SupAdvAccId, Guid CustAdvAccId, Guid RoundAccId)> SeedS24WorldAsync(
        PostgresTestDatabaseFixture fx, W.World w)
    {
        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        var supplierId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var deptId = Guid.NewGuid();
        var docId = Guid.NewGuid();
        var bankId = Guid.NewGuid();
        var supAdvAccId = Guid.NewGuid();
        var custAdvAccId = Guid.NewGuid();
        var roundAccId = Guid.NewGuid();

        await using var db = fx.CreateMigratorDbContext();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.tenant_id', {w.TenantAId.ToString("D")}, true)");
        var approverId = await db.Users.Where(u => u.Email == w.ApproverEmail).Select(u => u.Id).SingleAsync();
        foreach (var (actor, perm) in new[]
        {
            (w.ControllerId, PermissionCodes.ApManage),
            (w.ControllerId, PermissionCodes.ApApprove),
            (w.ControllerId, PermissionCodes.FinanceJournalPost),
            (approverId, PermissionCodes.ApApprove),
            (approverId, PermissionCodes.FinanceJournalApprove),
            (approverId, PermissionCodes.FinanceConfigManage)
        })
        {
            if (!await db.EntityAccessGrants.AnyAsync(g => g.TenantId == w.TenantAId && g.LegalEntityId == w.EntityA1Id && g.UserId == actor && g.PermissionCode == perm))
                db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, actor, perm, now, null, now));
        }

        var supAdvAcc = GlAccount.Create(supAdvAccId, w.TenantAId, w.EntityA1Id, "1140", "Uang Muka Pemasok",
            GlAccountTypes.Asset, GlAccountCategories.AccountsReceivable, null, true, true, now);
        var custAdvAcc = GlAccount.Create(custAdvAccId, w.TenantAId, w.EntityA1Id, "2140", "Uang Muka Pelanggan",
            GlAccountTypes.Liability, GlAccountCategories.AccountsPayable, null, true, true, now);
        var roundAcc = GlAccount.Create(roundAccId, w.TenantAId, w.EntityA1Id, "6990", "Selisih Pembulatan Faktur",
            GlAccountTypes.Expense, GlAccountCategories.OperatingExpense, null, true, false, now);
        db.GlAccounts.AddRange(supAdvAcc, custAdvAcc, roundAcc);

        var cashAcc = await db.GlAccounts.SingleAsync(a => a.AccountId == w.CashId);
        var clearingId = await db.AccountMappings
            .Where(m => m.TenantId == w.TenantAId && m.LegalEntityId == w.EntityA1Id && m.PurposeCode == GlMappingPurposes.BankOutboundClearing)
            .Select(m => m.AccountId).SingleAsync();

        db.AccountMappings.AddRange(
            AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, GlMappingPurposes.BankMainOperating, cashAcc, "Main bank", w.ControllerId, now),
            AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, GlMappingPurposes.SupplierAdvances, supAdvAcc, "Supplier advances", w.ControllerId, now),
            AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, GlMappingPurposes.CustomerAdvances, custAdvAcc, "Customer advances", w.ControllerId, now),
            AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, GlMappingPurposes.InvoiceRounding, roundAcc, "Invoice rounding", w.ControllerId, now));

        db.BankAccounts.Add(BankAccount.Create(bankId, w.TenantAId, w.EntityA1Id, "BCA-S24", "BCA Operating", null,
            "111222333", "PT S24", "IDR", w.CashId, clearingId, w.ControllerId, now));
        db.Partners.AddRange(
            Partner.Create(supplierId, w.TenantAId, "SUP-S24", "PT Pemasok Jasa", "PT Pemasok Jasa", true, false, null, "UNKNOWN", "ALL_ENTITIES", now),
            Partner.Create(customerId, w.TenantAId, "CUST-S24", "PT Pelanggan Utama", "PT Pelanggan Utama", false, true, null, "UNKNOWN", "ALL_ENTITIES", now));
        db.DimensionValues.Add(DimensionValue.Create(deptId, w.TenantAId, DimensionTypes.Department, "GA", "General Affairs", DimensionEntityScopes.AllEntities, now));
        db.BusinessDocuments.Add(BusinessDocument.Create(docId, w.TenantAId, w.EntityA1Id, "DOC-2026-00001", "evidence.pdf",
            "application/pdf", DocumentCategories.General, Encoding.UTF8.GetBytes("%PDF-1.4\nS24 evidence"), "Evidence", w.ControllerId, now));

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (supplierId, customerId, deptId, docId, bankId, supAdvAccId, custAdvAccId, roundAccId);
    }

    [Fact]
    public async Task S24_API_01_NonPoExpenseBillRoundingSupplierAdvanceRefundReceivableAndReleaseEvidence()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        var s = await SeedS24WorldAsync(fx, w);

        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await W.CreateYearAsync(preparer, w, 2026);
        await TestAuthFlow.StepUpWithPasswordAsync(preparer, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, W.Password);

        var scope = $"/api/workspaces/{w.TenantAId}/entities/{w.EntityA1Id}";
        var date = new DateOnly(2026, 5, 10);

        // 0. Manual journal to SUPPLIER_ADVANCES control account is refused.
        var manualCtrl = await preparer.PostAsJsonAsync($"{W.Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S24-CTRL", date, "IDR", "Blocked",
            [
                new(s.SupAdvAccId, null, 10_000m, 0m, null, null, null),
                new(w.CashId, null, 0m, 10_000m, null, null, null)
            ], null));
        Assert.Equal(HttpStatusCode.Conflict, manualCtrl.StatusCode);
        Assert.Contains("control_account_manual_posting_blocked", await manualCtrl.Content.ReadAsStringAsync());

        // 1. Non-PO expense bill: reject rounding > Rp 1,000, reject missing evidence doc, create & four-eyes approve/post valid bill.
        var badRound = await preparer.PostAsJsonAsync($"{scope}/payables/expense-bills", new
        {
            supplierPartnerId = s.SupplierId, supplierInvoiceNumber = "UTIL-BAD", invoiceDate = date, dueDate = date.AddDays(30),
            expenseAccountId = w.ExpenseId, departmentId = s.DeptId, evidenceDocumentId = s.DocId,
            expenseSubtotal = 500_000m, headerRoundingAmount = 1_500m
        });
        Assert.Equal(HttpStatusCode.BadRequest, badRound.StatusCode);
        Assert.Contains("rounding_exceeds_policy_limit", await badRound.Content.ReadAsStringAsync());

        var badDoc = await preparer.PostAsJsonAsync($"{scope}/payables/expense-bills", new
        {
            supplierPartnerId = s.SupplierId, supplierInvoiceNumber = "UTIL-NODOC", invoiceDate = date, dueDate = date.AddDays(30),
            expenseAccountId = w.ExpenseId, departmentId = s.DeptId, evidenceDocumentId = Guid.NewGuid(),
            expenseSubtotal = 500_000m, headerRoundingAmount = 0m
        });
        Assert.Equal(HttpStatusCode.NotFound, badDoc.StatusCode);

        var createdBill = await preparer.PostAsJsonAsync($"{scope}/payables/expense-bills", new
        {
            supplierPartnerId = s.SupplierId, supplierInvoiceNumber = "UTIL-2026-05", invoiceDate = date, dueDate = date.AddDays(30),
            expenseAccountId = w.ExpenseId, departmentId = s.DeptId, evidenceDocumentId = s.DocId,
            expenseSubtotal = 500_000m, headerRoundingAmount = 300m, notes = "May electricity"
        });
        Assert.Equal(HttpStatusCode.Created, createdBill.StatusCode);
        var billId = (await createdBill.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("bill").GetProperty("supplierBillId").GetGuid();

        // Self-approval blocked.
        Assert.Equal(HttpStatusCode.Forbidden,
            (await preparer.PostAsJsonAsync($"{scope}/payables/expense-bills/{billId}/approve-post", new { postingDate = date })).StatusCode);

        // Approve & post + idempotent replay.
        var approvedBill = await approver.PostAsJsonAsync($"{scope}/payables/expense-bills/{billId}/approve-post", new { postingDate = date });
        Assert.Equal(HttpStatusCode.OK, approvedBill.StatusCode);
        var payableId = (await approvedBill.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("payable").GetProperty("payableItemId").GetGuid();
        Assert.Equal(HttpStatusCode.OK,
            (await approver.PostAsJsonAsync($"{scope}/payables/expense-bills/{billId}/approve-post", new { postingDate = date })).StatusCode);

        // 2. Supplier advance: create 300,000 -> approve -> apply 200,000 to non-PO payable -> reconcile -> refund 100,000.
        var advResp = await preparer.PostAsJsonAsync($"{scope}/payables/advances", new { partnerId = s.SupplierId, advanceDate = date, reference = "DP-MAY", amount = 300_000m });
        Assert.Equal(HttpStatusCode.Created, advResp.StatusCode);
        var advId = (await advResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("advanceId").GetGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await preparer.PostAsync($"{scope}/payables/advances/{advId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsync($"{scope}/payables/advances/{advId}/approve", null)).StatusCode);

        var applied = await approver.PostAsJsonAsync($"{scope}/payables/advances/{advId}/apply",
            new { targetId = payableId, amount = 200_000m, postingDate = date, reference = "APPLY-1" });
        Assert.Equal(HttpStatusCode.OK, applied.StatusCode);

        var rep1 = await preparer.GetFromJsonAsync<AccountingReportsOverviewResponse>($"{W.Reports(w)}/overview", TestAuthFlow.JsonOptions);
        var supAdvRecon1 = Assert.Single(rep1!.Reconciliations, r => r.PurposeCode == GlMappingPurposes.SupplierAdvances);
        Assert.Equal("RECONCILED", supAdvRecon1.Status);
        Assert.Equal(100_000m, supAdvRecon1.GlBalance);

        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsJsonAsync($"{scope}/payables/advances/{advId}/refund",
            new { amount = 100_000m, postingDate = date, reference = "REFUND-DP" })).StatusCode);

        // 3. Post-payment supplier refund receivable (OD-05) on the 200,000 paid portion -> approve -> settle.
        var refRecResp = await preparer.PostAsJsonAsync($"{scope}/payables/refund-receivables", new
        {
            payableItemId = payableId, creditAccountId = w.ExpenseId, departmentId = s.DeptId,
            amount = 50_000m, requestDate = date, reason = "Overbilling adjustment after payment"
        });
        Assert.Equal(HttpStatusCode.Created, refRecResp.StatusCode);
        var refRecId = (await refRecResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("refundReceivableId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsJsonAsync($"{scope}/payables/refund-receivables/{refRecId}/approve", new { postingDate = date })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsJsonAsync($"{scope}/payables/refund-receivables/{refRecId}/settle", new { postingDate = date, bankReference = "BANK-RFD-1" })).StatusCode);

        var rep2 = await preparer.GetFromJsonAsync<AccountingReportsOverviewResponse>($"{W.Reports(w)}/overview", TestAuthFlow.JsonOptions);
        Assert.All(rep2!.Reconciliations, r => Assert.Equal("RECONCILED", r.Status));

        // 4. OD-06 structured payment release evidence (bankConfirmationDocumentId).
        var prop = await preparer.PostAsJsonAsync($"{scope}/payments", new CreateSupplierPaymentProposalRequest(
            s.BankId, s.SupplierId, "BCA", "999888", "PT Pemasok Jasa", PaymentMethods.BankTransferIdr, date, "Final settlement",
            [new PaymentAllocationInputRequest(payableId, 300_300m, null)]));
        Assert.True(prop.IsSuccessStatusCode, await prop.Content.ReadAsStringAsync());
        var payId = (await prop.Content.ReadFromJsonAsync<SupplierPaymentDetailResponse>(TestAuthFlow.JsonOptions))!.Payment.SupplierPaymentId;
        Assert.True((await preparer.PostAsJsonAsync($"{scope}/payments/{payId}/simulate-file", new SimulatePaymentInstructionRequest(null))).IsSuccessStatusCode);
        Assert.True((await preparer.PostAsJsonAsync($"{scope}/payments/{payId}/submit", new { })).IsSuccessStatusCode);

        var bogusDocRelease = await approver.PostAsJsonAsync($"{scope}/payments/{payId}/release",
            new ReleaseSupplierPaymentRequest(date, "REL-BAD", "s24-rel-1", Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.NotFound, bogusDocRelease.StatusCode);
        Assert.Contains("bank_confirmation_document_not_found", await bogusDocRelease.Content.ReadAsStringAsync());

        var validDocRelease = await approver.PostAsJsonAsync($"{scope}/payments/{payId}/release",
            new ReleaseSupplierPaymentRequest(date, "REL-OK-01", "s24-rel-2", s.DocId));
        Assert.True(validDocRelease.IsSuccessStatusCode, await validDocRelease.Content.ReadAsStringAsync());
        await using var verifyDb = fx.CreateMigratorDbContext();
        Assert.Equal(s.DocId, (await verifyDb.SupplierPayments.SingleAsync(p => p.SupplierPaymentId == payId)).BankConfirmationDocumentId);
    }

    [Fact]
    public async Task S24_API_02_CustomerAdvanceArWriteOffCreditLimitRlsAndM29RoundTrip()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        var s = await SeedS24WorldAsync(fx, w);

        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await W.CreateYearAsync(preparer, w, 2026);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, W.Password);

        var date = new DateOnly(2026, 6, 5);
        Guid receivableId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            var arAcc = await db.AccountMappings.Where(m => m.TenantId == w.TenantAId && m.LegalEntityId == w.EntityA1Id && m.PurposeCode == GlMappingPurposes.ArTradeControl).Select(m => m.AccountId).SingleAsync();
            await using var tx = await db.Database.BeginTransactionAsync();
            var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
                w.TenantAId, w.EntityA1Id, "IDR", date, "IDR", "Seed AR invoice", "BILLING", "CUSTOMER_INVOICE", "seed-inv", "s24:seed-ar",
                [new(arAcc, "AR", 500_000m, 0m, PartnerId: s.CustomerId), new(w.RevenueId, "Rev", 0m, 500_000m, PartnerId: s.CustomerId)],
                w.ControllerId, DateTimeOffset.UtcNow), CancellationToken.None);
            Assert.True(jrn.Succeeded, jrn.ErrorDetail);
            var cust = await db.Partners.SingleAsync(p => p.PartnerId == s.CustomerId);
            var invId = Guid.NewGuid();
            var run = OpeningRun.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, OpeningRunAreas.Ar, "seed", w.ControllerId, DateTimeOffset.UtcNow);
            var line = OpeningRunLine.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, run.RunId, 1, s.CustomerId, null, null, null, "INV-S24-1", date, date.AddDays(30), 0m, 500_000m, null, null, null, DateTimeOffset.UtcNow);
            db.OpeningRuns.Add(run);
            db.OpeningRunLines.Add(line);
            var inv = CustomerInvoice.CreateOpening(invId, run, line, cust, DateTimeOffset.UtcNow);
            receivableId = Guid.NewGuid();
            inv.MarkPosted(jrn.Journal!.JournalId, jrn.Journal.JournalNumber, receivableId, null, w.ControllerId, DateTimeOffset.UtcNow);
            db.CustomerInvoices.Add(inv);
            db.CustomerReceivables.Add(CustomerReceivable.Create(receivableId, w.TenantAId, w.EntityA1Id, "AR-S24-0001", invId, "INV-S24-1",
                s.CustomerId, cust.PartnerCode, cust.LegalName, date, date.AddDays(30), "IDR", 500_000m, jrn.Journal.JournalId, jrn.Journal.JournalNumber, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        var scope = $"/api/workspaces/{w.TenantAId}/entities/{w.EntityA1Id}";

        // 1. Customer credit limit & exposure check.
        var limResp = await approver.PutAsJsonAsync($"{scope}/receivables/customers/{s.CustomerId}/credit-limit", new { creditLimitIdr = 400_000m });
        Assert.Equal(HttpStatusCode.OK, limResp.StatusCode);
        var exp = await limResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(500_000m, exp.GetProperty("openReceivablesIdr").GetDecimal());
        Assert.True(exp.GetProperty("exceedsLimit").GetBoolean());

        // 2. Customer advance 350,000 -> approve -> apply 250,000 -> reconcile -> refund 100,000.
        var cAdvResp = await preparer.PostAsJsonAsync($"{scope}/receivables/advances", new { partnerId = s.CustomerId, advanceDate = date, reference = "CUST-DEP-1", amount = 350_000m });
        Assert.Equal(HttpStatusCode.Created, cAdvResp.StatusCode);
        var cAdvId = (await cAdvResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("advanceId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsync($"{scope}/receivables/advances/{cAdvId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await preparer.PostAsJsonAsync($"{scope}/receivables/advances/{cAdvId}/apply",
            new { targetId = receivableId, amount = 250_000m, postingDate = date, reference = "AR-APPLY-1" })).StatusCode);

        var rep1 = await preparer.GetFromJsonAsync<AccountingReportsOverviewResponse>($"{W.Reports(w)}/overview", TestAuthFlow.JsonOptions);
        var custAdvRecon = Assert.Single(rep1!.Reconciliations, r => r.PurposeCode == GlMappingPurposes.CustomerAdvances);
        Assert.Equal("RECONCILED", custAdvRecon.Status);
        Assert.Equal(100_000m, custAdvRecon.GlBalance);

        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsJsonAsync($"{scope}/receivables/advances/{cAdvId}/refund",
            new { amount = 100_000m, postingDate = date, reference = "CUST-RFD-1" })).StatusCode);

        // 3. AR write-off for remaining 250,000 -> four-eyes approve -> open AR == 0 & reconciled.
        var woResp = await preparer.PostAsJsonAsync($"{scope}/receivables/write-offs", new
        {
            receivableId, expenseAccountId = w.ExpenseId, departmentId = s.DeptId,
            amount = 250_000m, postingDate = date, reason = "Customer insolvency write-off"
        });
        Assert.Equal(HttpStatusCode.Created, woResp.StatusCode);
        var woId = (await woResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("writeOffId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsync($"{scope}/receivables/write-offs/{woId}/approve", null)).StatusCode);

        var rep2 = await preparer.GetFromJsonAsync<AccountingReportsOverviewResponse>($"{W.Reports(w)}/overview", TestAuthFlow.JsonOptions);
        Assert.All(rep2!.Reconciliations, r => Assert.Equal("RECONCILED", r.Status));

        // 4. RLS negative + insert-only enforcement on application logs under athera_app.
        await using (var conn = new NpgsqlConnection(fx.RuntimeConnectionString))
        {
            await conn.OpenAsync();
            foreach (var table in new[]
            {
                "ap.supplier_advances", "ap.supplier_advance_applications", "ap.supplier_refund_receivables",
                "ar.customer_advances", "ar.customer_advance_applications", "ar.receivable_write_offs"
            })
            {
                await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table}", conn);
                Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
            }

            await using var tx = await conn.BeginTransactionAsync();
            await using (var setT = new NpgsqlCommand($"SELECT set_config('app.tenant_id', '{w.TenantAId:D}', true)", conn, tx))
                await setT.ExecuteNonQueryAsync();
            var ex = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var del = new NpgsqlCommand("DELETE FROM ar.customer_advance_applications", conn, tx);
                await del.ExecuteNonQueryAsync();
            });
            Assert.Equal("42501", ex.SqlState);
            await tx.RollbackAsync();
        }

        // 5. M29 down/up migration round-trip.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.MigrateAsync("20261201124233_M28_Dimensions");
            await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand("SELECT to_regclass('ap.supplier_advances') IS NULL AND to_regclass('ar.customer_advances') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);

            await db.Database.MigrateAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE ((n.nspname = 'ap' AND c.relname IN ('supplier_advances', 'supplier_advance_applications', 'supplier_refund_receivables'))
                    OR (n.nspname = 'ar' AND c.relname IN ('customer_advances', 'customer_advance_applications', 'receivable_write_offs')))
                  AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(6L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
        }
    }
}
