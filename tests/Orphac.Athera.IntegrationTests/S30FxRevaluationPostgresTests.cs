using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Tax;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S30FxRevaluationPostgresTests
{
    [Fact]
    public async Task S30_PG_02_IntercompanyRevaluationPreservesFourDecimalLedgerPrecision()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        var now = DateTimeOffset.UtcNow;
        var date = new DateOnly(2026, 1, 2);
        var periodId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var departmentId = Guid.NewGuid();
        var gainId = Guid.NewGuid();
        await using var db = fx.CreateMigratorDbContext();
        var approver = await db.Users.SingleAsync(u => u.Email == w.ApproverEmail);
        var rate = ExchangeRate.CreateDraft(Guid.NewGuid(), w.TenantAId, "USD", "IDR", ExchangeRateTypes.Accounting,
            date, 1m, "test", w.ControllerId, now);
        rate.Approve(approver.Id, now);
        var gain = GlAccount.Create(gainId, w.TenantAId, w.EntityA1Id, "7195", "Unrealized FX gain", GlAccountTypes.Revenue,
            GlAccountCategories.General, null, true, false, now);
        var entity = await db.LegalEntities.SingleAsync(e => e.LegalEntityId == w.EntityA1Id);
        entity.SetRequireDepartmentOnPnl(true, now);
        db.AddRange(
            CurrencyRecord.Create(w.TenantAId, "IDR", "Indonesian Rupiah", "Rp", 2, now),
            CurrencyRecord.Create(w.TenantAId, "USD", "US Dollar", "$", 2, now),
            rate,
            gain,
            AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, GlMappingPurposes.FxUnrealizedGain,
                gain, null, w.ControllerId, now),
            DimensionValue.Create(departmentId, w.TenantAId, DimensionTypes.Department, "AFF", "Affiliate operations", null, now),
            FinancialPeriod.Create(periodId, w.TenantAId, w.EntityA1Id, "2026-01", 2026, 1,
                date.AddDays(-1), date.AddDays(29), FinancialPeriodStatuses.Open, now),
            FinancialPeriod.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, "2026-02", 2026, 2,
                new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28), FinancialPeriodStatuses.Open, now),
            GlAccount.Create(accountId, w.TenantAId, w.EntityA1Id, "1495", "Due from affiliate", GlAccountTypes.Asset,
                GlAccountCategories.IntercompanyDueFrom, null, true, true, now));
        await db.SaveChangesAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        var post = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            w.TenantAId, w.EntityA1Id, "IDR", date, "USD", "Affiliate balance", GlSourceModules.Intercompany,
            "TEST", "affiliate-1", "affiliate-1",
            [
                new(accountId, null, 125.235m, 0m, TransactionCurrencyCode: "USD", ExchangeRate: 1m,
                    TransactionDebitAmount: 125.235m, TransactionCreditAmount: 0m),
                new(w.RevenueId, null, 0m, 125.235m, DepartmentId: departmentId)
            ], w.ControllerId, now), default);
        Assert.True(post.Succeeded, post.ErrorDetail);
        var unchanged = await FxRevaluationService.PreviewAsync(db, w.TenantAId, w.EntityA1Id, periodId, default);
        var line = Assert.Single(unchanged!.Lines);
        Assert.Equal(0m, line.UnrealizedGainLoss);
        Assert.Equal(125.235m, line.HistoricalFunctionalAmount);
        Assert.Equal(125.235m, line.RevaluedFunctionalAmount);
        var closingRate = ExchangeRate.CreateDraft(Guid.NewGuid(), w.TenantAId, "USD", "IDR", ExchangeRateTypes.Accounting,
            date.AddDays(1), 1.00001m, "test close", w.ControllerId, now);
        closingRate.Approve(approver.Id, now);
        db.ExchangeRates.Add(closingRate);
        await db.SaveChangesAsync();
        var changed = await FxRevaluationService.PreviewAsync(db, w.TenantAId, w.EntityA1Id, periodId, default);
        Assert.Equal(0.0013m, changed!.TotalUnrealizedGain);
        Assert.Equal(0.0013m, changed.NetUnrealizedAmount);
        var result = await FxRevaluationService.RunAsync(db, w.TenantAId, w.EntityA1Id, periodId,
            "s35-department", w.ControllerId, now, default);
        Assert.True(result.Succeeded, result.ErrorDetail);
        var adjustments = await db.JournalLines.Where(l => l.AccountId == gainId
            && (l.JournalId == result.Run!.RevaluationJournalId || l.JournalId == result.Run.ReversalJournalId)).ToArrayAsync();
        Assert.Equal(2, adjustments.Length);
        Assert.All(adjustments, line => Assert.Equal(departmentId, line.DepartmentId));

        var close = await AccountingReportsService.ClosePeriodAsync(db, w.TenantAId, w.EntityA1Id, periodId,
            "Close January", w.ControllerId, now, default);
        Assert.True(close.Succeeded, close.Detail);
        var department = await db.DimensionValues.SingleAsync(d => d.DimensionValueId == departmentId);
        department.Update(department.Name, null, "INACTIVE", now);
        await db.SaveChangesAsync();

        var request = await PeriodReopenService.SubmitPeriodAsync(db, w.TenantAId, w.EntityA1Id, periodId,
            "Correct January", w.ControllerId, now, default);
        Assert.True(request.Succeeded, request.ErrorDetail);
        var reopened = await PeriodReopenService.DecideAsync(db, w.TenantAId, w.EntityA1Id, "IDR",
            request.Request!.ApprovalId, ApprovalDecisions.Approved, "Approved", approver.Id, now, default);
        Assert.True(reopened.Succeeded, reopened.ErrorDetail);

        var superseded = await db.FxRevaluationRuns.AsNoTracking().SingleAsync(r => r.RunId == result.Run!.RunId);
        Assert.Equal(FxRevaluationRunStatuses.Superseded, superseded.Status);
        var undo = await db.JournalLines.Where(l => l.AccountId == gainId
            && (l.JournalId == superseded.UndoRevaluationJournalId || l.JournalId == superseded.UndoReversalJournalId)).ToArrayAsync();
        Assert.Equal(2, undo.Length);
        Assert.All(undo, line => Assert.Equal(departmentId, line.DepartmentId));
    }

    [Fact]
    public async Task S30_PG_01_RevaluesOpenMonetaryItemsExcludesNonMonetaryAutoReversesGatesCloseSupersedesOnReopenRlsAndM35RoundTrip()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);

        var now = DateTimeOffset.UtcNow;
        var supplierId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var bankUsdGlId = Guid.NewGuid();
        var supAdvGlId = Guid.NewGuid();
        var unrealGainGlId = Guid.NewGuid();
        var unrealLossGlId = Guid.NewGuid();
        var deptId = Guid.NewGuid();
        var docId = Guid.NewGuid();
        Guid clearingGlId;
        Guid arGlId;
        Guid invGlId;
        Guid approverId;
        Guid janPeriodId;
        Guid febPeriodId;

        await using (var db = fx.CreateMigratorDbContext())
        {
            approverId = await db.Users.Where(u => u.Email == w.ApproverEmail).Select(u => u.Id).SingleAsync();

            var periods = new List<FinancialPeriod>();
            for (var m = 1; m <= 12; m++)
            {
                var start = new DateOnly(2026, m, 1);
                var p = FinancialPeriod.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, $"2026-{m:D2}", 2026, m, start, start.AddMonths(1).AddDays(-1), FinancialPeriodStatuses.Open, now);
                periods.Add(p);
                db.FinancialPeriods.Add(p);
            }
            db.FinancialPeriods.Add(FinancialPeriod.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, "2026-13", 2026, 13, new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31), FinancialPeriodStatuses.Open, now));
            janPeriodId = periods[0].PeriodId;
            febPeriodId = periods[1].PeriodId;

            db.Currencies.AddRange(
                CurrencyRecord.Create(w.TenantAId, "IDR", "Indonesian Rupiah", "Rp", 2, now),
                CurrencyRecord.Create(w.TenantAId, "USD", "US Dollar", "$", 2, now));

            ExchangeRate MakeRate(DateOnly date, decimal rate, string src)
            {
                var r = ExchangeRate.CreateDraft(Guid.NewGuid(), w.TenantAId, "USD", "IDR", ExchangeRateTypes.Accounting, date, rate, src, w.ControllerId, now);
                r.Approve(approverId, now.AddMinutes(1));
                return r;
            }
            db.ExchangeRates.AddRange(
                MakeRate(new DateOnly(2026, 1, 1), 16_000m, "BI-2026-01-01"),
                MakeRate(new DateOnly(2026, 1, 31), 16_500m, "BI-2026-01-31"));

            var existingMap = await db.AccountMappings.AsNoTracking()
                .Where(m => m.TenantId == w.TenantAId && m.LegalEntityId == w.EntityA1Id)
                .ToDictionaryAsync(m => m.PurposeCode, m => m.AccountId, StringComparer.Ordinal);
            clearingGlId = existingMap[GlMappingPurposes.BankOutboundClearing];
            arGlId = existingMap[GlMappingPurposes.ArTradeControl];
            invGlId = existingMap[GlMappingPurposes.InventoryAsset];

            var bankUsdAcc = GlAccount.Create(bankUsdGlId, w.TenantAId, w.EntityA1Id, "1115", "Bank USD", GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, false, now);
            bankUsdAcc.ConfigureForeignCurrency("USD", true, now);
            var supAdvAcc = GlAccount.Create(supAdvGlId, w.TenantAId, w.EntityA1Id, "1450", "Uang Muka Pemasok", GlAccountTypes.Asset, GlAccountCategories.General, null, true, true, now);
            var unrealGainAcc = GlAccount.Create(unrealGainGlId, w.TenantAId, w.EntityA1Id, "7120", "Laba Selisih Kurs Belum Terealisasi", GlAccountTypes.Revenue, GlAccountCategories.General, null, true, false, now);
            var unrealLossAcc = GlAccount.Create(unrealLossGlId, w.TenantAId, w.EntityA1Id, "7220", "Rugi Selisih Kurs Belum Terealisasi", GlAccountTypes.Expense, GlAccountCategories.General, null, true, false, now);
            var cashAcc = await db.GlAccounts.SingleAsync(a => a.AccountId == w.CashId);
            var revAcc = await db.GlAccounts.SingleAsync(a => a.AccountId == w.RevenueId);
            db.GlAccounts.AddRange(bankUsdAcc, supAdvAcc, unrealGainAcc, unrealLossAcc);

            foreach (var (purpose, acc) in new (string, GlAccount)[]
            {
                (GlMappingPurposes.BankMainOperating, cashAcc),
                (GlMappingPurposes.SupplierAdvances, supAdvAcc),
                (GlMappingPurposes.SalesRevenueDefault, revAcc),
                (GlMappingPurposes.FxUnrealizedGain, unrealGainAcc),
                (GlMappingPurposes.FxUnrealizedLoss, unrealLossAcc),
            })
            {
                if (!existingMap.ContainsKey(purpose))
                {
                    db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, purpose, acc, null, w.ControllerId, now));
                }
            }

            db.DimensionValues.Add(DimensionValue.Create(deptId, w.TenantAId, DimensionTypes.Department, "OPS", "Operations", DimensionEntityScopes.AllEntities, now));
            db.Partners.AddRange(
                Partner.Create(supplierId, w.TenantAId, "SUP-S30", "USD Vendor", "USD Vendor", true, false, null, TaxPkpStatuses.NonPkp, EntityScopeModes.AllEntities, now),
                Partner.Create(customerId, w.TenantAId, "CUS-S30", "USD Buyer", "USD Buyer", false, true, null, TaxPkpStatuses.NonPkp, EntityScopeModes.AllEntities, now));
            await db.SaveChangesAsync();
        }

        async Task RunTxAsync(Func<Orphac.Athera.Modules.Persistence.AtheraDbContext, Task> action)
        {
            await using var db = fx.CreateMigratorDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.tenant_id', {w.TenantAId.ToString("D")}, true)");
            await action(db);
            await tx.CommitAsync();
        }

        // Phase 1: Seed open USD monetary balances (Bank USD, AP USD, AR USD) + non-monetary Supplier Advance
        await RunTxAsync(async db =>
        {
            db.BusinessDocuments.Add(Orphac.Athera.Modules.Documents.BusinessDocument.Create(
                docId, w.TenantAId, w.EntityA1Id, "DOC-S30-1", "inv.pdf", "application/pdf",
                Orphac.Athera.Modules.Documents.DocumentCategories.SupplierInvoice, [1, 2, 3, 4], "s30-doc-1", w.ControllerId, now));
            await db.SaveChangesAsync();

            var bankUsd = await SupplierSettlementCoordinator.UpsertBankAccountAsync(db, new UpsertBankAccountCommand(
                w.TenantAId, w.EntityA1Id, "IDR", "BANK-USD", "BCA USD", "JKT", "888-01", "PT Nusantara",
                bankUsdGlId, clearingGlId, "ACTIVE", w.ControllerId, now, "USD"), CancellationToken.None);
            Assert.True(bankUsd.Succeeded, bankUsd.ErrorDetail);

            var usdBankJrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
                w.TenantAId, w.EntityA1Id, "IDR", new DateOnly(2026, 1, 15), "USD", "Capital injection into USD bank",
                "S30_TEST", "FX_DEPOSIT", "DEP-1", "s30:dep:1",
                [
                    new(bankUsdGlId, "USD Bank Deposit", 3_200_000m, 0m, TransactionCurrencyCode: "USD", ExchangeRate: 16_000m, TransactionDebitAmount: 200m, TransactionCreditAmount: 0m),
                    new(w.CapitalId, "Capital", 0m, 3_200_000m)
                ], w.ControllerId, now), CancellationToken.None);
            Assert.True(usdBankJrn.Succeeded, usdBankJrn.ErrorDetail);

            var (expBill, expErr) = await ApArCompletenessService.CreateNonPoExpenseBillAsync(
                db, w.TenantAId, w.EntityA1Id, supplierId, "VINV-S30-USD", new DateOnly(2026, 1, 12), new DateOnly(2026, 2, 12),
                w.ExpenseId, deptId, null, null, docId, 500m, 0m, "USD cloud fee", w.ControllerId, now, CancellationToken.None, "USD");
            Assert.Null(expErr);
            var (_, _, postErr) = await ApArCompletenessService.ApproveAndPostNonPoExpenseBillAsync(
                db, w.TenantAId, w.EntityA1Id, expBill!.SupplierBillId, new DateOnly(2026, 1, 12), approverId, now, CancellationToken.None);
            Assert.Null(postErr);

            var arJrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
                w.TenantAId, w.EntityA1Id, "IDR", new DateOnly(2026, 1, 10), "USD", "USD sales invoice",
                "BILLING", "CUSTOMER_INVOICE", "INV-S30-USD", "s30:ar:1",
                [
                    new(arGlId, "AR USD", 16_000_000m, 0m, customerId, TransactionCurrencyCode: "USD", ExchangeRate: 16_000m, TransactionDebitAmount: 1_000m, TransactionCreditAmount: 0m),
                    new(w.RevenueId, "Sales USD", 0m, 16_000_000m, customerId, TransactionCurrencyCode: "USD", ExchangeRate: 16_000m, TransactionDebitAmount: 0m, TransactionCreditAmount: 1_000m)
                ], w.ControllerId, now), CancellationToken.None);
            Assert.True(arJrn.Succeeded, arJrn.ErrorDetail);
            var openingRun = OpeningRun.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, OpeningRunAreas.Ar, "USD AR", w.ControllerId, now);
            var openingLine = OpeningRunLine.Create(
                Guid.NewGuid(), w.TenantAId, w.EntityA1Id, openingRun.RunId, 1,
                partnerId: customerId, itemId: null, warehouseId: null, accountId: null,
                externalReference: "INV-S30-USD", documentDate: new DateOnly(2026, 1, 10), dueDate: new DateOnly(2026, 2, 10),
                quantity: 0m, amount: 1_000m, debitAmount: null, creditAmount: null, description: null, nowUtc: now);
            db.OpeningRuns.Add(openingRun);
            db.OpeningRunLines.Add(openingLine);
            var custPartner = await db.Partners.AsNoTracking().SingleAsync(p => p.PartnerId == customerId);
            var invStub = CustomerInvoice.CreateOpening(Guid.NewGuid(), openingRun, openingLine, custPartner, now);
            invStub.MarkPosted(arJrn.Journal!.JournalId, arJrn.Journal.JournalNumber, Guid.NewGuid(), null, w.ControllerId, now);
            db.CustomerInvoices.Add(invStub);
            var arRec = CustomerReceivable.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, "AR-S30-001", invStub.InvoiceId, "INV-S30-USD",
                customerId, "CUS-S30", "USD Buyer", new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10), "USD", 1_000m,
                arJrn.Journal.JournalId, arJrn.Journal.JournalNumber, now, 16_000m, 16_000_000m);
            db.CustomerReceivables.Add(arRec);
            await db.SaveChangesAsync();

            var (supAdv, advErr) = await ApArCompletenessService.CreateSupplierAdvanceAsync(db, w.TenantAId, w.EntityA1Id, supplierId, new DateOnly(2026, 1, 15), "ADV-S30", 500_000m, w.ControllerId, now, CancellationToken.None);
            Assert.Null(advErr);
            var (_, advPostErr) = await ApArCompletenessService.ApproveSupplierAdvanceAsync(db, w.TenantAId, w.EntityA1Id, supAdv!.AdvanceId, approverId, now, CancellationToken.None);
            Assert.Null(advPostErr);
        });

        // Phase 2: Preview, verify close blocked before revaluation, run revaluation + idempotent replay
        Guid janRun1Id = Guid.Empty;
        await RunTxAsync(async db =>
        {
            var preview = await FxRevaluationService.PreviewAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, CancellationToken.None);
            Assert.NotNull(preview);
            Assert.True(preview!.CanRun, string.Join(" | ", preview.Blockers));
            Assert.Equal(3, preview.Lines.Count);
            Assert.DoesNotContain(preview.Lines, l => l.AccountId == supAdvGlId || l.AccountId == invGlId);
            Assert.Equal(600_000m, preview.TotalUnrealizedGain);
            Assert.Equal(250_000m, preview.TotalUnrealizedLoss);
            Assert.Equal(350_000m, preview.NetUnrealizedAmount);

            var checklistBefore = await PeriodCloseChecklistService.BuildAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, CancellationToken.None);
            Assert.False(checklistBefore!.CanClose);
            Assert.Equal(CloseChecklistStatuses.Pending, checklistBefore.Items.Single(i => i.Code == CloseChecklistItemCodes.FxRevaluation).Status);

            var blockedClose = await AccountingReportsService.ClosePeriodAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, "Try close", w.ControllerId, now, CancellationToken.None);
            Assert.False(blockedClose.Succeeded);
            Assert.Equal("fx_revaluation_required", blockedClose.ErrorCode);

            var run1 = await FxRevaluationService.RunAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, "s30-jan-1", w.ControllerId, now, CancellationToken.None);
            Assert.True(run1.Succeeded, run1.ErrorDetail);
            Assert.False(run1.IdempotentReplay);
            Assert.NotNull(run1.Run!.RevaluationJournalId);
            Assert.NotNull(run1.Run.ReversalJournalId);
            janRun1Id = run1.Run.RunId;

            var revJrn = await db.JournalEntries.AsNoTracking().SingleAsync(j => j.JournalId == run1.Run.ReversalJournalId);
            Assert.Equal(new DateOnly(2026, 2, 1), revJrn.PostingDate);
            Assert.Equal(JournalEntryKinds.Reversal, revJrn.EntryKind);

            var run1Replay = await FxRevaluationService.RunAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, "s30-jan-1", w.ControllerId, now, CancellationToken.None);
            Assert.True(run1Replay.Succeeded);
            Assert.True(run1Replay.IdempotentReplay);
            Assert.Equal(run1.Run.RunId, run1Replay.Run!.RunId);
        });

        // Phase 3: Verify closing-rate Balance Sheet + RECONCILED control tie-out, then close 2026-01
        await RunTxAsync(async db =>
        {
            var snapJan = await AccountingReportsService.BuildSnapshotAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, new DateOnly(2026, 1, 31), CancellationToken.None);
            Assert.True(snapJan.TrialBalance.IsBalanced);
            Assert.Equal(16_500_000m, snapJan.BalanceSheet.AssetLines.Single(a => a.AccountId == arGlId).Amount);
            Assert.All(snapJan.Reconciliations, r => Assert.Equal("RECONCILED", r.Status));

            var closeJan = await AccountingReportsService.ClosePeriodAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, "Jan close", w.ControllerId, now, CancellationToken.None);
            Assert.True(closeJan.Succeeded, closeJan.Detail);
        });

        // Phase 4: Run Feb revaluation, then close 2026-02
        Guid febRun1Id = Guid.Empty;
        await RunTxAsync(async db =>
        {
            var runFeb = await FxRevaluationService.RunAsync(db, w.TenantAId, w.EntityA1Id, febPeriodId, "s30-feb-1", w.ControllerId, now, CancellationToken.None);
            Assert.True(runFeb.Succeeded, runFeb.ErrorDetail);
            febRun1Id = runFeb.Run!.RunId;
        });
        await RunTxAsync(async db =>
        {
            var closeFeb = await AccountingReportsService.ClosePeriodAsync(db, w.TenantAId, w.EntityA1Id, febPeriodId, "Feb close", w.ControllerId, now, CancellationToken.None);
            Assert.True(closeFeb.Succeeded, closeFeb.Detail);
        });

        // Phase 5: Reopen 2026-01 -> cascades to 2026-02 and supersedes both revaluation runs
        await RunTxAsync(async db =>
        {
            var reopenReq = await PeriodReopenService.SubmitPeriodAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, "Late Jan FX adjustment", w.ControllerId, now, CancellationToken.None);
            Assert.True(reopenReq.Succeeded, reopenReq.ErrorDetail);
            var reopenDec = await PeriodReopenService.DecideAsync(db, w.TenantAId, w.EntityA1Id, "IDR", reopenReq.Request!.ApprovalId, ApprovalDecisions.Approved, "Approved", approverId, now, CancellationToken.None);
            Assert.True(reopenDec.Succeeded, reopenDec.ErrorDetail);
            Assert.Equal(["2026-01", "2026-02"], reopenDec.ReopenedPeriodCodes);

            var oldJanRun = await db.FxRevaluationRuns.AsNoTracking().SingleAsync(r => r.RunId == janRun1Id);
            var oldFebRun = await db.FxRevaluationRuns.AsNoTracking().SingleAsync(r => r.RunId == febRun1Id);
            Assert.Equal(FxRevaluationRunStatuses.Superseded, oldJanRun.Status);
            Assert.Equal(FxRevaluationRunStatuses.Superseded, oldFebRun.Status);
            Assert.NotNull(oldJanRun.UndoRevaluationJournalId);
            Assert.NotNull(oldJanRun.UndoReversalJournalId);
        });

        // Phase 6: Re-close blocked until fresh revaluation reruns, then re-close succeeds!
        await RunTxAsync(async db =>
        {
            var blockedReclose = await AccountingReportsService.ClosePeriodAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, "Retry close", w.ControllerId, now, CancellationToken.None);
            Assert.False(blockedReclose.Succeeded);
            Assert.Equal("fx_revaluation_required", blockedReclose.ErrorCode);

            var rerunJan = await FxRevaluationService.RunAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, "s30-jan-2", w.ControllerId, now, CancellationToken.None);
            Assert.True(rerunJan.Succeeded, rerunJan.ErrorDetail);
            Assert.Equal(1, rerunJan.Run!.CloseCycle);
        });
        await RunTxAsync(async db =>
        {
            var recloseJan = await AccountingReportsService.ClosePeriodAsync(db, w.TenantAId, w.EntityA1Id, janPeriodId, "Jan re-close", w.ControllerId, now, CancellationToken.None);
            Assert.True(recloseJan.Succeeded, recloseJan.Detail);
        });

        // 9. RLS negative under athera_app on gl.fx_revaluation_runs and gl.fx_revaluation_lines
        await using (var conn = new NpgsqlConnection(fx.RuntimeConnectionString))
        {
            await conn.OpenAsync();
            foreach (var table in new[] { "gl.fx_revaluation_runs", "gl.fx_revaluation_lines" })
            {
                await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table}", conn);
                Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
            }
        }

        // 10. M35 down/up round-trip
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.MigrateAsync("20261201150239_M34_ForeignCurrencySubledgers");
            await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand("SELECT to_regclass('gl.fx_revaluation_runs') IS NULL AND to_regclass('gl.fx_revaluation_lines') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);

            await db.Database.MigrateAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = 'gl' AND c.relname IN ('fx_revaluation_runs', 'fx_revaluation_lines') AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(2L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
        }
    }
}
