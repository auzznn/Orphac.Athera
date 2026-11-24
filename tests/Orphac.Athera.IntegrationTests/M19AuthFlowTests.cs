using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Identity;

namespace Orphac.Athera.IntegrationTests;

/// <summary>
/// M19 phase-2 end-to-end auth flows against real PostgreSQL: step-up on
/// guarded routes, password→TOTP challenge lifecycle, session management and
/// passkey ceremony state — all enforced by the session row, never stubs.
/// </summary>
public sealed class M19AuthFlowTests
{
    private static readonly JsonSerializerOptions JsonOptions = TestAuthFlow.JsonOptions;
    private const string Password = "AtheraDemo!2026";

    [Fact]
    public async Task PasswordOnlySessionHasNoSudoAndGuardedCallIsDeniedWithoutWrites()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.pwd@demo.local", "PwdOnly", Password);
        using var factory = fx.CreateApiFactory();
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);

        // Password-only session: DB row proves no sudo and amr == {pwd}.
        await using (var db = fx.CreateMigratorDbContext())
        {
            var row = await db.UserSessions.SingleAsync(s => s.UserId == user.UserId);
            Assert.Null(row.SudoUntil);
            Assert.Equal(["pwd"], row.Amr);
        }

        // Guarded endpoint returns 403 step_up_required before any mutation.
        var denied = await client.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var problem = await denied.Content.ReadAsStringAsync();
        Assert.Contains("step_up_required", problem);

        // Denied call wrote nothing: no authenticator token was staged.
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(0, await db.Database.SqlQuery<int>(
                $"SELECT COUNT(*)::int AS \"Value\" FROM identity.asp_net_user_tokens WHERE \"UserId\" = {user.UserId}")
                .SingleAsync());
        }
    }

    [Fact]
    public async Task StepUpElevatesCurrentSessionOnlyAndAuditsProof()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.sudo@demo.local", "Sudo", Password);
        using var factory = fx.CreateApiFactory();
        using var clientA = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);
        using var clientB = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);

        // Wrong proof fails closed and is audited.
        var bad = await clientA.PostAsJsonAsync("/api/auth/step-up",
            new StepUpRequest("password", "WrongPass!2026", null, null));
        Assert.Equal(HttpStatusCode.Forbidden, bad.StatusCode);

        // Ambiguous proof (two methods supplied) is rejected at the boundary.
        var ambiguous = await clientA.PostAsJsonAsync("/api/auth/step-up",
            new StepUpRequest("password", Password, "123456", null));
        Assert.Equal(HttpStatusCode.BadRequest, ambiguous.StatusCode);

        await TestAuthFlow.StepUpWithPasswordAsync(clientA, Password);

        DateTimeOffset sudoUntil;
        await using (var db = fx.CreateMigratorDbContext())
        {
            // Rotation leaves a retired tombstone per step-up; only live rows count.
            var rows = await db.UserSessions
                .Where(s => s.UserId == user.UserId && s.RevokedAt == null && s.RetiredAt == null)
                .OrderBy(s => s.CreatedAt).ToListAsync();
            Assert.Equal(2, rows.Count);
            var elevated = rows.Where(r => r.SudoUntil is not null).ToList();
            Assert.Single(elevated);
            sudoUntil = elevated[0].SudoUntil!.Value;
            Assert.True(sudoUntil > DateTimeOffset.UtcNow);
            Assert.True(sudoUntil <= DateTimeOffset.UtcNow.AddMinutes(6));
            // Password step-up never upgrades amr.
            Assert.DoesNotContain("mfa", elevated[0].Amr);
            Assert.Contains(await db.AccountSecurityEvents.CountAsync(e => e.EventType == "STEP_UP_SUCCEEDED"), new[] { 1 });
            Assert.Equal(1, await db.AccountSecurityEvents.CountAsync(e => e.EventType == "STEP_UP_FAILED"));
        }

        // Guarded endpoint now passes on session A; session B still denied.
        // A DELETE on a fresh random sid exercises RequireRecentAuth without
        // touching any real session row.
        var probeA = await clientA.DeleteAsync($"/api/auth/sessions/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.OK, probeA.StatusCode);
        var deniedB = await clientB.DeleteAsync($"/api/auth/sessions/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, deniedB.StatusCode);

        // sudo_until boundary: set it exactly to now -> treated expired (strict GT).
        // Step-up rotated the handle; expire sudo on the exact sid the API
        // reports as current for client A.
        var list = await clientA.GetFromJsonAsync<AuthSessionListResponse>("/api/auth/sessions", JsonOptions);
        var currentSid = list!.Sessions.Single(s => s.IsCurrent).SessionId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE identity.user_sessions SET sudo_until = {DateTimeOffset.UtcNow} WHERE session_id = {currentSid}");
        }
        var expiredSudo = await clientA.DeleteAsync($"/api/auth/sessions/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, expiredSudo.StatusCode);
    }

    [Fact]
    public async Task MfaChallengeCompletesOnceAndWrongCodeCountsLockout()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.totp@demo.local", "Totp", Password);
        using var factory = fx.CreateApiFactory();

        // Enroll TOTP on session A via genuine step-up + setup + verify.
        using var clientA = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(clientA, Password);
        var setup = await clientA.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var setupBody = await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions);
        var verify = await clientA.PostAsJsonAsync("/api/auth/mfa/verify",
            new MfaVerifyRequest(TestAuthFlow.ComputeTotpCode(setupBody!.SharedKey)));
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        // Verify persisted mfa evidence + revoked no other sessions (only A exists).
        await using (var db = fx.CreateMigratorDbContext())
        {
            var row = await db.UserSessions.SingleAsync(
                s => s.UserId == user.UserId && s.RevokedAt == null && s.RetiredAt == null);
            Assert.Contains("mfa", row.Amr);
            Assert.Equal(1, await db.AccountSecurityEvents.CountAsync(e => e.EventType == "MFA_ENROLLED"));
        }

        // New login: RequiresTwoFactor -> 401 pending, no app session row.
        using var pendingClient = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        pendingClient.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await (await pendingClient.GetAsync("/api/auth/csrf"))
            .Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(user.Email, Password, false))
        };
        loginReq.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        var pending = await pendingClient.SendAsync(loginReq);
        Assert.Equal(HttpStatusCode.Unauthorized, pending.StatusCode);
        Assert.Contains("mfa_challenge_required", await pending.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, (await pendingClient.GetAsync("/api/auth/me")).StatusCode);
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(1, await db.UserSessions.CountAsync(
                s => s.UserId == user.UserId && s.RevokedAt == null && s.RetiredAt == null));
            Assert.Equal(1, await db.LoginChallenges.CountAsync(c => c.UserId == user.UserId));
        }

        // Wrong TOTP: 401, MFA_FAILED audit, lockout counter incremented, no session.
        pendingClient.DefaultRequestHeaders.Add("X-CSRF-Token", csrf.RequestToken);
        var wrong = await TestAuthFlow.CompleteMfaChallengeAsync(pendingClient, "invalid");
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(1, await db.UserSessions.CountAsync(
                s => s.UserId == user.UserId && s.RevokedAt == null && s.RetiredAt == null));
            Assert.Equal(1, await db.AccountSecurityEvents.CountAsync(e => e.EventType == "MFA_FAILED"));
        }
        using (var scope = factory.Services.CreateScope())
        {
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var identityUser = await um.FindByIdAsync(user.UserId.ToString());
            Assert.Equal(1, identityUser!.AccessFailedCount);
        }

        // Correct TOTP succeeds exactly once: app session issued, amr [pwd,mfa].
        var done = await TestAuthFlow.CompleteMfaChallengeAsync(
            pendingClient, TestAuthFlow.ComputeTotpCode(setupBody.SharedKey));
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        var session = await done.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
        pendingClient.DefaultRequestHeaders.Remove("X-CSRF-Token");
        pendingClient.DefaultRequestHeaders.Add("X-CSRF-Token", session!.CsrfToken);
        Assert.Equal(HttpStatusCode.OK, (await pendingClient.GetAsync("/api/auth/me")).StatusCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var rows = await db.UserSessions
                .Where(s => s.UserId == user.UserId && s.RevokedAt == null && s.RetiredAt == null)
                .ToListAsync();
            Assert.Equal(2, rows.Count);
            Assert.All(rows, r => Assert.Equal(new[] { "pwd", "mfa" }, r.Amr));
            Assert.Equal(0, await db.LoginChallenges.CountAsync(c => c.UserId == user.UserId));
        }

        // Replay the original pending cookie in a fresh, unauthenticated browser.
        using var replayClient = factory.CreateClient();
        var replayCsrf = await replayClient.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        var pendingCookie = pending.Headers.GetValues("Set-Cookie")
            .Last(h => h.StartsWith("athera.mfa", StringComparison.Ordinal)).Split(';')[0];
        replayClient.DefaultRequestHeaders.Add("Cookie", pendingCookie);
        replayClient.DefaultRequestHeaders.Add(replayCsrf!.HeaderName, replayCsrf.RequestToken);
        var replay = await TestAuthFlow.CompleteMfaChallengeAsync(replayClient, TestAuthFlow.ComputeTotpCode(setupBody.SharedKey));
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task StaleStampAndExpiredChallengesAreRefused()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.stale@demo.local", "Stale", Password);
        using var factory = fx.CreateApiFactory();

        using var clientA = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(clientA, Password);
        var setup = await clientA.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var setupBody = await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions);
        var meBefore = await clientA.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meBefore.StatusCode);
        var verifyStale = await clientA.PostAsJsonAsync("/api/auth/mfa/verify",
            new MfaVerifyRequest(TestAuthFlow.ComputeTotpCode(setupBody!.SharedKey)));
        Assert.True(verifyStale.IsSuccessStatusCode, await verifyStale.Content.ReadAsStringAsync());

        async Task<HttpClient> BeginChallengeAsync()
        {
            var c = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = true
            });
            c.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            var token = await (await c.GetAsync("/api/auth/csrf"))
                .Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginRequest(user.Email, Password, false))
            };
            req.Headers.Add(token!.HeaderName, token.RequestToken);
            var loginRes = await c.SendAsync(req);
            Assert.Equal(HttpStatusCode.Unauthorized, loginRes.StatusCode);
            c.DefaultRequestHeaders.Add("X-CSRF-Token", token.RequestToken);
            return c;
        }

        // Rotated security stamp invalidates the pending challenge.
        using (var stale = await BeginChallengeAsync())
        {
            using var scope = factory.Services.CreateScope();
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var identityUser = await um.FindByIdAsync(user.UserId.ToString());
            Assert.True((await um.UpdateSecurityStampAsync(identityUser!)).Succeeded);

            var res = await TestAuthFlow.CompleteMfaChallengeAsync(
                stale, TestAuthFlow.ComputeTotpCode(setupBody.SharedKey));
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
            await using var db = fx.CreateMigratorDbContext();
            Assert.Equal(0, await db.LoginChallenges.CountAsync(c => c.UserId == user.UserId));
        }

        // Expired challenge row is refused and cleaned up.
        using (var expired = await BeginChallengeAsync())
        {
            await using var db = fx.CreateMigratorDbContext();
            var challenge = await db.LoginChallenges.SingleAsync(c => c.UserId == user.UserId);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE identity.login_challenges SET expires_at_utc = {DateTimeOffset.UtcNow.AddMinutes(-1)} WHERE challenge_id = {challenge.ChallengeId}");
            var res = await TestAuthFlow.CompleteMfaChallengeAsync(
                expired, TestAuthFlow.ComputeTotpCode(setupBody.SharedKey));
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        }
    }

    [Fact]
    public async Task SessionListAndRevocationAreOwnerScopedAndEffectiveImmediately()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.sess@demo.local", "Sess", Password);
        var other = await fx.CreateTestUserAsync("m19.other@demo.local", "Other", Password);
        using var factory = fx.CreateApiFactory();

        using var clientA = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);
        using var clientB = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);
        using var clientOther = await TestAuthFlow.SignInAsync(factory, other.Email, other.Password);

        var list = await clientA.GetFromJsonAsync<AuthSessionListResponse>("/api/auth/sessions", JsonOptions);
        Assert.Equal(2, list!.Sessions.Count);
        Assert.Single(list.Sessions, s => s.IsCurrent);
        var otherSession = list.Sessions.Single(s => !s.IsCurrent);

        // Revoke-others requires step-up on THIS session.
        await TestAuthFlow.StepUpWithPasswordAsync(clientA, Password);
        var revoke = await clientA.PostAsync("/api/auth/sessions/revoke-others", null);
        Assert.Equal(HttpStatusCode.OK, revoke.StatusCode);

        // The revoked session's cookie dies immediately.
        Assert.Equal(HttpStatusCode.Unauthorized, (await clientB.GetAsync("/api/auth/me")).StatusCode);
        // The other user's session is untouched.
        Assert.Equal(HttpStatusCode.OK, (await clientOther.GetAsync("/api/auth/me")).StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(1, await db.UserSessions.CountAsync(
            s => s.UserId == user.UserId && s.RevokedAt != null));
    }

    [Fact]
    public async Task AbsoluteExpiryBoundaryAndIdleExpiryTerminateTheSession()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.exp@demo.local", "Expiry", Password);
        using var factory = fx.CreateApiFactory();
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);

        Guid sid;
        await using (var db = fx.CreateMigratorDbContext())
        {
            sid = (await db.UserSessions.SingleAsync(s => s.UserId == user.UserId)).SessionId;
        }

        // now == absolute_expiry: strict GT check denies retrieval.
        await using (var db = fx.CreateMigratorDbContext())
        {
            var now = await db.Database.SqlQuery<DateTimeOffset>(
                $"SELECT now() AS \"Value\"").SingleAsync();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE identity.user_sessions SET absolute_expiry = {now}, idle_expiry = {now} WHERE session_id = {sid}");
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task LoginRejectedWhileApplicationSessionIsAuthenticated()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m19.rekey@demo.local", "Rekey", Password);
        using var factory = fx.CreateApiFactory();
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);

        // Same-user re-login is refused: no session rekey, no sudo carry-over.
        var relogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(user.Email, Password, false));
        Assert.Equal(HttpStatusCode.Conflict, relogin.StatusCode);
        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(1, await db.UserSessions.CountAsync(s => s.UserId == user.UserId));
    }

    [Fact]
    public async Task PasskeyCeremonyStateIsBoundToSessionAndConsumesOnce()
    {
        var previous = Environment.GetEnvironmentVariable("Security__Passkeys__Origin");
        Environment.SetEnvironmentVariable("Security__Passkeys__Origin", "http://localhost:3200");
        try
        {
            await using var fx = new PostgresTestDatabaseFixture();
            await fx.InitializeAsync();
            var user = await fx.CreateTestUserAsync("m19.pk@demo.local", "Pk", Password);
            using var factory = fx.CreateApiFactory();
            using var client = await TestAuthFlow.SignInAsync(factory, user.Email, user.Password);

            // Assertion options for step-up do not require prior sudo.
            var options = await client.PostAsync("/api/auth/step-up/passkey/options", null);
            Assert.Equal(HttpStatusCode.OK, options.StatusCode);
            var optionsBody = await options.Content.ReadFromJsonAsync<PasskeyOptionsResponse>(JsonOptions);
            Assert.Contains("challenge", optionsBody!.Options);

            Guid sid;
            await using (var db = fx.CreateMigratorDbContext())
            {
                var row = await db.UserSessions.SingleAsync(s => s.UserId == user.UserId);
                sid = row.SessionId;
                Assert.Equal("assert", row.PasskeyOperation);
                Assert.NotNull(row.PasskeyState);
                Assert.NotNull(row.PasskeyExpiresAt);
            }

            // An invalid assertion is rejected AND consumes the stored state.
            var bogus = await client.PostAsJsonAsync("/api/auth/step-up",
                new StepUpRequest("passkey", null, null,
                    JsonDocument.Parse("""{"id":"bogus","rawId":"bogus","type":"public-key","response":{"clientDataJSON":"e30","authenticatorData":"e30","signature":"e30"}}""").RootElement));
            Assert.Equal(HttpStatusCode.Forbidden, bogus.StatusCode);
            await using (var db = fx.CreateMigratorDbContext())
            {
                var row = await db.UserSessions.SingleAsync(s => s.SessionId == sid);
                Assert.Null(row.PasskeyState);
                Assert.Null(row.PasskeyOperation);
            }

            // Registration options require step-up first.
            var unauth = await client.PostAsync("/api/auth/passkeys/register/options", null);
            Assert.Equal(HttpStatusCode.Forbidden, unauth.StatusCode);
            await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
            var regOptions = await client.PostAsync("/api/auth/passkeys/register/options", null);
            Assert.Equal(HttpStatusCode.OK, regOptions.StatusCode);
            var regBody = await regOptions.Content.ReadFromJsonAsync<PasskeyOptionsResponse>(JsonOptions);
            Assert.Contains("challenge", regBody!.Options);
            Assert.Contains("\"rp\"", regBody.Options);
            await using (var db = fx.CreateMigratorDbContext())
            {
                // Step-up rotated the handle: the live row holds the ceremony state.
                var row = await db.UserSessions.SingleAsync(
                    s => s.UserId == user.UserId && s.RevokedAt == null && s.RetiredAt == null);
                Assert.Equal("attest", row.PasskeyOperation);
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("Security__Passkeys__Origin", previous);
        }
    }
}
