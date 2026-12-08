using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;

namespace Orphac.Athera.IntegrationTests;

public sealed class S50OperatorRolesPostgresTests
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

    private static string FreshCode() => $"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant();

    private static async Task<(Guid OperatorId, string Email)> SeedOperatorAsync(PostgresTestDatabaseFixture fx, string role = "SUPER_ADMIN")
    {
        var email = $"operator.{Guid.NewGuid():N}@test.local";
        var (operatorId, _, _) = await fx.CreateTestUserAsync(email, "Test Operator", Password);
        await using var db = fx.CreateMigratorDbContext();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO operator.operators (user_id, display_name, role, status, created_at_utc, created_by, disabled_at_utc, version)
            VALUES ({operatorId}, 'Test Operator', {role}, 'ACTIVE', {DateTimeOffset.UtcNow}, 'test', NULL, 1)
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

    private static async Task<(HttpStatusCode Status, string Body)> PostAsync(HttpClient client, string path, object? body)
    {
        var res = await client.PostAsJsonAsync(path, body);
        return (res.StatusCode, await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RoleMatrix_PartnerAndUserActionsEnforcedPerRole()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();

        var sales = await SeedOperatorAsync(fx, "SALES");
        var support = await SeedOperatorAsync(fx, "SUPPORT");
        var super = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        using var salesClient = await SignInOperatorWithMfaAsync(factory, sales.Email);
        using var supportClient = await SignInOperatorWithMfaAsync(factory, support.Email);
        using var superClient = await SignInOperatorWithMfaAsync(factory, super.Email);

        // Sales can create a partner; Support cannot.
        var salesCreate = await salesClient.PostAsJsonAsync("/api/operator/partners", PartnerRequest(FreshCode(), $"admin.{Guid.NewGuid():N}@test.local"));
        Assert.Equal(HttpStatusCode.Created, salesCreate.StatusCode);
        var supportCreate = await supportClient.PostAsJsonAsync("/api/operator/partners", PartnerRequest(FreshCode(), $"admin.{Guid.NewGuid():N}@test.local"));
        Assert.Equal(HttpStatusCode.Forbidden, supportCreate.StatusCode);
        Assert.Contains("operator_role_forbidden", await supportCreate.Content.ReadAsStringAsync());

        var created = (await salesCreate.Content.ReadFromJsonAsync<CreateOperatorPartnerResponse>(JsonOptions))!;

        // Sales can suspend; Support cannot.
        var salesSuspend = await salesClient.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/suspend", new OperatorLifecycleRequest("Sales suspend check"));
        Assert.Equal(HttpStatusCode.OK, salesSuspend.StatusCode);
        var supportResume = await supportClient.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/resume", new OperatorLifecycleRequest("Support resume check"));
        Assert.Equal(HttpStatusCode.Forbidden, supportResume.StatusCode);
        var salesResume = await salesClient.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/resume", new OperatorLifecycleRequest("Sales resume check"));
        Assert.Equal(HttpStatusCode.OK, salesResume.StatusCode);

        // Sales cannot record no wait — Sales CAN record subscriptions; Support cannot.
        var terms = new RecordOperatorSubscriptionRequest("Plan", "ACTIVE", "MONTHLY", 100m, "IDR", null, DateOnly.FromDateTime(DateTime.UtcNow), null, null, 0, "Terms check");
        var salesTerms = await salesClient.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/subscription", terms);
        Assert.Equal(HttpStatusCode.Created, salesTerms.StatusCode);
        var supportTerms = await supportClient.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/subscription", terms);
        Assert.Equal(HttpStatusCode.Forbidden, supportTerms.StatusCode);

        // Recovery admin: Support can, Sales cannot.
        var supportAddAdmin = await supportClient.PostAsJsonAsync(
            $"/api/operator/partners/{created.TenantId}/entities/{created.EntityId}/admins",
            new AddOperatorEntityAdminRequest($"recovery.{Guid.NewGuid():N}@test.local", "Recovery Admin", "Recovery check"));
        Assert.NotEqual(HttpStatusCode.Forbidden, supportAddAdmin.StatusCode);
        var salesAddAdmin = await salesClient.PostAsJsonAsync(
            $"/api/operator/partners/{created.TenantId}/entities/{created.EntityId}/admins",
            new AddOperatorEntityAdminRequest($"recovery.{Guid.NewGuid():N}@test.local", "Recovery Admin", "Recovery check"));
        Assert.Equal(HttpStatusCode.Forbidden, salesAddAdmin.StatusCode);

        // Customer user actions: Support can, Sales cannot.
        var salesDeactivate = await salesClient.PostAsJsonAsync($"/api/operator/users/{created.AdminUserId}/deactivate", new OperatorUserActionRequest("Sales tries"));
        Assert.Equal(HttpStatusCode.Forbidden, salesDeactivate.StatusCode);
        Assert.Contains("operator_role_forbidden", await salesDeactivate.Content.ReadAsStringAsync());
        var supportDeactivate = await supportClient.PostAsJsonAsync($"/api/operator/users/{created.AdminUserId}/deactivate", new OperatorUserActionRequest("Support deactivates"));
        Assert.Equal(HttpStatusCode.OK, supportDeactivate.StatusCode);

        // Team management: only super admin.
        var roster = await salesClient.GetAsync("/api/operator/operators");
        Assert.Equal(HttpStatusCode.OK, roster.StatusCode);
        var salesCreateOp = await salesClient.PostAsJsonAsync("/api/operator/operators",
            new CreateOperatorRequest($"new.{Guid.NewGuid():N}@test.local", "New Op", "SALES", "Sales tries to create"));
        Assert.Equal(HttpStatusCode.Forbidden, salesCreateOp.StatusCode);
    }

    [Fact]
    public async Task CreateOperator_HappyPath_ExistingEmail_SuperAdminOnCreate_RoleCaller()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var super = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        using var client = await SignInOperatorWithMfaAsync(factory, super.Email);

        var email = $"newop.{Guid.NewGuid():N}@test.local";
        var create = await client.PostAsJsonAsync("/api/operator/operators", new CreateOperatorRequest(email, "New Salesperson", "SALES", "Growing the team"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var response = (await create.Content.ReadFromJsonAsync<CreateOperatorResponse>(JsonOptions))!;
        Assert.Contains("/setup-account#token=", response.SetupLink);
        Assert.True(response.ExpiresAtUtc > DateTimeOffset.UtcNow.AddHours(70));

        await using (var db = fx.CreateMigratorDbContext())
        {
            var row = await db.Database.SqlQuery<RosterProbe>($"""
                SELECT role AS "Role", status AS "Status" FROM operator.operators WHERE user_id = {response.UserId}
                """).SingleAsync();
            Assert.Equal("SALES", row.Role);
            Assert.Equal("ACTIVE", row.Status);
        }

        // The new operator appears in the roster for any role.
        var roster = await client.GetFromJsonAsync<OperatorRosterResponse>("/api/operator/operators", JsonOptions);
        Assert.Contains(roster!.Operators, o => o.UserId == response.UserId && o.Role == "SALES");

        // Existing email → 409 account_exists.
        var dup = await client.PostAsJsonAsync("/api/operator/operators", new CreateOperatorRequest(email, "Duplicate", "SUPPORT", "Duplicate email"));
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        Assert.Contains("account_exists", await dup.Content.ReadAsStringAsync());

        // SUPER_ADMIN on create → 400.
        var sa = await client.PostAsJsonAsync("/api/operator/operators", new CreateOperatorRequest($"sa.{Guid.NewGuid():N}@test.local", "SA", "SUPER_ADMIN", "No direct super admin"));
        Assert.Equal(HttpStatusCode.BadRequest, sa.StatusCode);

        // Support caller → 403.
        var support = await SeedOperatorAsync(fx, "SUPPORT");
        using var supportClient = await SignInOperatorWithMfaAsync(factory, support.Email);
        var denied = await supportClient.PostAsJsonAsync("/api/operator/operators", new CreateOperatorRequest($"x.{Guid.NewGuid():N}@test.local", "X", "SALES", "Support tries"));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    [Fact]
    public async Task SelfActions_AreForbidden()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var super = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        using var client = await SignInOperatorWithMfaAsync(factory, super.Email);

        foreach (var (path, body) in new (string, object)[]
        {
            ($"/api/operator/operators/{super.OperatorId}/role", new ChangeOperatorRoleRequest("SALES", 1, "Self demote")),
            ($"/api/operator/operators/{super.OperatorId}/disable", new OperatorStateChangeRequest(1, "Self disable")),
            ($"/api/operator/operators/{super.OperatorId}/super-admin-requests", new CreateSuperAdminRequestRequest("Self promote")),
        })
        {
            var (status, responseBody) = await PostAsync(client, path, body);
            Assert.Equal(HttpStatusCode.Forbidden, status);
            Assert.Contains("operator_self_action_forbidden", responseBody);
        }
    }

    [Fact]
    public async Task ConcurrentDemotionsOfOnlyTwoSuperAdmins_ExactlyOneWins()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();

        var actor = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var targetB = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        // Exactly two active super admins: actor and targetB.
        using var clientA = await SignInOperatorWithMfaAsync(factory, actor.Email);
        using var clientB = await SignInOperatorWithMfaAsync(factory, targetB.Email);

        // Parallel: actor demotes targetB while targetB demotes actor. Exactly one may win;
        // the loser must see last_super_admin because after the winner commits only one active super admin remains.
        var race1 = clientA.PostAsJsonAsync($"/api/operator/operators/{targetB.OperatorId}/role", new ChangeOperatorRoleRequest("SALES", 1, "Race demote B"));
        var race2 = clientB.PostAsJsonAsync($"/api/operator/operators/{actor.OperatorId}/role", new ChangeOperatorRoleRequest("SALES", 1, "Race demote actor"));
        var results = await Task.WhenAll(race1, race2);
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var loserBody = await results.First(r => r.StatusCode == HttpStatusCode.Conflict).Content.ReadAsStringAsync();
        Assert.Contains("last_super_admin", loserBody);

        await using var verify = fx.CreateMigratorDbContext();
        var activeCount = await verify.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.operators WHERE role = 'SUPER_ADMIN' AND status = 'ACTIVE'").SingleAsync();
        Assert.Equal(1, activeCount);
    }

    [Fact]
    public async Task Promotion_RequestApproveFlow_RulesEnforced()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();

        var actor = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var approver = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var target = await SeedOperatorAsync(fx, "SALES");
        using var actorClient = await SignInOperatorWithMfaAsync(factory, actor.Email);
        using var approverClient = await SignInOperatorWithMfaAsync(factory, approver.Email);
        using var targetClient = await SignInOperatorWithMfaAsync(factory, target.Email);

        // Request a promotion for the target.
        var create = await actorClient.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/super-admin-requests", new CreateSuperAdminRequestRequest("Needs admin coverage"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var request = (await create.Content.ReadFromJsonAsync<CreateSuperAdminRequestResponse>(JsonOptions))!;

        // Duplicate pending request -> 409.
        var dup = await actorClient.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/super-admin-requests", new CreateSuperAdminRequestRequest("Duplicate"));
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        // Requester cannot approve; target cannot approve.
        var selfApprove = await actorClient.PostAsJsonAsync($"/api/operator/super-admin-requests/{request.RequestId}/approve", new DecideSuperAdminRequestRequest("Self approve"));
        Assert.Equal(HttpStatusCode.Forbidden, selfApprove.StatusCode);
        var targetApprove = await targetClient.PostAsJsonAsync($"/api/operator/super-admin-requests/{request.RequestId}/approve", new DecideSuperAdminRequestRequest("Target approve"));
        Assert.Equal(HttpStatusCode.Forbidden, targetApprove.StatusCode);

        // The roster surfaces the pending request.
        var roster = await actorClient.GetFromJsonAsync<OperatorRosterResponse>("/api/operator/operators", JsonOptions);
        Assert.Contains(roster!.PendingRequests, r => r.RequestId == request.RequestId && r.TargetUserId == target.OperatorId);

        // Second super admin approves -> target becomes SUPER_ADMIN ACTIVE.
        var approve = await approverClient.PostAsJsonAsync($"/api/operator/super-admin-requests/{request.RequestId}/approve", new DecideSuperAdminRequestRequest("Approved coverage"));
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        await using (var db = fx.CreateMigratorDbContext())
        {
            var role = await db.Database.SqlQuery<string>($"SELECT role AS \"Value\" FROM operator.operators WHERE user_id = {target.OperatorId}").SingleAsync();
            Assert.Equal("SUPER_ADMIN", role);
        }

        // Approved request can no longer be approved or rejected.
        var reapprove = await approverClient.PostAsJsonAsync($"/api/operator/super-admin-requests/{request.RequestId}/approve", new DecideSuperAdminRequestRequest("Again"));
        Assert.Equal(HttpStatusCode.Conflict, reapprove.StatusCode);
        Assert.Contains("request_not_pending", await reapprove.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Promotion_ConcurrentDoubleApprove_ExactlyOneWins()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();

        var actor = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var approver1 = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var approver2 = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var target = await SeedOperatorAsync(fx, "SUPPORT");
        using var actorClient = await SignInOperatorWithMfaAsync(factory, actor.Email);
        using var client1 = await SignInOperatorWithMfaAsync(factory, approver1.Email);
        using var client2 = await SignInOperatorWithMfaAsync(factory, approver2.Email);

        var create = await actorClient.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/super-admin-requests", new CreateSuperAdminRequestRequest("Coverage"));
        var request = (await create.Content.ReadFromJsonAsync<CreateSuperAdminRequestResponse>(JsonOptions))!;

        var race1 = client1.PostAsJsonAsync($"/api/operator/super-admin-requests/{request.RequestId}/approve", new DecideSuperAdminRequestRequest("Approve 1"));
        var race2 = client2.PostAsJsonAsync($"/api/operator/super-admin-requests/{request.RequestId}/approve", new DecideSuperAdminRequestRequest("Approve 2"));
        var results = await Task.WhenAll(race1, race2);
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        await using var db = fx.CreateMigratorDbContext();
        var role = await db.Database.SqlQuery<string>($"SELECT role AS \"Value\" FROM operator.operators WHERE user_id = {target.OperatorId}").SingleAsync();
        Assert.Equal("SUPER_ADMIN", role);
        var approvedCount = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.super_admin_requests WHERE request_id = {request.RequestId} AND status = 'APPROVED'").SingleAsync();
        Assert.Equal(1, approvedCount);
    }

    [Fact]
    public async Task Promotion_ExpiredRequest_CannotBeApproved()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();

        var actor = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var approver = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var target = await SeedOperatorAsync(fx, "SALES");
        using var actorClient = await SignInOperatorWithMfaAsync(factory, actor.Email);
        using var approverClient = await SignInOperatorWithMfaAsync(factory, approver.Email);

        var create = await actorClient.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/super-admin-requests", new CreateSuperAdminRequestRequest("Coverage"));
        var request = (await create.Content.ReadFromJsonAsync<CreateSuperAdminRequestResponse>(JsonOptions))!;

        // Force expiry.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE operator.super_admin_requests SET expires_at_utc = {DateTimeOffset.UtcNow.AddMinutes(-1)}
                WHERE request_id = {request.RequestId}
                """);
        }

        var approve = await approverClient.PostAsJsonAsync($"/api/operator/super-admin-requests/{request.RequestId}/approve", new DecideSuperAdminRequestRequest("Too late"));
        Assert.Equal(HttpStatusCode.Conflict, approve.StatusCode);
        Assert.Contains("request_not_pending", await approve.Content.ReadAsStringAsync());

        await using var verify = fx.CreateMigratorDbContext();
        var role = await verify.Database.SqlQuery<string>($"SELECT role AS \"Value\" FROM operator.operators WHERE user_id = {target.OperatorId}").SingleAsync();
        Assert.Equal("SALES", role);
    }

    [Fact]
    public async Task ReenableDisabledSuperAdmin_RequiresApproval()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();

        var actor = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var target = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        using var actorClient = await SignInOperatorWithMfaAsync(factory, actor.Email);

        // Disable the target (two active super admins exist, so this is allowed).
        var disable = await actorClient.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/disable", new OperatorStateChangeRequest(1, "Offboarding check"));
        Assert.Equal(HttpStatusCode.OK, disable.StatusCode);

        // Direct re-enable of a disabled super admin -> 409 super_admin_approval_required.
        var directEnable = await actorClient.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/enable", new OperatorStateChangeRequest(2, "Direct enable"));
        Assert.Equal(HttpStatusCode.Conflict, directEnable.StatusCode);
        Assert.Contains("super_admin_approval_required", await directEnable.Content.ReadAsStringAsync());

        // Request + approve promotion while disabled -> target becomes ACTIVE SUPER_ADMIN.
        var create = await actorClient.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/super-admin-requests", new CreateSuperAdminRequestRequest("Reinstate with approval"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var request = (await create.Content.ReadFromJsonAsync<CreateSuperAdminRequestResponse>(JsonOptions))!;

        var approver = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        using var approverClient = await SignInOperatorWithMfaAsync(factory, approver.Email);
        var approve = await approverClient.PostAsJsonAsync($"/api/operator/super-admin-requests/{request.RequestId}/approve", new DecideSuperAdminRequestRequest("Reinstatement approved"));
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var row = await db.Database.SqlQuery<RosterProbe>($"""
            SELECT role AS "Role", status AS "Status" FROM operator.operators WHERE user_id = {target.OperatorId}
            """).SingleAsync();
        Assert.Equal("SUPER_ADMIN", row.Role);
        Assert.Equal("ACTIVE", row.Status);
    }

    [Fact]
    public async Task Disable_RevokesSessionsAndSetupTokens_DisabledOperatorDenied()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();

        var actor = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var sales = await SeedOperatorAsync(fx, "SALES");
        using var actorClient = await SignInOperatorWithMfaAsync(factory, actor.Email);
        using var salesClient = await SignInOperatorWithMfaAsync(factory, sales.Email);

        // Sales operator is signed in and can read the roster.
        Assert.Equal(HttpStatusCode.OK, (await salesClient.GetAsync("/api/operator/operators")).StatusCode);

        // Give the sales operator a live setup token.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO identity.account_setup_tokens (token_id, user_id, purpose, token_hash, expires_at_utc, created_at_utc)
                VALUES ({Guid.NewGuid()}, {sales.OperatorId}, 'RESET', 's50testhash', {DateTimeOffset.UtcNow.AddHours(1)}, {DateTimeOffset.UtcNow})
                """);
        }

        var disable = await actorClient.PostAsJsonAsync($"/api/operator/operators/{sales.OperatorId}/disable", new OperatorStateChangeRequest(1, "Offboarding"));
        Assert.Equal(HttpStatusCode.OK, disable.StatusCode);

        // The disabled operator's sessions are revoked, so the next request is rejected as unauthenticated.
        var after = await salesClient.GetAsync("/api/operator/operators");
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);

        await using var verify = fx.CreateMigratorDbContext();
        var liveSessions = await verify.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM identity.user_sessions WHERE user_id = {sales.OperatorId} AND revoked_at IS NULL AND retired_at IS NULL").SingleAsync();
        Assert.Equal(0, liveSessions);
        var liveTokens = await verify.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM identity.account_setup_tokens WHERE user_id = {sales.OperatorId} AND used_at_utc IS NULL AND revoked_at_utc IS NULL").SingleAsync();
        Assert.Equal(0, liveTokens);
    }

    [Fact]
    public async Task DatabaseLevel_RosterWritesDeniedForNonSuperAdmin_PromotionTriggerEnforced()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        var sales = await SeedOperatorAsync(fx, "SALES");
        var super = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var target = await SeedOperatorAsync(fx, "SUPPORT");

        await using var conn = new NpgsqlConnection(fx.OperatorConnectionString);
        await conn.OpenAsync();

        // Sales actor: INSERT and UPDATE on the roster denied at database level.
        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using var set = conn.CreateCommand();
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
            set.Parameters.AddWithValue("actor", sales.OperatorId.ToString("D"));
            await set.ExecuteNonQueryAsync();

            await using var insert = conn.CreateCommand();
            insert.Transaction = tx;
            insert.CommandText = "INSERT INTO operator.operators (user_id, display_name, role, status, created_at_utc, created_by, version) VALUES (gen_random_uuid(), 'X', 'SALES', 'ACTIVE', now(), 'x', 1)";
            var pg = await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync());
            Assert.Equal("42501", pg.SqlState);
            await tx.RollbackAsync();
        }

        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using var set = conn.CreateCommand();
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
            set.Parameters.AddWithValue("actor", sales.OperatorId.ToString("D"));
            await set.ExecuteNonQueryAsync();

            await using var update = conn.CreateCommand();
            update.Transaction = tx;
            update.CommandText = "UPDATE operator.operators SET display_name = 'Hacked' WHERE user_id = @target";
            update.Parameters.AddWithValue("target", target.OperatorId);
            var pg = await Assert.ThrowsAsync<PostgresException>(() => update.ExecuteNonQueryAsync());
            Assert.Equal("42501", pg.SqlState);
            await tx.RollbackAsync();
        }

        // Super admin actor: direct UPDATE to SUPER_ADMIN without an approved same-transaction request must fail.
        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using var set = conn.CreateCommand();
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
            set.Parameters.AddWithValue("actor", super.OperatorId.ToString("D"));
            await set.ExecuteNonQueryAsync();

            await using var update = conn.CreateCommand();
            update.Transaction = tx;
            update.CommandText = "UPDATE operator.operators SET role = 'SUPER_ADMIN' WHERE user_id = @target";
            update.Parameters.AddWithValue("target", target.OperatorId);
            var pg = await Assert.ThrowsAsync<PostgresException>(() => update.ExecuteNonQueryAsync());
            Assert.Equal("P0001", pg.SqlState);
            await tx.RollbackAsync();
        }

        // Super admin actor: non-role update on a granted column (version) is allowed.
        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using var set = conn.CreateCommand();
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
            set.Parameters.AddWithValue("actor", super.OperatorId.ToString("D"));
            await set.ExecuteNonQueryAsync();

            await using var update = conn.CreateCommand();
            update.Transaction = tx;
            update.CommandText = "UPDATE operator.operators SET version = version + 1 WHERE user_id = @target";
            update.Parameters.AddWithValue("target", target.OperatorId);
            Assert.Equal(1, await update.ExecuteNonQueryAsync());
            await tx.RollbackAsync();
        }
    }

    [Fact]
    public async Task DatabaseLevel_RequestPoliciesEnforcedUnderOperatorRole()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        var super = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var other = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var target = await SeedOperatorAsync(fx, "SALES");

        // Seed one pending request by `other` for target directly as migrator.
        var requestId = Guid.NewGuid();
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO operator.super_admin_requests
                  (request_id, target_user_id, requested_by_user_id, reason, status, created_at_utc, expires_at_utc, version)
                VALUES
                  ({requestId}, {target.OperatorId}, {other.OperatorId}, 'Seeded', 'PENDING', {DateTimeOffset.UtcNow}, {DateTimeOffset.UtcNow.AddDays(7)}, 1)
                """);
        }

        await using var conn = new NpgsqlConnection(fx.OperatorConnectionString);
        await conn.OpenAsync();

        async Task<NpgsqlCommand> InActorTx(NpgsqlTransaction tx, string sql)
        {
            var set = conn.CreateCommand();
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
            set.Parameters.AddWithValue("actor", super.OperatorId.ToString("D"));
            await set.ExecuteNonQueryAsync();
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            return cmd;
        }

        // insert with requested_by <> actor -> denied
        await using (var tx = await conn.BeginTransactionAsync())
        {
            var cmd = await InActorTx(tx, """
                INSERT INTO operator.super_admin_requests
                  (request_id, target_user_id, requested_by_user_id, reason, status, created_at_utc, expires_at_utc, version)
                VALUES (gen_random_uuid(), @t, @other, 'Forged requester', 'PENDING', now(), now() + interval '7 days', 1)
                """);
            cmd.Parameters.AddWithValue("t", target.OperatorId);
            cmd.Parameters.AddWithValue("other", other.OperatorId);
            var pg = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal("42501", pg.SqlState);
            await tx.RollbackAsync();
        }

        // insert already-APPROVED -> denied
        await using (var tx = await conn.BeginTransactionAsync())
        {
            var cmd = await InActorTx(tx, """
                INSERT INTO operator.super_admin_requests
                  (request_id, target_user_id, requested_by_user_id, reason, status, created_at_utc, expires_at_utc, decided_by_user_id, decided_at_utc, version)
                VALUES (gen_random_uuid(), @t, @me, 'Pre-approved', 'APPROVED', now(), now() + interval '7 days', @me, now(), 1)
                """);
            cmd.Parameters.AddWithValue("t", target.OperatorId);
            cmd.Parameters.AddWithValue("me", super.OperatorId);
            var pg = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal("42501", pg.SqlState);
            await tx.RollbackAsync();
        }

        // update setting decided_by to another operator -> denied
        await using (var tx = await conn.BeginTransactionAsync())
        {
            var cmd = await InActorTx(tx, "UPDATE operator.super_admin_requests SET status = 'APPROVED', decided_by_user_id = @other, decided_at_utc = now() WHERE request_id = @r");
            cmd.Parameters.AddWithValue("other", other.OperatorId);
            cmd.Parameters.AddWithValue("r", requestId);
            var pg = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal("42501", pg.SqlState);
            await tx.RollbackAsync();
        }

        // direct approve of an EXPIRED request then promote in the same transaction -> promotion raises
        // (separate target: the partial unique index allows only one PENDING row per target)
        var expiredTarget = await SeedOperatorAsync(fx, "SUPPORT");
        var expiredId = Guid.NewGuid();
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO operator.super_admin_requests
                  (request_id, target_user_id, requested_by_user_id, reason, status, created_at_utc, expires_at_utc, version)
                VALUES
                  ({expiredId}, {expiredTarget.OperatorId}, {other.OperatorId}, 'Expired seeded', 'PENDING', {DateTimeOffset.UtcNow.AddDays(-8)}, {DateTimeOffset.UtcNow.AddDays(-1)}, 1)
                """);
        }

        await using (var tx = await conn.BeginTransactionAsync())
        {
            // The seeded expired request is still PENDING (never swept): the UPDATE reaches it,
            // but the trigger must reject the promotion because expires_at_utc <= decided_at_utc.
            var cmd = await InActorTx(tx, "UPDATE operator.super_admin_requests SET status = 'APPROVED', decided_by_user_id = @me, decided_at_utc = now() WHERE request_id = @r");
            cmd.Parameters.AddWithValue("me", super.OperatorId);
            cmd.Parameters.AddWithValue("r", expiredId);
            Assert.Equal(1, await cmd.ExecuteNonQueryAsync());

            await using var promote = conn.CreateCommand();
            promote.Transaction = tx;
            promote.CommandText = "UPDATE operator.operators SET role = 'SUPER_ADMIN' WHERE user_id = @t";
            promote.Parameters.AddWithValue("t", expiredTarget.OperatorId);
            var pg = await Assert.ThrowsAsync<PostgresException>(() => promote.ExecuteNonQueryAsync());
            Assert.Equal("P0001", pg.SqlState);
            await tx.RollbackAsync();
        }
    }

    [Fact]
    public async Task ExpiredRequest_IsSweptAndANewRequestSucceeds()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();

        var actor = await SeedOperatorAsync(fx, "SUPER_ADMIN");
        var target = await SeedOperatorAsync(fx, "SALES");
        using var client = await SignInOperatorWithMfaAsync(factory, actor.Email);

        var first = await client.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/super-admin-requests", new CreateSuperAdminRequestRequest("First"));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstBody = (await first.Content.ReadFromJsonAsync<CreateSuperAdminRequestResponse>(JsonOptions))!;

        // Force expiry of the first request.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE operator.super_admin_requests SET expires_at_utc = {DateTimeOffset.UtcNow.AddMinutes(-1)}
                WHERE request_id = {firstBody.RequestId}
                """);
        }

        // The roster no longer lists it as pending.
        var roster = await client.GetFromJsonAsync<OperatorRosterResponse>("/api/operator/operators", JsonOptions);
        Assert.DoesNotContain(roster!.PendingRequests, r => r.RequestId == firstBody.RequestId);

        // A new request for the same target succeeds, and the old row is EXPIRED.
        var second = await client.PostAsJsonAsync($"/api/operator/operators/{target.OperatorId}/super-admin-requests", new CreateSuperAdminRequestRequest("After expiry"));
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        await using var verify = fx.CreateMigratorDbContext();
        var oldStatus = await verify.Database.SqlQuery<string>($"SELECT status AS \"Value\" FROM operator.super_admin_requests WHERE request_id = {firstBody.RequestId}").SingleAsync();
        Assert.Equal("EXPIRED", oldStatus);
    }

    [Fact]
    public async Task M61_DownUpUp_KeepsSchemaConsistent()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        // Down to M60: role column, requests table, function, trigger, policies gone.
        await MigrateToAsync(fx, "M60_OperatorUserActions");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT
                    (SELECT count(*)::int FROM information_schema.columns
                     WHERE table_schema = 'operator' AND table_name = 'operators' AND column_name = 'role') AS role_column,
                    (SELECT count(*)::int FROM information_schema.tables
                     WHERE table_schema = 'operator' AND table_name = 'super_admin_requests') AS requests_table,
                    (SELECT count(*)::int FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace
                     WHERE n.nspname = 'operator' AND p.proname = 'current_operator_role') AS role_function
                """;
            await using var reader = await cmd.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(0, reader.GetInt32(0));
            Assert.Equal(0, reader.GetInt32(1));
            Assert.Equal(0, reader.GetInt32(2));
        }

        // Up, down, up again.
        await MigrateToAsync(fx, "M61_OperatorRoles");
        await MigrateToAsync(fx, "M60_OperatorUserActions");
        await MigrateToAsync(fx, "M61_OperatorRoles");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT
                    (SELECT count(*)::int FROM information_schema.columns
                     WHERE table_schema = 'operator' AND table_name = 'operators' AND column_name = 'role') AS role_column,
                    (SELECT count(*)::int FROM information_schema.tables
                     WHERE table_schema = 'operator' AND table_name = 'super_admin_requests') AS requests_table,
                    (SELECT count(*)::int FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace
                     WHERE n.nspname = 'operator' AND p.proname = 'current_operator_role') AS role_function,
                    (SELECT count(*)::int FROM pg_policies
                     WHERE schemaname = 'operator' AND tablename = 'operators') AS operator_policies
                """;
            await using var reader = await cmd.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(1, reader.GetInt32(0));
            Assert.Equal(1, reader.GetInt32(1));
            Assert.Equal(1, reader.GetInt32(2));
            Assert.True(reader.GetInt32(3) >= 2, "roster SELECT + INSERT/UPDATE policies present");
        }

        await MigrateToAsync(fx, null);
    }

    private static async Task MigrateToAsync(PostgresTestDatabaseFixture fx, string? target)
    {
        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync(target);
    }

    private sealed record RosterProbe(string Role, string Status);
}
