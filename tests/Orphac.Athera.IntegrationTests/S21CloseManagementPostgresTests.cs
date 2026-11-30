using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S21CloseManagementPostgresTests
{
    private static string Periods(W.World w) => $"{W.Finance(w)}/periods";

    [Fact]
    public async Task S21_API_01_OneCloseGateOrderedCloseAndNoVarianceBypass()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        await W.CreateYearAsync(controller, w, 2026);
        var p = await W.PeriodIdsAsync(controller, w);

        foreach (var url in new[] { $"{Periods(w)}/{p["2026-02"]:D}/close", $"{W.Reports(w)}/periods/{p["2026-02"]:D}/close" })
        {
            var outOfOrder = await controller.PostAsJsonAsync(url, new { note = "Feb", hardLock = false });
            Assert.Equal(HttpStatusCode.Conflict, outOfOrder.StatusCode);
            Assert.Contains("prior_period_not_closed", await outOfOrder.Content.ReadAsStringAsync());
        }

        var lockOpen = await controller.PostAsJsonAsync($"{Periods(w)}/{p["2026-01"]:D}/close", new CloseFinancialPeriodRequest("Jan", HardLock: true));
        Assert.Equal(HttpStatusCode.Conflict, lockOpen.StatusCode);
        Assert.Contains("period_must_be_closed_before_lock", await lockOpen.Content.ReadAsStringAsync());

        var janClose = await controller.PostAsJsonAsync($"{Periods(w)}/{p["2026-01"]:D}/close", new CloseFinancialPeriodRequest("Jan", HardLock: false));
        Assert.True(janClose.StatusCode == HttpStatusCode.OK, await janClose.Content.ReadAsStringAsync());

        Guid arControl;
        await using (var db = fx.CreateMigratorDbContext())
        {
            arControl = await db.AccountMappings.Where(m => m.LegalEntityId == w.EntityA1Id && m.PurposeCode == GlMappingPurposes.ArTradeControl).Select(m => m.AccountId).SingleAsync();
        }

        // A GL entry on the AR control account with no receivable behind it is a control variance.
        var stray = await W.PostAsync(fx, w, new DateOnly(2026, 2, 10), (arControl, 50_000m, 0m), (w.RevenueId, 0m, 50_000m));
        var bypass = await controller.PostAsJsonAsync($"{W.Reports(w)}/periods/{p["2026-02"]:D}/close", new { note = "Feb", blockOnVariance = false });
        Assert.Equal(HttpStatusCode.Conflict, bypass.StatusCode);
        Assert.Contains("period_close_control_variance", await bypass.Content.ReadAsStringAsync());
        var viaFinance = await controller.PostAsJsonAsync($"{Periods(w)}/{p["2026-02"]:D}/close", new CloseFinancialPeriodRequest("Feb", false));
        Assert.Contains("period_close_control_variance", await viaFinance.Content.ReadAsStringAsync());

        await using (var db = fx.CreateMigratorDbContext())
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var rev = await GlPostingKernel.ReverseJournalAsync(db, new GlReverseJournalCommand(
                w.TenantAId, w.EntityA1Id, "IDR", stray.JournalId, new DateOnly(2026, 2, 11), "Stray AR entry", w.ControllerId, DateTimeOffset.UtcNow), CancellationToken.None);
            Assert.True(rev.Succeeded, rev.ErrorDetail);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        var febClose = await controller.PostAsJsonAsync($"{W.Reports(w)}/periods/{p["2026-02"]:D}/close", new ClosePeriodRequest("Feb"));
        Assert.True(febClose.StatusCode == HttpStatusCode.OK, await febClose.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task S21_API_02_AuditNumbersAreGaplessPerFiscalYearAndInsertOnly()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var approver = await PeriodTestFlow.SignInPeriodApproverAsync(fx, factory, w.TenantAId, w.EntityA1Id, "period.approver.s21a@test.local");
        await W.CreateYearAsync(controller, w, 2026);
        await W.CreateYearAsync(controller, w, 2027);
        var p = await W.PeriodIdsAsync(controller, w);

        var jan1 = await W.PostAsync(fx, w, new DateOnly(2026, 1, 5), (w.CashId, 100m, 0m), (w.CapitalId, 0m, 100m));
        var jan2 = await W.PostAsync(fx, w, new DateOnly(2026, 1, 20), (w.CashId, 200m, 0m), (w.CapitalId, 0m, 200m));
        var feb1 = await W.PostAsync(fx, w, new DateOnly(2026, 2, 2), (w.CashId, 300m, 0m), (w.CapitalId, 0m, 300m));
        await CloseAsync(controller, w, p["2026-01"]);
        await CloseAsync(controller, w, p["2026-02"]);
        Assert.Equal(new[] { 1, 2, 3 }, await AuditNumbersAsync(fx, jan1.JournalId, jan2.JournalId, feb1.JournalId));

        var detail = (await controller.GetFromJsonAsync<JournalDetailDto>($"{W.Finance(w)}/journals/{feb1.JournalId:D}", TestAuthFlow.JsonOptions))!;
        Assert.Equal(3, detail.AuditNumber);

        await PeriodTestFlow.RequestAndApproveReopenAsync(controller, approver, W.Reports(w), p["2026-02"], "Late February accrual");
        var feb2 = await W.PostAsync(fx, w, new DateOnly(2026, 2, 27), (w.CashId, 400m, 0m), (w.CapitalId, 0m, 400m));
        await CloseAsync(controller, w, p["2026-02"]);
        Assert.Equal(new[] { 4 }, await AuditNumbersAsync(fx, feb2.JournalId));

        await W.SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number >= 3", "CLOSED");
        var jan27 = await W.PostAsync(fx, w, new DateOnly(2027, 1, 3), (w.CashId, 500m, 0m), (w.CapitalId, 0m, 500m));
        await CloseAsync(controller, w, p["2027-01"]);
        Assert.Equal(new[] { 1 }, await AuditNumbersAsync(fx, jan27.JournalId));

        await using var app = new NpgsqlConnection(fx.RuntimeConnectionString);
        await app.OpenAsync();
        foreach (var sql in new[]
        {
            "UPDATE gl.journal_audit_numbers SET audit_number = audit_number + 100",
            "DELETE FROM gl.journal_audit_numbers",
            "UPDATE gl.period_close_tasks SET note = 'x'",
            "DELETE FROM gl.period_close_tasks"
        })
        {
            await using var cmd = new NpgsqlCommand(sql, app);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState);
        }
    }

    [Fact]
    public async Task S21_API_03_ReopenNeedsIndependentApprovalAndCascades()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var journalApprover = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        using var approver = await PeriodTestFlow.SignInPeriodApproverAsync(fx, factory, w.TenantAId, w.EntityA1Id, "period.approver.s21b@test.local");
        await W.CreateYearAsync(controller, w, 2026);
        var p = await W.PeriodIdsAsync(controller, w);
        foreach (var code in new[] { "2026-01", "2026-02", "2026-03" }) await CloseAsync(controller, w, p[code]);

        var noReason = await controller.PostAsJsonAsync($"{W.Reports(w)}/periods/{p["2026-01"]:D}/reopen", new ReopenPeriodRequest(" "));
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        var notAllowed = await journalApprover.PostAsJsonAsync($"{W.Reports(w)}/periods/{p["2026-01"]:D}/reopen", new ReopenPeriodRequest("x"));
        Assert.Equal(HttpStatusCode.Forbidden, notAllowed.StatusCode);
        var openTarget = await controller.PostAsJsonAsync($"{W.Reports(w)}/periods/{p["2026-05"]:D}/reopen", new ReopenPeriodRequest("x"));
        Assert.Contains("period_not_closed", await openTarget.Content.ReadAsStringAsync());

        // Reject keeps the period closed.
        var rejected = await SubmitAsync(controller, w, p["2026-02"], "Wrong period");
        Assert.Equal(["2026-02", "2026-03"], rejected.AffectedPeriodCodes);
        using var noStepUp = await TestAuthFlow.SignInAsync(factory, "period.approver.s21b@test.local", PeriodTestFlow.ApproverPassword);
        var stepUpNeeded = await noStepUp.PostAsJsonAsync($"{W.Reports(w)}/reopen-requests/{rejected.RequestId:D}/decision", new DecideReopenRequestRequest("REJECTED", "no"));
        Assert.Equal(HttpStatusCode.Forbidden, stepUpNeeded.StatusCode);
        Assert.Contains("step_up_required", await stepUpNeeded.Content.ReadAsStringAsync());
        var rejectNoReason = await approver.PostAsJsonAsync($"{W.Reports(w)}/reopen-requests/{rejected.RequestId:D}/decision", new DecideReopenRequestRequest("REJECTED", " "));
        Assert.Equal(HttpStatusCode.BadRequest, rejectNoReason.StatusCode);
        var rejectedDto = await W.PostOkAsync<ReopenRequestDto>(approver, $"{W.Reports(w)}/reopen-requests/{rejected.RequestId:D}/decision", new DecideReopenRequestRequest("REJECTED", "Use the open period"));
        Assert.Equal("REJECTED", rejectedDto.Status);
        Assert.Equal("Period Approver", rejectedDto.DecidedByDisplayName);
        Assert.Equal(FinancialPeriodStatuses.Closed, await StatusAsync(fx, p["2026-02"]));

        // Only the requester cancels.
        var toCancel = await SubmitAsync(controller, w, p["2026-03"], "Mistake");
        var otherCancel = await approver.PostAsync($"{W.Reports(w)}/reopen-requests/{toCancel.RequestId:D}/cancel", null);
        Assert.Equal(HttpStatusCode.Forbidden, otherCancel.StatusCode);
        Assert.Equal("CANCELLED", (await W.PostOkAsync<ReopenRequestDto>(controller, $"{W.Reports(w)}/reopen-requests/{toCancel.RequestId:D}/cancel", new { })).Status);

        // Approval reopens January and cascades to February and March.
        var approved = await PeriodTestFlow.RequestAndApproveReopenAsync(controller, approver, W.Reports(w), p["2026-01"], "Bank fee missed in January");
        Assert.Equal(["2026-01", "2026-02", "2026-03"], approved.AffectedPeriodCodes);
        await using (var db = fx.CreateMigratorDbContext())
        {
            var periods = await db.FinancialPeriods.AsNoTracking().Where(x => x.LegalEntityId == w.EntityA1Id && x.PeriodNumber <= 3).ToListAsync();
            Assert.All(periods, x => Assert.Equal(FinancialPeriodStatuses.Open, x.Status));
            Assert.All(periods, x => Assert.Equal(1, x.ReopenCount));
            var reopenedReviews = await db.PeriodCloseReviews.AsNoTracking()
                .Where(r => r.LegalEntityId == w.EntityA1Id && r.ActionType == PeriodCloseActionTypes.Reopened).Select(r => r.PeriodCodeSnapshot).ToListAsync();
            Assert.Equal(["2026-01", "2026-02", "2026-03"], reopenedReviews.Order().ToList());
        }

        var list = (await controller.GetFromJsonAsync<ReopenRequestListResponse>($"{W.Reports(w)}/reopen-requests", TestAuthFlow.JsonOptions))!;
        Assert.Equal(["APPROVED", "CANCELLED", "REJECTED"], list.Items.Select(i => i.Status).Order().ToList());

        // A locked later period freezes everything before it.
        foreach (var code in new[] { "2026-01", "2026-02", "2026-03" }) await CloseAsync(controller, w, p[code]);
        var lockMar = await controller.PostAsJsonAsync($"{W.Reports(w)}/periods/{p["2026-03"]:D}/lock", new LockPeriodRequest("Audited"));
        Assert.Equal(HttpStatusCode.OK, lockMar.StatusCode);
        var frozen = await SubmitAsync(controller, w, p["2026-01"], "After audit");
        var lockedLater = await approver.PostAsJsonAsync($"{W.Reports(w)}/reopen-requests/{frozen.RequestId:D}/decision", new DecideReopenRequestRequest("APPROVED", "ok"));
        Assert.Equal(HttpStatusCode.Conflict, lockedLater.StatusCode);
        Assert.Contains("later_period_locked", await lockedLater.Content.ReadAsStringAsync());
        Assert.Equal(FinancialPeriodStatuses.Closed, await StatusAsync(fx, p["2026-01"]));
    }

    [Fact]
    public async Task S21_API_04_FiscalYearReopenCascadesIntoNextYear()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(controller, W.Password);
        using var approver = await PeriodTestFlow.SignInPeriodApproverAsync(fx, factory, w.TenantAId, w.EntityA1Id, "period.approver.s21c@test.local");
        await W.CreateYearAsync(controller, w, 2026);
        await W.CreateYearAsync(controller, w, 2027);
        var p = await W.PeriodIdsAsync(controller, w);
        await W.PostAsync(fx, w, new DateOnly(2026, 6, 1), (w.CashId, 900m, 0m), (w.RevenueId, 0m, 900m));
        await W.SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number <= 12", "CLOSED");
        await W.CloseYearAsync(controller, w, 2026);
        await CloseAsync(controller, w, p["2027-01"]);

        var request = await controller.PostAsJsonAsync($"{W.Finance(w)}/fiscal-years/2026/reopen", new ReopenFiscalYearRequest("Auditor reclass"));
        Assert.Equal(HttpStatusCode.Created, request.StatusCode);
        var dto = (await request.Content.ReadFromJsonAsync<ReopenRequestDto>(TestAuthFlow.JsonOptions))!;
        Assert.Equal(PeriodReopenKinds.FiscalYear, dto.Kind);
        Assert.Equal(["2026-13", "2027-01"], dto.AffectedPeriodCodes);

        var approved = await W.PostOkAsync<ReopenRequestDto>(approver, $"{W.Reports(w)}/reopen-requests/{dto.RequestId:D}/decision", new DecideReopenRequestRequest("APPROVED", "Agreed"));
        Assert.Equal(["2026-13", "2027-01"], approved.AffectedPeriodCodes);
        Assert.Equal(FinancialPeriodStatuses.Open, await StatusAsync(fx, p["2027-01"]));
        Assert.Equal(-900m, await W.NetDebitAsync(fx, w.RevenueId));
    }

    [Fact]
    public async Task S21_API_05_SoftLocksPerAreaWithLoggedOverride()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var journalApprover = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await W.CreateYearAsync(controller, w, 2026);
        var p = await W.PeriodIdsAsync(controller, w);
        var feb = new DateOnly(2026, 2, 10);
        var billingBefore = await PostModuleAsync(fx, w, feb, "BILLING", null);

        var denied = await journalApprover.PostAsJsonAsync($"{Periods(w)}/{p["2026-02"]:D}/soft-locks", new SetPeriodSoftLocksRequest(false, true, false));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var locked = await W.PostOkAsync<FinancialPeriodDto>(controller, $"{Periods(w)}/{p["2026-02"]:D}/soft-locks", new SetPeriodSoftLocksRequest(false, true, false));
        Assert.True(locked.ArLocked);
        Assert.False(locked.ApLocked);

        Assert.Equal("period_soft_locked", (await TryPostModuleAsync(fx, w, feb, "BILLING", null)).ErrorCode);
        Assert.Equal("period_soft_locked", (await TryPostModuleAsync(fx, w, feb, "RECEIVABLES", null)).ErrorCode);
        Assert.True((await TryPostModuleAsync(fx, w, feb, "ACCOUNTS_PAYABLE", null)).Succeeded);
        Assert.True((await TryPostModuleAsync(fx, w, new DateOnly(2026, 3, 1), "BILLING", null)).Succeeded);
        Assert.Equal("period_soft_locked", (await TryReverseAsync(fx, w, billingBefore.JournalId, feb, null)).ErrorCode);

        // Override: the acting user's scope carries finance.period.lock.override; the posting succeeds and is audited.
        var overridden = await TryPostModuleAsync(fx, w, feb, "BILLING", [PermissionCodes.FinanceRead, PermissionCodes.FinancePeriodLockOverride]);
        Assert.True(overridden.Succeeded, overridden.ErrorDetail);
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.True(await db.AuditEvents.AnyAsync(a => a.EventType == "GL_SOFT_LOCK_OVERRIDDEN" && a.SubjectId == overridden.Journal!.JournalId.ToString("D")));
            Assert.True(await db.AuditEvents.AnyAsync(a => a.EventType == "GL_PERIOD_SOFT_LOCKS_CHANGED"));
        }

        await W.PostOkAsync<FinancialPeriodDto>(controller, $"{Periods(w)}/{p["2026-02"]:D}/soft-locks", new SetPeriodSoftLocksRequest(false, false, true));
        Assert.Equal("period_soft_locked", (await TryPostModuleAsync(fx, w, feb, "ACCOUNTS_PAYABLE", null)).ErrorCode);
        var manual = await controller.PostAsJsonAsync($"{W.Finance(w)}/journal-requests", new SubmitJournalRequestRequest(
            "S21-LOCKED", feb, "IDR", "Manual into locked period",
            [new JournalLineInputDto(w.ExpenseId, null, 10m, 0m, null, null, null), new JournalLineInputDto(w.CashId, null, 0m, 10m, null, null, null)], null));
        Assert.Equal(HttpStatusCode.Conflict, manual.StatusCode);
        Assert.Contains("period_soft_locked", await manual.Content.ReadAsStringAsync());

        await CloseAsync(controller, w, p["2026-01"]);
        var closedLock = await controller.PostAsJsonAsync($"{Periods(w)}/{p["2026-01"]:D}/soft-locks", new SetPeriodSoftLocksRequest(true, true, true));
        Assert.Equal(HttpStatusCode.Conflict, closedLock.StatusCode);
    }

    [Fact]
    public async Task S21_PG_07_M25DownAndUpBackfillsAuditNumbersForClosedPeriods()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var controller = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        await W.CreateYearAsync(controller, w, 2026);
        var a = await W.PostAsync(fx, w, new DateOnly(2026, 1, 3), (w.CashId, 1m, 0m), (w.CapitalId, 0m, 1m));
        var b = await W.PostAsync(fx, w, new DateOnly(2026, 2, 3), (w.CashId, 2m, 0m), (w.CapitalId, 0m, 2m));
        var c = await W.PostAsync(fx, w, new DateOnly(2026, 3, 3), (w.CashId, 3m, 0m), (w.CapitalId, 0m, 3m));

        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261130150545_M24_FiscalYearsAndPeriodBalances");
        await W.SetStatusAsync(fx, w.EntityA1Id, 2026, "period_number <= 2", "CLOSED");
        await db.Database.MigrateAsync();

        Assert.Equal(new[] { 1, 2, 0 }, await AuditNumbersAsync(fx, a.JournalId, b.JournalId, c.JournalId));
        await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
        await conn.OpenAsync();
        await using var rls = new NpgsqlCommand("""
            SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'gl' AND c.relname IN ('period_close_tasks', 'journal_audit_numbers') AND c.relrowsecurity AND c.relforcerowsecurity
            """, conn);
        Assert.Equal(2L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
    }

    private static async Task CloseAsync(HttpClient client, W.World w, Guid periodId)
    {
        var response = await client.PostAsJsonAsync($"{W.Reports(w)}/periods/{periodId:D}/close", new ClosePeriodRequest("close"));
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    private static async Task<ReopenRequestDto> SubmitAsync(HttpClient client, W.World w, Guid periodId, string reason)
    {
        var response = await client.PostAsJsonAsync($"{W.Reports(w)}/periods/{periodId:D}/reopen", new ReopenPeriodRequest(reason));
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ReopenRequestDto>(TestAuthFlow.JsonOptions))!;
    }

    private static async Task<string> StatusAsync(PostgresTestDatabaseFixture fx, Guid periodId)
    {
        await using var db = fx.CreateMigratorDbContext();
        return await db.FinancialPeriods.AsNoTracking().Where(x => x.PeriodId == periodId).Select(x => x.Status).SingleAsync();
    }

    private static async Task<int[]> AuditNumbersAsync(PostgresTestDatabaseFixture fx, params Guid[] journalIds)
    {
        await using var db = fx.CreateMigratorDbContext();
        var map = await db.JournalAuditNumbers.AsNoTracking().Where(a => journalIds.Contains(a.JournalId)).ToDictionaryAsync(a => a.JournalId, a => a.AuditNumber);
        return journalIds.Select(id => map.TryGetValue(id, out var n) ? n : 0).ToArray();
    }

    private static async Task<JournalEntry> PostModuleAsync(PostgresTestDatabaseFixture fx, W.World w, DateOnly date, string module, string[]? permissions)
    {
        var outcome = await TryPostModuleAsync(fx, w, date, module, permissions);
        Assert.True(outcome.Succeeded, outcome.ErrorDetail);
        return outcome.Journal!;
    }

    private static Task<GlPostingOutcome> TryPostModuleAsync(PostgresTestDatabaseFixture fx, W.World w, DateOnly date, string module, string[]? permissions) =>
        InScopeAsync(fx, w, permissions, db => GlPostingKernel.PostJournalAsync(db,
            W.Command(w, date, module, $"s21:{Guid.NewGuid():N}", (w.CashId, 10m, 0m), (w.RevenueId, 0m, 10m)), CancellationToken.None));

    private static Task<GlPostingOutcome> TryReverseAsync(PostgresTestDatabaseFixture fx, W.World w, Guid journalId, DateOnly date, string[]? permissions) =>
        InScopeAsync(fx, w, permissions, db => GlPostingKernel.ReverseJournalAsync(db,
            new GlReverseJournalCommand(w.TenantAId, w.EntityA1Id, "IDR", journalId, date, "S21 reversal", w.ControllerId, DateTimeOffset.UtcNow), CancellationToken.None));

    /// <summary>Runs a kernel call the way an endpoint does: in a transaction, with the acting user's entity scope (if any) on the context.</summary>
    private static async Task<GlPostingOutcome> InScopeAsync(PostgresTestDatabaseFixture fx, W.World w, string[]? permissions, Func<Orphac.Athera.Modules.Persistence.AtheraDbContext, Task<GlPostingOutcome>> post)
    {
        await using var db = fx.CreateMigratorDbContext();
        if (permissions is not null)
        {
            var tenant = await db.Tenants.AsNoTracking().SingleAsync(t => t.TenantId == w.TenantAId);
            var entity = await db.LegalEntities.AsNoTracking().SingleAsync(e => e.LegalEntityId == w.EntityA1Id);
            db.ActiveEntityScope = new AuthorizedEntityScope(tenant, entity, permissions, DateTimeOffset.UtcNow);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        var outcome = await post(db);
        if (outcome.Succeeded)
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        return outcome;
    }
}
