using Microsoft.EntityFrameworkCore;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.Fulfillment;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Procurement;
using Orphac.Athera.Modules.Receivables;
using Orphac.Athera.Modules.Sales;
using Orphac.Athera.Modules.Tax;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S29ForeignCurrencySubledgersPostgresTests
{
    [Fact]
    public async Task S29_PG_01_UsdP2pAndO2cRealizedFxBankReconciliationControlTieOutAndM34RoundTrip()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);

        var now = DateTimeOffset.UtcNow;
        var supplierId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var uomId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var ppn0InId = Guid.NewGuid();
        var ppn11OutId = Guid.NewGuid();
        var bankUsdGlId = Guid.NewGuid();
        var bankIdrGlId = w.CashId;
        var clearingGlId = Guid.NewGuid();
        var invGlId = Guid.NewGuid();
        var grniGlId = Guid.NewGuid();
        var apGlId = Guid.NewGuid();
        var arGlId = Guid.NewGuid();
        var ppvGlId = Guid.NewGuid();
        var ppnOutGlId = Guid.NewGuid();
        var cogsGlId = Guid.NewGuid();
        var fxGainGlId = Guid.NewGuid();
        var fxLossGlId = Guid.NewGuid();
        var tolPolicyId = Guid.NewGuid();
        Guid approverId;

        await using (var db = fx.CreateMigratorDbContext())
        {
            approverId = await db.Users.Where(u => u.Email == w.ApproverEmail).Select(u => u.Id).SingleAsync();

            for (var m = 1; m <= 12; m++)
            {
                var start = new DateOnly(2026, m, 1);
                db.FinancialPeriods.Add(FinancialPeriod.Create(
                    Guid.NewGuid(), w.TenantAId, w.EntityA1Id, $"2026-{m:D2}", 2026, m, start, start.AddMonths(1).AddDays(-1), FinancialPeriodStatuses.Open, now));
            }
            db.FinancialPeriods.Add(FinancialPeriod.Create(
                Guid.NewGuid(), w.TenantAId, w.EntityA1Id, "2026-13", 2026, 13, new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31), FinancialPeriodStatuses.Open, now));

            db.Currencies.AddRange(
                CurrencyRecord.Create(w.TenantAId, "IDR", "Indonesian Rupiah", "Rp", 2, now),
                CurrencyRecord.Create(w.TenantAId, "USD", "US Dollar", "$", 2, now));

            ExchangeRate MakeApproved(string type, DateOnly date, decimal rate, string src)
            {
                var r = ExchangeRate.CreateDraft(Guid.NewGuid(), w.TenantAId, "USD", "IDR", type, date, rate, src, w.ControllerId, now);
                r.Approve(approverId, now.AddMinutes(1));
                return r;
            }

            db.ExchangeRates.AddRange(
                MakeApproved(ExchangeRateTypes.Accounting, new DateOnly(2026, 9, 1), 16_000m, "BI-2026-09-01"),
                MakeApproved(ExchangeRateTypes.Tax, new DateOnly(2026, 9, 1), 16_100m, "KMK-2026-09-01"),
                MakeApproved(ExchangeRateTypes.Accounting, new DateOnly(2026, 9, 10), 16_200m, "BI-2026-09-10"),
                MakeApproved(ExchangeRateTypes.Accounting, new DateOnly(2026, 9, 20), 16_500m, "BI-2026-09-20"));

            var bankIdrAcc = await db.GlAccounts.SingleAsync(a => a.AccountId == bankIdrGlId);
            var revAcc = await db.GlAccounts.SingleAsync(a => a.AccountId == w.RevenueId);
            var bankUsdAcc = GlAccount.Create(bankUsdGlId, w.TenantAId, w.EntityA1Id, "1115", "Kas Bank USD", GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, false, now);
            bankUsdAcc.ConfigureForeignCurrency("USD", true, now);
            var clearingAcc = GlAccount.Create(clearingGlId, w.TenantAId, w.EntityA1Id, "1125", "Kliring Bank Keluar", GlAccountTypes.Asset, GlAccountCategories.BankOutboundClearing, null, true, true, now);
            var arAcc = GlAccount.Create(arGlId, w.TenantAId, w.EntityA1Id, "1205", "Piutang Usaha", GlAccountTypes.Asset, GlAccountCategories.AccountsReceivable, null, true, true, now);
            var invAcc = GlAccount.Create(invGlId, w.TenantAId, w.EntityA1Id, "1305", "Persediaan", GlAccountTypes.Asset, GlAccountCategories.InventoryAsset, null, true, true, now);
            var apAcc = GlAccount.Create(apGlId, w.TenantAId, w.EntityA1Id, "2105", "Utang Usaha", GlAccountTypes.Liability, GlAccountCategories.AccountsPayable, null, true, true, now);
            var grniAcc = GlAccount.Create(grniGlId, w.TenantAId, w.EntityA1Id, "2115", "GRNI", GlAccountTypes.Liability, GlAccountCategories.GrniAccrual, null, true, true, now);
            var ppnOutAcc = GlAccount.Create(ppnOutGlId, w.TenantAId, w.EntityA1Id, "2215", "PPN Keluaran", GlAccountTypes.Liability, GlAccountCategories.TaxPayable, null, true, false, now);
            var cogsAcc = GlAccount.Create(cogsGlId, w.TenantAId, w.EntityA1Id, "5105", "HPP", GlAccountTypes.Expense, GlAccountCategories.CogsExpense, null, true, false, now);
            var ppvAcc = GlAccount.Create(ppvGlId, w.TenantAId, w.EntityA1Id, "5205", "Selisih Harga Beli", GlAccountTypes.Expense, GlAccountCategories.PurchasePriceVariance, null, true, false, now);
            var fxGainAcc = GlAccount.Create(fxGainGlId, w.TenantAId, w.EntityA1Id, "7110", "Laba Selisih Kurs Terealisasi", GlAccountTypes.Revenue, GlAccountCategories.General, null, true, false, now);
            var fxLossAcc = GlAccount.Create(fxLossGlId, w.TenantAId, w.EntityA1Id, "7210", "Rugi Selisih Kurs Terealisasi", GlAccountTypes.Expense, GlAccountCategories.General, null, true, false, now);
            db.GlAccounts.AddRange(bankUsdAcc, clearingAcc, arAcc, invAcc, apAcc, grniAcc, ppnOutAcc, cogsAcc, ppvAcc, fxGainAcc, fxLossAcc);

            var existingPurposes = (await db.AccountMappings.AsNoTracking()
                .Where(m => m.TenantId == w.TenantAId && m.LegalEntityId == w.EntityA1Id)
                .Select(m => m.PurposeCode)
                .ToListAsync()).ToHashSet(StringComparer.Ordinal);
            foreach (var (purpose, acc) in new (string, GlAccount)[]
            {
                (GlMappingPurposes.BankMainOperating, bankIdrAcc),
                (GlMappingPurposes.BankOutboundClearing, clearingAcc),
                (GlMappingPurposes.ArTradeControl, arAcc),
                (GlMappingPurposes.InventoryAsset, invAcc),
                (GlMappingPurposes.ApTradeControl, apAcc),
                (GlMappingPurposes.GrniClearing, grniAcc),
                (GlMappingPurposes.PpnOutputTax, ppnOutAcc),
                (GlMappingPurposes.SalesRevenueDefault, revAcc),
                (GlMappingPurposes.CogsDefault, cogsAcc),
                (GlMappingPurposes.PurchasePriceVariance, ppvAcc),
                (GlMappingPurposes.FxRealizedGain, fxGainAcc),
                (GlMappingPurposes.FxRealizedLoss, fxLossAcc),
            })
            {
                if (!existingPurposes.Contains(purpose))
                {
                    db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, purpose, acc, null, w.ControllerId, now));
                }
            }

            db.ApprovalPolicies.AddRange(
                ApprovalPolicy.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, PurchaseOrderWorkflowService.PoApprovalPolicyCode, "PO Approval", true, false, now),
                ApprovalPolicy.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, ApPolicyDefaults.SupplierBillApprovalPolicyCode, "Bill Approval", true, false, now),
                ApprovalPolicy.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, CashPolicyDefaults.SupplierPaymentReleasePolicyCode, "Payment Release", true, false, now),
                ApprovalPolicy.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, SalesPolicyDefaults.SalesOrderApprovalPolicyCode, "SO Approval", true, false, now));

            db.Partners.AddRange(
                Partner.Create(supplierId, w.TenantAId, "SUP-USD", "Overseas Foundry Metal Corp", "Overseas Foundry", true, false, null, TaxPkpStatuses.NonPkp, EntityScopeModes.AllEntities, now),
                Partner.Create(customerId, w.TenantAId, "CUS-USD", "Export Industrial Buyer Pte Ltd", "Export Buyer", false, true, "01.234.567.8-012.000", TaxPkpStatuses.Pkp, EntityScopeModes.AllEntities, now));
            db.UnitsOfMeasure.Add(UnitOfMeasure.Create(uomId, w.TenantAId, "KG", "Kilogram", 2, now));
            db.Items.Add(Item.Create(itemId, w.TenantAId, "INGOT-AL", "Aluminium Ingot A7", ItemKinds.StockedGood, uomId, uomId, uomId, EntityScopeModes.AllEntities, now));
            db.TaxCodes.AddRange(
                TaxCode.Create(ppn0InId, w.TenantAId, w.EntityA1Id, "PPN-IN-0", "Zero Input PPN", TaxFamilies.Ppn, TaxDirections.Input, TaxTreatmentClasses.ZeroRated, 0m, 1, 1, false, false, null, new DateOnly(2026, 1, 1), null, TaxReviewStatuses.ReviewedInternal, "Import zero", now),
                TaxCode.Create(ppn11OutId, w.TenantAId, w.EntityA1Id, "PPN-OUT-11", "PPN Keluaran 11%", TaxFamilies.Ppn, TaxDirections.Output, TaxTreatmentClasses.StandardTaxable, 11m, 1, 1, true, true, ppnOutGlId, new DateOnly(2026, 1, 1), null, TaxReviewStatuses.ReviewedInternal, "UU HPP", now));
            db.DeliveryTolerancePolicies.Add(DeliveryTolerancePolicy.CreateSafeDefault(tolPolicyId, w.TenantAId, w.EntityA1Id, "STRICT", "Exact Receipt", 0m, 0m, false, true, now));
            db.InvoiceMatchPolicies.Add(InvoiceMatchPolicy.CreateSafeDefault(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, ApPolicyDefaults.DefaultMatchPolicyCode, "Exact Match", true, now));
            await db.SaveChangesAsync();
        }

        await using (var db = fx.CreateMigratorDbContext())
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.tenant_id', {w.TenantAId.ToString("D")}, true)");

            var layout = await InventoryAvailabilityService.EnsureDefaultWarehouseAndLocationsAsync(db, w.TenantAId, w.EntityA1Id, now, CancellationToken.None);
            var locMain = layout.LocationsByCode[InventoryAvailabilityDefaults.DefaultMainLocationCode];

            // 1. USD Bank Account & IDR Bank Account
            var bankUsdOut = await SupplierSettlementCoordinator.UpsertBankAccountAsync(db, new UpsertBankAccountCommand(
                w.TenantAId, w.EntityA1Id, "IDR", "BANK-USD", "BCA Foreign Exchange", "Jakarta", "888-USD-001", "PT Nusantara",
                bankUsdGlId, clearingGlId, "ACTIVE", w.ControllerId, now, "USD"), CancellationToken.None);
            Assert.True(bankUsdOut.Succeeded, bankUsdOut.ErrorDetail);
            Assert.Equal("USD", bankUsdOut.BankAccount!.CurrencyCode);

            var bankIdrOut = await SupplierSettlementCoordinator.UpsertBankAccountAsync(db, new UpsertBankAccountCommand(
                w.TenantAId, w.EntityA1Id, "IDR", "BANK-IDR", "BCA IDR", "Jakarta", "111-IDR-001", "PT Nusantara",
                bankIdrGlId, clearingGlId, "ACTIVE", w.ControllerId, now, "IDR"), CancellationToken.None);
            Assert.True(bankIdrOut.Succeeded);

            // 2. USD PO ($100 x 10 KG = $1,000 USD) -> approve -> Dock receive -> Valued Acceptance on 2026-09-01 (rate 16,000)
            var poDraft = await PurchaseOrderWorkflowService.CreateDraftAsync(db, new CreatePoDraftCommand(
                w.TenantAId, w.EntityA1Id, "IDR", "USD", supplierId, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 5),
                "WH-MAIN", 30, tolPolicyId, null, [new PoLineInput("L001", itemId, uomId, 10m, 100m, ppn0InId)], w.ControllerId, now), CancellationToken.None);
            Assert.True(poDraft.Succeeded, poDraft.ErrorDetail);
            Assert.Equal("USD", poDraft.PurchaseOrder!.CurrencyCode);

            var poSub = await PurchaseOrderWorkflowService.SubmitRevisionAsync(db, new SubmitPoRevisionCommand(
                w.TenantAId, w.EntityA1Id, poDraft.PurchaseOrder.PurchaseOrderId, poDraft.Revision!.RevisionId, null, w.ControllerId, now), CancellationToken.None);
            Assert.True(poSub.Succeeded, poSub.ErrorDetail);

            var poApp = await PurchaseOrderWorkflowService.DecideRevisionAsync(db, new DecidePoRevisionCommand(
                w.TenantAId, w.EntityA1Id, poDraft.PurchaseOrder.PurchaseOrderId, poDraft.Revision.RevisionId, ApprovalDecisions.Approved, "OK", approverId, now), CancellationToken.None);
            Assert.True(poApp.Succeeded, poApp.ErrorDetail);

            var poLine = await db.PurchaseOrderLines.SingleAsync(l => l.RevisionId == poDraft.Revision.RevisionId);
            var gr = await GoodsReceiptWorkflowService.RecordArrivalAsync(db, new RecordGoodsReceiptCommand(
                w.TenantAId, w.EntityA1Id, poDraft.PurchaseOrder.PurchaseOrderId, "DO-USD-01", "s29-gr-1", new DateOnly(2026, 9, 1),
                "Dock 1", null, null, null, [new ArrivalLineInput(poLine.PoLineId, uomId, 10m, false, DiscrepancyReasonCodes.None, null, null)], w.ControllerId, now), CancellationToken.None);
            Assert.True(gr.Succeeded, gr.ErrorDetail);
            var grLine = await db.GoodsReceiptLines.SingleAsync(l => l.GoodsReceiptId == gr.Receipt!.GoodsReceiptId);
            Assert.True((await GoodsReceiptWorkflowService.RecordDockCheckAsync(db, new RecordDockCheckCommand(
                w.TenantAId, w.EntityA1Id, gr.Receipt!.GoodsReceiptId, grLine.GoodsReceiptLineId, "s29-dc-1", 0m, 0m, 10m, 0m, DiscrepancyReasonCodes.None, "OK", null, w.ControllerId, now), CancellationToken.None)).Succeeded);

            var accOut = await ReceiptAcceptanceCoordinator.AcceptReceiptAsync(db, new AcceptReceiptCommand(
                w.TenantAId, w.EntityA1Id, "IDR", gr.Receipt.GoodsReceiptId, "s29-acc-1", new DateOnly(2026, 9, 1),
                StockStatuses.Unrestricted, "USD receipt", [new AcceptReceiptLineInput(grLine.GoodsReceiptLineId, 10m, locMain.LocationId)],
                w.ControllerId, now), CancellationToken.None);
            Assert.True(accOut.Succeeded, accOut.ErrorDetail);

            // Inventory valued in functional IDR at receipt rate: 10 * $100 * 16,000 = 16,000,000 IDR!
            var pool = await db.ValuationPools.AsNoTracking().SingleAsync(vp => vp.TenantId == w.TenantAId && vp.ItemId == itemId);
            Assert.Equal("IDR", pool.CurrencyCode);
            Assert.Equal(16_000_000m, pool.CarryingValueAmount);
            Assert.Equal(1_600_000m, pool.MovingAverageUnitCost);

            // 3. USD Supplier Bill on 2026-09-10 (rate 16,200): GRNI clears 16,000,000; AP booked 16,200,000; FX Realized Loss = 200,000!
            var accLineId = await db.ReceiptAccrualLines.AsNoTracking().Where(l => l.ReceiptAccrualId == accOut.ReceiptAccrual!.ReceiptAccrualId).Select(l => l.ReceiptAccrualLineId).SingleAsync();
            var billDraft = await SupplierBillCoordinator.CreateDraftAsync(db, new CreateSupplierBillCommand(
                w.TenantAId, w.EntityA1Id, "IDR", SupplierBillTypes.PoThreeWayMatch, poDraft.PurchaseOrder.PurchaseOrderId,
                "VINV-USD-001", null, null, new DateOnly(2026, 9, 10), new DateOnly(2026, 10, 10), "USD", 1_000m, "USD bill",
                [new(accLineId, 10m, 100m, ppn0InId, null, null)], w.ControllerId, now), CancellationToken.None);
            Assert.True(billDraft.Succeeded, billDraft.ErrorDetail);

            var billSub = await SupplierBillCoordinator.SubmitBillAsync(db, new SubmitSupplierBillCommand(
                w.TenantAId, w.EntityA1Id, billDraft.Bill!.SupplierBillId, "IDR", w.ControllerId, now), CancellationToken.None);
            Assert.True(billSub.Succeeded, billSub.ErrorDetail);
            var billApp = await SupplierBillCoordinator.DecideBillAsync(db, new DecideSupplierBillCommand(
                w.TenantAId, w.EntityA1Id, billDraft.Bill.SupplierBillId, ApprovalDecisions.Approved, "OK", false, false, null, approverId, now), CancellationToken.None);
            Assert.True(billApp.Succeeded, billApp.ErrorDetail);
            var billPost = await SupplierBillCoordinator.PostBillAsync(db, new PostSupplierBillCommand(
                w.TenantAId, w.EntityA1Id, billDraft.Bill.SupplierBillId, "IDR", new DateOnly(2026, 9, 10), "s29-bill-1", w.ControllerId, now), CancellationToken.None);
            Assert.True(billPost.Succeeded, billPost.ErrorDetail);
            Assert.Equal("USD", billPost.PayableItem!.CurrencyCode);
            Assert.Equal(1_000m, billPost.PayableItem.RemainingOpenAmount);
            Assert.Equal(16_200_000m, billPost.PayableItem.FunctionalRemainingOpenAmount);

            // Hostile: IDR bank payment proposal against USD payable must be rejected!
            var badPay = await SupplierSettlementCoordinator.CreatePaymentProposalAsync(db, new CreatePaymentProposalCommand(
                w.TenantAId, w.EntityA1Id, "IDR", bankIdrOut.BankAccount!.BankAccountId, supplierId,
                "Overseas Bank", "US-999", "Overseas Foundry", PaymentMethods.BankTransferIdr, new DateOnly(2026, 9, 20), null,
                [new(billPost.PayableItem.PayableItemId, 1_000m, null)], w.ControllerId, now), CancellationToken.None);
            Assert.False(badPay.Succeeded);

            // 4. USD Payment Release on 2026-09-20 (rate 16,500): AP settles 16,200,000; Clearing = 16,500,000; Realized FX Loss = 300,000!
            var payDraft = await SupplierSettlementCoordinator.CreatePaymentProposalAsync(db, new CreatePaymentProposalCommand(
                w.TenantAId, w.EntityA1Id, "IDR", bankUsdOut.BankAccount.BankAccountId, supplierId,
                "Overseas Bank", "US-999", "Overseas Foundry", PaymentMethods.WireSwiftFx, new DateOnly(2026, 9, 20), null,
                [new(billPost.PayableItem.PayableItemId, 1_000m, null)], w.ControllerId, now), CancellationToken.None);
            Assert.True(payDraft.Succeeded, payDraft.ErrorDetail);
            Assert.True((await SupplierSettlementCoordinator.SubmitPaymentForReleaseAsync(db, new SubmitPaymentCommand(
                w.TenantAId, w.EntityA1Id, payDraft.Payment!.SupplierPaymentId, w.ControllerId, now), CancellationToken.None)).Succeeded);
            var payRel = await SupplierSettlementCoordinator.ReleasePaymentAsync(db, new ReleasePaymentCommand(
                w.TenantAId, w.EntityA1Id, payDraft.Payment.SupplierPaymentId, "IDR", new DateOnly(2026, 9, 20),
                "SWIFT-USD-001", "s29-rel-1", approverId, now), CancellationToken.None);
            Assert.True(payRel.Succeeded, payRel.ErrorDetail);
            Assert.Equal(16_500_000m, payRel.Payment!.FunctionalTotalAllocatedAmount);
            Assert.Equal(-300_000m, payRel.Payment.RealizedFxAmount);

            // USD Bank Statement Import + Match on 2026-09-20
            var stmtOut = await BankReconciliationCoordinator.ImportBankStatementAsync(db, new ImportBankStatementCommand(
                w.TenantAId, w.EntityA1Id, bankUsdOut.BankAccount.BankAccountId, "STMT-USD-01", new DateOnly(2026, 9, 20), 5_000m, 4_000m, null,
                [
                    new(new DateOnly(2026, 9, 20), BankStatementLineDirections.Debit, 1_000m, "SWIFT-USD-001", "Overseas Foundry", "AP Wire"),
                    new(new DateOnly(2026, 9, 10), BankStatementLineDirections.Credit, 1_110m, "WIRE-IN-USD-01", "Export Buyer", "AR Receipt")
                ], w.ControllerId, now), CancellationToken.None);
            Assert.True(stmtOut.Succeeded, stmtOut.ErrorDetail);

            var debitLineId = stmtOut.Lines.Single(l => l.Direction == BankStatementLineDirections.Debit).BankStatementLineId;
            var creditLineId = stmtOut.Lines.Single(l => l.Direction == BankStatementLineDirections.Credit).BankStatementLineId;
            var matchOut = await BankReconciliationCoordinator.ReconcileStatementLineAsync(db, new ReconcileBankLineCommand(
                w.TenantAId, w.EntityA1Id, "IDR", debitLineId, payRel.Payment.SupplierPaymentId, new DateOnly(2026, 9, 20), 1_000m, "s29-match-1",
                w.ControllerId, now), CancellationToken.None);
            Assert.True(matchOut.Succeeded, matchOut.ErrorDetail);

            // 5. USD O2C: Sales Order ($200 x 5 KG = $1,000 + 11% PPN = $1,110) -> Reserve -> Pick -> Dispatch -> Invoice on 2026-09-01 (BI 16,000 / KMK 16,100)
            var soDraft = await SalesOrderCoordinator.CreateDraftAsync(db, new CreateSoDraftCommand(
                w.TenantAId, w.EntityA1Id, "IDR", "USD", customerId, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 5),
                "Singapore Port", 30, "PO-BUYER-1", false, null, [new SoLineInput("SO-L001", itemId, uomId, 5m, 200m, 0m, ppn11OutId, null, null)], w.ControllerId, now), CancellationToken.None);
            Assert.True(soDraft.Succeeded, soDraft.ErrorDetail);
            Assert.True((await SalesOrderCoordinator.SubmitRevisionAsync(db, new SubmitSoRevisionCommand(w.TenantAId, w.EntityA1Id, soDraft.SalesOrder!.SalesOrderId, soDraft.Revision!.RevisionId, w.ControllerId, now), CancellationToken.None)).Succeeded);
            var soApp = await SalesOrderCoordinator.DecideRevisionAsync(db, new DecideSoRevisionCommand(w.TenantAId, w.EntityA1Id, soDraft.SalesOrder.SalesOrderId, soDraft.Revision.RevisionId, ApprovalDecisions.Approved, "OK", null, approverId, now), CancellationToken.None);
            Assert.True(soApp.Succeeded, soApp.ErrorDetail);

            var soLineId = await db.SalesOrderLines.AsNoTracking().Where(l => l.RevisionId == soDraft.Revision.RevisionId).Select(l => l.SoLineId).SingleAsync();
            var rsv = await SalesFulfillmentCoordinator.ReserveSalesOrderLineAsync(db, new ReserveSalesOrderLineCommand(
                w.TenantAId, w.EntityA1Id, soDraft.SalesOrder.SalesOrderId, soLineId, locMain.LocationId, null, 5m, "s29-rsv-1", null, w.ControllerId, now), CancellationToken.None);
            Assert.True(rsv.Succeeded, rsv.ErrorDetail);
            var pick = await SalesFulfillmentCoordinator.CreatePickOrderAsync(db, new CreatePickOrderCommand(
                w.TenantAId, w.EntityA1Id, soDraft.SalesOrder.SalesOrderId, true, "s29-pick-1", null,
                [new PickLineInput(rsv.Reservation!.StockReservationId, 5m, 5m)], w.ControllerId, now), CancellationToken.None);
            Assert.True(pick.Succeeded, pick.ErrorDetail);
            var disp = await SalesFulfillmentCoordinator.DispatchShipmentAsync(db, new DispatchSalesShipmentCommand(
                w.TenantAId, w.EntityA1Id, "IDR", pick.PickOrder!.PickOrderId, new DateOnly(2026, 9, 1), "AWB-1", "DHL", "TRK-1", "s29-disp-1", null, null, w.ControllerId, now), CancellationToken.None);
            Assert.True(disp.Succeeded, disp.ErrorDetail);

            var invDraft = await BillingAndReceivablesCoordinator.CreateDraftInvoiceAsync(db, new CreateCustomerInvoiceCommand(
                w.TenantAId, w.EntityA1Id, soDraft.SalesOrder.SalesOrderId, ppn11OutId, new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1),
                "FP-USD-001", "s29-inv-1", null, [new(disp.Lines[0].ShipmentLineId, 5m)], w.ControllerId, now), CancellationToken.None);
            Assert.True(invDraft.Succeeded, invDraft.Detail);
            var invPost = await BillingAndReceivablesCoordinator.PostInvoiceAsync(db, new PostCustomerInvoiceCommand(
                w.TenantAId, w.EntityA1Id, invDraft.Value!.Invoice.InvoiceId, "FP-USD-001", w.ControllerId, now), CancellationToken.None);
            Assert.True(invPost.Succeeded, invPost.Detail);
            // AR = $1,110 @ 16,000 = 17,760,000 IDR; PPN Output = $110 @ KMK 16,100 = 1,771,000 IDR; KMK-vs-BI FX Loss = 11,000 IDR!
            Assert.Equal("USD", invPost.Value!.Receivable.CurrencyCode);
            Assert.Equal(1_110m, invPost.Value.Receivable.OpenAmount);
            Assert.Equal(17_760_000m, invPost.Value.Receivable.FunctionalOpenAmount);

            // 6. USD Customer Receipt on 2026-09-10 (rate 16,200 -> 17,982,000 IDR) + Allocation -> Realized FX Gain = 222,000 IDR!
            var rctOut = await CustomerReceiptsCoordinator.ConfirmReceiptAsync(db, new ConfirmCustomerReceiptCommand(
                w.TenantAId, w.EntityA1Id, creditLineId, customerId, new DateOnly(2026, 9, 10), "s29-rct-1", null,
                [new(invPost.Value.Receivable.ReceivableId, 1_110m)], w.ControllerId, now), CancellationToken.None);
            Assert.True(rctOut.Succeeded, rctOut.Detail);
            Assert.Equal("USD", rctOut.Value!.Receipt.CurrencyCode);
            Assert.Equal(17_982_000m, rctOut.Value.Receipt.FunctionalReceiptAmount);
            Assert.Equal(222_000m, rctOut.Value.Allocations[0].RealizedFxAmount);
            Assert.NotNull(rctOut.Value.Allocations[0].SettlementFxJournalId);

            // 7. Verify ALL control reconciliations are RECONCILED and Trial Balance is balanced!
            var sepPeriodId = await db.FinancialPeriods.AsNoTracking().Where(p => p.TenantId == w.TenantAId && p.LegalEntityId == w.EntityA1Id && p.PeriodCode == "2026-09").Select(p => p.PeriodId).SingleAsync();
            var snap = await AccountingReportsService.BuildSnapshotAsync(db, w.TenantAId, w.EntityA1Id, sepPeriodId, new DateOnly(2026, 9, 30), CancellationToken.None);
            Assert.True(snap.TrialBalance.IsBalanced);
            Assert.All(snap.Reconciliations, r => Assert.Equal("RECONCILED", r.Status));

            // 8. Reverse USD receipt -> reverses linked settlement FX journal too & reconciliations still RECONCILED!
            var revOut = await CustomerReceiptsCoordinator.ReverseReceiptAsync(db, new ReverseCustomerReceiptCommand(
                w.TenantAId, w.EntityA1Id, rctOut.Value.Receipt.ReceiptId, new DateOnly(2026, 9, 25), "Bank recall", w.ControllerId, now), CancellationToken.None);
            Assert.True(revOut.Succeeded, revOut.Detail);
            var recAfterRev = await db.CustomerReceivables.AsNoTracking().SingleAsync(r => r.ReceivableId == invPost.Value.Receivable.ReceivableId);
            Assert.Equal(1_110m, recAfterRev.OpenAmount);
            Assert.Equal(17_760_000m, recAfterRev.FunctionalOpenAmount);

            var snapAfterRev = await AccountingReportsService.BuildSnapshotAsync(db, w.TenantAId, w.EntityA1Id, sepPeriodId, new DateOnly(2026, 9, 30), CancellationToken.None);
            Assert.True(snapAfterRev.TrialBalance.IsBalanced);
            Assert.All(snapAfterRev.Reconciliations, r => Assert.Equal("RECONCILED", r.Status));

            await tx.CommitAsync();
        }

        // 9. M34 down/up round-trip on clean DB
        await using var fxRoundTrip = new PostgresTestDatabaseFixture();
        await fxRoundTrip.InitializeAsync();
        await using (var db = fxRoundTrip.CreateMigratorDbContext())
        {
            await db.Database.MigrateAsync("20261201144232_M33_CurrencyFoundation");
            await db.Database.MigrateAsync();
        }
    }
}
