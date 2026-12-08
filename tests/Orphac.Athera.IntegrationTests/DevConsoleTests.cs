using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orphac.Athera.Api.Cli;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.IntegrationTests;

public sealed class DevConsoleTests
{
    private const string Password = "Pass!word1234";
    private const string CreatedPassword = "Created!Pass123";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record World(
        Guid OperatorId,
        string OperatorEmail,
        Guid AdminId,
        string AdminEmail,
        Guid TesterId,
        string TesterEmail,
        Guid InviteeId,
        string InviteeEmail,
        string InvitationToken);

    [Fact]
    public async Task DevConsole_RoutesAbsentWhenFlagOffOrOutsideDevelopment()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        using var enabledFactory = fx.CreateDevConsoleApiFactory();
        var enabledEndpoints = enabledFactory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        Assert.Contains(enabledEndpoints, endpoint => endpoint.RoutePattern.RawText == "/api/dev-admin/workspaces");

        using var testingFactory = fx.CreateApiFactory();
        AssertDevConsoleRoutesAbsent(testingFactory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await testingFactory.CreateClient().GetAsync("/api/dev-admin/workspaces")).StatusCode);

        using var flagOffFactory = fx.CreateDevConsoleApiFactory(enabled: false);
        AssertDevConsoleRoutesAbsent(flagOffFactory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await flagOffFactory.CreateClient().GetAsync("/api/dev-admin/workspaces")).StatusCode);

        using var productionFactory = fx.CreateDevConsoleApiFactory(enabled: true, environment: "Production");
        AssertDevConsoleRoutesAbsent(productionFactory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await productionFactory.CreateClient().GetAsync("/api/dev-admin/workspaces")).StatusCode);
    }

    [Fact]
    public async Task DevConsole_OrdinaryAdminCsrfAndRecentProofAreDenied()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateDevConsoleApiFactory();
        var world = await SeedWorldAsync(factory, fx);

        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/dev-admin/workspaces")).StatusCode);

        using var admin = await TestAuthFlow.SignInAsync(factory, world.AdminEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(admin, Password);
        var adminGet = await admin.GetAsync("/api/dev-admin/workspaces");
        Assert.Equal(HttpStatusCode.Forbidden, adminGet.StatusCode);
        Assert.Contains("dev_console_forbidden", await adminGet.Content.ReadAsStringAsync());
        var adminPost = await admin.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/subscription",
            new UpdateDevSubscriptionRequest(false));
        Assert.Equal(HttpStatusCode.Forbidden, adminPost.StatusCode);

        using var operatorClient = await TestAuthFlow.SignInAsync(factory, world.OperatorEmail, Password);
        var me = await operatorClient.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me", JsonOptions);
        Assert.True(me!.CanUseDevConsole);
        var csrf = operatorClient.DefaultRequestHeaders.GetValues("X-CSRF-Token").Single();
        operatorClient.DefaultRequestHeaders.Remove("X-CSRF-Token");
        Assert.Equal(HttpStatusCode.Forbidden, (await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/subscription",
            new UpdateDevSubscriptionRequest(false))).StatusCode);

        operatorClient.DefaultRequestHeaders.Add("X-CSRF-Token", csrf);
        var notSteppedUp = await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/subscription",
            new UpdateDevSubscriptionRequest(false));
        Assert.Equal(HttpStatusCode.Forbidden, notSteppedUp.StatusCode);
        Assert.Contains("step_up_required", await notSteppedUp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DevConsole_ProvisionsExactEntityUserAndRejectsInvalidSensitiveAndDuplicateWithoutSideEffects()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateDevConsoleApiFactory();
        var world = await SeedWorldAsync(factory, fx);
        using var operatorClient = await TestAuthFlow.SignInAsync(factory, world.OperatorEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(operatorClient, Password);

        var list = await operatorClient.GetFromJsonAsync<DevConsoleWorkspacesResponse>("/api/dev-admin/workspaces", JsonOptions);
        Assert.NotNull(list);
        Assert.Equal(2, list!.Workspaces.Count);
        Assert.All(list.Workspaces, w => Assert.True(w.SubscriptionActive));
        Assert.DoesNotContain(list.RoleTemplates, t => t is RoleTemplates.EntityAdmin or RoleTemplates.EntityApprover or RoleTemplates.FinanceOfficer);

        await using (var beforeDb = fx.CreateMigratorDbContext())
        {
            var userCountBefore = await beforeDb.Users.CountAsync();

            var invalidAlias = await operatorClient.PostAsJsonAsync(
                $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
                new CreateDevUserRequest("1bad", "Bad Alias", CreatedPassword, RoleTemplates.ProcurementOfficer));
            Assert.Equal(HttpStatusCode.BadRequest, invalidAlias.StatusCode);

            var sensitive = await operatorClient.PostAsJsonAsync(
                $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
                new CreateDevUserRequest("alpha", "Alpha Tester", CreatedPassword, RoleTemplates.EntityAdmin));
            Assert.Equal(HttpStatusCode.BadRequest, sensitive.StatusCode);
            Assert.Equal(userCountBefore, await beforeDb.Users.CountAsync());
        }

        var create = await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
            new CreateDevUserRequest("alpha", "Alpha Tester", CreatedPassword, RoleTemplates.ProcurementOfficer));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<CreateDevUserResponse>(JsonOptions);
        Assert.Equal("qa.nusa.alpha@demo.athera.local", created!.Email);
        Assert.DoesNotContain(CreatedPassword, await create.Content.ReadAsStringAsync());

        using var tester = await TestAuthFlow.SignInAsync(factory, created.Email, CreatedPassword);
        var workspaces = await tester.GetFromJsonAsync<WorkspacesResponse>("/api/workspaces", JsonOptions);
        var tenant = Assert.Single(workspaces!.Tenants);
        Assert.Equal(DemoDataSeeder.TenantNusaId, tenant.TenantId);
        var entity = Assert.Single(tenant.Entities);
        Assert.Equal(DemoDataSeeder.EntityNusaJakartaId, entity.LegalEntityId);
        Assert.Equal(HttpStatusCode.OK, (await tester.GetAsync(
            $"/api/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await tester.GetAsync(
            $"/api/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaSurabayaId}")).StatusCode);

        var duplicate = await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
            new CreateDevUserRequest("alpha", "Alpha Again", CreatedPassword, RoleTemplates.ProcurementOfficer));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var concurrentCreates = await Task.WhenAll(
            operatorClient.PostAsJsonAsync(
                $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
                new CreateDevUserRequest("beta", "Beta One", CreatedPassword, RoleTemplates.ProcurementOfficer)),
            operatorClient.PostAsJsonAsync(
                $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
                new CreateDevUserRequest("beta", "Beta Two", CreatedPassword, RoleTemplates.ProcurementOfficer)));
        Assert.Equal(
            new[] { HttpStatusCode.Created, HttpStatusCode.Conflict },
            concurrentCreates.Select(r => r.StatusCode).OrderBy(x => x).ToArray());

        await using var finalDb = fx.CreateMigratorDbContext();
        Assert.Equal(1, await finalDb.Users.CountAsync(u => u.Email == created.Email));
        var betaEmail = "qa.nusa.beta@demo.athera.local";
        var betaId = await finalDb.Users.Where(u => u.Email == betaEmail).Select(u => u.Id).SingleAsync();
        Assert.Equal(
            RoleTemplates.GetPermissions(RoleTemplates.ProcurementOfficer).Count,
            await finalDb.EntityAccessGrants.CountAsync(g => g.UserId == betaId && g.Status == GrantStatuses.Active));
        Assert.Equal(1, await finalDb.TenantMemberships.CountAsync(m => m.UserId == created.UserId && m.TenantId == DemoDataSeeder.TenantNusaId));
        Assert.True(await finalDb.EntityAccessGrants.AnyAsync(g => g.UserId == created.UserId && g.LegalEntityId == DemoDataSeeder.EntityNusaJakartaId));
        Assert.False(await finalDb.EntityAccessGrants.AnyAsync(g => g.UserId == created.UserId && g.LegalEntityId == DemoDataSeeder.EntityNusaSurabayaId));
    }

    [Fact]
    public async Task DevConsole_PauseBlocksExistingAccessAndInvitationWhileResumeRestoresGrants()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateDevConsoleApiFactory();
        var world = await SeedWorldAsync(factory, fx);
        using var operatorClient = await TestAuthFlow.SignInAsync(factory, world.OperatorEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(operatorClient, Password);
        using var tester = await TestAuthFlow.SignInAsync(factory, world.TesterEmail, Password);
        using var invitee = await TestAuthFlow.SignInAsync(factory, world.InviteeEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(invitee, Password);

        var before = await tester.GetFromJsonAsync<WorkspacesResponse>("/api/workspaces", JsonOptions);
        Assert.Equal(2, before!.Tenants.Count);

        var pause = await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/subscription",
            new UpdateDevSubscriptionRequest(false));
        Assert.Equal(HttpStatusCode.OK, pause.StatusCode);
        Assert.False((await pause.Content.ReadFromJsonAsync<DevSubscriptionResponse>(JsonOptions))!.Active);

        var pausedWorkspaces = await tester.GetFromJsonAsync<WorkspacesResponse>("/api/workspaces", JsonOptions);
        var remaining = Assert.Single(pausedWorkspaces!.Tenants);
        Assert.Equal(DemoDataSeeder.TenantSamudraId, remaining.TenantId);
        Assert.Equal(HttpStatusCode.NotFound, (await tester.GetAsync(
            $"/api/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}")).StatusCode);

        var acceptPaused = await invitee.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(world.InvitationToken));
        Assert.Equal(HttpStatusCode.NotFound, acceptPaused.StatusCode);

        var blockedCreate = await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
            new CreateDevUserRequest("paused", "Paused Tester", CreatedPassword, RoleTemplates.ProcurementOfficer));
        Assert.Equal(HttpStatusCode.Conflict, blockedCreate.StatusCode);
        Assert.Contains("subscription_paused", await blockedCreate.Content.ReadAsStringAsync());

        var resume = await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/subscription",
            new UpdateDevSubscriptionRequest(true));
        Assert.Equal(HttpStatusCode.OK, resume.StatusCode);

        var restored = await tester.GetFromJsonAsync<WorkspacesResponse>("/api/workspaces", JsonOptions);
        Assert.Equal(2, restored!.Tenants.Count);
        Assert.Equal(HttpStatusCode.OK, (await tester.GetAsync(
            $"/api/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}")).StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var grantCount = await db.EntityAccessGrants.CountAsync(g =>
            g.TenantId == DemoDataSeeder.TenantNusaId
            && g.LegalEntityId == DemoDataSeeder.EntityNusaJakartaId
            && g.UserId == world.TesterId
            && g.Status == GrantStatuses.Active);
        Assert.Equal(1, grantCount);
        Assert.Equal(2, await db.AuditEvents.CountAsync(e => e.EventType == "DEV_WORKSPACE_SUBSCRIPTION_CHANGED"));
    }

    [Fact]
    public async Task DevConsole_WrongTargetsInactiveMembershipAndRlsContextDenyWrites()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateDevConsoleApiFactory();
        var world = await SeedWorldAsync(factory, fx);
        using var operatorClient = await TestAuthFlow.SignInAsync(factory, world.OperatorEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(operatorClient, Password);

        Assert.Equal(HttpStatusCode.NotFound, (await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{Guid.NewGuid()}/subscription",
            new UpdateDevSubscriptionRequest(false))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntitySamudraBandungId}/users",
            new CreateDevUserRequest("wrong", "Wrong Pair", CreatedPassword, RoleTemplates.ProcurementOfficer))).StatusCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var membership = await db.TenantMemberships.SingleAsync(m => m.TenantId == DemoDataSeeder.TenantSamudraId && m.UserId == world.OperatorId);
            membership.Suspend(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound, (await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantSamudraId}/subscription",
            new UpdateDevSubscriptionRequest(false))).StatusCode);

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        async Task<int> TryUpdateAsync(string? tenant, string? actor)
        {
            await using var set = conn.CreateCommand();
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.tenant_id', @tenant, true), set_config('app.actor_user_id', @actor, true)";
            set.Parameters.AddWithValue("tenant", tenant ?? string.Empty);
            set.Parameters.AddWithValue("actor", actor ?? string.Empty);
            await set.ExecuteNonQueryAsync();

            await using var update = conn.CreateCommand();
            update.Transaction = tx;
            update.CommandText = "UPDATE platform.tenants SET dev_subscription_paused = true WHERE tenant_id = @tid";
            update.Parameters.AddWithValue("tid", DemoDataSeeder.TenantNusaId);
            return await update.ExecuteNonQueryAsync();
        }

        Assert.Equal(0, await TryUpdateAsync(null, world.OperatorId.ToString("D")));
        Assert.Equal(0, await TryUpdateAsync(DemoDataSeeder.TenantSamudraId.ToString("D"), world.OperatorId.ToString("D")));
        Assert.Equal(0, await TryUpdateAsync(DemoDataSeeder.TenantNusaId.ToString("D"), world.AdminId.ToString("D")));
        Assert.Equal(1, await TryUpdateAsync(DemoDataSeeder.TenantNusaId.ToString("D"), world.OperatorId.ToString("D")));

        await using var forbiddenColumn = conn.CreateCommand();
        forbiddenColumn.Transaction = tx;
        forbiddenColumn.CommandText = "UPDATE platform.tenants SET name = 'Tampered' WHERE tenant_id = @tid";
        forbiddenColumn.Parameters.AddWithValue("tid", DemoDataSeeder.TenantNusaId);
        var pg = await Assert.ThrowsAsync<PostgresException>(() => forbiddenColumn.ExecuteNonQueryAsync());
        Assert.Equal("42501", pg.SqlState);
        await tx.RollbackAsync();
    }

    private static void AssertDevConsoleRoutesAbsent(WebApplicationFactory<Program> factory)
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        Assert.DoesNotContain(endpoints, endpoint => endpoint.DisplayName?.Contains("/api/dev-admin", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task DevConsole_CreateUser_BlockedWhenSeatLimitReached()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateDevConsoleApiFactory();
        var world = await SeedWorldAsync(factory, fx);
        using var operatorClient = await TestAuthFlow.SignInAsync(factory, world.OperatorEmail, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(operatorClient, Password);

        // Unlimited by default: creation works.
        var unlimited = await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
            new CreateDevUserRequest("seatfree", "Seat Free", CreatedPassword, RoleTemplates.ProcurementOfficer));
        Assert.Equal(HttpStatusCode.Created, unlimited.StatusCode);

        // Clamp the seat limit below current usage: lowering removes nobody but blocks new seats.
        await using (var db = fx.CreateMigratorDbContext())
        {
            var activeCount = await db.TenantMemberships.CountAsync(m => m.TenantId == DemoDataSeeder.TenantNusaId && m.Status == "ACTIVE");
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE platform.tenants SET seat_limit = {activeCount} WHERE tenant_id = {DemoDataSeeder.TenantNusaId}");
        }

        var blocked = await operatorClient.PostAsJsonAsync(
            $"/api/dev-admin/workspaces/{DemoDataSeeder.TenantNusaId}/entities/{DemoDataSeeder.EntityNusaJakartaId}/users",
            new CreateDevUserRequest("seatfull", "Seat Full", CreatedPassword, RoleTemplates.ProcurementOfficer));
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("seat_limit_reached", await blocked.Content.ReadAsStringAsync());

        await using var verify = fx.CreateMigratorDbContext();
        Assert.Equal(0, await verify.Users.CountAsync(u => u.Email == "qa.nusa.seatfull@demo.athera.local"));
    }

    private static async Task<World> SeedWorldAsync(
        WebApplicationFactory<Program> factory,
        PostgresTestDatabaseFixture fx)
    {
        var operatorId = DevConsole.OperatorUserId;
        var adminId = Guid.NewGuid();
        var testerId = Guid.NewGuid();
        var inviteeId = Guid.NewGuid();
        const string operatorEmail = DevConsole.OperatorEmail;
        const string adminEmail = "admin.devconsole@test.local";
        const string testerEmail = "tester.devconsole@test.local";
        const string inviteeEmail = "invitee.devconsole@test.local";

        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var (id, email) in new[]
            {
                (operatorId, operatorEmail),
                (adminId, adminEmail),
                (testerId, testerEmail),
                (inviteeId, inviteeEmail)
            })
            {
                var result = await users.CreateAsync(new ApplicationUser
                {
                    Id = id,
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                }, Password);
                Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        await using var db = fx.CreateMigratorDbContext();
        db.UserAccounts.AddRange(
            UserAccount.Create(operatorId, "Dev Operator", "id-ID", now),
            UserAccount.Create(adminId, "Dev Console Admin", "id-ID", now),
            UserAccount.Create(testerId, "Dev Console Tester", "id-ID", now),
            UserAccount.Create(inviteeId, inviteeEmail, "id-ID", now));
        db.Tenants.AddRange(
            Tenant.Create(DemoDataSeeder.TenantNusaId, "NUSA", "PT Nusantara Niaga Utama", now),
            Tenant.Create(DemoDataSeeder.TenantSamudraId, "SMDR", "CV Samudra Teknik Mandiri", now));
        db.LegalEntities.AddRange(
            LegalEntity.Create(DemoDataSeeder.EntityNusaJakartaId, DemoDataSeeder.TenantNusaId, "NUSA-JKT", "PT Nusantara Distribusi Jakarta", null, "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(DemoDataSeeder.EntityNusaSurabayaId, DemoDataSeeder.TenantNusaId, "NUSA-SBY", "PT Nusantara Niaga Surabaya", null, "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(DemoDataSeeder.EntitySamudraBandungId, DemoDataSeeder.TenantSamudraId, "SMDR-BDG", "CV Samudra Teknik Bandung", null, "IDR", "ID", "Asia/Jakarta", now));

        foreach (var userId in new[] { operatorId, testerId })
        {
            db.TenantMemberships.AddRange(
                TenantMembership.Create(Guid.NewGuid(), DemoDataSeeder.TenantNusaId, userId, now),
                TenantMembership.Create(Guid.NewGuid(), DemoDataSeeder.TenantSamudraId, userId, now));
        }

        db.TenantMemberships.Add(TenantMembership.Create(Guid.NewGuid(), DemoDataSeeder.TenantNusaId, adminId, now));
        db.EntityAccessGrants.AddRange(
            EntityAccessGrant.Create(Guid.NewGuid(), DemoDataSeeder.TenantNusaId, DemoDataSeeder.EntityNusaJakartaId, testerId, PermissionCodes.WorkspaceView, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), DemoDataSeeder.TenantSamudraId, DemoDataSeeder.EntitySamudraBandungId, testerId, PermissionCodes.WorkspaceView, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), DemoDataSeeder.TenantNusaId, DemoDataSeeder.EntityNusaJakartaId, adminId, PermissionCodes.WorkspaceView, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), DemoDataSeeder.TenantNusaId, DemoDataSeeder.EntityNusaJakartaId, adminId, PermissionCodes.AdminManage, now, null, now));

        var (invitation, rawToken) = UserInvitation.Create(
            Guid.NewGuid(),
            DemoDataSeeder.TenantNusaId,
            DemoDataSeeder.EntityNusaJakartaId,
            inviteeEmail,
            RoleTemplates.ProcurementOfficer,
            adminId,
            now.AddDays(2),
            now);
        db.UserInvitations.Add(invitation);
        await db.SaveChangesAsync();

        return new World(operatorId, operatorEmail, adminId, adminEmail, testerId, testerEmail, inviteeId, inviteeEmail, rawToken);
    }
}
