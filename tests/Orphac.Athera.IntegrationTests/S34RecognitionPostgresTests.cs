using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Recognition;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S34RecognitionPostgresTests
{
    [Fact]
    public async Task S34_PG_02_TimedSchedulesRoundExactlyAndRequireIndependentApprovalAndLinkedCorrection()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var world = await W.SeedWorldAsync(fixture);
        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, world.ControllerEmail, W.Password);
        using var reviewer = await TestAuthFlow.SignInAsync(api, world.ApproverEmail, W.Password);
        using var foreign = await TestAuthFlow.SignInAsync(api, world.ForeignEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(maker, W.Password);
        await W.CreateYearAsync(maker, world, 2026);
        var finance = W.Finance(world);
        var route = finance + "/recognition";
        var periods = (await maker.GetFromJsonAsync<FinancialPeriodListResponse>(finance + "/periods", TestAuthFlow.JsonOptions))!.Items;
        var january = periods.Single(p => p.PeriodNumber == 1).PeriodId;
        var february = periods.Single(p => p.PeriodNumber == 2).PeriodId;
        var sourceDate = new DateOnly(2026, 1, 2);
        var starts = new DateOnly(2026, 1, 16);
        var ends = new DateOnly(2026, 2, 14);
        Guid prepaidAccount;
        Guid deferredAccount;
        await using (var db = fixture.CreateMigratorDbContext())
        {
            var grantTime = DateTimeOffset.UtcNow.AddMinutes(-1);
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id,
                world.ControllerId, PermissionCodes.FinanceJournalApprove, grantTime, null, grantTime));
            prepaidAccount = AddMapping("1450", GlAccountTypes.Asset, GlAccountCategories.PrepaidExpense).AccountId;
            deferredAccount = AddMapping("2250", GlAccountTypes.Liability, GlAccountCategories.DeferredRevenue).AccountId;
            await db.SaveChangesAsync();

            GlAccount AddMapping(string code, string type, string category)
            {
                var timestamp = DateTimeOffset.UtcNow;
                var account = GlAccount.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, code, category, type, category,
                    null, true, true, timestamp);
                db.GlAccounts.Add(account);
                db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, category, account,
                    "S34 test controls", world.ControllerId, timestamp));
                return account;
            }
        }

        using var denied = await foreign.GetAsync(route);
        Assert.True(denied.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);
        await TestAuthFlow.StepUpWithPasswordAsync(reviewer, W.Password);
        var prepaidLine = await PostSource(world.ExpenseId, 3000.01m, true, "Prepaid maintenance");
        var revenueLine = await PostSource(world.RevenueId, 600m, false, "Advance-billed support");
        var eligible = (await maker.GetFromJsonAsync<RecognitionSource[]>(route + "/sources?search=Advance-billed", TestAuthFlow.JsonOptions))!;
        Assert.Equal(revenueLine, Assert.Single(eligible).LineId);

        var prepaid = await Prepare(RecognitionKinds.PrepaidExpense, source: prepaidLine);
        var deferred = await Prepare(RecognitionKinds.DeferredRevenue, source: revenueLine);
        using var fourEyes = await maker.PostAsJsonAsync($"{route}/{prepaid.RequestId:D}/decision",
            new ReportsEndpoints.RecognitionDecisionInput(true, null));
        Assert.Equal(HttpStatusCode.Forbidden, fourEyes.StatusCode);
        Assert.Contains("four_eyes_violation", await fourEyes.Content.ReadAsStringAsync());
        prepaid = await Approve(prepaid.RequestId);
        deferred = await Approve(deferred.RequestId);
        Assert.Equal(3000.01m, prepaid.Amount);
        Assert.Equal(600m, deferred.Amount);

        var preview = (await maker.GetFromJsonAsync<RecognitionPeriodPreview>($"{route}/periods/{january:D}/preview", TestAuthFlow.JsonOptions))!;
        Assert.Equal(2, preview.ScheduleCount);
        Assert.Equal(1920.01m, preview.ScheduleAmount);
        var jan = await Approve((await Prepare(RecognitionKinds.PeriodRun, period: january)).RequestId);
        var feb = await Approve((await Prepare(RecognitionKinds.PeriodRun, period: february)).RequestId);
        Assert.Equal(1680m, feb.Amount);

        await using (var db = fixture.CreateMigratorDbContext())
        {
            var rows = await db.JournalLines.Where(x => x.AccountId == prepaidAccount || x.AccountId == deferredAccount).ToListAsync();
            Assert.Equal(3000.01m, rows.Where(x => x.AccountId == prepaidAccount).Sum(x => x.DebitAmount));
            Assert.Equal(600m, rows.Where(x => x.AccountId == deferredAccount).Sum(x => x.CreditAmount));
            Assert.All(rows.GroupBy(x => x.AccountId), bucket => Assert.Equal(bucket.Sum(x => x.DebitAmount), bucket.Sum(x => x.CreditAmount)));
        }

        using var blocked = await maker.PostAsJsonAsync(route,
            new RecognitionInput(Guid.NewGuid(), RecognitionKinds.Reversal, null, null, jan.RequestId, null, null, null, "Too early"));
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("recognition_reversal_has_dependents", await blocked.Content.ReadAsStringAsync());
        await Approve((await Prepare(RecognitionKinds.Reversal, reverse: feb.RequestId)).RequestId);
        await Approve((await Prepare(RecognitionKinds.Reversal, reverse: jan.RequestId)).RequestId);
        var correction = await Approve((await Prepare(RecognitionKinds.Reversal, reverse: prepaid.RequestId)).RequestId);
        Assert.Equal(prepaid.RequestId, correction.ReversesRequestId);
        Assert.Equal(0, await W.ProjectionMismatchCountAsync(fixture));

        await using var runtime = new NpgsqlConnection(fixture.RuntimeConnectionString);
        await runtime.OpenAsync();
        await using (var command = new NpgsqlCommand("SELECT count(*) FROM recognition.requests", runtime))
            Assert.Equal(0L, await command.ExecuteScalarAsync());
        await using var tx = await runtime.BeginTransactionAsync();
        await using (var scope = new NpgsqlCommand("SELECT set_config('app.tenant_id', $1, true)", runtime, tx))
        {
            scope.Parameters.AddWithValue(world.TenantBId.ToString("D"));
            await scope.ExecuteNonQueryAsync();
        }
        await using (var command = new NpgsqlCommand("SELECT count(*) FROM recognition.schedule_releases", runtime, tx))
            Assert.Equal(0L, await command.ExecuteScalarAsync());
        await using (var command = new NpgsqlCommand("UPDATE recognition.schedule_releases SET amount = 0", runtime, tx))
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege,
                (await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync())).SqlState);

        async Task<Guid> PostSource(Guid account, decimal amount, bool debit, string description)
        {
            using var submitted = await maker.PostAsJsonAsync(finance + "/journal-requests",
                new SubmitJournalRequestRequest(Guid.NewGuid().ToString("N"), sourceDate, "IDR", description,
                    [new(account, description, debit ? amount : 0m, debit ? 0m : amount, null, null, null),
                     new(world.CashId, "Cash", debit ? 0m : amount, debit ? amount : 0m, null, null, null)], null));
            Assert.True(submitted.IsSuccessStatusCode, await submitted.Content.ReadAsStringAsync());
            var source = (await submitted.Content.ReadFromJsonAsync<JournalRequestDetailDto>(TestAuthFlow.JsonOptions))!;
            var posted = await W.PostOkAsync<JournalRequestDetailDto>(reviewer, $"{finance}/journal-requests/{source.JournalRequestId:D}/decision",
                new DecideJournalRequestRequest("APPROVED", null));
            await using var db = fixture.CreateMigratorDbContext();
            return await db.JournalLines.Where(x => x.JournalId == posted.PostedJournalId && x.AccountId == account)
                .Select(x => x.LineId).SingleAsync();
        }

        Task<ReportsEndpoints.RecognitionRegisterDto> Prepare(string kind, Guid? source = null, Guid? period = null, Guid? reverse = null) =>
            W.PostOkAsync<ReportsEndpoints.RecognitionRegisterDto>(maker, route, new RecognitionInput(Guid.NewGuid(), kind, source, period,
                reverse, source.HasValue ? starts : null, source.HasValue ? ends : null, source.HasValue ? sourceDate : null, "S34 source evidence"));

        Task<ReportsEndpoints.RecognitionRegisterDto> Approve(Guid id) =>
            W.PostOkAsync<ReportsEndpoints.RecognitionRegisterDto>(reviewer, $"{route}/{id:D}/decision", new ReportsEndpoints.RecognitionDecisionInput(true, null));
    }

    [Fact]
    public async Task S34_PG_03_EmptyMigrationRoundTripsWithForcedTenantPolicies()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        await using var db = fixture.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261202045336_M38_FixedAssets");
        await using var connection = new NpgsqlConnection(fixture.MigratorConnectionString);
        await connection.OpenAsync();
        await using var absent = new NpgsqlCommand("SELECT to_regnamespace('recognition') IS NULL", connection);
        Assert.Equal(true, await absent.ExecuteScalarAsync());

        await db.Database.MigrateAsync();
        await using var check = new NpgsqlCommand("""
            SELECT count(*)::int FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'recognition' AND c.relkind = 'r' AND c.relrowsecurity AND c.relforcerowsecurity
            """, connection);
        Assert.Equal(4, await check.ExecuteScalarAsync());
    }
}
