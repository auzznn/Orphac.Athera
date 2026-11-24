using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.IntegrationTests;

/// <summary>
/// Session handle rotation (M21): credential/privilege changes retire the old
/// handle atomically and issue a replacement clone; replaying a retired
/// handle is detected once and revokes every handle for that user.
/// </summary>
public class SessionRotationTests
{
    private const string Password = "Passw0rd!2026";
    private static readonly JsonSerializerOptions JsonOptions = TestAuthFlow.JsonOptions;

    [Fact]
    public async Task StepUpRotatesHandlePreservesFactsAndElevates()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m21.rotate@demo.local", "Rotate", Password);
        using var factory = fx.CreateApiFactory();

        var session = await SignInRawAsync(factory, user.Email, user.Password, rememberMe: true);
        var cookieA = SessionCookieValue(session.Cookies);
        Guid sidA;
        DateTimeOffset absoluteA;
        await using (var db0 = fx.CreateMigratorDbContext())
        {
            var rowA = await db0.UserSessions.SingleAsync(s => s.UserId == user.UserId);
            sidA = rowA.SessionId;
            absoluteA = rowA.AbsoluteExpiry;
        }

        // Step-up on handle A returns a different handle B on the same client.
        var stepRes = await SendAsync(session, HttpMethod.Post, "/api/auth/step-up",
            new StepUpRequest("password", Password, null, null));
        Assert.Equal(HttpStatusCode.OK, stepRes.StatusCode);
        var cookiesB = MergeCookies(session.Cookies, stepRes);
        var sidB = await LiveSidAsync(fx, user.UserId);
        Assert.NotEqual(sidA, sidB);
        Assert.NotEqual(cookieA, SessionCookieValue(cookiesB));

        // A persistent replacement stays bounded by the original row's
        // absolute expiry — rotation is not a fresh 12h login.
        var setCookie = Assert.Single(stepRes.Headers.GetValues("Set-Cookie"),
            v => v.StartsWith("athera.session=", StringComparison.Ordinal));
        var expiresPart = Assert.Single(setCookie.Split(';'),
            p => p.TrimStart().StartsWith("expires=", StringComparison.OrdinalIgnoreCase));
        var cookieExpires = DateTimeOffset.Parse(
            expiresPart.Split('=', 2)[1].Trim(), CultureInfo.InvariantCulture);
        Assert.True(Math.Abs((cookieExpires - absoluteA).TotalSeconds) <= 2);

        // B is authenticated and carries the elevation.
        var elevated = await SendAsync(
            session with { Cookies = cookiesB }, HttpMethod.Post, "/api/auth/sessions/revoke-others");
        Assert.Equal(HttpStatusCode.OK, elevated.StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var all = await db.UserSessions.Where(s => s.UserId == user.UserId).ToListAsync();
        var tombstone = Assert.Single(all, r => r.SessionId == sidA);
        Assert.NotNull(tombstone.RetiredAt);
        Assert.Equal(sidB, tombstone.ReplacedBySessionId);
        Assert.Null(tombstone.RevokedAt);

        var live = Assert.Single(all, r => r.RetiredAt == null && r.RevokedAt == null);
        Assert.Equal(sidB, live.SessionId);
        Assert.Equal(tombstone.CreatedAt, live.CreatedAt);
        Assert.Equal(tombstone.AbsoluteExpiry, live.AbsoluteExpiry);
        Assert.NotNull(live.SudoUntil);
        Assert.DoesNotContain("mfa", live.Amr);
    }

    [Fact]
    public async Task ReusedRetiredHandleRevokesAllHandlesAndAuditsOnce()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m21.reuse@demo.local", "Reuse", Password);
        var other = await fx.CreateTestUserAsync("m21.other@demo.local", "Other", Password);
        using var factory = fx.CreateApiFactory();

        var session = await SignInRawAsync(factory, user.Email, user.Password);
        var cookieA = SessionCookieValue(session.Cookies);
        var sidA = await LiveSidAsync(fx, user.UserId);

        var stepRes = await SendAsync(session, HttpMethod.Post, "/api/auth/step-up",
            new StepUpRequest("password", Password, null, null));
        Assert.Equal(HttpStatusCode.OK, stepRes.StatusCode);
        var cookiesB = MergeCookies(session.Cookies, stepRes);

        // An independent login for the same user and an unrelated user's handle.
        var second = await SignInRawAsync(factory, user.Email, user.Password);
        var unrelated = await SignInRawAsync(factory, other.Email, other.Password);

        // Replaying the retired handle on a fresh client fails and wipes every
        // handle belonging to that user.
        var replayed = await GetMeAsync(factory, cookieA);
        Assert.Equal(HttpStatusCode.Unauthorized, replayed.StatusCode);

        var bAfter = await SendAsync(session with { Cookies = cookiesB }, HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, bAfter.StatusCode);
        var dAfter = await SendAsync(second, HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, dAfter.StatusCode);
        var eAfter = await SendAsync(unrelated, HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, eAfter.StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var reuseEvents = await db.AccountSecurityEvents
            .Where(e => e.UserId == user.UserId && e.EventType == "SESSION_REUSE_DETECTED")
            .ToListAsync();
        var reuse = Assert.Single(reuseEvents);
        Assert.Equal(sidA, reuse.SessionId);

        // Replaying the consumed tombstone again is only a 401 — it must not
        // wipe a fresh login that happens afterwards.
        var fresh = await SignInRawAsync(factory, user.Email, user.Password);
        var replay2 = await GetMeAsync(factory, cookieA);
        Assert.Equal(HttpStatusCode.Unauthorized, replay2.StatusCode);
        var freshAfter = await SendAsync(fresh, HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, freshAfter.StatusCode);
        Assert.Equal(1, await db.AccountSecurityEvents
            .CountAsync(e => e.UserId == user.UserId && e.EventType == "SESSION_REUSE_DETECTED"));
    }

    [Fact]
    public async Task CredentialMutationRotatesHandleAndFailureIssuesNoCookie()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m21.cred@demo.local", "Cred", Password);
        using var factory = fx.CreateApiFactory();

        var session = await SignInRawAsync(factory, user.Email, user.Password);
        var stepRes = await SendAsync(session, HttpMethod.Post, "/api/auth/step-up",
            new StepUpRequest("password", Password, null, null));
        Assert.Equal(HttpStatusCode.OK, stepRes.StatusCode);
        var cookiesB = MergeCookies(session.Cookies, stepRes);
        var sidB = await LiveSidAsync(fx, user.UserId);
        var elevated = session with { Cookies = cookiesB };

        // A failed credential change must not emit a replacement handle.
        var wrong = await SendAsync(elevated, HttpMethod.Post, "/api/auth/password/change",
            new PasswordChangeRequest("WrongPass!2026", "NewPass!2026"));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.False(HasSessionCookie(wrong));

        var changed = await SendAsync(elevated, HttpMethod.Post, "/api/auth/password/change",
            new PasswordChangeRequest(Password, "NewPass!2026"));
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.True(HasSessionCookie(changed));
        var cookiesC = MergeCookies(cookiesB, changed);
        var sidC = await LiveSidAsync(fx, user.UserId);
        Assert.NotEqual(sidB, sidC);

        var me = await SendAsync(elevated with { Cookies = cookiesC }, HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var tombstoneB = await db.UserSessions.SingleAsync(s => s.SessionId == sidB);
        Assert.Equal(sidC, tombstoneB.ReplacedBySessionId);
    }

    [Fact]
    public async Task OrdinaryRequestDoesNotReissueCookieAndRenewLeavesRetiredRowDead()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m21.idle@demo.local", "Idle", Password);
        using var factory = fx.CreateApiFactory();

        var session = await SignInRawAsync(factory, user.Email, user.Password);
        var sidA = await LiveSidAsync(fx, user.UserId);

        // Capture the real stored ticket — including its valid security-stamp
        // claim — so the later renew fails only because the row is retired,
        // not because a fabricated principal lacks claims.
        var store = factory.Services.GetRequiredService<PostgresTicketStore>();
        var keyA = PostgresTicketStore.FormatKey(user.UserId, sidA);
        var liveTicketA = await store.RetrieveAsync(keyA);
        Assert.NotNull(liveTicketA);

        var stepRes = await SendAsync(session, HttpMethod.Post, "/api/auth/step-up",
            new StepUpRequest("password", Password, null, null));
        Assert.Equal(HttpStatusCode.OK, stepRes.StatusCode);
        var cookiesB = MergeCookies(session.Cookies, stepRes);

        // A normal authenticated GET never reissues the session cookie.
        var plain = await SendAsync(session with { Cookies = cookiesB }, HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, plain.StatusCode);
        Assert.False(HasSessionCookie(plain));

        // A cached in-flight ticket renew against the retired row writes nothing.
        byte[] tombstoneTicket;
        await using (var db = fx.CreateMigratorDbContext())
        {
            tombstoneTicket = (await db.UserSessions.SingleAsync(s => s.SessionId == sidA)).ProtectedTicket;
        }

        await store.RenewAsync(keyA, liveTicketA!);

        await using var db2 = fx.CreateMigratorDbContext();
        var after = (await db2.UserSessions.SingleAsync(s => s.SessionId == sidA)).ProtectedTicket;
        Assert.Equal(tombstoneTicket, after);
    }

    [Fact]
    public async Task StalePrincipalStampCannotPassTheSharedLockBoundary()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m21.stamp@demo.local", "Stamp", Password);
        using var factory = fx.CreateApiFactory();

        await SignInRawAsync(factory, user.Email, user.Password);
        var sidA = await LiveSidAsync(fx, user.UserId);
        string? stampBefore;
        await using (var db0 = fx.CreateMigratorDbContext())
        {
            stampBefore = (await db0.Users.SingleAsync(u => u.Id == user.UserId)).SecurityStamp;
        }

        // A request-bound principal whose stamp claim no longer matches the
        // committed account stamp must be rejected at the shared lock
        // boundary, before any credential mutation.
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<AtheraDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();

        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString("D")),
                new Claim(PostgresTicketStore.SessionIdClaim, sidA.ToString("D")),
                new Claim(PostgresTicketStore.SecurityStampClaim, "stale-stamp")
            ],
            IdentityConstants.ApplicationScheme));
        AtheraSession.Set(http, user.UserId, sidA);

        await Assert.ThrowsAsync<SessionRotationException>(async () =>
            await ActorScope.InActorScopeAsync(
                db, user.UserId,
                async ct => await SessionRotation.LockCurrentAsync(
                    http, db, users, clock, requireRecent: false, ct),
                CancellationToken.None, http));

        await using var check = fx.CreateMigratorDbContext();
        var row = await check.UserSessions.SingleAsync(s => s.SessionId == sidA);
        Assert.Null(row.RetiredAt);
        Assert.Null(row.RevokedAt);
        Assert.Equal(stampBefore,
            (await check.Users.SingleAsync(u => u.Id == user.UserId)).SecurityStamp);
    }

    [Fact]
    public async Task RequestBlockedBehindUncommittedRetirementGets401NotWipe()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var user = await fx.CreateTestUserAsync("m21.block@demo.local", "Block", Password);
        using var factory = fx.CreateApiFactory();

        var session = await SignInRawAsync(factory, user.Email, user.Password);
        var cookieA = SessionCookieValue(session.Cookies);
        var sidA = await LiveSidAsync(fx, user.UserId);
        var second = await SignInRawAsync(factory, user.Email, user.Password);

        // Simulate the rotation's uncommitted retirement: the row lock makes
        // the replayed request's single-statement retrieve wait past commit,
        // so its snapshot matches neither the live nor the replay branch.
        await using var txDb = fx.CreateMigratorDbContext();
        var tx = await txDb.Database.BeginTransactionAsync();
        var blockerPid = await txDb.Database
            .SqlQuery<int>($"SELECT pg_backend_pid() AS \"Value\"")
            .SingleAsync();
        await txDb.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE identity.user_sessions SET retired_at = {DateTimeOffset.UtcNow} WHERE session_id = {sidA}");

        var blockedRequest = GetMeAsync(factory, cookieA);
        var observed = false;
        try
        {
            await using var probe = fx.CreateMigratorDbContext();
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < deadline)
            {
                observed = await probe.Database.SqlQuery<bool>($"""
                    SELECT EXISTS (
                        SELECT 1 FROM pg_stat_activity
                        WHERE datname = current_database()
                          AND {blockerPid} = ANY (pg_blocking_pids(pid))) AS "Value"
                    """).SingleAsync();
                if (observed)
                {
                    break;
                }
                await Task.Delay(15);
            }
            Assert.True(observed, "The replayed request never blocked on the uncommitted retirement.");
        }
        finally
        {
            await tx.CommitAsync();
        }

        // The request reached PostgreSQL before the retirement committed:
        // plain 401 — no wipe, no audit, the other live device survives.
        Assert.Equal(HttpStatusCode.Unauthorized, (await blockedRequest).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(second, HttpMethod.Get, "/api/auth/me")).StatusCode);
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(0, await db.AccountSecurityEvents
                .CountAsync(e => e.UserId == user.UserId && e.EventType == "SESSION_REUSE_DETECTED"));
        }

        // A replay arriving after the tombstone committed IS theft: it wipes
        // every handle for the user and audits exactly once.
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetMeAsync(factory, cookieA)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(second, HttpMethod.Get, "/api/auth/me")).StatusCode);
        await using var db2 = fx.CreateMigratorDbContext();
        Assert.Equal(1, await db2.AccountSecurityEvents
            .CountAsync(e => e.UserId == user.UserId && e.EventType == "SESSION_REUSE_DETECTED"));
    }

    private sealed record RawClient(HttpClient Http, string Cookies, string CsrfToken);

    private static async Task<RawClient> SignInRawAsync(
        WebApplicationFactory<Program> factory, string email, string password, bool rememberMe = false)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrfRes = await client.GetAsync("/api/auth/csrf");
        var csrfCookie = CaptureAtheraCookies(csrfRes);
        var csrf = await csrfRes.Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password, rememberMe))
        };
        if (csrfCookie.Length > 0)
        {
            loginReq.Headers.Add("Cookie", csrfCookie);
        }
        loginReq.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        var loginRes = await client.SendAsync(loginReq);
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var body = await loginRes.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
        // The csrf cookie comes from the token endpoint; the session cookie
        // from login. Both must ride on subsequent requests.
        var cookies = MergeCookies(csrfCookie, loginRes);
        Assert.Contains("athera.session=", cookies);
        return new RawClient(client, cookies, body!.CsrfToken);
    }

    private static Task<HttpResponseMessage> GetMeAsync(
        WebApplicationFactory<Program> factory, string sessionCookieValue)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        req.Headers.Add("Cookie", $"athera.session={sessionCookieValue}");
        return client.SendAsync(req);
    }

    private static Task<HttpResponseMessage> SendAsync(
        RawClient session, HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Add("Cookie", session.Cookies);
        req.Headers.Add("X-CSRF-Token", session.CsrfToken);
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }
        return session.Http.SendAsync(req);
    }

    private static string CaptureAtheraCookies(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            return string.Empty;
        }
        return string.Join("; ", values
            .Select(v => v.Split(';')[0].Trim())
            .Where(p => p.StartsWith("athera.", StringComparison.Ordinal)));
    }

    private static string MergeCookies(string existing, HttpResponseMessage response)
    {
        var pairs = existing.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.Split('=', 2))
            .Where(kv => kv.Length == 2)
            .ToDictionary(kv => kv[0], kv => kv[1]);
        if (response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            foreach (var v in values)
            {
                var kv = v.Split(';')[0].Trim().Split('=', 2);
                if (kv.Length == 2 && kv[0].StartsWith("athera.", StringComparison.Ordinal))
                {
                    pairs[kv[0]] = kv[1];
                }
            }
        }
        return string.Join("; ", pairs.Select(kv => $"{kv.Key}={kv.Value}"));
    }

    private static bool HasSessionCookie(HttpResponseMessage response)
        => response.Headers.TryGetValues("Set-Cookie", out var values)
            && values.Any(v => v.StartsWith("athera.session=", StringComparison.Ordinal));

    private static string SessionCookieValue(string cookies)
        => cookies.Split(';', StringSplitOptions.TrimEntries)
            .Select(p => p.Split('=', 2))
            .Single(kv => kv[0] == "athera.session")[1];

    private static async Task<Guid> LiveSidAsync(PostgresTestDatabaseFixture fx, Guid userId)
    {
        await using var db = fx.CreateMigratorDbContext();
        return (await db.UserSessions.SingleAsync(
            s => s.UserId == userId && s.RevokedAt == null && s.RetiredAt == null)).SessionId;
    }
}
