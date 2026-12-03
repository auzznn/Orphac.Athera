using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.FixedAssets;
using Orphac.Athera.Modules.Documents;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S33FixedAssetsPostgresTests
{
    private static readonly DateOnly JanuaryEnd = new(2026, 1, 31);
    private static readonly DateOnly FebruaryEnd = new(2026, 2, 28);
    private static readonly DateOnly DisposalDate = new(2026, 3, 9);

    [Fact]
    public async Task S33_PG_01_CapitalizationDepreciationDisposalAndCorrectionsTieToTheLedger()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var world = await W.SeedWorldAsync(fixture);
        var accounts = await SeedAccountsAsync(fixture, world);
        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, world.ControllerEmail, W.Password);
        using var reviewer = await TestAuthFlow.SignInAsync(api, world.ApproverEmail, W.Password);
        using var otherReviewer = await TestAuthFlow.SignInAsync(api, world.ApproverEmail, W.Password);
        using var foreign = await TestAuthFlow.SignInAsync(api, world.ForeignEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(maker, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(otherReviewer, W.Password);
        await W.CreateYearAsync(maker, world, 2026);
        var finance = W.Finance(world);
        var path = $"{finance}/fixed-assets";

        var assetClass = await W.PostOkAsync<FixedAssetClass>(maker, $"{path}/classes", accounts);
        var acquisitionDate = new DateOnly(2026, 1, 12);
        var initialSource = await PostSourceAsync(fixture, world, maker, otherReviewer, finance, acquisitionDate, 12_000_000m);
        var smallSource = await PostSourceAsync(fixture, world, maker, otherReviewer, finance, acquisitionDate, 4_999_999m);
        var input = new PrepareFixedAssetInput(Guid.NewGuid(), initialSource.LineId, assetClass.ClassId, "S33-M01",
            "Packaging bench", acquisitionDate, acquisitionDate, null, null, "Approved supplier invoice acquisition evidence");
        var tooSmall = input with { RequestId = Guid.NewGuid(), SourceLineId = smallSource.LineId, Code = "S33-BELOW" };
        await AssertProblemAsync(maker.PostAsJsonAsync(path, tooSmall), HttpStatusCode.Conflict, "fixed_asset_below_policy");

        var sources = await maker.GetFromJsonAsync<FixedAssetSource[]>($"{path}/sources", TestAuthFlow.JsonOptions);
        Assert.Contains(sources!, x => x.LineId == initialSource.LineId && x.FunctionalAmount == 12_000_000m);
        await AssertProblemAsync(maker.PostAsJsonAsync($"{W.Finance(world, world.EntityA2Id)}/fixed-assets",
            input with { RequestId = Guid.NewGuid() }), HttpStatusCode.NotFound, "fixed_asset_class_not_found");
        Assert.True((await foreign.GetAsync(path)).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);

        var draft = await W.PostOkAsync<ReportsEndpoints.FixedAssetRegisterDto>(maker, path, input);
        Assert.Equal(draft.AssetId, (await W.PostOkAsync<ReportsEndpoints.FixedAssetRegisterDto>(maker, path, input)).AssetId);
        await AssertProblemAsync(maker.PostAsJsonAsync(path, input with { RequestId = Guid.NewGuid(), Code = "S33-DUP" }),
            HttpStatusCode.Conflict, "fixed_asset_source_or_code_used");
        var decideAsset = $"{path}/{draft.AssetId:D}/decision";
        var approval = new ReportsEndpoints.FixedAssetDecisionInput(true, null);
        await AssertProblemAsync(reviewer.PostAsJsonAsync(decideAsset, approval), HttpStatusCode.Forbidden, "step_up_required");
        await AssertProblemAsync(maker.PostAsJsonAsync(decideAsset, approval), HttpStatusCode.Forbidden, "four_eyes_violation");
        await TestAuthFlow.StepUpWithPasswordAsync(reviewer, W.Password);
        var postedAsset = await W.PostOkAsync<ReportsEndpoints.FixedAssetRegisterDto>(reviewer, decideAsset, approval);
        Assert.Equal(12_000_000m, postedAsset.CarryingAmount);
        Assert.Equal(12_000_000m, await W.NetDebitAsync(fixture, accounts.CostAccountId));

        await using (var db = fixture.CreateMigratorDbContext())
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var blocked = await GlPostingKernel.ReverseJournalAsync(db, new GlReverseJournalCommand(world.TenantAId,
                world.EntityA1Id, "IDR", initialSource.JournalId, acquisitionDate, "Attempt to reverse the claimed source",
                world.ControllerId, DateTimeOffset.UtcNow), CancellationToken.None);
            Assert.Equal("fixed_asset_source_reversal_blocked", blocked.ErrorCode);
        }

        var januaryPeriodId = (await W.PeriodIdsAsync(maker, world))["2026-01"];
        Assert.Contains("FIXED_ASSET_DEPRECIATION",
            await (await maker.GetAsync($"{W.Reports(world)}/periods/{januaryPeriodId:D}/checklist")).Content.ReadAsStringAsync());
        var februaryRequest = new PrepareFixedAssetPostingInput(Guid.NewGuid(), FixedAssetKinds.Depreciate, null, null, FebruaryEnd, 0m, "February run");
        await AssertProblemAsync(maker.PostAsJsonAsync($"{path}/postings", februaryRequest),
            HttpStatusCode.Conflict, "fixed_asset_depreciation_prior_month_missing");

        var januaryDraft = await W.PostOkAsync<ReportsEndpoints.FixedAssetPostingDto>(maker, $"{path}/postings",
            new PrepareFixedAssetPostingInput(Guid.NewGuid(), FixedAssetKinds.Depreciate, null, null, JanuaryEnd, 0m, "January run"));
        Assert.Equal(500_000m, januaryDraft.ImpactAmount);
        var januaryDecision = $"{path}/postings/{januaryDraft.PostingId:D}/decision";
        var race = await Task.WhenAll(
            W.PostOkAsync<ReportsEndpoints.FixedAssetPostingDto>(reviewer, januaryDecision, approval),
            W.PostOkAsync<ReportsEndpoints.FixedAssetPostingDto>(otherReviewer, januaryDecision, approval));
        Assert.Equal(race[0].JournalId, race[1].JournalId);
        Assert.NotNull(race[0].JournalId);
        Assert.Equal(-500_000m, await W.NetDebitAsync(fixture, accounts.AccumulatedDepreciationAccountId));
        Assert.DoesNotContain("FIXED_ASSET_DEPRECIATION",
            await (await maker.GetAsync($"{W.Reports(world)}/periods/{januaryPeriodId:D}/checklist")).Content.ReadAsStringAsync());

        var impairment = await PostOperationAsync(maker, reviewer, path, FixedAssetKinds.Impair, draft.AssetId, null,
            new DateOnly(2026, 2, 8), 2_300_000m);
        Assert.Equal(2_300_000m, impairment.ImpactAmount);
        var february = await PostOperationAsync(maker, reviewer, path, FixedAssetKinds.Depreciate, null, null, FebruaryEnd, 0m);
        Assert.Equal(400_000m, february.ImpactAmount);

        var fiscal = await W.PostOkAsync<ReportsEndpoints.FixedAssetFiscalDto>(maker, $"{path}/{draft.AssetId:D}/fiscal",
            new ReportsEndpoints.FixedAssetFiscalInput(2026, "SUPPLIED-GROUP", 8.125m, 975_000m, "Test source schedule for advisor review"));
        Assert.Equal("UNREVIEWED", fiscal.ReviewStatus);
        Assert.Equal(-900_000m, await W.NetDebitAsync(fixture, accounts.AccumulatedDepreciationAccountId));

        var disposal = await PostOperationAsync(maker, reviewer, path, FixedAssetKinds.Dispose, draft.AssetId, null, DisposalDate, 8_000_000m);
        Assert.Equal(-800_000m, disposal.ImpactAmount);
        Assert.Equal(0m, await W.NetDebitAsync(fixture, accounts.CostAccountId));
        Assert.Equal(0m, await W.NetDebitAsync(fixture, accounts.AccumulatedDepreciationAccountId));
        Assert.Equal(0m, await W.NetDebitAsync(fixture, accounts.AccumulatedImpairmentAccountId));
        Assert.Equal(800_000m, await W.NetDebitAsync(fixture, accounts.DisposalLossAccountId));
        Assert.Equal(8_000_000m, await W.NetDebitAsync(fixture, accounts.DisposalClearingAccountId));
        var disposed = (await maker.GetFromJsonAsync<ReportsEndpoints.FixedAssetRegisterDto[]>(path, TestAuthFlow.JsonOptions))!.Single();
        Assert.True(disposed.Disposed);
        Assert.Equal(0m, disposed.CarryingAmount);

        var correction = await PostOperationAsync(maker, reviewer, path, FixedAssetKinds.Reverse, null, disposal.PostingId, DisposalDate, 0m);
        Assert.Equal(disposal.PostingId, correction.ReversesPostingId);
        var restored = (await maker.GetFromJsonAsync<ReportsEndpoints.FixedAssetRegisterDto[]>(path, TestAuthFlow.JsonOptions))!.Single();
        Assert.False(restored.Disposed);
        Assert.Equal(8_800_000m, restored.CarryingAmount);
        Assert.Equal(0, await W.ProjectionMismatchCountAsync(fixture));

        await using var runtime = new NpgsqlConnection(fixture.RuntimeConnectionString);
        await runtime.OpenAsync();
        await using (var command = new NpgsqlCommand("SELECT count(*) FROM fixed_assets.assets", runtime))
            Assert.Equal(0L, await command.ExecuteScalarAsync());
        await using var transaction = await runtime.BeginTransactionAsync();
        await using (var scope = new NpgsqlCommand("SELECT set_config('app.tenant_id', $1, true)", runtime, transaction))
        {
            scope.Parameters.AddWithValue(world.TenantBId.ToString("D"));
            await scope.ExecuteNonQueryAsync();
        }
        await using (var command = new NpgsqlCommand("SELECT count(*) FROM fixed_assets.movements", runtime, transaction))
            Assert.Equal(0L, await command.ExecuteScalarAsync());
        await using (var command = new NpgsqlCommand("DELETE FROM fixed_assets.movements", runtime, transaction))
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege,
                (await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync())).SqlState);
    }

    [Fact]
    public async Task S33_PG_02_EmptyFixedAssetMigrationRoundTripsWithForcedTenantPolicies()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        await using var db = fixture.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261202025622_M37_StandardAndLandedCosts");
        await using var connection = new NpgsqlConnection(fixture.MigratorConnectionString);
        await connection.OpenAsync();
        await using var absent = new NpgsqlCommand("SELECT to_regnamespace('fixed_assets') IS NULL", connection);
        Assert.Equal(true, await absent.ExecuteScalarAsync());

        await db.Database.MigrateAsync();
        await using var check = new NpgsqlCommand("""
            SELECT count(*)::int
            FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'fixed_assets' AND c.relkind = 'r' AND c.relrowsecurity AND c.relforcerowsecurity
            """, connection);
        Assert.Equal(6, await check.ExecuteScalarAsync());
    }

    [Fact]
    public async Task S33_PG_03_BillCaptureBlocksDuplicateAllocationAndCanBeCompensated()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var world = await W.SeedWorldAsync(fixture);
        var accounts = await SeedAccountsAsync(fixture, world);
        var supplier = Guid.NewGuid();
        var department = Guid.NewGuid();
        var evidence = Guid.NewGuid();
        await using (var db = fixture.CreateMigratorDbContext())
        {
            var now = DateTimeOffset.UtcNow;
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT set_config('app.tenant_id', {world.TenantAId.ToString("D")}, true)");
            db.Partners.Add(Partner.Create(supplier, world.TenantAId, "FA-VENDOR", "Equipment vendor", "Equipment vendor",
                true, false, null, "UNKNOWN", "ALL_ENTITIES", now));
            db.DimensionValues.Add(DimensionValue.Create(department, world.TenantAId, DimensionTypes.Department,
                "EQUIP", "Equipment operations", DimensionEntityScopes.AllEntities, now));
            db.BusinessDocuments.Add(BusinessDocument.Create(evidence, world.TenantAId, world.EntityA1Id,
                "DOC-2026-00001", "acquisition.pdf", "application/pdf", DocumentCategories.General,
                Encoding.UTF8.GetBytes("%PDF-1.4\nEquipment invoice"), "Acquisition evidence", world.ControllerId, now));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, world.ControllerEmail, W.Password);
        using var reviewer = await TestAuthFlow.SignInAsync(api, world.ApproverEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(reviewer, W.Password);
        await W.CreateYearAsync(maker, world, 2026);
        var scope = $"/api/workspaces/{world.TenantAId:D}/entities/{world.EntityA1Id:D}";
        var path = $"{scope}/finance/fixed-assets";
        var day = new DateOnly(2026, 5, 10);
        var assetClass = await W.PostOkAsync<FixedAssetClass>(maker, $"{path}/classes", accounts);
        using var submitted = await maker.PostAsJsonAsync($"{scope}/payables/expense-bills", new ReportsEndpoints.CreateNonPoExpenseBillRequest(
            supplier, "FA-BILL-01", day, day.AddDays(30), world.ExpenseId, department, null, null, evidence, 6_000_000m, 0m, null));
        Assert.Equal(HttpStatusCode.Created, submitted.StatusCode);
        var billId = (await submitted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("bill").GetProperty("supplierBillId").GetGuid();
        await W.PostOkAsync<JsonElement>(reviewer, $"{scope}/payables/expense-bills/{billId:D}/approve-post",
            new ReportsEndpoints.ApproveNonPoExpenseBillRequest(day));

        var source = (await maker.GetFromJsonAsync<FixedAssetSource[]>($"{path}/sources?search=FA-BILL-01", TestAuthFlow.JsonOptions))!.Single();
        Assert.Equal(billId, source.SupplierBillId);
        var registration = await W.PostOkAsync<ReportsEndpoints.FixedAssetRegisterDto>(maker, path, new PrepareFixedAssetInput(
            Guid.NewGuid(), source.LineId, assetClass.ClassId, "FA-BILL", "Bench from invoice", day, day, null, null, "Vendor invoice and in-service evidence"));
        await W.PostOkAsync<ReportsEndpoints.FixedAssetRegisterDto>(reviewer, $"{path}/{registration.AssetId:D}/decision",
            new ReportsEndpoints.FixedAssetDecisionInput(true, null));
        await AssertProblemAsync(maker.PostAsJsonAsync($"{scope}/inventory/landed-costs", new ReportsEndpoints.PrepareLandedCostRequest(
            billId, day, "QUANTITY", "Check source reservation", [new LandedCostReceiptInput(Guid.NewGuid(), null)])),
            HttpStatusCode.Conflict, "landed_cost_source_capitalized");

        var reversal = await PostOperationAsync(maker, reviewer, path, FixedAssetKinds.Reverse, registration.AssetId, null, day, 0m);
        var corrected = (await maker.GetFromJsonAsync<ReportsEndpoints.FixedAssetRegisterDto[]>(path, TestAuthFlow.JsonOptions))!.Single();
        Assert.Equal(FixedAssetStatuses.Reversed, corrected.Status);
        Assert.Equal(reversal.JournalId, corrected.ReversalJournalId);
        Assert.Equal(0m, await W.NetDebitAsync(fixture, accounts.CostAccountId));
        var availableAgain = await maker.GetFromJsonAsync<FixedAssetSource[]>($"{path}/sources?search=FA-BILL-01", TestAuthFlow.JsonOptions);
        Assert.Contains(availableAgain!, result => result.LineId == source.LineId);
        await using var verify = fixture.CreateMigratorDbContext();
        Assert.Equal(6_000_000m, await verify.PayableItems.Where(x => x.SupplierBillId == billId)
            .Select(x => x.NetPayableAmount).SingleAsync());
    }

    private static async Task<FixedAssetClassInput> SeedAccountsAsync(PostgresTestDatabaseFixture fixture, W.World world)
    {
        await using var db = fixture.CreateMigratorDbContext();
        var now = DateTimeOffset.UtcNow.AddMinutes(-2);
        Guid Add(string code, string name, string type, string category)
        {
            var account = GlAccount.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, code, name, type, category, null, true, false, now);
            db.GlAccounts.Add(account);
            return account.AccountId;
        }

        db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id,
            world.ControllerId, PermissionCodes.FinanceJournalApprove, now, null, now));
        var input = new FixedAssetClassInput("EQUIP", "Equipment", 24,
            Add("1500", "Equipment cost", GlAccountTypes.Asset, GlAccountCategories.FixedAssetControl),
            Add("1590", "Accumulated depreciation", GlAccountTypes.Asset, GlAccountCategories.FixedAssetContra),
            Add("5400", "Depreciation expense", GlAccountTypes.Expense, GlAccountCategories.OperatingExpense),
            Add("1591", "Accumulated impairment", GlAccountTypes.Asset, GlAccountCategories.FixedAssetContra),
            Add("5410", "Impairment expense", GlAccountTypes.Expense, GlAccountCategories.OperatingExpense),
            Add("1350", "Disposal clearing", GlAccountTypes.Asset, GlAccountCategories.General),
            Add("4200", "Disposal gain", GlAccountTypes.Revenue, GlAccountCategories.General),
            Add("5420", "Disposal loss", GlAccountTypes.Expense, GlAccountCategories.OperatingExpense));
        await db.SaveChangesAsync();
        return input;
    }

    private static async Task<(Guid JournalId, Guid LineId)> PostSourceAsync(PostgresTestDatabaseFixture fixture, W.World world, HttpClient maker,
        HttpClient reviewer, string finance, DateOnly postingDate, decimal cost)
    {
        await using var db = fixture.CreateMigratorDbContext();
        var reference = $"S33-{Guid.NewGuid():N}";
        using var request = await maker.PostAsJsonAsync($"{finance}/journal-requests", new SubmitJournalRequestRequest(
            reference, postingDate, "IDR", "Fixed asset purchase",
            [new(world.ExpenseId, "Equipment acquisition", cost, 0m, null, null, null), new(world.CashId, "Cash paid", 0m, cost, null, null, null)], null));
        Assert.True(request.IsSuccessStatusCode, await request.Content.ReadAsStringAsync());
        var prepared = (await request.Content.ReadFromJsonAsync<JournalRequestDetailDto>(TestAuthFlow.JsonOptions))!;
        var approved = await W.PostOkAsync<JournalRequestDetailDto>(reviewer, $"{finance}/journal-requests/{prepared.JournalRequestId:D}/decision",
            new DecideJournalRequestRequest("APPROVED", null));
        Assert.NotNull(approved.PostedJournalId);
        var journalId = approved.PostedJournalId.Value;
        var lineId = await db.JournalLines.AsNoTracking().Where(x => x.JournalId == journalId && x.DebitAmount == cost)
            .Select(x => x.LineId).SingleAsync();
        return (journalId, lineId);
    }

    private static async Task<ReportsEndpoints.FixedAssetPostingDto> PostOperationAsync(HttpClient maker, HttpClient reviewer,
        string path, string kind, Guid? assetId, Guid? targetId, DateOnly date, decimal amount)
    {
        var draft = await W.PostOkAsync<ReportsEndpoints.FixedAssetPostingDto>(maker, $"{path}/postings",
            new PrepareFixedAssetPostingInput(Guid.NewGuid(), kind, assetId, targetId, date, amount, "Supporting document reference"));
        return await W.PostOkAsync<ReportsEndpoints.FixedAssetPostingDto>(reviewer, $"{path}/postings/{draft.PostingId:D}/decision",
            new ReportsEndpoints.FixedAssetDecisionInput(true, null));
    }

    private static async Task AssertProblemAsync(Task<HttpResponseMessage> request, HttpStatusCode status, string problem)
    {
        using var response = await request;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == status, $"{response.StatusCode}: {body}");
        Assert.Contains(problem, body);
    }
}
