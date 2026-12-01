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

public sealed class S27BudgetsPostgresTests
{
    [Fact]
    public async Task S27_API_01_BudgetVersionsNeverPostToGlCompareActualsByDimensionRlsAndM32RoundTrip()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);

        var deptSales = Guid.NewGuid();
        var deptOps = Guid.NewGuid();
        await using (var db = fx.CreateMigratorDbContext())
        {
            var now = DateTimeOffset.UtcNow;
            db.DimensionValues.AddRange(
                DimensionValue.Create(deptSales, w.TenantAId, DimensionTypes.Department, "SALES", "Sales", DimensionEntityScopes.AllEntities, now),
                DimensionValue.Create(deptOps, w.TenantAId, DimensionTypes.Department, "OPS", "Operations", DimensionEntityScopes.AllEntities, now));
            await db.SaveChangesAsync();
        }

        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await W.CreateYearAsync(preparer, w, 2026);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, W.Password);

        var fin = W.Finance(w);
        var rep = W.Reports(w);

        // 1. Create FY2026 budget version, load period 9 lines by department, lock version.
        var verResp = await preparer.PostAsJsonAsync($"{fin}/budgets", new { fiscalYear = 2026, code = "FY26-V1", name = "FY26 Operating Budget", category = BudgetCategories.Original });
        Assert.Equal(HttpStatusCode.Created, verResp.StatusCode);
        var verId = (await verResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("budgetVersionId").GetGuid();

        var linesResp = await preparer.PutAsJsonAsync($"{fin}/budgets/{verId}/lines", new object[]
        {
            new { accountId = w.RevenueId, periodNumber = 9, amount = 2_000_000m, departmentId = deptSales },
            new { accountId = w.ExpenseId, periodNumber = 9, amount = 600_000m, departmentId = deptSales },
            new { accountId = w.ExpenseId, periodNumber = 9, amount = 400_000m, departmentId = deptOps }
        });
        Assert.Equal(HttpStatusCode.NoContent, linesResp.StatusCode);

        // Lock version -> further edits blocked with 409 budget_version_locked.
        Assert.Equal(HttpStatusCode.OK, (await preparer.PostAsync($"{fin}/budgets/{verId}/lock", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await preparer.PutAsJsonAsync($"{fin}/budgets/{verId}/lines", Array.Empty<object>())).StatusCode);

        // Invariant: budgets NEVER post to GL!
        await using (var db = fx.CreateMigratorDbContext())
            Assert.Equal(0, await db.JournalEntries.CountAsync(j => j.TenantId == w.TenantAId && j.LegalEntityId == w.EntityA1Id));

        // 2. Post actuals in September 2026 (Sales Rev 2,300,000, Sales Exp 500,000, Ops Exp 450,000).
        var sepDate = new DateOnly(2026, 9, 15);
        var req = await ManualJournalTestFlow.SubmitAsync(preparer, fin, new SubmitJournalRequestRequest("S27-SEP", sepDate, "IDR", "Sep actuals",
        [
            new(w.CashId, null, 2_300_000m, 0m, null, null, null),
            new(w.RevenueId, null, 0m, 2_300_000m, null, null, null, DepartmentId: deptSales),
            new(w.ExpenseId, null, 500_000m, 0m, null, null, null, DepartmentId: deptSales),
            new(w.ExpenseId, null, 450_000m, 0m, null, null, null, DepartmentId: deptOps),
            new(w.CashId, null, 0m, 950_000m, null, null, null)
        ], null));
        await ManualJournalTestFlow.ApproveAsync(approver, fin, req.JournalRequestId);

        // 3. Budget-vs-Actual unfiltered (Sep): Budget Rev 2M vs Actual 2.3M (+300k); Budget Exp 1M vs Actual 950k (+50k); Net Variance +350k.
        var bvaAll = await preparer.GetFromJsonAsync<JsonElement>($"{rep}/budget-vs-actual?budgetVersionId={verId:D}&fromPeriodNumber=9&toPeriodNumber=9");
        Assert.Equal(2_000_000m, bvaAll.GetProperty("totalBudgetRevenue").GetDecimal());
        Assert.Equal(2_300_000m, bvaAll.GetProperty("totalActualRevenue").GetDecimal());
        Assert.Equal(1_000_000m, bvaAll.GetProperty("totalBudgetExpense").GetDecimal());
        Assert.Equal(950_000m, bvaAll.GetProperty("totalActualExpense").GetDecimal());
        Assert.Equal(350_000m, bvaAll.GetProperty("netIncomeVariance").GetDecimal());

        // 4. Budget-vs-Actual filtered by OPS: Budget Exp 400k vs Actual 450k (-50k unfavorable).
        var bvaOps = await preparer.GetFromJsonAsync<JsonElement>($"{rep}/budget-vs-actual?budgetVersionId={verId:D}&fromPeriodNumber=9&toPeriodNumber=9&departmentId={deptOps:D}");
        Assert.Equal(400_000m, bvaOps.GetProperty("totalBudgetExpense").GetDecimal());
        Assert.Equal(450_000m, bvaOps.GetProperty("totalActualExpense").GetDecimal());
        Assert.Equal(-50_000m, bvaOps.GetProperty("netIncomeVariance").GetDecimal());

        // 5. RLS negative on gl.budget_versions and gl.budget_lines under athera_app.
        await using (var conn = new NpgsqlConnection(fx.RuntimeConnectionString))
        {
            await conn.OpenAsync();
            foreach (var table in new[] { "gl.budget_versions", "gl.budget_lines" })
            {
                await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table}", conn);
                Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
            }
        }

        // 6. M32 down/up round-trip.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.MigrateAsync("20261201133351_M31_RecurringAllocationsStatistical");
            await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand("SELECT to_regclass('gl.budget_versions') IS NULL AND to_regclass('gl.budget_lines') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);

            await db.Database.MigrateAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = 'gl' AND c.relname IN ('budget_versions', 'budget_lines') AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(2L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
        }
    }
}
