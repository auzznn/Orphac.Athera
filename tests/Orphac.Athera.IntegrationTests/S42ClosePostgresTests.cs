using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;
using static Orphac.Athera.Api.Endpoints.ReportsEndpoints;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S42ClosePostgresTests
{
    [Fact]
    public async Task S42_CLOSE_01_MultiEntityCloseThroughTaxLockAndBankFreeze()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var w = await W.SeedWorldAsync(fixture);
        var month = new DateOnly(2026, 1, 1);
        var bankDate = month.AddMonths(1);
        var now = DateTimeOffset.UtcNow.AddMinutes(-1);
        var bankGl = Guid.NewGuid();
        var investment = Guid.NewGuid();
        var childEquity = Guid.NewGuid();
        Guid reviewer;

        await using (var db = fixture.CreateMigratorDbContext())
        {
            reviewer = await db.Users.Where(x => x.Email == w.ApproverEmail).Select(x => x.Id).SingleAsync();
            foreach (var entity in new[] { w.EntityA1Id, w.EntityA2Id })
            {
                db.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, entity, reviewer,
                    PermissionCodes.FinancePeriodApprove, now, null, now));
                db.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, entity, w.ControllerId,
                    PermissionCodes.FinancePeriodApprove, now, null, now));
                var parent = entity == w.EntityA1Id;
                var category = parent ? GlAccountCategories.IntercompanyDueFrom : GlAccountCategories.IntercompanyDueTo;
                var account = GlAccount.Create(Guid.NewGuid(), w.TenantAId, entity, parent ? "1495" : "2495", "Affiliate control",
                    parent ? GlAccountTypes.Asset : GlAccountTypes.Liability, category, null, true, true, now);
                db.AddRange(account, AccountMapping.Create(Guid.NewGuid(), w.TenantAId, entity, category, account, null, w.ControllerId, now));
            }
            foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalApprove })
                db.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, w.EntityA2Id, reviewer, permission, now, null, now));
            db.Add(new EntityHierarchyLink { TenantId = w.TenantAId, ParentEntityId = w.EntityA1Id,
                ChildEntityId = w.EntityA2Id, CreatedByUserId = w.ControllerId, CreatedAtUtc = now });
            var sourceMappings = await db.AccountMappings.Where(x => x.LegalEntityId == w.EntityA1Id
                && x.PurposeCode != GlMappingPurposes.RetainedEarnings).ToListAsync();
            foreach (var mapping in sourceMappings)
            {
                var source = await db.GlAccounts.SingleAsync(x => x.AccountId == mapping.AccountId);
                var copy = GlAccount.Create(Guid.NewGuid(), w.TenantAId, w.EntityA2Id, source.AccountCode, source.Name,
                    source.AccountType, source.AccountCategory, null, true, false, now);
                db.AddRange(copy, AccountMapping.Create(Guid.NewGuid(), w.TenantAId, w.EntityA2Id, mapping.PurposeCode, copy, null, w.ControllerId, now));
            }
            db.Add(GlAccount.Create(bankGl, w.TenantAId, w.EntityA1Id, "1118", "Dedicated S42 bank",
                GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, true, now));
            db.AddRange(
                GlAccount.Create(investment, w.TenantAId, w.EntityA1Id, "1450", "Investment in subsidiary",
                    GlAccountTypes.Asset, GlAccountCategories.General, null, true, false, now),
                GlAccount.Create(childEquity, w.TenantAId, w.EntityA2Id, "3100", "Subsidiary capital",
                    GlAccountTypes.Equity, GlAccountCategories.EquityCapital, null, true, false, now));
            db.Currencies.AddRange(CurrencyRecord.Create(w.TenantAId, "USD", "US Dollar", "$", 2, now),
                CurrencyRecord.Create(w.TenantAId, "IDR", "Indonesian Rupiah", "Rp", 2, now));
            var rate = ExchangeRate.CreateDraft(Guid.NewGuid(), w.TenantAId, "USD", "IDR", ExchangeRateTypes.Accounting,
                month, 15_000m, "Synthetic S42 test rate", w.ControllerId, now);
            rate.Approve(reviewer, now);
            db.Add(rate);
            await db.SaveChangesAsync();
        }

        using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, w.ControllerEmail, W.Password);
        using var checker = await TestAuthFlow.SignInAsync(api, w.ApproverEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(maker, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(checker, W.Password);
        var finance = W.Finance(w);
        var childFinance = W.Finance(w, w.EntityA2Id);
        var payments = finance.Replace("/finance", "/payments");
        await W.CreateYearAsync(maker, w, 2026);
        await W.CreateYearAsync(maker, w, 2026, w.EntityA2Id);
        await ManualJournalTestFlow.SubmitAndApproveAsync(maker, checker, finance,
            new SubmitJournalRequestRequest("S42-INVESTMENT", month, "IDR", "Acquisition evidence",
                [new(investment, null, 100m, 0m, null, null, null), new(w.CapitalId, null, 0m, 100m, null, null, null)], null));
        await ManualJournalTestFlow.SubmitAndApproveAsync(maker, checker, childFinance,
            new SubmitJournalRequestRequest("S42-EQUITY", month, "IDR", "Acquisition evidence",
                [new(w.A2CashId, null, 100m, 0m, null, null, null), new(childEquity, null, 0m, 100m, null, null, null)], null));
        var book = await Post<AccountingBookDto>(maker, $"{finance}/books", new CreateAccountingBookRequest("S42", "S42 correction"));
        var pair = new IntercompanyJournalInput(Guid.NewGuid(), w.EntityA1Id, w.EntityA2Id, w.ExpenseId, w.A2RevenueId,
            month.AddDays(6), "USD", 12.34m, "S42 cross-currency close fixture", null, null);
        var pairRoute = $"{finance}/intercompany/journals";
        await Post<IntercompanyJournalRequest>(maker, pairRoute, pair);
        await Post<IntercompanyJournalRequest>(checker, $"{pairRoute}/{pair.RequestId:D}/approve");

        var consolidation = $"{finance}/consolidation";
        var run = new ConsolidationInput(Guid.NewGuid(), month, [], [new(w.EntityA2Id, 100m, "Synthetic ownership register")],
            [new("S42-ACQUISITION", "Synthetic acquisition evidence",
                [new(w.EntityA2Id, childEquity, null, 100m, 0m), new(w.EntityA1Id, investment, null, 0m, 100m)])]);
        using var premature = await maker.PostAsJsonAsync($"{consolidation}/preview", run);
        Assert.Equal(HttpStatusCode.Conflict, premature.StatusCode);
        Assert.Contains("consolidation_period_not_closed", await premature.Content.ReadAsStringAsync());
        var parentPeriod = await ClosePeriod(finance);
        await ClosePeriod(childFinance);
        var prepared = await Post<ConsolidationPackage>(maker, $"{consolidation}/runs", run);
        Assert.Contains(prepared.Report.EliminationEntries, e => e.PairIds is [var request] && request == pair.RequestId);
        Assert.Equal(prepared.Report.Statements.TrialBalanceDebit, prepared.Report.Statements.TrialBalanceCredit);
        var publish = $"{consolidation}/runs/{run.RunId:D}/publish";
        using var selfPublish = await maker.PostAsync(publish, null);
        Assert.Contains("consolidation_self_approval", await selfPublish.Content.ReadAsStringAsync());
        var published = await Post<ConsolidationPackage>(checker, publish);
        Assert.Equal(reviewer, published.Run.PublishedByUserId);
        Assert.False(published.Stale);

        var commercialBefore = await W.OverviewAsync(maker, w, parentPeriod, parentPeriod);
        Assert.Equal(185_200m, commercialBefore.TrialBalance.TotalPeriodDebit);
        var adjustment = await ManualJournalTestFlow.SubmitAndApproveAsync(maker, checker, finance,
            new SubmitJournalRequestRequest("S42-ADJ", month.AddDays(7), "IDR", "Adjustment after commercial close",
                [new(w.ExpenseId, null, 9.01m, 0m, null, null, null), new(w.RevenueId, null, 0m, 9.01m, null, null, null)], null,
                AccountingBookId: book.BookId));
        Assert.Equal(book.BookId, adjustment.AccountingBookId);
        var commercialAfter = await W.OverviewAsync(maker, w, parentPeriod, parentPeriod);
        Assert.Equal(commercialBefore.TrialBalance.Rows, commercialAfter.TrialBalance.Rows);
        var preserved = await maker.GetFromJsonAsync<ConsolidationPackage>($"{consolidation}/runs/{run.RunId:D}", TestAuthFlow.JsonOptions);
        Assert.False(preserved!.Stale);
        Assert.Equal(published.Report.TrialBalance, preserved.Report.TrialBalance);

        var tax = $"{finance}/tax-periods";
        var calendar = await Post<TaxPeriodDto>(maker, tax,
            new PrepareTaxPeriodRequest("S42-TAX", bankDate, bankDate.AddMonths(1).AddDays(-1), "Synthetic tax calendar"));
        var decision = $"{tax}/{calendar.TaxPeriodId:D}/decision";
        calendar = await Post<TaxPeriodDto>(checker, decision, new DecideTaxPeriodRequest(true, calendar.Version, "Review calendar"));
        calendar = await Post<TaxPeriodDto>(maker, $"{tax}/{calendar.TaxPeriodId:D}/request",
            new RequestTaxPeriodStatus("LOCKED", "Close tax calendar independently"));
        calendar = await Post<TaxPeriodDto>(checker, decision, new DecideTaxPeriodRequest(true, calendar.Version, "Review lock"));
        Assert.Equal("LOCKED", calendar.Status);

        var bank = await Post<BankAccountDto>(maker, $"{payments}/bank-accounts",
            new UpsertBankAccountRequest("S42-BANK", "Sample bank", null, "420001", "S42 holder", bankGl, null, "ACTIVE", "IDR"));
        var rules = $"{payments}/bank-accounts/{bank.BankAccountId:D}/matching-rules";
        var rule = await Post<BankMatchingRuleRevision>(maker, rules,
            new BankMatchingRuleProposal([new("CREDIT", "S42 interest", BankMatchingRule.Interest)]));
        var review = new BankMatchingRuleDecision(true, "Compare to statement evidence");
        await Post<BankMatchingRuleRevision>(checker, $"{rules}/{rule.RuleSetId:D}/decision", review);
        var statement = await Post<BankStatementDto>(maker, $"{payments}/bank-statements",
            new ImportBankStatementRequest(bank.BankAccountId, "S42-FEB", bankDate, 0m, 7.0101m,
                "Date,Direction,Amount,BankReference,Counterparty,Description\n2026-02-01,CREDIT,7.0101,S42-INT,,S42 interest", null));
        var overview = await maker.GetFromJsonAsync<PaymentsOverviewResponse>($"{payments}/overview", TestAuthFlow.JsonOptions);
        var line = Assert.Single(overview!.StatementLines, l => l.BankStatementId == statement.BankStatementId);
        var entries = $"{payments}/bank-statement-lines/{line.BankStatementLineId:D}/entries";
        var proposal = await Post<BankEntryProposalDto>(maker, entries, new ProposeBankEntryRequest(w.RevenueId, null, null, null));
        var approved = await Post<BankEntryProposalDto>(checker, $"{entries}/{proposal.ProposalId:D}/decision", review);
        Assert.NotNull(approved.JournalId);
        var frozen = await Post<BankStatementCloseDto>(checker, $"{payments}/bank-statements/{statement.BankStatementId:D}/reconcile",
            new ReconcileBankStatementRequest("Ledger ties to bank statement"));
        Assert.Equal("7.0101", frozen.LedgerBalance);
        var refreshed = await maker.GetFromJsonAsync<PaymentsOverviewResponse>($"{payments}/overview", TestAuthFlow.JsonOptions);
        Assert.NotNull(Assert.Single(refreshed!.BankStatements, s => s.BankStatementId == statement.BankStatementId).Reconciliation);

        async Task<Guid> ClosePeriod(string root)
        {
            var list = await maker.GetFromJsonAsync<FinancialPeriodListResponse>($"{root}/periods", TestAuthFlow.JsonOptions);
            var period = Assert.Single(list!.Items, p => p.PeriodCode == "2026-01");
            using var blocked = await maker.PostAsJsonAsync($"{root}/periods/{period.PeriodId:D}/close",
                new CloseFinancialPeriodRequest("S42 commercial close", HardLock: false));
            Assert.Contains("fx_revaluation_required", await blocked.Content.ReadAsStringAsync());
            var revaluation = await Post<FxRevaluationRunDto>(maker, $"{root}/fx-revaluation/run",
                new RunFxRevaluationRequest(period.PeriodId, "S42-JAN"));
            Assert.Equal(0m, revaluation.NetUnrealizedAmount);
            var closed = await Post<FinancialPeriodDto>(maker, $"{root}/periods/{period.PeriodId:D}/close",
                new CloseFinancialPeriodRequest("S42 commercial close", HardLock: false));
            Assert.Equal("CLOSED", closed.Status);
            return period.PeriodId;
        }
    }

    private static async Task<T> Post<T>(HttpClient client, string url, object? body = null)
    {
        using var response = body is null ? await client.PostAsync(url, null) : await client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"{url}: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>(TestAuthFlow.JsonOptions))!;
    }
}
