using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.IntegrationTests;

public sealed class M19AccountStorageTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string M17Migration = "20261119015232_M17_DocumentsAndEvidenceTrails";

    // --- Argon2id password hasher ------------------------------------------

    [Fact]
    public void ArgonHashUsesFreshSaltRoundTripsAndRejectsWrongPassword()
    {
        var hasher = new AtheraPasswordHasher();
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = "u@x.local" };

        var h1 = hasher.HashPassword(user, "AtheraDemo!2026");
        var h2 = hasher.HashPassword(user, "AtheraDemo!2026");

        Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=1$", h1);
        Assert.NotEqual(h1, h2);
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, h1, "AtheraDemo!2026"));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, h1, "WrongPassword!1"));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, h1, string.Empty));
    }

    [Theory]
    [InlineData("$argon2i$v=19$m=65536,t=3,p=1$abc$def")]
    [InlineData("$argon2id$v=16$m=65536,t=3,p=1$abc$def")]
    [InlineData("$argon2id$v=19$m=1024,t=3,p=1$abc$def")]
    [InlineData("$argon2id$v=19$m=65536,t=3,p=1$!!!notb64$def")]
    [InlineData("$argon2id$v=19$m=65536,t=3,p=1$abc")]
    [InlineData("$scrypt$v=1$abc$def")]
    [InlineData("not-a-hash-at-all")]
    [InlineData("")]
    public void MalformedHashStringsFailClosed(string malformed)
    {
        var hasher = new AtheraPasswordHasher();
        var user = new ApplicationUser { Id = Guid.NewGuid() };
        Assert.Equal(
            PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, malformed, "whatever"));
    }

    [Fact]
    public void LegacyIdentityHashVerifiesAndRequestsRehash()
    {
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = "legacy@x.local" };
        var legacy = new PasswordHasher<ApplicationUser>().HashPassword(user, "AtheraDemo!2026");

        var hasher = new AtheraPasswordHasher();
        Assert.Equal(
            PasswordVerificationResult.SuccessRehashNeeded,
            hasher.VerifyHashedPassword(user, legacy, "AtheraDemo!2026"));
        Assert.Equal(
            PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, legacy, "WrongPassword!1"));
    }

    // --- Data Protection ring ----------------------------------------------

    [Fact]
    public async Task DataProtectionRingIsEncryptedAndSurvivesNewProvider()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        using var factory = fx.CreateApiFactory();
        using var client = factory.CreateClient(); // forces host start + ring write
        await client.GetAsync("/api/health");

        var ringFiles = Directory.GetFiles(TestDataProtection.Shared.Value.KeyRingPath, "*.xml");
        Assert.NotEmpty(ringFiles);
        var anyEncrypted = false;
        foreach (var file in ringFiles)
        {
            var xml = await File.ReadAllTextAsync(file);
            if (xml.Contains("<key", StringComparison.Ordinal))
            {
                Assert.Contains("<encryptedSecret", xml);
                Assert.DoesNotContain("<masterKey", xml);
                anyEncrypted = true;
            }
        }
        Assert.True(anyEncrypted);

        // Cross-provider: a second provider over the same ring + cert decrypts.
        var provider1 = factory.Services.GetRequiredService<IDataProtectionProvider>();
        var sealedValue = provider1.CreateProtector("cross-check").Protect("synthetic");
        var provider2 = TestDataProtection.Shared.Value.CreateProvider();
        Assert.Equal("synthetic", provider2.CreateProtector("cross-check").Unprotect(sealedValue));
    }

    // --- Session rows, RLS and tickets --------------------------------------

    [Fact]
    public async Task LoginCreatesActorOwnedSessionAndOpaqueCookie()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.login@demo.local", "M19 Login", "AtheraDemo!2026");

        using var factory = fx.CreateApiFactory();
        var (client, cookieValue) = await CreateSignedInClientAsync(factory, user.Email, user.Password);
        using var owned = client;

        Assert.False(string.IsNullOrWhiteSpace(cookieValue));

        await using var db = fx.CreateMigratorDbContext();
        var session = await db.UserSessions.AsNoTracking().SingleAsync(s => s.UserId == user.UserId);
        Assert.Equal(new[] { "pwd" }, session.Amr);
        Assert.Null(session.SudoUntil);
        Assert.Null(session.RevokedAt);
        Assert.NotEmpty(session.ProtectedTicket);
        Assert.True(session.AbsoluteExpiry > session.IdleExpiry);
        // The browser cookie is an opaque handle, not the serialized ticket.
        Assert.DoesNotContain(Convert.ToBase64String(session.ProtectedTicket), cookieValue);

        var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        // Session-scoped audit appended once.
        var events = await db.AccountSecurityEvents
            .AsNoTracking()
            .Where(e => e.SessionId == session.SessionId)
            .Select(e => e.EventType)
            .ToListAsync();
        Assert.Contains(AccountSecurityEvents.SessionCreated, events);
    }

    [Fact]
    public async Task ActorRlsIsolatesSessionsAndDeniedContextHidesRows()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var a = await fx.CreateTestUserAsync("m19.a@demo.local", "Actor A", "AtheraDemo!2026");
        var b = await fx.CreateTestUserAsync("m19.b@demo.local", "Actor B", "AtheraDemo!2026");

        using var factory = fx.CreateApiFactory();
        using var clientA = (await CreateSignedInClientAsync(factory, a.Email, a.Password)).Client;
        using var clientB = (await CreateSignedInClientAsync(factory, b.Email, b.Password)).Client;
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientB.GetAsync("/api/auth/me")).StatusCode);

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();

        // Actor A sees only own rows.
        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using var scope = conn.CreateCommand();
            scope.Transaction = tx;
            scope.CommandText = $"SELECT set_config('app.actor_user_id', '{a.UserId:D}', true)";
            await scope.ExecuteNonQueryAsync();

            await using var read = conn.CreateCommand();
            read.Transaction = tx;
            read.CommandText = "SELECT user_id FROM identity.user_sessions";
            var seen = new List<Guid>();
            await using (var reader = await read.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    seen.Add(reader.GetGuid(0));
                }
            }
            Assert.Single(seen);
            Assert.Equal(a.UserId, seen[0]);

            // Actor A cannot insert a session owned by actor B.
            await using var insert = conn.CreateCommand();
            insert.Transaction = tx;
            insert.CommandText = """
                INSERT INTO identity.user_sessions
                  (session_id, user_id, created_at, last_seen_at, absolute_expiry,
                   idle_expiry, auth_time, amr, protected_ticket)
                VALUES (gen_random_uuid(), @uid, now(), now(), now() + interval '1 hour',
                        now() + interval '1 hour', now(), '{pwd}', '\\x00'::bytea)
                """;
            insert.Parameters.AddWithValue("uid", b.UserId);
            await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync());
            await tx.RollbackAsync();
        }

        // No actor context: nothing visible, writes denied.
        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using var read = conn.CreateCommand();
            read.Transaction = tx;
            read.CommandText = "SELECT count(*) FROM identity.user_sessions";
            Assert.Equal(0L, Convert.ToInt64(await read.ExecuteScalarAsync()));
            await tx.RollbackAsync();
        }
    }

    [Fact]
    public async Task LoginThrottleRowsAreForcedAndActorScoped()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var a = await fx.CreateTestUserAsync("m19.throttle-a@demo.local", "Throttle A", "AtheraDemo!2026");
        var b = await fx.CreateTestUserAsync("m19.throttle-b@demo.local", "Throttle B", "AtheraDemo!2026");

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();

        await using (var rls = conn.CreateCommand())
        {
            rls.CommandText = """
                SELECT relrowsecurity AND relforcerowsecurity
                FROM pg_class
                WHERE oid = 'identity.login_throttles'::regclass
                """;
            Assert.True((bool)(await rls.ExecuteScalarAsync())!);
        }

        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using (var scope = conn.CreateCommand())
            {
                scope.Transaction = tx;
                scope.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
                scope.Parameters.AddWithValue("actor", a.UserId.ToString("D"));
                await scope.ExecuteNonQueryAsync();
            }

            await using (var insert = conn.CreateCommand())
            {
                insert.Transaction = tx;
                insert.CommandText = """
                    INSERT INTO identity.login_throttles
                        (user_id, consecutive_failures, blocked_until, updated_at)
                    VALUES (@user_id, 5, now() + interval '1 minute', now())
                    """;
                insert.Parameters.AddWithValue("user_id", a.UserId);
                await insert.ExecuteNonQueryAsync();
            }

            await using (var ownRead = conn.CreateCommand())
            {
                ownRead.Transaction = tx;
                ownRead.CommandText = "SELECT count(*) FROM identity.login_throttles";
                Assert.Equal(1L, Convert.ToInt64(await ownRead.ExecuteScalarAsync()));
            }

            await using (var switchActor = conn.CreateCommand())
            {
                switchActor.Transaction = tx;
                switchActor.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
                switchActor.Parameters.AddWithValue("actor", b.UserId.ToString("D"));
                await switchActor.ExecuteNonQueryAsync();
            }

            await using (var otherRead = conn.CreateCommand())
            {
                otherRead.Transaction = tx;
                otherRead.CommandText = "SELECT count(*) FROM identity.login_throttles";
                Assert.Equal(0L, Convert.ToInt64(await otherRead.ExecuteScalarAsync()));
            }

            await tx.RollbackAsync();
        }

        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using var noActorRead = conn.CreateCommand();
            noActorRead.Transaction = tx;
            noActorRead.CommandText = "SELECT count(*) FROM identity.login_throttles";
            Assert.Equal(0L, Convert.ToInt64(await noActorRead.ExecuteScalarAsync()));
            await tx.RollbackAsync();
        }
    }

    [Fact]
    public async Task AccountSecurityEventsAreAppendOnlyForRuntimeAndMigrator()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.audit@demo.local", "Audit", "AtheraDemo!2026");

        await using (var conn = new NpgsqlConnection(fx.RuntimeConnectionString))
        {
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();
            await using var scope = conn.CreateCommand();
            scope.Transaction = tx;
            scope.CommandText = $"SELECT set_config('app.actor_user_id', '{user.UserId:D}', true)";
            await scope.ExecuteNonQueryAsync();

            await using var insert = conn.CreateCommand();
            insert.Transaction = tx;
            insert.CommandText = """
                INSERT INTO audit.account_security_events
                  (event_id, user_id, session_id, occurred_at_utc, event_type, ip, user_agent)
                VALUES (gen_random_uuid(), @uid, NULL, now(), 'SESSION_CREATED', NULL, 'test')
                """;
            insert.Parameters.AddWithValue("uid", user.UserId);
            await insert.ExecuteNonQueryAsync();

            await using var update = conn.CreateCommand();
            update.Transaction = tx;
            update.CommandText = "UPDATE audit.account_security_events SET event_type = 'X'";
            var denied = await Assert.ThrowsAsync<PostgresException>(() => update.ExecuteNonQueryAsync());
            Assert.Equal("42501", denied.SqlState);
            await tx.RollbackAsync();
        }

        // Runtime role cannot DELETE either.
        await using (var conn = new NpgsqlConnection(fx.RuntimeConnectionString))
        {
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();
            await using var del = conn.CreateCommand();
            del.Transaction = tx;
            del.CommandText = "DELETE FROM audit.account_security_events";
            var denied = await Assert.ThrowsAsync<PostgresException>(() => del.ExecuteNonQueryAsync());
            Assert.Equal("42501", denied.SqlState);
            await tx.RollbackAsync();
        }

        // Migrator hits the append-only trigger instead.
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();
            await using var insert = conn.CreateCommand();
            insert.Transaction = tx;
            insert.CommandText = """
                INSERT INTO audit.account_security_events
                  (event_id, user_id, session_id, occurred_at_utc, event_type)
                VALUES (gen_random_uuid(), NULL, NULL, now(), 'SESSION_CREATED')
                """;
            await insert.ExecuteNonQueryAsync();

            await using var update = conn.CreateCommand();
            update.Transaction = tx;
            update.CommandText = "UPDATE audit.account_security_events SET event_type = 'X'";
            var triggerDenied = await Assert.ThrowsAsync<PostgresException>(() => update.ExecuteNonQueryAsync());
            Assert.Contains("append-only", triggerDenied.MessageText);
            await tx.RollbackAsync();
        }
    }

    [Fact]
    public async Task RevokedOrExpiredSessionCannotBeRestoredByRenew()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.revoke@demo.local", "Revoke", "AtheraDemo!2026");

        using var factory = fx.CreateApiFactory();
        using var client = (await CreateSignedInClientAsync(factory, user.Email, user.Password)).Client;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        Guid sessionId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            var session = await db.UserSessions.SingleAsync(s => s.UserId == user.UserId);
            sessionId = session.SessionId;
        }

        var store = factory.Services.GetRequiredService<PostgresTicketStore>();
        var key = PostgresTicketStore.FormatKey(user.UserId, sessionId);

        var ticket = await store.RetrieveAsync(key);
        Assert.NotNull(ticket);

        // Revoke the row: Renew must not revive it.
        await ExecuteMigratorSqlAsync(fx,
            "UPDATE identity.user_sessions SET revoked_at = now() WHERE session_id = @sid",
            sessionId);

        await store.RenewAsync(key, ticket);
        Assert.Null(await store.RetrieveAsync(key));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

        // And an idle-expired row stays dead the same way.
        var user2 = await fx.CreateTestUserAsync("m19.expire@demo.local", "Expire", "AtheraDemo!2026");
        using var client2 = (await CreateSignedInClientAsync(factory, user2.Email, user2.Password)).Client;
        Assert.Equal(HttpStatusCode.OK, (await client2.GetAsync("/api/auth/me")).StatusCode);

        Guid session2Id;
        await using (var db = fx.CreateMigratorDbContext())
        {
            session2Id = (await db.UserSessions.SingleAsync(s => s.UserId == user2.UserId)).SessionId;
        }

        await ExecuteMigratorSqlAsync(fx,
            "UPDATE identity.user_sessions SET idle_expiry = now() - interval '1 minute' WHERE session_id = @sid",
            session2Id);

        var key2 = PostgresTicketStore.FormatKey(user2.UserId, session2Id);
        await store.RenewAsync(key2, ticket);
        Assert.Null(await store.RetrieveAsync(key2));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client2.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task OnlyTrustedPeersCanChangeAuditedClientAddress()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.ip@demo.local", "Audit address", "AtheraDemo!2026");
        using var factory = fx.CreateApiFactory();
        var login = await CreateSignedInClientAsync(factory, user.Email, user.Password);
        using var client = login.Client;
        const string forwarded = "192.0.2.24";
        async Task RequestFromAsync(string peer)
        {
            var result = await factory.Server.SendAsync(ctx =>
            {
                ctx.Request.Method = "GET";
                ctx.Request.Path = "/api/auth/me";
                ctx.Connection.RemoteIpAddress = IPAddress.Parse(peer);
                ctx.Request.Headers.Cookie = login.SessionCookie.Split(';')[0];
                ctx.Request.Headers["X-Forwarded-For"] = forwarded;
            });
            Assert.Equal(200, result.Response.StatusCode);
            Assert.True(Guid.TryParse(result.User.FindFirstValue("sid"), out _));
        }
        await RequestFromAsync("198.51.100.10");
        await RequestFromAsync("127.0.0.1");
        await RequestFromAsync("127.0.0.1");
        await using var db = fx.CreateMigratorDbContext();
        var ips = await db.AccountSecurityEvents.Where(e => e.UserId == user.UserId && e.EventType == AccountSecurityEvents.SessionContextChanged)
            .OrderBy(e => e.OccurredAtUtc).Select(e => e.Ip).ToListAsync();
        Assert.Equal(new[] { IPAddress.Parse("198.51.100.10"), IPAddress.Parse(forwarded) }, ips);
    }

    // --- Token sealing -------------------------------------------------------

    [Fact]
    public async Task IdentityTokenValuesAreSealedAtRestAndBoundToContext()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.mfa@demo.local", "MFA", "AtheraDemo!2026");

        using var factory = fx.CreateApiFactory();
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(client, user.Password);
        var setup = await client.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var body = await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.SharedKey));

        // Raw DB value is sealed: dp1: envelope, plaintext never at rest.
        await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
        await conn.OpenAsync();
        await using var read = conn.CreateCommand();
        read.CommandText = """
            SELECT "Value" FROM identity.asp_net_user_tokens
            WHERE "UserId" = @uid
            """;
        read.Parameters.AddWithValue("uid", user.UserId);
        var raw = Assert.IsType<string>(await read.ExecuteScalarAsync());
        Assert.StartsWith("dp1:", raw);
        Assert.DoesNotContain(body.SharedKey, raw);

        // Bound context: unsealing with a different user id fails closed.
        var dp = factory.Services.GetRequiredService<IDataProtectionProvider>();
        var protector = dp.CreateProtector("athera.identity-tokens", "v1",
            Guid.NewGuid().ToString("D"), "[AspNetUserStore]", "AuthenticatorKey");
        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(raw["dp1:".Length..]));

        // The runtime still resolves the real key through the store.
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var identityUser = await users.FindByIdAsync(user.UserId.ToString());
        Assert.NotNull(identityUser);
        var scopedDb = scope.ServiceProvider.GetRequiredService<AtheraDbContext>();
        var key = await ActorScope.InActorScopeAsync(scopedDb, user.UserId,
            async _ => await users.GetAuthenticatorKeyAsync(identityUser), CancellationToken.None);
        Assert.Equal(body.SharedKey, key);
    }

    [Fact]
    public async Task MigrationRefusesLegacyTokensAndConverterSealsIdempotently()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.conv@demo.local", "Convert", "AtheraDemo!2026");

        // Roll M19 down (schema empty at fixture init), then plant a legacy row.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.MigrateAsync(M17Migration);
        }

        const string legacyValue = "BASE32FAKELEGACYTOKEN";
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var insert = conn.CreateCommand();
            insert.CommandText = """
                INSERT INTO identity.asp_net_user_tokens ("UserId", "LoginProvider", "Name", "Value")
                VALUES (@uid, '[AspNetUserStore]', 'AuthenticatorKey', @val)
                """;
            insert.Parameters.AddWithValue("uid", user.UserId);
            insert.Parameters.AddWithValue("val", legacyValue);
            await insert.ExecuteNonQueryAsync();
        }

        // M19 refuses to apply while unprotected values remain.
        await using (var db = fx.CreateMigratorDbContext())
        {
            var ex = await Assert.ThrowsAnyAsync<Exception>(() => db.Database.MigrateAsync());
            Assert.Contains("protect-identity-tokens", ex.Message + ex.InnerException?.Message);
        }

        var dp = TestDataProtection.Shared.Value.CreateProvider();
        var sealedCount = await IdentityTokenMaintenance.ProtectLegacyTokensAsync(
            fx.MigratorConnectionString, dp, CancellationToken.None);
        Assert.Equal(1, sealedCount);

        // Second run validates the envelope and converts nothing.
        Assert.Equal(0, await IdentityTokenMaintenance.ProtectLegacyTokensAsync(
            fx.MigratorConnectionString, dp, CancellationToken.None));

        string raw;
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var read = conn.CreateCommand();
            read.CommandText = """
                SELECT "Value" FROM identity.asp_net_user_tokens WHERE "UserId" = @uid
                """;
            read.Parameters.AddWithValue("uid", user.UserId);
            raw = Assert.IsType<string>(await read.ExecuteScalarAsync());
        }

        Assert.StartsWith("dp1:", raw);
        Assert.Equal(
            legacyValue,
            IdentityTokenProtection.Unseal(dp, user.UserId, "[AspNetUserStore]", "AuthenticatorKey", raw));

        await using var db2 = fx.CreateMigratorDbContext();
        await db2.Database.MigrateAsync();
    }

    // --- Legacy password conversion ------------------------------------------

    [Fact]
    public async Task LegacyPasswordHashConvertsToArgonOnLogin()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.argon@demo.local", "Argon", "AtheraDemo!2026");

        // Downgrade the stored hash to a legacy Identity hash.
        await using (var db = fx.CreateMigratorDbContext())
        {
            var identityUser = await db.Users.SingleAsync(u => u.Id == user.UserId);
            identityUser.PasswordHash = new PasswordHasher<ApplicationUser>()
                .HashPassword(identityUser, user.Password);
            await db.SaveChangesAsync();
        }

        using var factory = fx.CreateApiFactory();
        using var client = (await CreateSignedInClientAsync(factory, user.Email, user.Password)).Client;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        await using var db2 = fx.CreateMigratorDbContext();
        var stored = await db2.Users.AsNoTracking().SingleAsync(u => u.Id == user.UserId);
        Assert.StartsWith("$argon2id$", stored.PasswordHash);
    }

    // --- Helpers --------------------------------------------------------------

    private static async Task<(HttpClient Client, string SessionCookie)> CreateSignedInClientAsync(
        WebApplicationFactory<Program> factory,
        string email,
        string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        var csrf = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password, false))
        };
        req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var cookie = res.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.FirstOrDefault(v => v.StartsWith("athera.session=", StringComparison.Ordinal))
            : null;
        return (client, cookie ?? string.Empty);
    }

    private static async Task ExecuteMigratorSqlAsync(
        PostgresTestDatabaseFixture fx,
        string sql,
        Guid sessionId)
    {
        await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("sid", sessionId);
        await cmd.ExecuteNonQueryAsync();
    }
}
