using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;

namespace Orphac.Athera.IntegrationTests;

public sealed class S49UserActionsPostgresTests
{
    private const string Password = "Pass!word1234";
    private const string NewPassword = "New!pass5678";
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

    private static async Task<HttpClient> RedeemAdminAndSignInAsync(WebApplicationFactory<Program> factory, CreateOperatorPartnerResponse created, string adminEmail)
    {
        var rawToken = created.SetupLink[(created.SetupLink.IndexOf("#token=", StringComparison.Ordinal) + 7)..];
        await TestAuthFlow.RedeemAccountSetupAsync(factory, rawToken, Password);
        return await TestAuthFlow.SignInAsync(factory, adminEmail, Password);
    }

    private static async Task<HttpStatusCode> TryLoginAsync(WebApplicationFactory<Program> factory, string email, string password)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await (await client.GetAsync("/api/auth/csrf"))
            .Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password, false))
        };
        req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        var res = await client.SendAsync(req);
        return res.StatusCode;
    }

    private static async Task<(HttpStatusCode Status, string Body)> PostActionAsync(HttpClient op, Guid userId, string action, object? body)
    {
        var res = await op.PostAsJsonAsync($"/api/operator/users/{userId}/{action}", body);
        return (res.StatusCode, await res.Content.ReadAsStringAsync());
    }

    private static async Task<int> CountOperatorAuditAsync(PostgresTestDatabaseFixture fx, string eventType, Guid userId)
    {
        await using var db = fx.CreateMigratorDbContext();
        return await db.Database.SqlQuery<int>($"""
            SELECT count(*)::int AS "Value" FROM operator.audit_events
            WHERE event_type = {eventType} AND subject_id = {userId.ToString("D")}
            """).SingleAsync();
    }

    private sealed record Fixture
    {
        public required PostgresTestDatabaseFixture Fx { get; init; }
        public required WebApplicationFactory<Program> Factory { get; init; }
        public required WebApplicationFactory<Program> CustomerFactory { get; init; }
        public required HttpClient Operator { get; init; }
        public required Guid OperatorUserId { get; init; }
        public required CreateOperatorPartnerResponse Partner { get; init; }
        public required string AdminEmail { get; init; }
        public required HttpClient Admin { get; init; }
        public required Guid AdminUserId { get; init; }
    }

    private static async Task<Fixture> SeedWorldAsync()
    {
        var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var factory = fx.CreateOperatorPlaneFactory();
        var customerFactory = fx.CreateApiFactory();
        var op = await SeedOperatorAsync(fx);
        var opClient = await SignInOperatorWithMfaAsync(factory, op.Email);
        var adminEmail = $"admin.{Guid.NewGuid():N}@test.local";
        var partner = await CreatePartnerAsync(opClient, FreshCode(), adminEmail);
        var admin = await RedeemAdminAndSignInAsync(customerFactory, partner, adminEmail);
        var me = await admin.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me", JsonOptions);
        return new Fixture
        {
            Fx = fx,
            Factory = factory,
            CustomerFactory = customerFactory,
            Operator = opClient,
            OperatorUserId = op.OperatorId,
            Partner = partner,
            AdminEmail = adminEmail,
            Admin = admin,
            AdminUserId = me!.UserId,
        };
    }

    [Fact]
    public async Task Deactivate_KillsLiveSessionBlocksSignIn_IdempotentNoOp_ReactivateRestores()
    {
        var w = await SeedWorldAsync();
        await using var fx = w.Fx;
        using var factory = w.Factory;

        // Baseline: the admin's session is live.
        Assert.Equal(HttpStatusCode.OK, (await w.Admin.GetAsync("/api/auth/me")).StatusCode);

        var (status, _) = await PostActionAsync(w.Operator, w.AdminUserId, "deactivate", new OperatorUserActionRequest("Fraud investigation."));
        Assert.Equal(HttpStatusCode.OK, status);

        // Live session is dead.
        Assert.Equal(HttpStatusCode.Unauthorized, (await w.Admin.GetAsync("/api/auth/me")).StatusCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var account = await db.UserAccounts.SingleAsync(u => u.UserId == w.AdminUserId);
            Assert.False(account.IsActive);
            var liveSessions = await db.Database.SqlQuery<int>($"""
                SELECT count(*)::int AS "Value" FROM identity.user_sessions
                WHERE user_id = {w.AdminUserId} AND revoked_at IS NULL AND retired_at IS NULL
                """).SingleAsync();
            Assert.Equal(0, liveSessions);
        }

        // Sign-in is blocked.
        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(w.CustomerFactory, w.AdminEmail, Password));

        // Idempotent no-op: changed=false and no additional audit rows.
        var auditBefore = await CountOperatorAuditAsync(fx, "USER_DEACTIVATED", w.AdminUserId);
        Assert.Equal(1, auditBefore);
        var (noopStatus, noopBody) = await PostActionAsync(w.Operator, w.AdminUserId, "deactivate", new OperatorUserActionRequest("Repeat attempt."));
        Assert.Equal(HttpStatusCode.OK, noopStatus);
        Assert.Contains("\"changed\":false", noopBody);
        Assert.Equal(1, await CountOperatorAuditAsync(fx, "USER_DEACTIVATED", w.AdminUserId));

        // Reset-link on an inactive account is refused.
        var (linkStatus, linkBody) = await PostActionAsync(w.Operator, w.AdminUserId, "setup-link", new OperatorUserActionRequest("Reset while inactive."));
        Assert.Equal(HttpStatusCode.Conflict, linkStatus);
        Assert.Contains("account_inactive", linkBody);

        // Reactivate restores sign-in; idempotent no-op on second call.
        var (reStatus, reBody) = await PostActionAsync(w.Operator, w.AdminUserId, "reactivate", new OperatorUserActionRequest("Cleared."));
        Assert.Equal(HttpStatusCode.OK, reStatus);
        Assert.Contains("\"changed\":true", reBody);
        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(w.CustomerFactory, w.AdminEmail, Password));

        var (reNoopStatus, reNoopBody) = await PostActionAsync(w.Operator, w.AdminUserId, "reactivate", new OperatorUserActionRequest("Repeat."));
        Assert.Equal(HttpStatusCode.OK, reNoopStatus);
        Assert.Contains("\"changed\":false", reNoopBody);
    }

    [Fact]
    public async Task RevokeSessions_ReturnsCountAndKillsLiveSessions()
    {
        var w = await SeedWorldAsync();
        await using var fx = w.Fx;
        using var factory = w.Factory;

        var (status, body) = await PostActionAsync(w.Operator, w.AdminUserId, "revoke-sessions", new OperatorUserActionRequest("Suspicious device."));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("\"revokedCount\":1", body);

        Assert.Equal(HttpStatusCode.Unauthorized, (await w.Admin.GetAsync("/api/auth/me")).StatusCode);

        // Second revoke counts zero live sessions.
        var (status2, body2) = await PostActionAsync(w.Operator, w.AdminUserId, "revoke-sessions", new OperatorUserActionRequest("Again."));
        Assert.Equal(HttpStatusCode.OK, status2);
        Assert.Contains("\"revokedCount\":0", body2);

        // Account stays active: sign-in still works.
        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(w.CustomerFactory, w.AdminEmail, Password));
    }

    [Fact]
    public async Task SetupLink_RedeemsAndOldPasswordFails()
    {
        var w = await SeedWorldAsync();
        await using var fx = w.Fx;
        using var factory = w.Factory;

        var (status, body) = await PostActionAsync(w.Operator, w.AdminUserId, "setup-link", new OperatorUserActionRequest("User forgot password."));
        Assert.Equal(HttpStatusCode.OK, status);
        var response = JsonSerializer.Deserialize<OperatorUserSetupLinkResponse>(body, JsonOptions)!;
        var rawToken = response.SetupLink[(response.SetupLink.IndexOf("#token=", StringComparison.Ordinal) + 7)..];

        await TestAuthFlow.RedeemAccountSetupAsync(w.CustomerFactory, rawToken, NewPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, await TryLoginAsync(w.CustomerFactory, w.AdminEmail, Password));
        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(w.CustomerFactory, w.AdminEmail, NewPassword));
    }

    [Fact]
    public async Task SetupLink_ReissueRevokesTheFirstLink()
    {
        var w = await SeedWorldAsync();
        await using var fx = w.Fx;
        using var factory = w.Factory;

        var (_, body1) = await PostActionAsync(w.Operator, w.AdminUserId, "setup-link", new OperatorUserActionRequest("First."));
        var link1 = JsonSerializer.Deserialize<OperatorUserSetupLinkResponse>(body1, JsonOptions)!;
        var (_, body2) = await PostActionAsync(w.Operator, w.AdminUserId, "setup-link", new OperatorUserActionRequest("Second."));
        var link2 = JsonSerializer.Deserialize<OperatorUserSetupLinkResponse>(body2, JsonOptions)!;

        var raw1 = link1.SetupLink[(link1.SetupLink.IndexOf("#token=", StringComparison.Ordinal) + 7)..];
        var raw2 = link2.SetupLink[(link2.SetupLink.IndexOf("#token=", StringComparison.Ordinal) + 7)..];

        // First link is dead; second redeems.
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await (await client.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/account-setup")
        {
            Content = JsonContent.Create(new AccountSetupRequest(raw1, NewPassword))
        };
        req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(req)).StatusCode);

        await TestAuthFlow.RedeemAccountSetupAsync(w.CustomerFactory, raw2, NewPassword);
        Assert.Equal(HttpStatusCode.OK, await TryLoginAsync(w.CustomerFactory, w.AdminEmail, NewPassword));
    }

    [Fact]
    public async Task SetupLink_RevokedByDeactivate()
    {
        var w = await SeedWorldAsync();
        await using var fx = w.Fx;
        using var factory = w.Factory;

        var (_, body) = await PostActionAsync(w.Operator, w.AdminUserId, "setup-link", new OperatorUserActionRequest("Reset."));
        var link = JsonSerializer.Deserialize<OperatorUserSetupLinkResponse>(body, JsonOptions)!;
        var raw = link.SetupLink[(link.SetupLink.IndexOf("#token=", StringComparison.Ordinal) + 7)..];

        var (status, _) = await PostActionAsync(w.Operator, w.AdminUserId, "deactivate", new OperatorUserActionRequest("Lockdown."));
        Assert.Equal(HttpStatusCode.OK, status);

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await (await client.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/account-setup")
        {
            Content = JsonContent.Create(new AccountSetupRequest(raw, NewPassword))
        };
        req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task OperatorTarget_AndSelfTarget_Refused()
    {
        var w = await SeedWorldAsync();
        await using var fx = w.Fx;
        using var factory = w.Factory;

        // Self-target (the actor is an operator).
        var (selfStatus, selfBody) = await PostActionAsync(w.Operator, w.OperatorUserId, "deactivate", new OperatorUserActionRequest("Self."));
        Assert.Equal(HttpStatusCode.Forbidden, selfStatus);
        Assert.Contains("operator_target_forbidden", selfBody);

        // Another operator as target.
        var other = await SeedOperatorAsync(fx);
        var (otherStatus, otherBody) = await PostActionAsync(w.Operator, other.OperatorId, "revoke-sessions", new OperatorUserActionRequest("Other operator."));
        Assert.Equal(HttpStatusCode.Forbidden, otherStatus);
        Assert.Contains("operator_target_forbidden", otherBody);

        // Unknown user.
        var (nfStatus, nfBody) = await PostActionAsync(w.Operator, Guid.NewGuid(), "deactivate", new OperatorUserActionRequest("Ghost."));
        Assert.Equal(HttpStatusCode.NotFound, nfStatus);
        Assert.Contains("user_not_found", nfBody);
    }

    [Fact]
    public async Task NonOperator_NoMfa_NoStepUp_NoReason_DeniedWithNoSideEffects()
    {
        var w = await SeedWorldAsync();
        await using var fx = w.Fx;
        using var factory = w.Factory;

        var body = new OperatorUserActionRequest("Should not land.");

        // S51: the customer admin's session lives on the customer plane — where operator
        // routes are never mapped, so the probe is a bare 404.
        Assert.Equal(HttpStatusCode.NotFound,
            (await w.Admin.PostAsJsonAsync($"/api/operator/users/{w.AdminUserId}/deactivate", body)).StatusCode);

        // Operator signed in without step-up or MFA.
        var freshEmail = (await SeedOperatorAsync(fx)).Email;
        using var noStepUp = await TestAuthFlow.SignInAsync(factory, freshEmail, Password);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await noStepUp.PostAsJsonAsync($"/api/operator/users/{w.AdminUserId}/deactivate", body)).StatusCode);

        // Step-up done but no MFA evidence in the session.
        await TestAuthFlow.StepUpWithPasswordAsync(noStepUp, Password);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await noStepUp.PostAsJsonAsync($"/api/operator/users/{w.AdminUserId}/deactivate", body)).StatusCode);

        // Missing reason on a fully gated operator.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await w.Operator.PostAsJsonAsync($"/api/operator/users/{w.AdminUserId}/deactivate", new OperatorUserActionRequest("  "))).StatusCode);

        // No side effects: account active, session live, no audit rows.
        Assert.Equal(HttpStatusCode.OK, (await w.Admin.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(0, await CountOperatorAuditAsync(fx, "USER_DEACTIVATED", w.AdminUserId));
        await using var db = fx.CreateMigratorDbContext();
        Assert.True((await db.UserAccounts.SingleAsync(u => u.UserId == w.AdminUserId)).IsActive);
    }

    [Fact]
    public async Task TargetSeesSecurityEvents_AndTenantAuditRowsPerActiveMembership()
    {
        var w = await SeedWorldAsync();
        await using var fx = w.Fx;
        using var factory = w.Factory;

        var (status, _) = await PostActionAsync(w.Operator, w.AdminUserId, "deactivate", new OperatorUserActionRequest("Audit check."));
        Assert.Equal(HttpStatusCode.OK, status);
        var (rstatus, _) = await PostActionAsync(w.Operator, w.AdminUserId, "reactivate", new OperatorUserActionRequest("Audit check."));
        Assert.Equal(HttpStatusCode.OK, rstatus);
        var (lstatus, _) = await PostActionAsync(w.Operator, w.AdminUserId, "setup-link", new OperatorUserActionRequest("Audit check."));
        Assert.Equal(HttpStatusCode.OK, lstatus);
        var (vstatus, _) = await PostActionAsync(w.Operator, w.AdminUserId, "revoke-sessions", new OperatorUserActionRequest("Audit check."));
        Assert.Equal(HttpStatusCode.OK, vstatus);

        // The target sees all four event types in their own activity feed.
        using var target = await TestAuthFlow.SignInAsync(w.CustomerFactory, w.AdminEmail, Password);
        var events = await target.GetFromJsonAsync<SecurityEventListResponse>("/api/auth/security-events", JsonOptions);
        var types = events!.Events.Select(e => e.EventType).ToHashSet();
        Assert.Contains("DEACTIVATED_BY_ORPHAC", types);
        Assert.Contains("REACTIVATED_BY_ORPHAC", types);
        Assert.Contains("RESET_LINK_ISSUED_BY_ORPHAC", types);
        Assert.Contains("SESSIONS_REVOKED_BY_ORPHAC", types);

        // Tenant audit rows exist per active membership (one tenant here).
        await using var db = fx.CreateMigratorDbContext();
        foreach (var eventType in new[] { "OPERATOR_USER_DEACTIVATED", "OPERATOR_USER_REACTIVATED", "OPERATOR_USER_RESET_LINK_ISSUED", "OPERATOR_USER_SESSIONS_REVOKED" })
        {
            var count = await db.Database.SqlQuery<int>($"""
                SELECT count(*)::int AS "Value" FROM audit.audit_events
                WHERE tenant_id = {w.Partner.TenantId} AND event_type = {eventType} AND subject_id = {w.AdminUserId.ToString("D")}
                """).SingleAsync();
            Assert.Equal(1, count);
        }

        // Operator audit rows for all four actions.
        Assert.Equal(1, await CountOperatorAuditAsync(fx, "USER_DEACTIVATED", w.AdminUserId));
        Assert.Equal(1, await CountOperatorAuditAsync(fx, "USER_REACTIVATED", w.AdminUserId));
        Assert.Equal(1, await CountOperatorAuditAsync(fx, "USER_RESET_LINK_ISSUED", w.AdminUserId));
        Assert.Equal(1, await CountOperatorAuditAsync(fx, "USER_SESSIONS_REVOKED", w.AdminUserId));
    }

    [Fact]
    public async Task OperatorMigration_M60DownUpUpRestoresTheGrants()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        // Down to M59: policies and grants gone.
        await MigrateToAsync(fx, "M59_SubscriptionTerms");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT count(*)::int FROM pg_policies
                WHERE policyname IN ('p_user_accounts_operator_update', 'p_user_sessions_operator_update', 'p_account_security_events_operator_insert')
                """;
            Assert.Equal(0, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
        }

        // Up to M60 twice, verifying structure.
        await MigrateToAsync(fx, "M60_OperatorUserActions");
        await MigrateToAsync(fx, "M60_OperatorUserActions");
        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT count(*)::int FROM pg_policies
                WHERE policyname IN ('p_user_accounts_operator_update', 'p_user_sessions_operator_update', 'p_account_security_events_operator_insert')
                """;
            Assert.Equal(3, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
        }

        await MigrateToAsync(fx, null);
    }

    private static async Task MigrateToAsync(PostgresTestDatabaseFixture fx, string? target)
    {
        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync(target);
    }
}
