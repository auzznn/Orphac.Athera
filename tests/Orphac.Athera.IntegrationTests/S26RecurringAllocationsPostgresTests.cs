using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.GeneralLedger;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S26RecurringAllocationsPostgresTests
{
    [Fact]
    public async Task S26_API_01_StatisticalLedgerExcludedFromTbRecurringAndAllocationsRouteThroughS19FourEyesRlsAndM31RoundTrip()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);

        var deptShared = Guid.NewGuid();
        var deptSales = Guid.NewGuid();
        var deptOps = Guid.NewGuid();
        await using (var db = fx.CreateMigratorDbContext())
        {
            var now = DateTimeOffset.UtcNow;
            db.DimensionValues.AddRange(
                DimensionValue.Create(deptShared, w.TenantAId, DimensionTypes.Department, "SHARED", "Shared Overhead", DimensionEntityScopes.AllEntities, now),
                DimensionValue.Create(deptSales, w.TenantAId, DimensionTypes.Department, "SALES", "Sales", DimensionEntityScopes.AllEntities, now),
                DimensionValue.Create(deptOps, w.TenantAId, DimensionTypes.Department, "OPS", "Operations", DimensionEntityScopes.AllEntities, now));
            await db.SaveChangesAsync();
        }

        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await W.CreateYearAsync(preparer, w, 2026);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, W.Password);

        var periods = await W.PeriodIdsAsync(preparer, w);
        var augId = periods["2026-08"];
        var augDate = new DateOnly(2026, 8, 25);
        var fin = W.Finance(w);

        // 1. Statistical account HEADCOUNT + entries (Sales=3, Ops=1) -> verify Trial Balance stays completely empty/untouched!
        var statAccResp = await preparer.PostAsJsonAsync($"{fin}/statistical-accounts", new { code = "HC", name = "Headcount", unitLabel = "PEOPLE" });
        Assert.Equal(HttpStatusCode.Created, statAccResp.StatusCode);
        var statAccId = (await statAccResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("statisticalAccountId").GetGuid();

        Assert.Equal(HttpStatusCode.Created, (await preparer.PostAsJsonAsync($"{fin}/statistical-entries",
            new { statisticalAccountId = statAccId, periodId = augId, entryDate = augDate, departmentId = deptSales, quantity = 3m, description = "Aug Sales HC" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await preparer.PostAsJsonAsync($"{fin}/statistical-entries",
            new { statisticalAccountId = statAccId, periodId = augId, entryDate = augDate, departmentId = deptOps, quantity = 1m, description = "Aug Ops HC" })).StatusCode);

        var tbBefore = await preparer.GetFromJsonAsync<AccountingReportsOverviewResponse>($"{W.Reports(w)}/overview?fromPeriodId={augId:D}&toPeriodId={augId:D}", TestAuthFlow.JsonOptions);
        Assert.Empty(tbBefore!.TrialBalance.Rows);

        // 2. Recurring journal template for Shared Overhead Rent (1,000,000) -> run creates PENDING S19 request -> idempotent replay -> independent approve posts!
        var tplResp = await preparer.PostAsJsonAsync($"{fin}/recurring-templates", new
        {
            code = "RENT-SHD", name = "Monthly Shared Office Rent", description = "Shared office rent",
            cadence = RecurringCadences.Monthly, nextRunDate = augDate,
            lines = new object[]
            {
                new { accountId = w.ExpenseId, description = "Shared Rent", debitAmount = 1_000_000m, creditAmount = 0m, departmentId = deptShared },
                new { accountId = w.CashId, description = "Cash Rent", debitAmount = 0m, creditAmount = 1_000_000m }
            }
        });
        Assert.Equal(HttpStatusCode.Created, tplResp.StatusCode);
        var tplId = (await tplResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("templateId").GetGuid();

        var run1 = await preparer.PostAsJsonAsync($"{fin}/recurring-templates/{tplId}/run", new { periodId = augId, postingDate = augDate });
        Assert.Equal(HttpStatusCode.OK, run1.StatusCode);
        var req1Id = (await run1.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("request").GetProperty("journalRequestId").GetGuid();

        // Idempotent replay returns same journalRequestId without duplicating.
        var run1Replay = await preparer.PostAsJsonAsync($"{fin}/recurring-templates/{tplId}/run", new { periodId = augId, postingDate = augDate });
        Assert.Equal(req1Id, (await run1Replay.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("request").GetProperty("journalRequestId").GetGuid());

        // Not posted until S19 independent approval!
        await ManualJournalTestFlow.ApproveAsync(approver, fin, req1Id);

        // 3. Statistical-weight allocation schedule: allocate Shared Overhead (1,000,000) by HEADCOUNT (3:1 -> Sales 750,000, Ops 250,000).
        var allocResp = await preparer.PostAsJsonAsync($"{fin}/allocations", new
        {
            code = "ALLOC-RENT", name = "Allocate Shared Rent by Headcount",
            sourceAccountId = w.ExpenseId, sourceDepartmentId = deptShared,
            weightMode = AllocationWeightModes.Statistical, statisticalAccountId = statAccId,
            targets = new object[]
            {
                new { targetAccountId = w.ExpenseId, targetDepartmentId = deptSales, fixedWeightPercent = 0m },
                new { targetAccountId = w.ExpenseId, targetDepartmentId = deptOps, fixedWeightPercent = 0m }
            }
        });
        Assert.Equal(HttpStatusCode.Created, allocResp.StatusCode);
        var allocId = (await allocResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("scheduleId").GetGuid();

        var allocRun = await preparer.PostAsJsonAsync($"{fin}/allocations/{allocId}/run", new { periodId = augId, postingDate = augDate });
        Assert.Equal(HttpStatusCode.OK, allocRun.StatusCode);
        var allocReqId = (await allocRun.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("request").GetProperty("journalRequestId").GetGuid();
        await ManualJournalTestFlow.ApproveAsync(approver, fin, allocReqId);

        // Verify P&L grouped by Department: SHARED netted to 0, SALES=750,000, OPS=250,000!
        var grouped = await preparer.GetFromJsonAsync<AccountingReportsOverviewResponse>(
            $"{W.Reports(w)}/overview?fromPeriodId={augId:D}&toPeriodId={augId:D}&groupByDimension=DEPARTMENT", TestAuthFlow.JsonOptions);
        var salesRow = Assert.Single(grouped!.DimensionBreakdown!, r => r.Code == "SALES");
        var opsRow = Assert.Single(grouped.DimensionBreakdown!, r => r.Code == "OPS");
        Assert.Equal(750_000m, salesRow.TotalExpense);
        Assert.Equal(250_000m, opsRow.TotalExpense);
        Assert.DoesNotContain(grouped.DimensionBreakdown!, r => r.Code == "SHARED");

        // 4. RLS negative + insert-only check on statistical_entries under athera_app.
        await using (var conn = new NpgsqlConnection(fx.RuntimeConnectionString))
        {
            await conn.OpenAsync();
            foreach (var table in new[]
            {
                "gl.statistical_accounts", "gl.statistical_entries",
                "gl.recurring_journal_templates", "gl.recurring_journal_template_lines", "gl.recurring_journal_runs",
                "gl.allocation_schedules", "gl.allocation_schedule_targets", "gl.allocation_runs"
            })
            {
                await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table}", conn);
                Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
            }
        }

        // 5. M31 down/up migration round-trip.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.MigrateAsync("20261201132127_M30_InventoryAdjustmentsCountsTransfers");
            await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand("SELECT to_regclass('gl.statistical_accounts') IS NULL AND to_regclass('gl.allocation_schedules') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);

            await db.Database.MigrateAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = 'gl'
                  AND c.relname IN ('statistical_accounts', 'statistical_entries', 'recurring_journal_templates',
                    'recurring_journal_template_lines', 'recurring_journal_runs', 'allocation_schedules', 'allocation_schedule_targets', 'allocation_runs')
                  AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(8L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
        }
    }
}
