using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.GeneralLedger;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S37MultiBookPostgresTests
{
    [Fact]
    public async Task S37_AdjustmentJournalsAndReversalsStayOutOfCommercialBalancesAndRegister()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, W.Password);
        var finance = W.Finance(w);
        using var created = await maker.PostAsJsonAsync($"{finance}/books", new CreateAccountingBookRequest("FISCAL", "Fiscal corrections"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var book = (await created.Content.ReadFromJsonAsync<AccountingBookDto>(TestAuthFlow.JsonOptions))!;
        await W.CreateYearAsync(maker, w, 2026);
        var periodId = (await W.PeriodIdsAsync(maker, w))["2026-01"];
        var periods = await maker.GetFromJsonAsync<AccountingBookPeriodListResponse>($"{finance}/books/{book.BookId:D}/periods", TestAuthFlow.JsonOptions);
        Assert.Equal(13, periods!.Items.Count);
        Assert.All(periods.Items, period => Assert.Equal("OPEN", period.Status));

        var date = new DateOnly(2026, 1, 5);
        var request = new SubmitJournalRequestRequest("S37-01", date, "IDR", "Commercial baseline",
            [new(w.ExpenseId, null, 10m, 0m, null, null, null), new(w.CashId, null, 0m, 10m, null, null, null)], null);
        var commercial = await ManualJournalTestFlow.SubmitAndApproveAsync(maker, approver, finance, request);
        await W.SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number = 1", "CLOSED");
        using var rejectedCommercial = await maker.PostAsJsonAsync($"{finance}/journal-requests", request with { Reference = "S37-Closed" });
        Assert.Equal(HttpStatusCode.Conflict, rejectedCommercial.StatusCode);
        var adjustment = await ManualJournalTestFlow.SubmitAndApproveAsync(maker, approver, finance,
            request with { Reference = "S37-02", Description = "Fiscal correction", AccountingBookId = book.BookId });
        Assert.Equal(book.BookId, adjustment.AccountingBookId);
        await AssertCommercialUnchanged();

        using var periodApprover = await PeriodTestFlow.SignInPeriodApproverAsync(fx, factory, w.TenantAId, w.EntityA1Id, "period.s37@test.local");
        var bookPeriod = $"{finance}/books/{book.BookId:D}/periods/{periodId:D}";
        using var close = await periodApprover.PostAsJsonAsync($"{bookPeriod}/close", new CloseAccountingBookPeriodRequest("Fiscal review complete"));
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        using var blocked = await maker.PostAsJsonAsync($"{finance}/journal-requests",
            request with { Reference = "S37-BookClosed", AccountingBookId = book.BookId });
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("accounting_book_period_closed", await blocked.Content.ReadAsStringAsync());
        using var reopen = await periodApprover.PostAsJsonAsync($"{bookPeriod}/reopen", new CloseAccountingBookPeriodRequest("Reverse fiscal correction"));
        Assert.Equal(HttpStatusCode.OK, reopen.StatusCode);

        var reversalRequest = await ManualJournalTestFlow.SubmitReversalAsync(maker, finance, adjustment.JournalId, date.AddDays(1), "Reverse fiscal correction");
        Assert.Equal(book.BookId, reversalRequest.AccountingBookId);
        var reversal = await ManualJournalTestFlow.ApproveAsync(approver, finance, reversalRequest.JournalRequestId);
        Assert.Equal(book.BookId, reversal.AccountingBookId);
        await AssertCommercialUnchanged();
        var bookRegister = await maker.GetFromJsonAsync<PagedJournalsResponse>($"{finance}/journals?bookId={book.BookId:D}", TestAuthFlow.JsonOptions);
        Assert.Equal(2, bookRegister!.Items.Count);
        using var detailJson = System.Text.Json.JsonDocument.Parse(await maker.GetStringAsync($"{finance}/journals/{adjustment.JournalId:D}"));
        Assert.Equal(10m, decimal.Parse(detailJson.RootElement.GetProperty("totalDebit").GetString()!, System.Globalization.CultureInfo.InvariantCulture));
        Assert.All(detailJson.RootElement.GetProperty("lines").EnumerateArray(),
            line => Assert.Equal(System.Text.Json.JsonValueKind.String, line.GetProperty("debitAmount").ValueKind));
        await using (var db = fx.CreateMigratorDbContext())
        {
            var subject = $"{book.BookId:D}/{periodId:D}";
            var audit = await db.AuditEvents.Where(a => a.TenantId == w.TenantAId && a.SubjectId == subject)
                .OrderBy(a => a.OccurredAtUtc).ToListAsync();
            Assert.Equal(new[] { "ACCOUNTING_BOOK_PERIOD_CLOSED", "ACCOUNTING_BOOK_PERIOD_REOPENED" }, audit.Select(a => a.EventType));
            Assert.Contains("Fiscal review complete", audit[0].PayloadJson);
            Assert.Contains("Reverse fiscal correction", audit[1].PayloadJson);
            var journalSubjects = new[] { adjustment.JournalId, reversal.JournalId, reversalRequest.JournalRequestId }
                .Select(id => id.ToString("D")).ToArray();
            var journalAudit = await db.AuditEvents.Where(a => a.TenantId == w.TenantAId && journalSubjects.Contains(a.SubjectId)).ToListAsync();
            Assert.Equal(new[] { "GL_JOURNAL_POSTED", "GL_JOURNAL_REQUEST_APPROVED", "GL_JOURNAL_REQUEST_SUBMITTED", "GL_JOURNAL_REVERSED" },
                journalAudit.Select(a => a.EventType).OrderBy(action => action, StringComparer.Ordinal));
            Assert.All(journalAudit, a =>
            {
                using var payload = System.Text.Json.JsonDocument.Parse(a.PayloadJson!);
                Assert.Equal(book.BookId, payload.RootElement.GetProperty("AccountingBookId").GetGuid());
            });
        }

        async Task AssertCommercialUnchanged()
        {
            var register = await maker.GetFromJsonAsync<PagedJournalsResponse>($"{finance}/journals", TestAuthFlow.JsonOptions);
            Assert.Equal(commercial.JournalId, Assert.Single(register!.Items).JournalId);
            var overview = await W.OverviewAsync(maker, w, periodId, periodId);
            Assert.Equal(10m, overview.TrialBalance.TotalPeriodDebit);
            Assert.Equal(10m, overview.TrialBalance.TotalPeriodCredit);
            var payments = await maker.GetFromJsonAsync<PaymentsOverviewResponse>(
                $"/api/workspaces/{w.TenantAId:D}/entities/{w.EntityA1Id:D}/payments/overview", TestAuthFlow.JsonOptions);
            Assert.Equal(-10m, payments!.ClearingProof.GlMainOperatingBankNetBalance);
            await using var db = fx.CreateMigratorDbContext();
            Assert.True(await PeriodCloseChecklistService.ProjectionMatchesAsync(db, w.TenantAId, w.EntityA1Id, periodId, CancellationToken.None));
        }
    }

    [Fact]
    public async Task S37_M42RoundTripRestoresForcedRlsForLowPrivilegeRuntime()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261202092609_M41_Consolidation");
        await db.Database.MigrateAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var created = await maker.PostAsJsonAsync($"{W.Finance(w)}/books", new CreateAccountingBookRequest("FISCAL", "Fiscal"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        await W.CreateYearAsync(maker, w, 2026);

        await using var connection = new NpgsqlConnection(fx.RuntimeConnectionString);
        await connection.OpenAsync();
        Assert.True((bool)(await Scalar("""
            SELECT current_user = 'athera_app'
               AND NOT (SELECT rolbypassrls OR rolsuper FROM pg_roles WHERE rolname = current_user)
               AND (SELECT count(*) = 2 FROM pg_class WHERE oid IN ('gl.accounting_books'::regclass, 'gl.accounting_book_periods'::regclass)
                    AND relrowsecurity AND relforcerowsecurity AND relowner <> (SELECT oid FROM pg_roles WHERE rolname = current_user))
            """))!);
        Assert.Equal(0L, await Scalar("SELECT count(*) FROM gl.accounting_books"));
        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await Scalar($"SELECT set_config('app.tenant_id', '{w.TenantBId:D}', true)");
            Assert.Equal(0L, await Scalar("SELECT count(*) FROM gl.accounting_book_periods"));
            Assert.Equal(0L, await Scalar("WITH changed AS (UPDATE gl.accounting_book_periods SET status = 'CLOSED' RETURNING 1) SELECT count(*) FROM changed"));
            await Scalar($"SELECT set_config('app.tenant_id', '{w.TenantAId:D}', true)");
            Assert.Equal(13L, await Scalar("SELECT count(*) FROM gl.accounting_book_periods"));
            await transaction.CommitAsync();
        }
        Assert.Equal(0L, await Scalar("SELECT count(*) FROM gl.accounting_book_periods"));

        async Task<object?> Scalar(string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            return await command.ExecuteScalarAsync();
        }
    }
}
