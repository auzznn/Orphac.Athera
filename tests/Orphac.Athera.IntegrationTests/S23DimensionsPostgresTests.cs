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

public sealed class S23DimensionsPostgresTests
{
    [Fact]
    public async Task S23_API_01_DimensionsCrudMandatoryDepartmentValidationReversalAndReportBreakdown()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);

        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, W.Password);
        await W.CreateYearAsync(controller, w, 2026);

        var dimsUrl = W.Finance(w) + "/dimensions";

        async Task<Guid> CreateDimAsync(string type, string code, string name, string scope = "ALL_ENTITIES", bool? eligible = null)
        {
            var resp = await controller.PostAsJsonAsync(dimsUrl, new
            {
                dimensionType = type,
                code,
                name,
                entityScope = scope,
                isEligibleForCurrentEntity = eligible
            });
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            return (await resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("dimensionValueId").GetGuid();
        }

        var deptSales = await CreateDimAsync(DimensionTypes.Department, "SALES", "Sales & Marketing");
        var deptOps = await CreateDimAsync(DimensionTypes.Department, "OPS", "Operations");
        var branchJkt = await CreateDimAsync(DimensionTypes.Branch, "JKT", "Jakarta HQ");
        var projIneligible = await CreateDimAsync(DimensionTypes.Project, "P-SBY", "Surabaya Expansion", DimensionEntityScopes.SelectedEntities, false);
        var deptInactive = await CreateDimAsync(DimensionTypes.Department, "OLD", "Retired Dept");

        // Deactivate OLD department.
        var deactivate = await controller.PutAsJsonAsync($"{dimsUrl}/{deptInactive}", new
        {
            name = "Retired Dept",
            entityScope = "ALL_ENTITIES",
            status = "INACTIVE"
        });
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        // Enable mandatory department on P&L for Entity A1.
        var policy = await controller.PutAsJsonAsync($"{dimsUrl}/policy", new { requireDepartmentOnPnl = true });
        Assert.Equal(HttpStatusCode.NoContent, policy.StatusCode);

        var date = new DateOnly(2026, 4, 10);

        // 1. Missing department on Revenue/Expense blocked with 400 department_required_on_pnl.
        var missingDept = await controller.PostAsJsonAsync($"{W.Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S23-NO-DEPT", date, "IDR", "Missing dept",
            [
                new(w.CashId, null, 100_000m, 0m, null, null, null),
                new(w.RevenueId, null, 0m, 100_000m, null, null, null)
            ], null));
        Assert.Equal(HttpStatusCode.BadRequest, missingDept.StatusCode);
        Assert.Contains("department_required_on_pnl", await missingDept.Content.ReadAsStringAsync());

        // 2. Wrong dimension type in department slot blocked with 400 dimension_type_mismatch.
        var wrongType = await controller.PostAsJsonAsync($"{W.Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S23-WRONG-TYPE", date, "IDR", "Wrong dim type",
            [
                new(w.CashId, null, 100_000m, 0m, null, null, null),
                new(w.RevenueId, null, 0m, 100_000m, null, null, null, DepartmentId: branchJkt)
            ], null));
        Assert.Equal(HttpStatusCode.BadRequest, wrongType.StatusCode);
        Assert.Contains("dimension_type_mismatch", await wrongType.Content.ReadAsStringAsync());

        // 3. Entity-ineligible project blocked with 403 dimension_entity_ineligible.
        var ineligible = await controller.PostAsJsonAsync($"{W.Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S23-INELIG", date, "IDR", "Ineligible project",
            [
                new(w.CashId, null, 100_000m, 0m, null, null, null),
                new(w.RevenueId, null, 0m, 100_000m, null, null, null, DepartmentId: deptSales, ProjectId: projIneligible)
            ], null));
        Assert.Equal(HttpStatusCode.Forbidden, ineligible.StatusCode);
        Assert.Contains("dimension_entity_ineligible", await ineligible.Content.ReadAsStringAsync());

        // 4. Inactive department blocked with 400 dimension_inactive.
        var inactive = await controller.PostAsJsonAsync($"{W.Finance(w)}/journal-requests",
            new SubmitJournalRequestRequest("S23-INACTIVE", date, "IDR", "Inactive dept",
            [
                new(w.CashId, null, 100_000m, 0m, null, null, null),
                new(w.RevenueId, null, 0m, 100_000m, null, null, null, DepartmentId: deptInactive)
            ], null));
        Assert.Equal(HttpStatusCode.BadRequest, inactive.StatusCode);
        Assert.Contains("dimension_inactive", await inactive.Content.ReadAsStringAsync());

        // 5. Valid dimensional journals post through four-eyes and carry dimensions into detail & reversals.
        var reqSalesRev = await ManualJournalTestFlow.SubmitAsync(controller, W.Finance(w),
            new SubmitJournalRequestRequest("S23-SALES-REV", date, "IDR", "Sales rev",
            [
                new(w.CashId, null, 1_000_000m, 0m, null, null, null, DepartmentId: deptSales, BranchId: branchJkt),
                new(w.RevenueId, null, 0m, 1_000_000m, null, null, null, DepartmentId: deptSales, BranchId: branchJkt)
            ], null));
        var postedSalesRev = await ManualJournalTestFlow.ApproveAsync(approver, W.Finance(w), reqSalesRev.JournalRequestId);
        Assert.All(postedSalesRev.Lines, l =>
        {
            Assert.Equal(deptSales, l.DepartmentId);
            Assert.Equal(branchJkt, l.BranchId);
        });

        var reqSalesExp = await ManualJournalTestFlow.SubmitAsync(controller, W.Finance(w),
            new SubmitJournalRequestRequest("S23-SALES-EXP", date, "IDR", "Sales exp",
            [
                new(w.ExpenseId, null, 300_000m, 0m, null, null, null, DepartmentId: deptSales),
                new(w.CashId, null, 0m, 300_000m, null, null, null, DepartmentId: deptSales)
            ], null));
        await ManualJournalTestFlow.ApproveAsync(approver, W.Finance(w), reqSalesExp.JournalRequestId);

        var reqOpsExp = await ManualJournalTestFlow.SubmitAsync(controller, W.Finance(w),
            new SubmitJournalRequestRequest("S23-OPS-EXP", date, "IDR", "Ops exp",
            [
                new(w.ExpenseId, null, 200_000m, 0m, null, null, null, DepartmentId: deptOps, BranchId: branchJkt),
                new(w.CashId, null, 0m, 200_000m, null, null, null, DepartmentId: deptOps, BranchId: branchJkt)
            ], null));
        await ManualJournalTestFlow.ApproveAsync(approver, W.Finance(w), reqOpsExp.JournalRequestId);

        // Post and reverse one extra journal to prove reversal copies dimensions and nets to zero.
        var reqExtra = await ManualJournalTestFlow.SubmitAsync(controller, W.Finance(w),
            new SubmitJournalRequestRequest("S23-EXTRA", date, "IDR", "Extra exp to reverse",
            [
                new(w.ExpenseId, null, 50_000m, 0m, null, null, null, DepartmentId: deptOps),
                new(w.CashId, null, 0m, 50_000m, null, null, null, DepartmentId: deptOps)
            ], null));
        var postedExtra = await ManualJournalTestFlow.ApproveAsync(approver, W.Finance(w), reqExtra.JournalRequestId);
        var revReq = await ManualJournalTestFlow.SubmitReversalAsync(controller, W.Finance(w), postedExtra.JournalId, date, "Duplicate");
        var postedRev = await ManualJournalTestFlow.ApproveAsync(approver, W.Finance(w), revReq.JournalRequestId);
        Assert.All(postedRev.Lines, l => Assert.Equal(deptOps, l.DepartmentId));

        // 6. Reports filtered by SALES and grouped by DEPARTMENT.
        var periods = await W.PeriodIdsAsync(controller, w);
        var apr = periods["2026-04"];

        var filtered = await controller.GetFromJsonAsync<AccountingReportsOverviewResponse>(
            $"{W.Reports(w)}/overview?fromPeriodId={apr:D}&toPeriodId={apr:D}&departmentId={deptSales:D}",
            TestAuthFlow.JsonOptions);
        Assert.NotNull(filtered);
        Assert.Equal(1_000_000m, filtered.ProfitAndLoss.TotalRevenue);
        Assert.Equal(300_000m, filtered.ProfitAndLoss.TotalExpense);
        Assert.Equal(700_000m, filtered.ProfitAndLoss.NetIncome);
        Assert.True(filtered.TrialBalance.IsBalanced);

        var grouped = await controller.GetFromJsonAsync<AccountingReportsOverviewResponse>(
            $"{W.Reports(w)}/overview?fromPeriodId={apr:D}&toPeriodId={apr:D}&groupByDimension=DEPARTMENT",
            TestAuthFlow.JsonOptions);
        Assert.NotNull(grouped);
        Assert.Equal(DimensionTypes.Department, grouped.GroupByDimension);
        Assert.NotNull(grouped.DimensionBreakdown);
        Assert.Equal(2, grouped.DimensionBreakdown.Count);
        var salesRow = Assert.Single(grouped.DimensionBreakdown, r => r.Code == "SALES");
        var opsRow = Assert.Single(grouped.DimensionBreakdown, r => r.Code == "OPS");
        Assert.Equal(700_000m, salesRow.NetIncome);
        Assert.Equal(-200_000m, opsRow.NetIncome);
        Assert.Equal(grouped.ProfitAndLoss.NetIncome, salesRow.NetIncome + opsRow.NetIncome);

        // 7. RLS negative test on gl.dimension_values and gl.dimension_entity_eligibilities without tenant context.
        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        foreach (var table in new[] { "gl.dimension_values", "gl.dimension_entity_eligibilities" })
        {
            await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table}", conn);
            Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }
    }

    [Fact]
    public async Task S23_PG_02_M28DownAndUpRoundTripPreservesRls()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using var db = fx.CreateMigratorDbContext();

        await db.Database.MigrateAsync("20261201105451_M27_OpeningSubledgers");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand(
                "SELECT to_regclass('gl.dimension_values') IS NULL AND to_regclass('gl.dimension_entity_eligibilities') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);
        }

        await db.Database.MigrateAsync();
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = 'gl'
                  AND c.relname IN ('dimension_values', 'dimension_entity_eligibilities')
                  AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(2L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
        }
    }
}
