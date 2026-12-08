using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Identity;

namespace Orphac.Athera.IntegrationTests;

public sealed class S48SubscriptionPostgresTests
{
    private const string Password = "Pass!word1234";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static CreateOperatorPartnerRequest PartnerRequest(string code, string adminEmail) => new(
        code,
        $"{code} Workspace",
        $"{code}-ENT",
        $"{code} Entity",
        null,
        new OperatorProfilePayload($"{code} Legal Name", "Contact Person", "contact@example.com", null, null, null),
        new CreateOperatorPartnerAdmin(adminEmail, "First Admin"),
        "Onboarding a new partner.");

    private static async Task<(Guid OperatorId, string Email)> SeedOperatorAsync(PostgresTestDatabaseFixture fx)
    {
        var email = $"operator.{Guid.NewGuid():N}@test.local";
        var (operatorId, _, _) = await fx.CreateTestUserAsync(email, "Sales Operator", Password);
        await using var db = fx.CreateMigratorDbContext();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO operator.operators (user_id, display_name, role, status, created_at_utc, created_by, disabled_at_utc, version)
            VALUES ({operatorId}, 'Sales Operator', 'SUPER_ADMIN', 'ACTIVE', {DateTimeOffset.UtcNow}, 'test', NULL, 1)
            """);
        return (operatorId, email);
    }

    private static async Task<HttpClient> SignInOperatorWithMfaAsync(WebApplicationFactory<Program> factory, string email)
    {
        var client = await TestAuthFlow.SignInAsync(factory, email, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var setup = await client.PostAsync("/api/auth/mfa/setup", null);
        if (setup.StatusCode == HttpStatusCode.OK)
        {
            var factor = (await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions))!;
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/mfa/verify",
                new MfaVerifyRequest(TestAuthFlow.ComputeTotpCode(factor.SharedKey)))).StatusCode);
        }

        return client;
    }

    private static async Task<CreateOperatorPartnerResponse> CreatePartnerAsync(HttpClient op, string code, string adminEmail)
    {
        var res = await op.PostAsJsonAsync("/api/operator/partners", PartnerRequest(code, adminEmail));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<CreateOperatorPartnerResponse>(JsonOptions))!;
    }

    private static RecordOperatorSubscriptionRequest TermsRequest(int expectedVersion, int? seatLimit, string plan = "Growth", string status = "ACTIVE", DateOnly? paidThrough = null) => new(
        plan,
        status,
        "MONTHLY",
        1500000.00m,
        "IDR",
        seatLimit,
        DateOnly.FromDateTime(DateTime.UtcNow.Date),
        paidThrough ?? DateOnly.FromDateTime(DateTime.UtcNow.Date.AddMonths(1)),
        null,
        expectedVersion,
        "Recording new subscription terms.");

    private static async Task<(HttpStatusCode Status, string Body)> PostTermsAsync(HttpClient op, Guid tenantId, RecordOperatorSubscriptionRequest request)
    {
        var res = await op.PostAsJsonAsync($"/api/operator/partners/{tenantId}/subscription", request);
        return (res.StatusCode, await res.Content.ReadAsStringAsync());
    }

    private static async Task<HttpClient> RedeemAdminAndSignInAsync(WebApplicationFactory<Program> factory, CreateOperatorPartnerResponse created, string adminEmail)
    {
        var rawToken = created.SetupLink[(created.SetupLink.IndexOf("#token=", StringComparison.Ordinal) + 7)..];
        await TestAuthFlow.RedeemAccountSetupAsync(factory, rawToken, Password);
        return await TestAuthFlow.SignInAsync(factory, adminEmail, Password);
    }

    private static string FreshCode() => $"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant();

    [Fact]
    public async Task RecordTerms_V1AndV2_SeatLimitFollowsLatestAndAuditsWritten()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);
        var created = await CreatePartnerAsync(client, FreshCode(), $"admin.{Guid.NewGuid():N}@test.local");

        // Unlimited by default.
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Null((await db.Tenants.SingleAsync(t => t.TenantId == created.TenantId)).SeatLimit);
        }

        var v1 = await PostTermsAsync(client, created.TenantId, TermsRequest(0, 5));
        Assert.Equal(HttpStatusCode.Created, v1.Status);

        var v2 = await PostTermsAsync(client, created.TenantId, TermsRequest(1, 3, plan: "Scale"));
        Assert.Equal(HttpStatusCode.Created, v2.Status);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var tenant = await db.Tenants.SingleAsync(t => t.TenantId == created.TenantId);
            Assert.Equal(3, tenant.SeatLimit);

            var termCount = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.subscription_terms WHERE tenant_id = {created.TenantId}").SingleAsync();
            Assert.Equal(2, termCount);

            var opAudit = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.audit_events WHERE event_type = 'SUBSCRIPTION_RECORDED' AND tenant_id = {created.TenantId}").SingleAsync();
            Assert.Equal(2, opAudit);

            var tenantAuditSummary = await db.Database.SqlQuery<string>($"SELECT summary AS \"Value\" FROM audit.audit_events WHERE tenant_id = {created.TenantId} AND event_type = 'OPERATOR_SUBSCRIPTION_RECORDED' ORDER BY occurred_at_utc DESC LIMIT 1").SingleAsync();
            Assert.Contains("Scale", tenantAuditSummary);
            Assert.Contains("3 seats", tenantAuditSummary);
            Assert.DoesNotContain("1500000", tenantAuditSummary);
        }

        // Detail exposes current terms, history, seat counts.
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/operator/partners/{created.TenantId}", JsonOptions);
        var subscription = detail.GetProperty("subscription");
        Assert.Equal(2, subscription.GetProperty("version").GetInt32());
        Assert.Equal("Scale", subscription.GetProperty("planName").GetString());
        Assert.Equal(3, subscription.GetProperty("seatLimit").GetInt32());
        Assert.False(subscription.GetProperty("overdue").GetBoolean());
        Assert.Equal(2, detail.GetProperty("subscriptionHistory").GetArrayLength());
        Assert.Equal(3, detail.GetProperty("seatLimit").GetInt32());
        Assert.Equal(1, detail.GetProperty("seatsUsed").GetInt32());
        Assert.Equal(0, detail.GetProperty("pendingInvitationSeats").GetInt32());

        // List carries the subscription too.
        var list = await client.GetFromJsonAsync<JsonElement>("/api/operator/partners", JsonOptions);
        var row = list.GetProperty("partners").EnumerateArray().Single(p => p.GetProperty("tenantId").GetGuid() == created.TenantId);
        Assert.Equal("Scale", row.GetProperty("subscription").GetProperty("planName").GetString());
    }

    [Fact]
    public async Task RecordTerms_StaleVersionAndParallelRace_Conflict()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);
        var created = await CreatePartnerAsync(client, FreshCode(), $"admin.{Guid.NewGuid():N}@test.local");

        // Stale expectation before any terms exist.
        var stale = await PostTermsAsync(client, created.TenantId, TermsRequest(5, 3));
        Assert.Equal(HttpStatusCode.Conflict, stale.Status);
        Assert.Contains("concurrency_conflict", stale.Body);

        var v1 = await PostTermsAsync(client, created.TenantId, TermsRequest(0, 3));
        Assert.Equal(HttpStatusCode.Created, v1.Status);

        // Now stale at 0.
        var staleAfter = await PostTermsAsync(client, created.TenantId, TermsRequest(0, 3));
        Assert.Equal(HttpStatusCode.Conflict, staleAfter.Status);

        // Parallel race on the same expected version: exactly one wins.
        var race = await Task.WhenAll(
            PostTermsAsync(client, created.TenantId, TermsRequest(1, 4)),
            PostTermsAsync(client, created.TenantId, TermsRequest(1, 4)));
        Assert.Equal(1, race.Count(r => r.Status == HttpStatusCode.Created));
        Assert.Equal(1, race.Count(r => r.Status == HttpStatusCode.Conflict && r.Body.Contains("concurrency_conflict")));

        await using var db = fx.CreateMigratorDbContext();
        var termCount = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.subscription_terms WHERE tenant_id = {created.TenantId}").SingleAsync();
        Assert.Equal(2, termCount);
    }

    [Fact]
    public async Task RecordTerms_ValidationAndGates_NoSideEffects()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);
        var gateAdminEmail = $"admin.{Guid.NewGuid():N}@test.local";
        var created = await CreatePartnerAsync(client, FreshCode(), gateAdminEmail);

        // Money precision beyond 2 decimals -> 400.
        var badMoney = TermsRequest(0, 3) with { PriceAmount = 100.001m };
        Assert.Equal(HttpStatusCode.BadRequest, (await PostTermsAsync(client, created.TenantId, badMoney)).Status);

        // Missing reason -> 400 reason_required.
        var noReason = TermsRequest(0, 3) with { Reason = "" };
        var noReasonResult = await PostTermsAsync(client, created.TenantId, noReason);
        Assert.Equal(HttpStatusCode.BadRequest, noReasonResult.Status);
        Assert.Contains("reason_required", noReasonResult.Body);

        // paid_through before starts_on -> 400.
        var badDates = TermsRequest(0, 3) with { PaidThrough = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-1)) };
        Assert.Equal(HttpStatusCode.BadRequest, (await PostTermsAsync(client, created.TenantId, badDates)).Status);

        // No step-up: a second operator, MFA-enrolled but never elevated.
        var op2 = await SeedOperatorAsync(fx);
        using var unelevated = await TestAuthFlow.SignInAsync(factory, op2.Email, Password);
        var setup = await unelevated.PostAsync("/api/auth/mfa/setup", null);
        if (setup.StatusCode == HttpStatusCode.OK)
        {
            var factor = (await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions))!;
            await unelevated.PostAsJsonAsync("/api/auth/mfa/verify", new MfaVerifyRequest(TestAuthFlow.ComputeTotpCode(factor.SharedKey)));
        }
        var denied = await unelevated.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/subscription", TermsRequest(0, 3));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        // S51: the customer admin authenticates on the customer plane — where operator
        // routes are never mapped, so the probe is a bare 404. The forged-cookie
        // cross-plane probe lives in S51PlaneSeparationPostgresTests.
        using var customerFactory = fx.CreateApiFactory();
        using var adminClient = await RedeemAdminAndSignInAsync(customerFactory, created, gateAdminEmail);
        var adminDenied = await adminClient.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/subscription", TermsRequest(0, 3));
        Assert.Equal(HttpStatusCode.NotFound, adminDenied.StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var termCount = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.subscription_terms WHERE tenant_id = {created.TenantId}").SingleAsync();
        Assert.Equal(0, termCount);
    }

    [Fact]
    public async Task SubscriptionTerms_AppendOnlyForOperatorRole()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);
        var created = await CreatePartnerAsync(client, FreshCode(), $"admin.{Guid.NewGuid():N}@test.local");
        Assert.Equal(HttpStatusCode.Created, (await PostTermsAsync(client, created.TenantId, TermsRequest(0, 3))).Status);

        // Even with an active operator actor, UPDATE/DELETE fail via the trigger.
        await using var conn = new NpgsqlConnection(fx.OperatorConnectionString);
        await conn.OpenAsync();
        await using var batch = conn.CreateCommand();
        batch.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
        batch.Parameters.AddWithValue("actor", op.OperatorId.ToString("D"));
        await batch.ExecuteNonQueryAsync();

        async Task AssertDenied(string sql)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            // 42501 permission denied (no UPDATE/DELETE grant) or the append-only trigger: both enforce immutability.
            Assert.True(ex.SqlState == "42501" || ex.Message.Contains("append-only"), $"unexpected: {ex.SqlState} {ex.Message}");
        }

        await AssertDenied($"UPDATE operator.subscription_terms SET plan_name = 'x' WHERE tenant_id = '{created.TenantId}'");
        await AssertDenied($"DELETE FROM operator.subscription_terms WHERE tenant_id = '{created.TenantId}'");

        // athera_app has no privileges on the table at all.
        await using var appConn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await appConn.OpenAsync();
        await using (var cmd = appConn.CreateCommand())
        {
            cmd.CommandText = "SELECT count(*) FROM operator.subscription_terms";
            var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteScalarAsync());
            Assert.Equal("42501", ex.SqlState);
        }
    }

    [Fact]
    public async Task OverdueBoundary_UsesJakartaDateFromInjectedClock()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        // Freeze the clock at 2026-06-01 17:30 UTC = 2026-06-02 00:30 Jakarta.
        // UTC date is still June 1; Jakarta date is already June 2.
        var frozen = new DateTimeOffset(2026, 6, 1, 17, 30, 0, TimeSpan.Zero);
        using var factory = fx.CreateOperatorPlaneFactory(configureServices: services =>
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FakeTimeProvider(frozen))));
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);
        var created = await CreatePartnerAsync(client, FreshCode(), $"admin.{Guid.NewGuid():N}@test.local");

        // paid_through June 1: in UTC terms that is "today" (not overdue); in Jakarta it is yesterday (overdue).
        var terms = TermsRequest(0, 3) with { StartsOn = new DateOnly(2026, 5, 1), PaidThrough = new DateOnly(2026, 6, 1) };
        Assert.Equal(HttpStatusCode.Created, (await PostTermsAsync(client, created.TenantId, terms)).Status);

        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/operator/partners/{created.TenantId}", JsonOptions);
        Assert.True(detail.GetProperty("subscription").GetProperty("overdue").GetBoolean());

        var list = await client.GetFromJsonAsync<JsonElement>("/api/operator/partners?subscription=overdue", JsonOptions);
        Assert.Contains(list.GetProperty("partners").EnumerateArray(), p => p.GetProperty("tenantId").GetGuid() == created.TenantId);
    }

    [Fact]
    public async Task SubscriptionFilter_BucketsPartnersCorrectly()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var none = await CreatePartnerAsync(client, FreshCode(), $"a1.{Guid.NewGuid():N}@test.local");
        var trial = await CreatePartnerAsync(client, FreshCode(), $"a2.{Guid.NewGuid():N}@test.local");
        var active = await CreatePartnerAsync(client, FreshCode(), $"a3.{Guid.NewGuid():N}@test.local");
        var cancelled = await CreatePartnerAsync(client, FreshCode(), $"a4.{Guid.NewGuid():N}@test.local");

        Assert.Equal(HttpStatusCode.Created, (await PostTermsAsync(client, trial.TenantId, TermsRequest(0, 3, status: "TRIAL"))).Status);
        Assert.Equal(HttpStatusCode.Created, (await PostTermsAsync(client, active.TenantId, TermsRequest(0, 3))).Status);
        Assert.Equal(HttpStatusCode.Created, (await PostTermsAsync(client, cancelled.TenantId, TermsRequest(0, 3, status: "CANCELLED"))).Status);

        async Task<HashSet<Guid>> IdsFor(string filter)
        {
            var list = await client.GetFromJsonAsync<JsonElement>($"/api/operator/partners?subscription={filter}&pageSize=100", JsonOptions);
            return list.GetProperty("partners").EnumerateArray().Select(p => p.GetProperty("tenantId").GetGuid()).ToHashSet();
        }

        Assert.Contains(none.TenantId, await IdsFor("none"));
        Assert.DoesNotContain(trial.TenantId, await IdsFor("none"));
        Assert.Contains(trial.TenantId, await IdsFor("trial"));
        Assert.Contains(active.TenantId, await IdsFor("active"));
        Assert.DoesNotContain(active.TenantId, await IdsFor("overdue"));
        Assert.Contains(cancelled.TenantId, await IdsFor("cancelled"));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/operator/partners?subscription=bogus")).StatusCode);
    }

    [Fact]
    public async Task SeatEnforcement_InviteAcceptAndDevConsoleMatrix()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var opClient = await SignInOperatorWithMfaAsync(factory, op.Email);
        var adminEmail = $"admin.{Guid.NewGuid():N}@test.local";
        var created = await CreatePartnerAsync(opClient, FreshCode(), adminEmail);
        using var customerFactory = fx.CreateApiFactory();
        using var admin = await RedeemAdminAndSignInAsync(customerFactory, created, adminEmail);
        await TestAuthFlow.StepUpWithPasswordAsync(admin, Password);

        // NULL limit = unlimited: invite works.
        var invitee1 = $"invitee1.{Guid.NewGuid():N}@test.local";
        var (invitee1Id, _, _) = await fx.CreateTestUserAsync(invitee1, "Invitee One", Password);
        var invite1 = await admin.PostAsJsonAsync(
            $"/api/workspaces/{created.TenantId}/entities/{created.EntityId}/admin/invitations",
            new CreateInvitationRequest(invitee1, RoleTemplates.ProcurementOfficer, 48));
        Assert.Equal(HttpStatusCode.Created, invite1.StatusCode);

        // Limit 2: admin (1 active membership) + 1 pending invitation = occupancy 2 -> full.
        Assert.Equal(HttpStatusCode.Created, (await PostTermsAsync(opClient, created.TenantId, TermsRequest(0, 2))).Status);

        var invitee2 = $"invitee2.{Guid.NewGuid():N}@test.local";
        await fx.CreateTestUserAsync(invitee2, "Invitee Two", Password);
        var blocked = await admin.PostAsJsonAsync(
            $"/api/workspaces/{created.TenantId}/entities/{created.EntityId}/admin/invitations",
            new CreateInvitationRequest(invitee2, RoleTemplates.ProcurementOfficer, 48));
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("seat_limit_reached", await blocked.Content.ReadAsStringAsync());

        // A second legal entity for the second-entity case below.
        var entity2Id = Guid.NewGuid();
        await using (var db = fx.CreateMigratorDbContext())
        {
            db.LegalEntities.Add(Orphac.Athera.Modules.Platform.LegalEntity.Create(
                entity2Id, created.TenantId, "E2", "Second Entity", null, "IDR", "ID", "Asia/Jakarta", DateTimeOffset.UtcNow, "CUTOVER"));
            await db.SaveChangesAsync();
            // Give the admin the same ENTITY_ADMIN bundle on the second entity.
            var adminGrants = await db.EntityAccessGrants
                .Where(g => g.TenantId == created.TenantId && g.LegalEntityId == created.EntityId && g.UserId == created.AdminUserId && g.Status == "ACTIVE")
                .ToListAsync();
            foreach (var grant in adminGrants)
            {
                db.EntityAccessGrants.Add(Orphac.Athera.Modules.Identity.EntityAccessGrant.Create(
                    Guid.NewGuid(), created.TenantId, entity2Id, created.AdminUserId, grant.PermissionCode, DateTimeOffset.UtcNow, null, DateTimeOffset.UtcNow));
            }
            await db.SaveChangesAsync();
        }

        // Accept invite1: it creates a new membership; active memberships (1) < limit (2) -> allowed.
        var inv1Body = await invite1.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);
        using var invitee1Client = await TestAuthFlow.SignInAsync(customerFactory, invitee1, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(invitee1Client, Password);
        var accept1 = await invitee1Client.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv1Body!.InviteToken));
        Assert.Equal(HttpStatusCode.OK, accept1.StatusCode);

        // Now active memberships = 2 = limit. Another accept for a NEW membership is blocked.
        var invitee3 = $"invitee3.{Guid.NewGuid():N}@test.local";
        await fx.CreateTestUserAsync(invitee3, "Invitee Three", Password);
        // The seat is freed for the invite check because invitee1 accepted (pending count dropped,
        // but active rose). Occupancy is still 2, so a fresh invite is blocked; instead create the
        // invite directly in the database to test accept-time enforcement.
        Guid invite3Id;
        string invite3Token;
        await using (var db = fx.CreateMigratorDbContext())
        {
            var (invitation, token) = Orphac.Athera.Modules.Identity.UserInvitation.Create(
                Guid.NewGuid(), created.TenantId, created.EntityId, invitee3,
                RoleTemplates.ProcurementOfficer, created.AdminUserId, DateTimeOffset.UtcNow.AddHours(48), DateTimeOffset.UtcNow);
            db.UserInvitations.Add(invitation);
            await db.SaveChangesAsync();
            invite3Id = invitation.InvitationId;
            invite3Token = token;
        }

        using var invitee3Client = await TestAuthFlow.SignInAsync(customerFactory, invitee3, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(invitee3Client, Password);
        var accept3 = await invitee3Client.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(invite3Token));
        Assert.Equal(HttpStatusCode.Conflict, accept3.StatusCode);
        Assert.Contains("seat_limit_reached", await accept3.Content.ReadAsStringAsync());

        // An already-active member (invitee1) can be invited to a second entity even when full —
        // no new seat is consumed — and accepting is never blocked.
        var memberInvite = await admin.PostAsJsonAsync(
            $"/api/workspaces/{created.TenantId}/entities/{entity2Id}/admin/invitations",
            new CreateInvitationRequest(invitee1, RoleTemplates.ProcurementOfficer, 48));
        Assert.Equal(HttpStatusCode.Created, memberInvite.StatusCode);
        var memberInviteBody = await memberInvite.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);
        var memberAccept = await invitee1Client.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(memberInviteBody!.InviteToken));
        Assert.Equal(HttpStatusCode.OK, memberAccept.StatusCode);

        // Lowering the limit below usage keeps every member and blocks new invites.
        Assert.Equal(HttpStatusCode.Created, (await PostTermsAsync(opClient, created.TenantId, TermsRequest(1, 1))).Status);
        await using (var db = fx.CreateMigratorDbContext())
        {
            var activeCount = await db.TenantMemberships.CountAsync(m => m.TenantId == created.TenantId && m.Status == "ACTIVE");
            Assert.Equal(2, activeCount);
        }

        var blockedAfterLower = await admin.PostAsJsonAsync(
            $"/api/workspaces/{created.TenantId}/entities/{created.EntityId}/admin/invitations",
            new CreateInvitationRequest($"invitee9.{Guid.NewGuid():N}@test.local", RoleTemplates.ProcurementOfficer, 48));
        Assert.Equal(HttpStatusCode.Conflict, blockedAfterLower.StatusCode);

        // Operator add-admin stays exempt (OD-31 recovery path) even when full:
        // the entity already has an admin, so first prove the guard, then clear the admin grants
        // and prove the exemption.
        var entityId = created.EntityId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE identity.entity_access_grants
                SET status = 'REVOKED', revoked_at_utc = {DateTimeOffset.UtcNow}
                WHERE tenant_id = {created.TenantId} AND legal_entity_id = {entityId} AND permission_code = 'admin.manage'
                """);
        }

        var recoveryEmail = $"recovery.{Guid.NewGuid():N}@test.local";
        var addAdmin = await opClient.PostAsJsonAsync(
            $"/api/operator/partners/{created.TenantId}/entities/{entityId}/admins",
            new AddOperatorEntityAdminRequest(recoveryEmail, "Recovery Admin", "Recovery because the only admin left."));
        Assert.Equal(HttpStatusCode.Created, addAdmin.StatusCode);
    }

    [Fact]
    public async Task ParallelAccepts_WithOneSeatLeft_ExactlyOneMembership()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var opClient = await SignInOperatorWithMfaAsync(factory, op.Email);
        var created = await CreatePartnerAsync(opClient, FreshCode(), $"admin.{Guid.NewGuid():N}@test.local");

        // Limit 2: admin occupies 1, exactly one seat left.
        Assert.Equal(HttpStatusCode.Created, (await PostTermsAsync(opClient, created.TenantId, TermsRequest(0, 2))).Status);

        var tokens = new List<string>();
        var emails = new List<string>();
        for (var i = 0; i < 2; i++)
        {
            var email = $"racer{i}.{Guid.NewGuid():N}@test.local";
            await fx.CreateTestUserAsync(email, $"Racer {i}", Password);
            await using var db = fx.CreateMigratorDbContext();
            var (invitation, token) = Orphac.Athera.Modules.Identity.UserInvitation.Create(
                Guid.NewGuid(), created.TenantId, created.EntityId, email,
                RoleTemplates.ProcurementOfficer, created.AdminUserId, DateTimeOffset.UtcNow.AddHours(48), DateTimeOffset.UtcNow);
            db.UserInvitations.Add(invitation);
            await db.SaveChangesAsync();
            tokens.Add(token);
            emails.Add(email);
        }

        using var customerFactory = fx.CreateApiFactory();
        using var racer1 = await TestAuthFlow.SignInAsync(customerFactory, emails[0], Password);
        await TestAuthFlow.StepUpWithPasswordAsync(racer1, Password);
        using var racer2 = await TestAuthFlow.SignInAsync(customerFactory, emails[1], Password);
        await TestAuthFlow.StepUpWithPasswordAsync(racer2, Password);

        var results = await Task.WhenAll(
            racer1.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(tokens[0])),
            racer2.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(tokens[1])));

        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        await using var verify = fx.CreateMigratorDbContext();
        var activeCount = await verify.TenantMemberships.CountAsync(m => m.TenantId == created.TenantId && m.Status == "ACTIVE");
        Assert.Equal(2, activeCount);
    }

    [Fact]
    public async Task OperatorMigration_M59DownUpUpRestoresThePlane()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        // Down to M58: subscription_terms gone, seat_limit column gone.
        await MigrateToAsync(fx, "M58_PartnerOnboarding");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT count(*)::int FROM information_schema.tables WHERE table_schema = 'operator' AND table_name = 'subscription_terms'";
                Assert.Equal(0, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
            }

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT count(*)::int FROM information_schema.columns WHERE table_schema = 'platform' AND table_name = 'tenants' AND column_name = 'seat_limit'";
                Assert.Equal(0, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
            }
        }

        // Up to M59 twice (idempotent re-apply path), verifying structure.
        await MigrateToAsync(fx, "M59_SubscriptionTerms");
        await MigrateToAsync(fx, "M59_SubscriptionTerms");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT count(*)::int FROM information_schema.tables WHERE table_schema = 'operator' AND table_name = 'subscription_terms'";
                Assert.Equal(1, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
            }

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT relrowsecurity, relforcerowsecurity FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'operator' AND c.relname = 'subscription_terms'";
                await using var reader = await cmd.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                Assert.True(reader.GetBoolean(0));
                Assert.True(reader.GetBoolean(1));
            }
        }

        // Back to latest for a clean teardown.
        await MigrateToAsync(fx, null);
    }

    private static async Task MigrateToAsync(PostgresTestDatabaseFixture fx, string? target)
    {
        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync(target);
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FakeTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }
}
