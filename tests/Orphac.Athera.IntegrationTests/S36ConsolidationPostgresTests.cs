using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S36ConsolidationPostgresTests
{
    [Fact]
    public async Task S36_PG_01_ConsolidationRequiresAllGrantsAndPreservesPublishedLedgerEvidence()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        var w = await W.SeedWorldAsync(fixture);
        var now = DateTimeOffset.UtcNow.AddMinutes(-1);
        var month = new DateOnly(2026, 1, 1);
        await using var api = fixture.CreateApiFactory();
        using var maker = await TestAuthFlow.SignInAsync(api, w.ControllerEmail, W.Password);
        using var approver = await TestAuthFlow.SignInAsync(api, w.ApproverEmail, W.Password);
        using var foreign = await TestAuthFlow.SignInAsync(api, w.ForeignEmail, W.Password);
        ConsolidationInput input;
        Guid reviewerId;
        var outsideGroup = Guid.NewGuid();
        var outsideOffset = Guid.NewGuid();
        await using (var db = fixture.CreateMigratorDbContext())
        {
            reviewerId = await db.Users.Where(x => x.Email == w.ApproverEmail).Select(x => x.Id).SingleAsync();
            db.LegalEntities.Add(LegalEntity.Create(outsideGroup, w.TenantAId, "S36-EXT", "Outside group",
                "01.111.111.1-023.000", "IDR", "ID", "Asia/Jakarta", now));
            db.Add(GlAccount.Create(outsideOffset, w.TenantAId, outsideGroup, "4100", "Revenue",
                GlAccountTypes.Revenue, GlAccountCategories.SalesRevenue, null, true, false, now));
            db.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, outsideGroup, w.ControllerId,
                PermissionCodes.FinanceJournalPost, now, null, now));
            var investment = GlAccount.Create(Guid.NewGuid(), w.TenantAId, w.EntityA1Id, "1450", "Child investment",
                GlAccountTypes.Asset, GlAccountCategories.General, null, true, false, now);
            var childEquity = GlAccount.Create(Guid.NewGuid(), w.TenantAId, w.EntityA2Id, "3100", "Child equity",
                GlAccountTypes.Equity, GlAccountCategories.EquityCapital, null, true, false, now);
            db.AddRange(investment, childEquity, new EntityHierarchyLink
            {
                TenantId = w.TenantAId, ParentEntityId = w.EntityA1Id, ChildEntityId = w.EntityA2Id,
                CreatedByUserId = w.ControllerId, CreatedAtUtc = now
            });
            foreach (var entity in new[] { w.EntityA1Id, w.EntityA2Id, outsideGroup })
            {
                db.Add(FinancialPeriod.Create(Guid.NewGuid(), w.TenantAId, entity, "2026-01", 2026, 1,
                    month, month.AddMonths(1).AddDays(-1), FinancialPeriodStatuses.Open, now));
                db.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, entity, w.ControllerId,
                    PermissionCodes.FinancePeriodApprove, now, null, now));
                var receivable = entity == w.EntityA1Id;
                var category = receivable ? GlAccountCategories.IntercompanyDueFrom : GlAccountCategories.IntercompanyDueTo;
                var account = GlAccount.Create(Guid.NewGuid(), w.TenantAId, entity, receivable ? "1495" : "2495", "Affiliate control",
                    receivable ? GlAccountTypes.Asset : GlAccountTypes.Liability, category, null, true, true, now);
                db.AddRange(account, AccountMapping.Create(Guid.NewGuid(), w.TenantAId, entity, category, account, null, w.ControllerId, now));
                if (entity != w.EntityA1Id)
                    db.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, entity, reviewerId,
                        PermissionCodes.FinanceJournalApprove, now, null, now));
            }
            await db.SaveChangesAsync();
            await using var tx = await db.Database.BeginTransactionAsync();
            async Task Post(Guid entity, Guid debit, Guid credit, decimal amount)
            {
                var post = await GlPostingKernel.PostJournalAsync(db, new(w.TenantAId, entity, "IDR", month, "IDR",
                    "Acquisition evidence", "GL", "TEST", "evidence", $"evidence:{entity:D}",
                    [new(debit, null, amount, 0m), new(credit, null, 0m, amount)], w.ControllerId, now), default);
                Assert.True(post.Succeeded, post.ErrorDetail);
            }
            await Post(w.EntityA1Id, investment.AccountId, w.CapitalId, 80m);
            await Post(w.EntityA2Id, w.A2CashId, childEquity.AccountId, 100m);
            await tx.CommitAsync();

            input = new(Guid.NewGuid(), month, [], [new(w.EntityA2Id, 80m, "Share register")],
                [new("ACQUISITION", "Purchase evidence",
                    [new(w.EntityA2Id, childEquity.AccountId, null, 80m, 0m), new(w.EntityA1Id, investment.AccountId, null, 0m, 80m)])]);
        }

        var route = W.Finance(w) + "/consolidation";
        var journalRoute = W.Finance(w) + "/intercompany/journals";
        var pair = new IntercompanyJournalInput(Guid.NewGuid(), w.EntityA1Id, w.EntityA2Id, w.ExpenseId,
            w.A2RevenueId, month.AddDays(6), "IDR", 12.3401m, "Bilateral offset", null, null);
        using var paired = await maker.PostAsJsonAsync(journalRoute, pair);
        Assert.True(paired.IsSuccessStatusCode, await paired.Content.ReadAsStringAsync());
        await TestAuthFlow.StepUpWithPasswordAsync(approver, W.Password);
        using var posted = await approver.PostAsync($"{journalRoute}/{pair.RequestId:D}/approve", null);
        Assert.True(posted.IsSuccessStatusCode, await posted.Content.ReadAsStringAsync());

        var canceled = pair with { RequestId = Guid.NewGuid(), PayableEntityId = outsideGroup, PayableOffsetAccountId = outsideOffset };
        using var canceledPrepared = await maker.PostAsJsonAsync(journalRoute, canceled);
        Assert.True(canceledPrepared.IsSuccessStatusCode, await canceledPrepared.Content.ReadAsStringAsync());
        using var canceledPosted = await approver.PostAsync($"{journalRoute}/{canceled.RequestId:D}/approve", null);
        Assert.True(canceledPosted.IsSuccessStatusCode, await canceledPosted.Content.ReadAsStringAsync());
        var reversalId = Guid.NewGuid();
        using var correction = await maker.PostAsJsonAsync($"{journalRoute}/{canceled.RequestId:D}/corrections",
            new { requestId = reversalId, postingDate = canceled.PostingDate, reason = "Cancel duplicate pair" });
        Assert.True(correction.IsSuccessStatusCode, await correction.Content.ReadAsStringAsync());
        using var reversed = await approver.PostAsync($"{journalRoute}/{reversalId:D}/approve", null);
        Assert.True(reversed.IsSuccessStatusCode, await reversed.Content.ReadAsStringAsync());

        using var unclosed = await maker.PostAsJsonAsync(route + "/preview", input);
        Assert.Equal(HttpStatusCode.Conflict, unclosed.StatusCode);
        Assert.Contains("consolidation_period_not_closed", await unclosed.Content.ReadAsStringAsync());
        await using (var db = fixture.CreateMigratorDbContext())
        {
            foreach (var period in await db.FinancialPeriods.Where(p => p.TenantId == w.TenantAId).ToArrayAsync())
                period.Close(w.ControllerId, "Fixture close", now);
            foreach (var entity in new[] { w.EntityA1Id, w.EntityA2Id })
                db.Add(EntityAccessGrant.Create(Guid.NewGuid(), w.TenantAId, entity, reviewerId, PermissionCodes.FinancePeriodApprove, now, null, now));
            await db.SaveChangesAsync();
        }
        using var denied = await approver.GetAsync(route + "/runs?month=2026-01-01");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var hostile = await foreign.GetAsync(route + "/runs?month=2026-01-01");
        Assert.Equal(HttpStatusCode.NotFound, hostile.StatusCode);
        using var selector = await maker.PostAsJsonAsync(route + "/preview", input with { Ownership = [new(w.EntityB1Id, 80m, "Hostile")] });
        Assert.Equal(HttpStatusCode.BadRequest, selector.StatusCode);
        var acquisition = input.AcquisitionEntries.Single();
        using var excessive = await maker.PostAsJsonAsync(route + "/preview", input with { AcquisitionEntries =
            [acquisition with { Lines = [acquisition.Lines[0] with { Debit = 80.0001m }, acquisition.Lines[1] with { Credit = 80.0001m }] }] });
        Assert.Equal(HttpStatusCode.Conflict, excessive.StatusCode);
        Assert.Contains("consolidation_acquisition_exceeds_balance", await excessive.Content.ReadAsStringAsync());
        using var prepared = await maker.PostAsJsonAsync(route + "/runs", input);
        Assert.True(prepared.IsSuccessStatusCode, await prepared.Content.ReadAsStringAsync());
        using var wire = System.Text.Json.JsonDocument.Parse(await prepared.Content.ReadAsStringAsync());
        Assert.Equal("100.0000", wire.RootElement.GetProperty("report").GetProperty("statements").GetProperty("assets").GetString());
        var package = await prepared.Content.ReadFromJsonAsync<ConsolidationPackage>(TestAuthFlow.JsonOptions);
        Assert.NotNull(package);
        Assert.Equal(2, package.Report.EliminationEntries.Length);
        Assert.Contains(package.Report.EliminationEntries, e => e.PairIds is [var id] && id == pair.RequestId);
        Assert.Equal(100m, package.Report.Statements.Assets);
        Assert.Equal(package.Report.Statements.TrialBalanceDebit, package.Report.Statements.TrialBalanceCredit);
        Assert.All(package.Report.TrialBalance, r => Assert.Equal(r.TranslatedEnding + r.AdjustmentEnding, r.Ending));
        using var replay = await maker.PostAsJsonAsync(route + "/runs", input);
        Assert.True(replay.IsSuccessStatusCode, await replay.Content.ReadAsStringAsync());
        using var wrongRoot = await maker.GetAsync(W.Finance(w, w.EntityA2Id) + $"/consolidation/runs/{input.RunId:D}");
        Assert.Equal(HttpStatusCode.NotFound, wrongRoot.StatusCode);
        var publication = route + $"/runs/{input.RunId:D}/publish";
        await TestAuthFlow.StepUpWithPasswordAsync(maker, W.Password);
        using var self = await maker.PostAsync(publication, null);
        Assert.Contains("consolidation_self_approval", await self.Content.ReadAsStringAsync());
        using var published = await approver.PostAsync(publication, null);
        Assert.True(published.IsSuccessStatusCode, await published.Content.ReadAsStringAsync());
        using var noReplacement = await maker.PostAsJsonAsync(route + "/runs", input with { RunId = Guid.NewGuid() });
        Assert.Contains("consolidation_replacement_required", await noReplacement.Content.ReadAsStringAsync());

        await using (var db = fixture.CreateMigratorDbContext())
        {
            Assert.Equal(8, await db.JournalEntries.CountAsync());
            Assert.Equal(1, await db.Set<ConsolidationRun>().CountAsync());
            var period = await db.FinancialPeriods.SingleAsync(p => p.LegalEntityId == w.EntityA2Id);
            period.ReopenFromClosed(reviewerId, "Correction", now);
            await db.SaveChangesAsync();
        }
        var stale = await maker.GetFromJsonAsync<ConsolidationPackage>(route + $"/runs/{input.RunId:D}", TestAuthFlow.JsonOptions);
        Assert.True(stale!.Stale);

        await using var runtime = new NpgsqlConnection(fixture.RuntimeConnectionString);
        await runtime.OpenAsync();
        await using (var count = new NpgsqlCommand("SELECT count(*) FROM consolidation.runs", runtime))
            Assert.Equal(0L, await count.ExecuteScalarAsync());
        await using (var flag = new NpgsqlCommand("SELECT relforcerowsecurity FROM pg_class WHERE oid = 'consolidation.runs'::regclass", runtime))
            Assert.Equal(true, await flag.ExecuteScalarAsync());
        await using var scope = new NpgsqlCommand("SELECT set_config('app.tenant_id', $1, false)", runtime);
        scope.Parameters.AddWithValue(w.TenantBId.ToString("D"));
        await scope.ExecuteNonQueryAsync();
        await using (var count = new NpgsqlCommand("SELECT count(*) FROM consolidation.runs", runtime))
            Assert.Equal(0L, await count.ExecuteScalarAsync());
        await using var mutate = new NpgsqlCommand("UPDATE consolidation.runs SET input = '{}'::jsonb", runtime);
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => mutate.ExecuteNonQueryAsync())).SqlState);
        await using var reset = new NpgsqlCommand("RESET app.tenant_id", runtime);
        await reset.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task S36_PG_02_M41MigrationRoundTrip()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync();
        await using var db = fixture.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261202082036_M40_Intercompany");
        Assert.DoesNotContain(await db.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_M41_Consolidation", StringComparison.Ordinal));
        await db.Database.MigrateAsync();
        Assert.Contains(await db.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_M41_Consolidation", StringComparison.Ordinal));
    }
}
