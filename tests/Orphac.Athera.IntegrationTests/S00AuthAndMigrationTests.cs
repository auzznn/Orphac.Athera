using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;

namespace Orphac.Athera.IntegrationTests;

public sealed class S00AuthAndMigrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task S00_PG_01_MigrationUpDownUpRoundTripSucceeds()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync("0");

        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var countCmd = conn.CreateCommand();
            countCmd.CommandText = "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'identity' AND table_name <> '__ef_migrations_history';";
            var remaining = Convert.ToInt64(await countCmd.ExecuteScalarAsync());
            Assert.Equal(0L, remaining);
        }

        await db.Database.MigrateAsync("20261117173251_M00_InitialIdentityFoundation");

        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var countCmd = conn.CreateCommand();
            countCmd.CommandText = "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'identity' AND table_name <> '__ef_migrations_history';";
            var restored = Convert.ToInt64(await countCmd.ExecuteScalarAsync());
            Assert.Equal(8L, restored);
        }
    }

    [Fact]
    public async Task S00_PG_02_RuntimeRoleLacksSuperuserBypassAndTableOwnership()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();

        await using (var roleCmd = conn.CreateCommand())
        {
            roleCmd.CommandText = """
                SELECT rolsuper, rolbypassrls, rolcreatedb, rolcreaterole
                FROM pg_roles
                WHERE rolname = current_user;
                """;
            await using var reader = await roleCmd.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.False(reader.GetBoolean(0));
            Assert.False(reader.GetBoolean(1));
            Assert.False(reader.GetBoolean(2));
            Assert.False(reader.GetBoolean(3));
        }

        await using var ownerCmd = conn.CreateCommand();
        ownerCmd.CommandText = """
            SELECT count(*)
            FROM pg_tables
            WHERE schemaname = 'identity' AND tableowner = current_user;
            """;
        var ownedCount = Convert.ToInt64(await ownerCmd.ExecuteScalarAsync());
        Assert.Equal(0L, ownedCount);
    }

    [Fact]
    public async Task S00_API_01_HealthEndpointVerifiesPostgreSqlAsRuntimeRole()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        using var factory = fx.CreateApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<HealthResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
    }

    [Fact]
    public async Task S00_API_02_04_05_CsrfLoginMeAndLogoutEndToEnd()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("rina.utami@demo.athera.local", "Rina Utami", "AtheraDemo!2026");

        using var factory = fx.CreateApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        // Unauthenticated /api/auth/me returns 401 JSON (never redirect)
        var unauth = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        // Fallback authorization policy: unmapped routes require authentication
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/definitely-not-mapped")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/openapi/v1.json")).StatusCode);

        // Missing CSRF token on login fails with 403
        var missingCsrf = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, user.Password, false));
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrf.StatusCode);

        // Fetch CSRF token
        var csrfRes = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        Assert.NotNull(csrfRes);
        Assert.False(string.IsNullOrWhiteSpace(csrfRes.RequestToken));

        // Login with bad origin fails 403
        using (var badOriginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(user.Email, user.Password, false))
        })
        {
            badOriginReq.Headers.Add(csrfRes.HeaderName, csrfRes.RequestToken);
            badOriginReq.Headers.Add("Origin", "https://attacker.invalid");
            var badOriginRes = await client.SendAsync(badOriginReq);
            Assert.Equal(HttpStatusCode.Forbidden, badOriginRes.StatusCode);
        }

        // Valid login succeeds and returns rotated CSRF token + session cookie
        string rotatedCsrf;
        using (var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(user.Email, user.Password, false))
        })
        {
            loginReq.Headers.Add(csrfRes.HeaderName, csrfRes.RequestToken);
            var loginRes = await client.SendAsync(loginReq);
            Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
            var session = await loginRes.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
            Assert.NotNull(session);
            Assert.Equal(user.UserId, session.User.UserId);
            Assert.Equal("Rina Utami", session.User.DisplayName);
            rotatedCsrf = session.CsrfToken;
            Assert.False(string.IsNullOrWhiteSpace(rotatedCsrf));
        }

        // Authenticated /api/auth/me reads PostgreSQL user account and enforces no-store cache headers
        var meRes = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        Assert.True(meRes.Headers.CacheControl?.NoStore);
        var me = await meRes.Content.ReadFromJsonAsync<CurrentUserResponse>(JsonOptions);
        Assert.NotNull(me);
        Assert.Equal("Rina Utami", me.DisplayName);
        Assert.NotNull(me.LastSignedInAtUtc);

        // Authenticated callers reach routing: unmapped routes 404, OpenAPI is not served outside Development
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/definitely-not-mapped")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/openapi/v1.json")).StatusCode);

        // Logout with rotated CSRF clears session
        using (var logoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout"))
        {
            logoutReq.Headers.Add("X-CSRF-Token", rotatedCsrf);
            var logoutRes = await client.SendAsync(logoutReq);
            Assert.Equal(HttpStatusCode.OK, logoutRes.StatusCode);
        }

        var postLogoutMe = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, postLogoutMe.StatusCode);
    }

    [Fact]
    public async Task S00_API_03_LoginFailuresAreGenericAndDoNotMutateIdentityLockout()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var active = await fx.CreateTestUserAsync("active@demo.athera.local", "Active User", "AtheraDemo!2026");
        var inactive = await fx.CreateTestUserAsync(
            "inactive@demo.athera.local", "Inactive User", "AtheraDemo!2026", isActive: false);
        var adminLocked = await fx.CreateTestUserAsync(
            "locked@demo.athera.local", "Locked User", "AtheraDemo!2026");

        using var factory = fx.CreateApiFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var lockedUser = await userManager.FindByIdAsync(adminLocked.UserId.ToString());
            Assert.NotNull(lockedUser);
            Assert.True((await userManager.SetLockoutEndDateAsync(
                lockedUser,
                DateTimeOffset.UtcNow.AddMinutes(15))).Succeeded);
        }

        using var client = factory.CreateClient();

        var csrf = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        Assert.NotNull(csrf);

        var unknownProblem = await SendFailedLoginAsync(
            client, csrf, "unknown@demo.athera.local", "WrongPassword!99");
        var wrongPasswordProblem = await SendFailedLoginAsync(
            client, csrf, active.Email, "WrongPassword!99");
        var inactiveProblem = await SendFailedLoginAsync(
            client, csrf, inactive.Email, inactive.Password);
        var adminLockedProblem = await SendFailedLoginAsync(
            client, csrf, adminLocked.Email, adminLocked.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, unknownProblem.Status);
        Assert.Equal("Invalid credentials", unknownProblem.Title);
        Assert.Equal(
            "The email or password is incorrect, or sign-in is temporarily paused after repeated attempts. Wait a few minutes and try again.",
            unknownProblem.Detail);
        Assert.Equal("invalid_credentials", unknownProblem.ErrorCode);
        Assert.Equal(unknownProblem, wrongPasswordProblem);
        Assert.Equal(unknownProblem, inactiveProblem);
        Assert.Equal(unknownProblem, adminLockedProblem);

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var activeUser = await userManager.FindByIdAsync(active.UserId.ToString());
            var lockedUser = await userManager.FindByIdAsync(adminLocked.UserId.ToString());
            Assert.NotNull(activeUser);
            Assert.Equal(0, activeUser.AccessFailedCount);
            Assert.Null(activeUser.LockoutEnd);
            Assert.NotNull(lockedUser);
            Assert.Equal(0, lockedUser.AccessFailedCount);
            Assert.True(lockedUser.LockoutEnd is { } lockoutEnd && lockoutEnd > DateTimeOffset.UtcNow);
        }

        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(0, await db.Database.SqlQuery<int>($"""
            SELECT count(*)::int AS "Value"
            FROM identity.login_throttles
            WHERE user_id = {inactive.UserId}
            """).SingleAsync());
    }

    [Fact]
    public async Task S00_API_03b_AccountThrottleDoesNotKillExistingSessionsAndClearsOnSuccess()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("throttle@demo.athera.local", "Throttle User", "AtheraDemo!2026");

        using var factory = fx.CreateApiFactory();
        using var existingSessionClient = factory.CreateClient();
        using var loginClient = factory.CreateClient();

        var existingCsrf = await existingSessionClient.GetFromJsonAsync<CsrfTokenResponse>(
            "/api/auth/csrf", JsonOptions);
        Assert.NotNull(existingCsrf);
        using (var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(user.Email, user.Password, false))
        })
        {
            loginRequest.Headers.Add(existingCsrf.HeaderName, existingCsrf.RequestToken);
            using var response = await existingSessionClient.SendAsync(loginRequest);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        Assert.Equal(HttpStatusCode.OK, (await existingSessionClient.GetAsync("/api/auth/me")).StatusCode);

        var csrf = await loginClient.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        Assert.NotNull(csrf);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failure = await SendFailedLoginAsync(
                loginClient, csrf, user.Email, "WrongPassword!99");
            Assert.Equal(HttpStatusCode.Unauthorized, failure.Status);
            Assert.Equal("invalid_credentials", failure.ErrorCode);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var identityUser = await userManager.FindByIdAsync(user.UserId.ToString());
            Assert.NotNull(identityUser);
            Assert.Equal(0, identityUser.AccessFailedCount);
            Assert.Null(identityUser.LockoutEnd);
        }

        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(5, await db.Database.SqlQuery<int>($"""
                SELECT consecutive_failures AS "Value"
                FROM identity.login_throttles
                WHERE user_id = {user.UserId}
                """).SingleAsync());
        }

        var throttledCorrectPassword = await SendFailedLoginAsync(
            loginClient, csrf, user.Email, user.Password);
        Assert.Equal(HttpStatusCode.Unauthorized, throttledCorrectPassword.Status);
        Assert.Equal("invalid_credentials", throttledCorrectPassword.ErrorCode);
        Assert.Equal("Invalid credentials", throttledCorrectPassword.Title);
        Assert.Equal(
            "The email or password is incorrect, or sign-in is temporarily paused after repeated attempts. Wait a few minutes and try again.",
            throttledCorrectPassword.Detail);
        Assert.Equal(
            HttpStatusCode.OK,
            (await existingSessionClient.GetAsync("/api/auth/me")).StatusCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(5, await db.Database.SqlQuery<int>($"""
                SELECT consecutive_failures AS "Value"
                FROM identity.login_throttles
                WHERE user_id = {user.UserId}
                """).SingleAsync());
        }

        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE identity.login_throttles
                SET blocked_until = {DateTimeOffset.UtcNow.AddMinutes(-1)}
                WHERE user_id = {user.UserId}
                """);
        }

        using (var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(user.Email, user.Password, false))
        })
        {
            request.Headers.Add(csrf.HeaderName, csrf.RequestToken);
            using var response = await loginClient.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        await using var verifyDb = fx.CreateMigratorDbContext();
        Assert.Equal(0, await verifyDb.Database.SqlQuery<int>($"""
            SELECT count(*)::int AS "Value"
            FROM identity.login_throttles
            WHERE user_id = {user.UserId}
            """).SingleAsync());
    }

    [Fact]
    public async Task S00_API_03c_HighFailureCountUsesCappedThrottleBackoff()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("high-count@demo.athera.local", "High Count", "AtheraDemo!2026");

        var seededAt = DateTimeOffset.UtcNow;
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO identity.login_throttles
                    (user_id, consecutive_failures, blocked_until, updated_at)
                VALUES
                    ({user.UserId}, 40, {seededAt.AddMinutes(-1)}, {seededAt})
                """);
        }

        using var factory = fx.CreateApiFactory();
        using var client = factory.CreateClient();
        var csrf = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        Assert.NotNull(csrf);

        var responseAt = DateTimeOffset.UtcNow;
        var failure = await SendFailedLoginAsync(client, csrf, user.Email, "WrongPassword!99");
        Assert.Equal(HttpStatusCode.Unauthorized, failure.Status);
        Assert.Equal("Invalid credentials", failure.Title);
        Assert.Equal("invalid_credentials", failure.ErrorCode);
        Assert.Equal(
            "The email or password is incorrect, or sign-in is temporarily paused after repeated attempts. Wait a few minutes and try again.",
            failure.Detail);

        await using var verifyDb = fx.CreateMigratorDbContext();
        var blockedUntil = await verifyDb.Database.SqlQuery<DateTimeOffset?>($"""
            SELECT blocked_until AS "Value"
            FROM identity.login_throttles
            WHERE user_id = {user.UserId}
            """).SingleAsync();
        Assert.NotNull(blockedUntil);
        Assert.InRange(
            blockedUntil.Value,
            responseAt.AddMinutes(4),
            DateTimeOffset.UtcNow.AddMinutes(6));
    }

    [Fact]
    public async Task S00_API_03a_UnknownAccountsReturnGenericFailureWithoutAuditWrites()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        using var factory = fx.CreateApiFactory();
        using var client = factory.CreateClient();

        var csrf = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        Assert.NotNull(csrf);

        foreach (var email in new[] { "missing-one@example.invalid", "missing-two@example.invalid" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginRequest(email, "NotARealPassword!99", false))
            };
            request.Headers.Add(csrf.HeaderName, csrf.RequestToken);

            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
            Assert.NotNull(problem);
            Assert.True(problem.Extensions.TryGetValue("errorCode", out var errorCode));
            Assert.Equal("invalid_credentials", errorCode?.ToString());
        }

        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(0, await db.AccountSecurityEvents.CountAsync(e =>
            e.UserId == null && e.EventType == AccountSecurityEvents.LoginFailed));
    }

    [Fact]
    public async Task S00_API_05b_DeactivatedUserAccountRejectedImmediately()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("deact@demo.athera.local", "Deact User", "AtheraDemo!2026");

        using var factory = fx.CreateApiFactory();
        using var client = factory.CreateClient();

        var csrf = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        Assert.NotNull(csrf);

        using (var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(user.Email, user.Password, false))
        })
        {
            loginReq.Headers.Add(csrf.HeaderName, csrf.RequestToken);
            var loginRes = await client.SendAsync(loginReq);
            Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        }

        await using (var db = fx.CreateMigratorDbContext())
        {
            var account = await db.UserAccounts.SingleAsync(x => x.UserId == user.UserId);
            account.Deactivate(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        var meRes = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meRes.StatusCode);
    }

    private static async Task<(HttpStatusCode Status, string? Title, string? Detail, string? ErrorCode)>
        SendFailedLoginAsync(
            HttpClient client,
            CsrfTokenResponse csrf,
            string email,
            string password)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password, false))
        };
        request.Headers.Add(csrf.HeaderName, csrf.RequestToken);
        using var response = await client.SendAsync(request);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        string? errorCode = null;
        if (problem is not null && problem.Extensions.TryGetValue("errorCode", out var extension))
        {
            errorCode = extension?.ToString();
        }

        return (response.StatusCode, problem?.Title, problem?.Detail, errorCode);
    }
}
