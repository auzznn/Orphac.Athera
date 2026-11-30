using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.IntegrationTests;

public sealed class S20FiscalYearsPostgresTests
{
    internal const string Password = "Pass!word1234";
    private const string TestModule = "S20_TEST";

    internal sealed record World(
        Guid TenantAId,
        Guid EntityA1Id,
        Guid EntityA2Id,
        Guid TenantBId,
        Guid EntityB1Id,
        string ControllerEmail,
        string ApproverEmail,
        string ForeignEmail,
        Guid ControllerId,
        Guid CashId,
        Guid CapitalId,
        Guid RetainedEarningsId,
        Guid RevenueId,
        Guid ExpenseId,
        Guid A2CashId,
        Guid A2RevenueId);

    internal static string Finance(World w, Guid? entity = null) => $"/api/workspaces/{w.TenantAId:D}/entities/{(entity ?? w.EntityA1Id):D}/finance";
    internal static string Reports(World w) => $"/api/workspaces/{w.TenantAId:D}/entities/{w.EntityA1Id:D}/reports";

    [Fact]
    public async Task S20_API_01_ProjectionWrittenAtomicallyAndReadOnlyForRuntimeRole()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, Password);
        using var foreign = await TestAuthFlow.SignInAsync(factory, w.ForeignEmail, Password);

        var created = await CreateYearAsync(controller, w, 2026);
        Assert.Equal(13, created.PeriodCount);
        Assert.Equal(FiscalYearStatuses.Open, created.Status);
        Assert.Equal(13, (await CreateYearAsync(controller, w, 2026)).PeriodCount); // idempotent

        var denied = await approver.PostAsJsonAsync($"{Finance(w)}/fiscal-years", new CreateFiscalYearRequest(2027));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var foreignRead = await foreign.GetAsync($"{Finance(w)}/fiscal-years");
        Assert.True(foreignRead.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);

        await PostAsync(fx, w, new DateOnly(2026, 1, 10), (w.CashId, 1_000_000m, 0m), (w.CapitalId, 0m, 1_000_000m));
        var sale = await PostAsync(fx, w, new DateOnly(2026, 2, 3), (w.CashId, 250_000m, 0m), (w.RevenueId, 0m, 250_000m));
        await PostAsync(fx, w, new DateOnly(2026, 2, 4), (w.ExpenseId, 75_000.1234m, 0m), (w.CashId, 0m, 75_000.1234m));
        await using (var db = fx.CreateMigratorDbContext())
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var rev = await GlPostingKernel.ReverseJournalAsync(db, new GlReverseJournalCommand(
                w.TenantAId, w.EntityA1Id, "IDR", sale.JournalId, new DateOnly(2026, 2, 5), "S20 reversal", w.ControllerId, DateTimeOffset.UtcNow), CancellationToken.None);
            Assert.True(rev.Succeeded, rev.ErrorDetail);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        Assert.Equal(0, await ProjectionMismatchCountAsync(fx));
        await using (var db = fx.CreateMigratorDbContext())
        {
            var feb = await db.PeriodAccountBalances.AsNoTracking()
                .Join(db.FinancialPeriods, b => b.PeriodId, p => p.PeriodId, (b, p) => new { b, p })
                .Where(x => x.p.PeriodCode == "2026-02" && x.b.AccountId == w.RevenueId && x.b.TenantId == w.TenantAId)
                .SingleAsync();
            Assert.Equal(250_000m, feb.b.DebitTotal);
            Assert.Equal(250_000m, feb.b.CreditTotal);
            Assert.False(feb.b.IsYearEnd);
        }

        await using var app = new NpgsqlConnection(fx.RuntimeConnectionString);
        await app.OpenAsync();
        foreach (var sql in new[]
        {
            "INSERT INTO gl.period_account_balances (tenant_id, legal_entity_id, period_id, account_id, is_year_end, debit_total, credit_total) SELECT tenant_id, legal_entity_id, period_id, account_id, true, 1, 0 FROM gl.period_account_balances LIMIT 1",
            "UPDATE gl.period_account_balances SET debit_total = debit_total + 1",
            "DELETE FROM gl.period_account_balances"
        })
        {
            await using var cmd = new NpgsqlCommand(sql, app);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState);
        }
    }

    [Fact]
    public async Task S20_API_02_YearCloseReportsAndBlockers()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, Password);
        await CreateYearAsync(controller, w, 2026);

        await PostAsync(fx, w, new DateOnly(2026, 1, 10), (w.CashId, 10_000_000m, 0m), (w.CapitalId, 0m, 10_000_000m));
        await PostAsync(fx, w, new DateOnly(2026, 3, 15), (w.CashId, 5_000_000m, 0m), (w.RevenueId, 0m, 5_000_000m));
        await PostAsync(fx, w, new DateOnly(2026, 6, 20), (w.ExpenseId, 2_000_000m, 0m), (w.CashId, 0m, 2_000_000m));
        var p = await PeriodIdsAsync(controller, w);

        var march = await OverviewAsync(controller, w, p["2026-03"], p["2026-03"]);
        Assert.Equal(5_000_000m, march.ProfitAndLoss.NetIncome);
        Assert.Equal(10_000_000m, march.TrialBalance.TotalOpeningDebit);
        var ytd = await OverviewAsync(controller, w, p["2026-01"], p["2026-06"]);
        Assert.Equal(3_000_000m, ytd.ProfitAndLoss.NetIncome);
        Assert.Equal(3_000_000m, ytd.BalanceSheet.CurrentEarnings);
        Assert.Equal(0m, ytd.BalanceSheet.PriorYearsUnclosedEarnings);
        Assert.True(ytd.BalanceSheet.IsBalanced);
        Assert.True(ytd.CashFlow.IsReconciled);
        Assert.Equal(13_000_000m, ytd.CashFlow.NetChangeInCash);
        Assert.Equal(10_000_000m, ytd.CashFlow.FinancingActivities);
        var junOnly = await OverviewAsync(controller, w, p["2026-06"], p["2026-06"]);
        Assert.Equal(-2_000_000m, junOnly.ProfitAndLoss.NetIncome);
        Assert.Equal(3_000_000m, junOnly.BalanceSheet.CurrentEarnings); // balance sheet is year-to-date as of June

        var badRange = await controller.GetAsync($"{Reports(w)}/overview?fromPeriodId={p["2026-06"]:D}&toPeriodId={p["2026-03"]:D}");
        Assert.Equal(HttpStatusCode.BadRequest, badRange.StatusCode);
        Assert.Contains("invalid_report_range", await badRange.Content.ReadAsStringAsync());

        var noStepUp = await controller.PostAsJsonAsync($"{Finance(w)}/fiscal-years/2026/close", new CloseFiscalYearRequest(null));
        Assert.Equal(HttpStatusCode.Forbidden, noStepUp.StatusCode);
        Assert.Contains("step_up_required", await noStepUp.Content.ReadAsStringAsync());
        await TestAuthFlow.StepUpWithPasswordAsync(controller, Password);

        await AssertCloseBlockedAsync(controller, w, 2026, "fiscal_year_periods_not_closed");
        var listed = await ListYearsAsync(controller, w);
        Assert.Contains(FiscalYearBlockers.PeriodsNotClosed, listed.Single(y => y.FiscalYear == 2026).Blockers);

        await SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number <= 12", "CLOSED");
        var closed = await CloseYearAsync(controller, w, 2026);
        Assert.Equal(FiscalYearStatuses.Closed, closed.Status);
        Assert.Equal("JRN-2026-13-00001", closed.ClosingJournalNumber);
        Assert.Equal("S20 Controller", closed.ClosedByDisplayName);
        Assert.Equal(FinancialPeriodStatuses.Closed, closed.AdjustmentPeriodStatus);
        Assert.Contains(FiscalYearBlockers.AlreadyClosed, closed.Blockers);

        var journal = (await controller.GetFromJsonAsync<JournalDetailDto>($"{Finance(w)}/journals/{closed.ClosingJournalId:D}", TestAuthFlow.JsonOptions))!;
        Assert.Equal(GlSourceModules.YearEnd, journal.SourceModule);
        Assert.Equal(new DateOnly(2026, 12, 31), journal.PostingDate);
        Assert.Equal(5_000_000m, journal.TotalDebit);
        Assert.Equal(3_000_000m, journal.Lines.Single(l => l.AccountId == w.RetainedEarningsId).CreditAmount);

        Assert.Equal(0m, await NetDebitAsync(fx, w.RevenueId));
        Assert.Equal(0m, await NetDebitAsync(fx, w.ExpenseId));
        Assert.Equal(-3_000_000m, await NetDebitAsync(fx, w.RetainedEarningsId));

        var fullYear = await OverviewAsync(controller, w, p["2026-01"], p["2026-13"]);
        Assert.Equal(3_000_000m, fullYear.ProfitAndLoss.NetIncome); // closing journal excluded from P&L
        Assert.Equal(0m, fullYear.BalanceSheet.CurrentEarnings);
        Assert.Equal(3_000_000m, fullYear.BalanceSheet.EquityLines.Single(l => l.AccountId == w.RetainedEarningsId).Amount);
        Assert.True(fullYear.BalanceSheet.IsBalanced);
        Assert.True(fullYear.TrialBalance.IsBalanced);
        Assert.True(fullYear.CashFlow.IsReconciled);

        await AssertCloseBlockedAsync(controller, w, 2026, "fiscal_year_already_closed");
        Assert.Equal(0, await ProjectionMismatchCountAsync(fx));
    }

    [Fact]
    public async Task S20_API_03_ReopenReversesAndRecloses()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(controller, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, Password);
        await CreateYearAsync(controller, w, 2026);
        await PostAsync(fx, w, new DateOnly(2026, 4, 1), (w.CashId, 800_000m, 0m), (w.RevenueId, 0m, 800_000m));
        await SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number <= 12", "CLOSED");
        var first = await CloseYearAsync(controller, w, 2026);

        var p = await PeriodIdsAsync(controller, w);
        foreach (var code in new[] { "2026-04", "2026-13" })
        {
            var periodReopen = await controller.PostAsJsonAsync($"{Reports(w)}/periods/{p[code]:D}/reopen", new { reason = "Late entry" });
            Assert.Equal(HttpStatusCode.Conflict, periodReopen.StatusCode);
            Assert.Contains("fiscal_year_closed", await periodReopen.Content.ReadAsStringAsync());
        }

        var noReason = await controller.PostAsJsonAsync($"{Finance(w)}/fiscal-years/2026/reopen", new ReopenFiscalYearRequest(" "));
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Contains("fiscal_year_reopen_reason_required", await noReason.Content.ReadAsStringAsync());
        var notPermitted = await approver.PostAsJsonAsync($"{Finance(w)}/fiscal-years/2026/reopen", new ReopenFiscalYearRequest("Audit"));
        Assert.Equal(HttpStatusCode.Forbidden, notPermitted.StatusCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO gl.fiscal_years (tenant_id, legal_entity_id, fiscal_year, status, close_sequence, closed_at_utc, closed_by_user_id, created_at_utc, updated_at_utc, version)
                VALUES ({w.TenantAId}, {w.EntityA1Id}, 2027, 'CLOSED', 1, now(), {w.ControllerId}, now(), now(), 1)
                """);
        }
        // S21: a fiscal-year reopen is a four-eyes request; the next-year check runs when it is approved.
        using var periodApprover = await PeriodTestFlow.SignInPeriodApproverAsync(fx, factory, w.TenantAId, w.EntityA1Id, "period.approver.s20@test.local");
        var nextClosedRequest = await SubmitYearReopenAsync(controller, w, 2026, "Audit");
        var nextClosed = await periodApprover.PostAsJsonAsync($"{Reports(w)}/reopen-requests/{nextClosedRequest.RequestId:D}/decision", new DecideReopenRequestRequest("APPROVED", "ok"));
        Assert.Equal(HttpStatusCode.Conflict, nextClosed.StatusCode);
        Assert.Contains("next_fiscal_year_closed", await nextClosed.Content.ReadAsStringAsync());
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE gl.fiscal_years SET status = 'OPEN' WHERE fiscal_year = 2027 AND legal_entity_id = {w.EntityA1Id}");
        }

        var duplicate = await controller.PostAsJsonAsync($"{Finance(w)}/fiscal-years/2026/reopen", new ReopenFiscalYearRequest("Again"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Contains("reopen_request_pending", await duplicate.Content.ReadAsStringAsync());
        var selfApprove = await controller.PostAsJsonAsync($"{Reports(w)}/reopen-requests/{nextClosedRequest.RequestId:D}/decision", new DecideReopenRequestRequest("APPROVED", "self"));
        Assert.Equal(HttpStatusCode.Forbidden, selfApprove.StatusCode);
        var approvedYear = await PostOkAsync<ReopenRequestDto>(periodApprover, $"{Reports(w)}/reopen-requests/{nextClosedRequest.RequestId:D}/decision", new DecideReopenRequestRequest("APPROVED", "Auditor adjustment"));
        Assert.Equal("APPROVED", approvedYear.Status);
        Assert.Equal(["2026-13"], approvedYear.AffectedPeriodCodes);
        var reopened = (await ListYearsAsync(controller, w)).Single(y => y.FiscalYear == 2026);
        Assert.Equal(FiscalYearStatuses.Open, reopened.Status);
        Assert.Equal("2026: Audit", reopened.ReopenReason);
        Assert.Equal(FinancialPeriodStatuses.Open, reopened.AdjustmentPeriodStatus);
        Assert.Equal(-800_000m, await NetDebitAsync(fx, w.RevenueId));
        Assert.Equal(0m, await NetDebitAsync(fx, w.RetainedEarningsId));
        await using (var db = fx.CreateMigratorDbContext())
        {
            var reversal = await db.JournalEntries.AsNoTracking().SingleAsync(j => j.ReversalOfJournalId == first.ClosingJournalId);
            Assert.Equal(GlSourceModules.YearEnd, reversal.SourceModule);
            Assert.Equal("JRN-2026-13-00002", reversal.JournalNumber);
        }

        var second = await CloseYearAsync(controller, w, 2026);
        Assert.Equal("JRN-2026-13-00003", second.ClosingJournalNumber);
        Assert.NotEqual(first.ClosingJournalId, second.ClosingJournalId);
        Assert.Equal(-800_000m, await NetDebitAsync(fx, w.RetainedEarningsId));

        await SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number = 13", "LOCKED");
        var locked = await controller.PostAsJsonAsync($"{Finance(w)}/fiscal-years/2026/reopen", new ReopenFiscalYearRequest("Try"));
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Contains("period_locked_reopen_blocked", await locked.Content.ReadAsStringAsync());
        Assert.Equal(0, await ProjectionMismatchCountAsync(fx));
    }

    [Fact]
    public async Task S20_API_04_AdjustmentPeriodAndRetainedEarningsGuards()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, Password);
        await CreateYearAsync(controller, w, 2026);
        await SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number = 12", "CLOSED");

        var reLines = new List<JournalLineInputDto>
        {
            new(w.RetainedEarningsId, null, 0m, 10_000m, null, null, null),
            new(w.CashId, null, 10_000m, 0m, null, null, null)
        };
        var reRequest = await controller.PostAsJsonAsync($"{Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S20-RE", new DateOnly(2026, 11, 2), "IDR", "Manual RE", reLines, null));
        Assert.Equal(HttpStatusCode.Conflict, reRequest.StatusCode);
        Assert.Contains("control_account_manual_posting_blocked", await reRequest.Content.ReadAsStringAsync());

        var adjLines = new List<JournalLineInputDto>
        {
            new(w.ExpenseId, null, 40_000m, 0m, null, null, null),
            new(w.CashId, null, 0m, 40_000m, null, null, null)
        };
        var dec31 = new DateOnly(2026, 12, 31);
        var regular = await controller.PostAsJsonAsync($"{Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S20-DEC", dec31, "IDR", "Year-end accrual", adjLines, null));
        Assert.Equal(HttpStatusCode.Conflict, regular.StatusCode);
        Assert.Contains("period_closed", await regular.Content.ReadAsStringAsync());

        var wrongDate = await controller.PostAsJsonAsync($"{Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S20-ADJ-BAD", new DateOnly(2026, 12, 30), "IDR", "Year-end accrual", adjLines, null, UseAdjustmentPeriod: true));
        Assert.Equal(HttpStatusCode.BadRequest, wrongDate.StatusCode);
        Assert.Contains("adjustment_period_date_invalid", await wrongDate.Content.ReadAsStringAsync());

        var submitted = await ManualJournalTestFlow.SubmitAsync(controller, Finance(w),
            new SubmitJournalRequestRequest("S20-ADJ", dec31, "IDR", "Year-end accrual", adjLines, null, UseAdjustmentPeriod: true));
        Assert.True(submitted.UseAdjustmentPeriod);
        var posted = await ManualJournalTestFlow.ApproveAsync(approver, Finance(w), submitted.JournalRequestId);
        Assert.Equal("JRN-2026-13-00001", posted.JournalNumber);
        Assert.Equal("2026-13", posted.PeriodCode);

        await using var db = fx.CreateMigratorDbContext();
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var outcome = await GlPostingKernel.PostJournalAsync(db, Command(w, new DateOnly(2026, 11, 30), GlSourceModules.YearEnd, "s20:ye-in-nov",
                (w.RevenueId, 1m, 0m), (w.RetainedEarningsId, 0m, 1m)), CancellationToken.None);
            Assert.True(outcome.Succeeded, outcome.ErrorDetail);
            await db.SaveChangesAsync();
            var ex = await Assert.ThrowsAsync<PostgresException>(() => tx.CommitAsync());
            Assert.Contains("gl_year_end_requires_adjustment_period", ex.MessageText);
        }

        db.ChangeTracker.Clear();
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var outcome = await GlPostingKernel.PostJournalAsync(db, Command(w, dec31, TestModule, "s20:subledger-adj",
                (w.CashId, 1m, 0m), (w.RevenueId, 0m, 1m)) with { UseAdjustmentPeriod = true }, CancellationToken.None);
            Assert.True(outcome.Succeeded, outcome.ErrorDetail);
            await db.SaveChangesAsync();
            var ex = await Assert.ThrowsAsync<PostgresException>(() => tx.CommitAsync());
            Assert.Contains("gl_adjustment_period_module_blocked", ex.MessageText);
        }
    }

    [Fact]
    public async Task S20_API_05_PriorYearUnmappedAndTamperedProjectionBlock()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(controller, Password);

        await CreateYearAsync(controller, w, 2025);
        await CreateYearAsync(controller, w, 2026);
        await PostAsync(fx, w, new DateOnly(2025, 5, 5), (w.CashId, 1_000_000m, 0m), (w.RevenueId, 0m, 1_000_000m));
        await PostAsync(fx, w, new DateOnly(2026, 2, 2), (w.ExpenseId, 400_000m, 0m), (w.CashId, 0m, 400_000m));
        var p = await PeriodIdsAsync(controller, w);

        var bs = await OverviewAsync(controller, w, p["2026-03"], p["2026-03"]);
        Assert.Equal(-400_000m, bs.BalanceSheet.CurrentEarnings);
        Assert.Equal(1_000_000m, bs.BalanceSheet.PriorYearsUnclosedEarnings);
        Assert.True(bs.BalanceSheet.IsBalanced);
        var acrossYears = await controller.GetAsync($"{Reports(w)}/overview?fromPeriodId={p["2025-12"]:D}&toPeriodId={p["2026-01"]:D}");
        Assert.Equal(HttpStatusCode.BadRequest, acrossYears.StatusCode);

        await SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number <= 12", "CLOSED");
        await AssertCloseBlockedAsync(controller, w, 2026, "prior_fiscal_year_not_closed");

        var a2Created = await CreateYearAsync(controller, w, 2026, w.EntityA2Id);
        Assert.Contains(FiscalYearBlockers.RetainedEarningsUnmapped, a2Created.Blockers);
        await SetStatusAsync(fx, w.EntityA2Id, 2026, "period_number <= 12", "CLOSED");
        var unmapped = await controller.PostAsJsonAsync($"{Finance(w, w.EntityA2Id)}/fiscal-years/2026/close", new CloseFiscalYearRequest(null));
        Assert.Equal(HttpStatusCode.Conflict, unmapped.StatusCode);
        Assert.Contains("retained_earnings_unmapped", await unmapped.Content.ReadAsStringAsync());

        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE gl.period_account_balances SET debit_total = debit_total + 1
                WHERE period_id = {p["2025-05"]} AND account_id = {w.CashId}
                """);
        }
        Assert.Equal(1, await ProjectionMismatchCountAsync(fx));
        await SetStatusAsync(fx, w.EntityA1Id, 2025, "period_number < 5", "CLOSED");
        var tampered = await controller.PostAsJsonAsync($"{Reports(w)}/periods/{p["2025-05"]:D}/close", new { note = "May" });
        Assert.Equal(HttpStatusCode.Conflict, tampered.StatusCode);
        Assert.Contains("period_balance_projection_mismatch", await tampered.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task S20_API_06_ConcurrentYearClosePostsOneClosingJournal()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var a = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, Password);
        using var b = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(a, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(b, Password);
        await CreateYearAsync(a, w, 2026);
        await PostAsync(fx, w, new DateOnly(2026, 8, 8), (w.CashId, 300_000m, 0m), (w.RevenueId, 0m, 300_000m));
        await SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number <= 12", "CLOSED");

        var results = await Task.WhenAll(
            a.PostAsJsonAsync($"{Finance(w)}/fiscal-years/2026/close", new CloseFiscalYearRequest("A")),
            b.PostAsJsonAsync($"{Finance(w)}/fiscal-years/2026/close", new CloseFiscalYearRequest("B")));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);

        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(1, await db.JournalEntries.CountAsync(j => j.TenantId == w.TenantAId && j.SourceModule == GlSourceModules.YearEnd));
    }

    [Fact]
    public async Task S20_PG_07_M24DownAndUpBackfillsProjectionFromExistingLines()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, Password);
        await CreateYearAsync(controller, w, 2026);
        await PostAsync(fx, w, new DateOnly(2026, 3, 3), (w.CashId, 120_000m, 0m), (w.RevenueId, 0m, 120_000m));
        await PostAsync(fx, w, new DateOnly(2026, 3, 4), (w.ExpenseId, 20_000m, 0m), (w.CashId, 0m, 20_000m));

        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261130131738_M23_ControlledManualJournals");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand("SELECT to_regclass('gl.period_account_balances') IS NULL AND to_regclass('gl.fiscal_years') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);
        }

        await db.Database.MigrateAsync();
        Assert.Equal(0, await ProjectionMismatchCountAsync(fx));
        Assert.Equal(100_000m, await NetDebitAsync(fx, w.CashId));
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = 'gl' AND c.relname IN ('fiscal_years', 'period_account_balances') AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(2L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
        }
    }

    private static async Task<ReopenRequestDto> SubmitYearReopenAsync(HttpClient client, World w, int fy, string reason)
    {
        var response = await client.PostAsJsonAsync($"{Finance(w)}/fiscal-years/{fy}/reopen", new ReopenFiscalYearRequest(reason));
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ReopenRequestDto>(TestAuthFlow.JsonOptions))!;
    }

    internal static GlPostJournalCommand Command(World w, DateOnly date, string module, string key, params (Guid Account, decimal Dr, decimal Cr)[] lines) =>
        new(w.TenantAId, w.EntityA1Id, "IDR", date, "IDR", $"S20 {key}", module, "S20_DOC", key, key,
            lines.Select(l => new GlJournalLineInput(l.Account, null, l.Dr, l.Cr)).ToList(), w.ControllerId, DateTimeOffset.UtcNow);

    internal static async Task<JournalEntry> PostAsync(PostgresTestDatabaseFixture fx, World w, DateOnly date, params (Guid Account, decimal Dr, decimal Cr)[] lines)
    {
        await using var db = fx.CreateMigratorDbContext();
        await using var tx = await db.Database.BeginTransactionAsync();
        var outcome = await GlPostingKernel.PostJournalAsync(db, Command(w, date, TestModule, $"s20:{Guid.NewGuid():N}", lines), CancellationToken.None);
        Assert.True(outcome.Succeeded, outcome.ErrorDetail);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return outcome.Journal!;
    }

    internal static async Task SetStatusAsync(PostgresTestDatabaseFixture fx, Guid entityId, int fiscalYear, string periodFilter, string status)
    {
        await using var db = fx.CreateMigratorDbContext();
#pragma warning disable EF1002 // test-only filter literal
        await db.Database.ExecuteSqlRawAsync(
            $"UPDATE gl.financial_periods SET status = '{status}', closed_at_utc = now() WHERE legal_entity_id = '{entityId:D}' AND fiscal_year = {fiscalYear} AND {periodFilter}");
#pragma warning restore EF1002
    }

    internal static async Task<int> ProjectionMismatchCountAsync(PostgresTestDatabaseFixture fx)
    {
        await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            WITH lines AS (
              SELECT l.tenant_id, l.legal_entity_id, j.period_id, l.account_id, j.source_module = 'GL_YEAR_END' AS is_year_end,
                     SUM(l.debit_amount) AS d, SUM(l.credit_amount) AS c
              FROM gl.journal_lines l
              JOIN gl.journal_entries j ON j.tenant_id = l.tenant_id AND j.legal_entity_id = l.legal_entity_id AND j.journal_id = l.journal_id
              GROUP BY 1, 2, 3, 4, 5)
            SELECT COUNT(*)::int FROM lines FULL JOIN gl.period_account_balances b
              USING (tenant_id, legal_entity_id, period_id, account_id, is_year_end)
            WHERE lines.d IS DISTINCT FROM b.debit_total OR lines.c IS DISTINCT FROM b.credit_total
            """, conn);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    internal static async Task<decimal> NetDebitAsync(PostgresTestDatabaseFixture fx, Guid accountId)
    {
        await using var db = fx.CreateMigratorDbContext();
        return await db.PeriodAccountBalances.AsNoTracking().Where(b => b.AccountId == accountId).SumAsync(b => b.DebitTotal - b.CreditTotal);
    }

    internal static async Task<T> PostOkAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>(TestAuthFlow.JsonOptions))!;
    }

    internal static Task<FiscalYearDto> CreateYearAsync(HttpClient client, World w, int fy, Guid? entity = null) =>
        PostOkAsync<FiscalYearDto>(client, $"{Finance(w, entity)}/fiscal-years", new CreateFiscalYearRequest(fy));

    internal static Task<FiscalYearDto> CloseYearAsync(HttpClient client, World w, int fy) =>
        PostOkAsync<FiscalYearDto>(client, $"{Finance(w)}/fiscal-years/{fy}/close", new CloseFiscalYearRequest(null));

    private static async Task AssertCloseBlockedAsync(HttpClient client, World w, int fy, string code)
    {
        var response = await client.PostAsJsonAsync($"{Finance(w)}/fiscal-years/{fy}/close", new CloseFiscalYearRequest(null));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(code, await response.Content.ReadAsStringAsync());
    }

    private static async Task<IReadOnlyList<FiscalYearDto>> ListYearsAsync(HttpClient client, World w) =>
        (await client.GetFromJsonAsync<FiscalYearListResponse>($"{Finance(w)}/fiscal-years", TestAuthFlow.JsonOptions))!.Items;

    internal static async Task<Dictionary<string, Guid>> PeriodIdsAsync(HttpClient client, World w) =>
        (await client.GetFromJsonAsync<FinancialPeriodListResponse>($"{Finance(w)}/periods", TestAuthFlow.JsonOptions))!
            .Items.ToDictionary(p => p.PeriodCode, p => p.PeriodId);

    internal static async Task<AccountingReportsOverviewResponse> OverviewAsync(HttpClient client, World w, Guid from, Guid to) =>
        (await client.GetFromJsonAsync<AccountingReportsOverviewResponse>(
            $"{Reports(w)}/overview?fromPeriodId={from:D}&toPeriodId={to:D}", TestAuthFlow.JsonOptions))!;

    internal static async Task<World> SeedWorldAsync(PostgresTestDatabaseFixture fx)
    {
        var (controllerId, controllerEmail, _) = await fx.CreateTestUserAsync("controller.s20@test.local", "S20 Controller", Password);
        var (approverId, approverEmail, _) = await fx.CreateTestUserAsync("approver.s20@test.local", "S20 Approver", Password);
        var (foreignId, foreignEmail, _) = await fx.CreateTestUserAsync("foreign.s20@test.local", "S20 Foreign", Password);

        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        var tenantAId = Guid.NewGuid();
        var entityA1Id = Guid.NewGuid();
        var entityA2Id = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var entityB1Id = Guid.NewGuid();

        await using var db = fx.CreateMigratorDbContext();
        db.Tenants.AddRange(Tenant.Create(tenantAId, "S20A", "PT S20 Alpha", now), Tenant.Create(tenantBId, "S20B", "PT S20 Beta", now));
        db.LegalEntities.AddRange(
            LegalEntity.Create(entityA1Id, tenantAId, "S20A-1", "PT S20 Alpha One", "01.111.111.1-021.000", "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityA2Id, tenantAId, "S20A-2", "PT S20 Alpha Two", "01.111.111.1-022.000", "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityB1Id, tenantBId, "S20B-1", "PT S20 Beta One", "02.222.222.2-421.000", "IDR", "ID", "Asia/Jakarta", now));
        db.TenantMemberships.AddRange(
            TenantMembership.Create(Guid.NewGuid(), tenantAId, controllerId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantAId, approverId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantBId, foreignId, now));

        string[] controllerPerms = [PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost];
        foreach (var entity in new[] { entityA1Id, entityA2Id })
        foreach (var perm in controllerPerms)
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entity, controllerId, perm, now, null, now));
        foreach (var perm in new[] { PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalApprove })
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, approverId, perm, now, null, now));
        foreach (var perm in controllerPerms)
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantBId, entityB1Id, foreignId, perm, now, null, now));

        GlAccount Account(Guid entity, string code, string type, string category) =>
            GlAccount.Create(Guid.NewGuid(), tenantAId, entity, code, $"S20 {code}", type, category, null, true, false, now);
        var cash = Account(entityA1Id, "1110", GlAccountTypes.Asset, GlAccountCategories.CashBank);
        var capital = Account(entityA1Id, "3100", GlAccountTypes.Equity, GlAccountCategories.EquityCapital);
        var re = Account(entityA1Id, "3200", GlAccountTypes.Equity, GlAccountCategories.EquityCapital);
        var revenue = Account(entityA1Id, "4100", GlAccountTypes.Revenue, GlAccountCategories.SalesRevenue);
        var expense = Account(entityA1Id, "5300", GlAccountTypes.Expense, GlAccountCategories.OperatingExpense);
        var a2Cash = Account(entityA2Id, "1110", GlAccountTypes.Asset, GlAccountCategories.CashBank);
        var a2Revenue = Account(entityA2Id, "4100", GlAccountTypes.Revenue, GlAccountCategories.SalesRevenue);
        db.GlAccounts.AddRange(cash, capital, re, revenue, expense, a2Cash, a2Revenue);
        db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, GlMappingPurposes.RetainedEarnings, re, "S20 RE", controllerId, now));
        foreach (var (purpose, code, type, category) in new[]
        {
            (GlMappingPurposes.BankOutboundClearing, "1120", GlAccountTypes.Liability, GlAccountCategories.BankOutboundClearing),
            (GlMappingPurposes.ArTradeControl, "1200", GlAccountTypes.Asset, GlAccountCategories.AccountsReceivable),
            (GlMappingPurposes.InventoryAsset, "1300", GlAccountTypes.Asset, GlAccountCategories.InventoryAsset),
            (GlMappingPurposes.GrniClearing, "2110", GlAccountTypes.Liability, GlAccountCategories.GrniAccrual),
            (GlMappingPurposes.ApTradeControl, "2100", GlAccountTypes.Liability, GlAccountCategories.AccountsPayable)
        })
        {
            // Zero-balance control accounts so the S16 close gate reconciles instead of reporting UNMAPPED.
            var control = Account(entityA1Id, code, type, category);
            db.GlAccounts.Add(control);
            db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, purpose, control, "S20 control", controllerId, now));
        }
        await db.SaveChangesAsync();

        return new World(tenantAId, entityA1Id, entityA2Id, tenantBId, entityB1Id, controllerEmail, approverEmail, foreignEmail, controllerId,
            cash.AccountId, capital.AccountId, re.AccountId, revenue.AccountId, expense.AccountId, a2Cash.AccountId, a2Revenue.AccountId);
    }
}
