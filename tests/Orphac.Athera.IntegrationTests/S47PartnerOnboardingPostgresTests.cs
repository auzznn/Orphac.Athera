using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.IntegrationTests.Infrastructure;

namespace Orphac.Athera.IntegrationTests;

public sealed class S47PartnerOnboardingPostgresTests
{
    private const string Password = "Pass!word1234";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static CreateOperatorPartnerRequest ValidRequest(string code, string adminEmail) => new(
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

    private static string ExtractRawToken(string setupLink)
    {
        var marker = "#token=";
        var idx = setupLink.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(idx > 0, $"setup link lacks fragment token: {setupLink}");
        return setupLink[(idx + marker.Length)..];
    }

    private static async Task<(HttpStatusCode Status, string Body, CreateOperatorPartnerResponse? Response)> PostCreateAsync(
        HttpClient client, CreateOperatorPartnerRequest request)
    {
        var res = await client.PostAsJsonAsync("/api/operator/partners", request);
        var body = await res.Content.ReadAsStringAsync();
        CreateOperatorPartnerResponse? parsed = null;
        if (res.StatusCode == HttpStatusCode.Created)
        {
            parsed = JsonSerializer.Deserialize<CreateOperatorPartnerResponse>(body, JsonOptions);
        }

        return (res.StatusCode, body, parsed);
    }

    [Fact]
    public async Task CreatePartner_HappyPath_ProvisionsWorkspaceBaselineAndRedeemableAdmin()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var code = $"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        var adminEmail = $"admin.{Guid.NewGuid():N}@test.local";
        var (status, body, created) = await PostCreateAsync(client, ValidRequest(code, adminEmail));
        Assert.Equal(HttpStatusCode.Created, status);
        Assert.NotNull(created);
        Assert.StartsWith("http://127.0.0.1:3200/setup-account#token=", created!.SetupLink);
        Assert.DoesNotContain("tokenHash", body, StringComparison.OrdinalIgnoreCase);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var tenant = await db.Tenants.SingleAsync(t => t.TenantId == created.TenantId);
            Assert.Equal("ACTIVE", tenant.Status);
            var entity = await db.LegalEntities.SingleAsync(e => e.LegalEntityId == created.EntityId);
            Assert.Equal("CUTOVER", entity.OperationalStatus);
            Assert.Equal(5, await db.ApprovalPolicies.CountAsync(p => p.TenantId == created.TenantId));
            Assert.Equal(1, await db.DeliveryTolerancePolicies.CountAsync(p => p.TenantId == created.TenantId));
            Assert.Equal(1, await db.InvoiceMatchPolicies.CountAsync(p => p.TenantId == created.TenantId));
            Assert.Equal(1, await db.Warehouses.CountAsync(w => w.TenantId == created.TenantId));
            Assert.Equal(4, await db.WarehouseLocations.CountAsync(l => l.TenantId == created.TenantId));

            var adminUser = await db.Users.SingleAsync(u => u.Id == created.AdminUserId);
            Assert.Null(adminUser.PasswordHash);
            Assert.False(adminUser.EmailConfirmed);
            var membership = await db.TenantMemberships.SingleAsync(m => m.TenantId == created.TenantId && m.UserId == created.AdminUserId);
            Assert.Equal("ACTIVE", membership.Status);
            var grants = await db.EntityAccessGrants.CountAsync(g => g.TenantId == created.TenantId && g.UserId == created.AdminUserId && g.Status == "ACTIVE");
            Assert.Equal(6, grants);

            var tokens = await db.Database.SqlQuery<string>($"SELECT token_hash AS \"Value\" FROM identity.account_setup_tokens WHERE user_id = {created.AdminUserId}").ToListAsync();
            Assert.Single(tokens);
            Assert.DoesNotContain(tokens[0], created.SetupLink);
            Assert.DoesNotContain(tokens[0], body);

            var profile = await db.Database.SqlQuery<string>($"SELECT legal_name AS \"Value\" FROM operator.workspace_profiles WHERE tenant_id = {created.TenantId}").SingleAsync();
            Assert.Equal($"{code} Legal Name", profile);
            var opAudit = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.audit_events WHERE event_type = 'PARTNER_CREATED' AND tenant_id = {created.TenantId} AND reason IS NOT NULL AND operator_user_id = {op.OperatorId}").SingleAsync();
            Assert.Equal(1, opAudit);
            var tenantAudit = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM audit.audit_events WHERE tenant_id = {created.TenantId} AND event_type = 'OPERATOR_PARTNER_CREATED'").SingleAsync();
            Assert.Equal(1, tenantAudit);
        }

        // The new admin redeems the link once, signs in, and sees exactly one workspace.
        // S51: the admin is a customer subject — redemption and sign-in happen on the customer plane.
        using var customerFactory = fx.CreateApiFactory();
        var rawToken = ExtractRawToken(created.SetupLink);
        await TestAuthFlow.RedeemAccountSetupAsync(customerFactory, rawToken, Password);
        using var admin = await TestAuthFlow.SignInAsync(customerFactory, adminEmail, Password);
        var me = await admin.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me", JsonOptions);
        Assert.NotNull(me);
        var workspaces = await admin.GetFromJsonAsync<JsonElement>("/api/workspaces", JsonOptions);
        Assert.Equal(1, workspaces.GetProperty("tenants").GetArrayLength());

        // Second redemption is uniformly invalid.
        using var anonymous = customerFactory.CreateClient();
        anonymous.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await (await anonymous.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var secondReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/account-setup")
        {
            Content = JsonContent.Create(new AccountSetupRequest(rawToken, "Other!Pass12345"))
        };
        secondReq.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        var second = await anonymous.SendAsync(secondReq);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Contains("setup_link_invalid", await second.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreatePartner_ConflictsValidationAndAtomicRollback()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var code = $"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        var adminEmail = $"admin.{Guid.NewGuid():N}@test.local";
        var first = await PostCreateAsync(client, ValidRequest(code, adminEmail));
        Assert.Equal(HttpStatusCode.Created, first.Status);

        var duplicate = await PostCreateAsync(client, ValidRequest(code, $"other.{Guid.NewGuid():N}@test.local"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.Status);
        Assert.Contains("partner_code_taken", duplicate.Body);

        var existingEmail = await PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), adminEmail));
        Assert.Equal(HttpStatusCode.Conflict, existingEmail.Status);
        Assert.Contains("admin_account_exists", existingEmail.Body);

        var badCode = ValidRequest("x", $"x.{Guid.NewGuid():N}@test.local");
        Assert.Equal(HttpStatusCode.BadRequest, (await PostCreateAsync(client, badCode)).Status);

        // Atomic rollback: an over-long NPWP fails inside the transaction after
        // earlier rows were staged; nothing may persist.
        var rollbackCode = $"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        var rollbackEmail = $"atomic.{Guid.NewGuid():N}@test.local";
        var failing = ValidRequest(rollbackCode, rollbackEmail) with { Npwp = new string('1', 65) };
        var res = await client.PostAsJsonAsync("/api/operator/partners", failing);
        Assert.Equal(HttpStatusCode.InternalServerError, res.StatusCode);
        await using var db = fx.CreateMigratorDbContext();
        Assert.False(await db.Tenants.AnyAsync(t => t.Code == rollbackCode));
        Assert.False(await db.Users.AnyAsync(u => u.Email == rollbackEmail));
        var auditCount = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.audit_events WHERE event_type = 'PARTNER_CREATED' AND payload_json::text LIKE '%{rollbackCode}%'").SingleAsync();
        Assert.Equal(0, auditCount);
    }

    [Fact]
    public async Task CreatePartner_DenialMatrixLeavesNoSideEffects()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);

        long baseline;
        await using (var db = fx.CreateMigratorDbContext())
        {
            baseline = await db.Tenants.LongCountAsync();
        }

        // S51: a non-operator cannot authenticate on the operator plane at all —
        // the wrong-plane failure is indistinguishable from a wrong password.
        var memberEmail = $"member.{Guid.NewGuid():N}@test.local";
        await fx.CreateTestUserAsync(memberEmail, "Member", Password);
        using var memberProbe = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        memberProbe.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var memberCsrf = await (await memberProbe.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var memberLoginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(memberEmail, Password, false))
        };
        memberLoginReq.Headers.Add(memberCsrf!.HeaderName, memberCsrf.RequestToken);
        var memberLogin = await memberProbe.SendAsync(memberLoginReq);
        Assert.Equal(HttpStatusCode.Unauthorized, memberLogin.StatusCode);
        Assert.Contains("invalid_credentials", await memberLogin.Content.ReadAsStringAsync());
        var req = ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), $"a.{Guid.NewGuid():N}@test.local");

        // Operator without MFA.
        using var passwordOnly = await TestAuthFlow.SignInAsync(factory, op.Email, Password);
        Assert.Equal(HttpStatusCode.Forbidden, (await passwordOnly.PostAsJsonAsync("/api/operator/partners", req)).StatusCode);

        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        // No step-up: strip sudo proof from the MFA session; the operator gate passes
        // and RequireRecentAuth must still deny before anything is written.
        var meNow = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me", JsonOptions);
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE identity.user_sessions SET sudo_until = {DateTimeOffset.UtcNow.AddMinutes(-1)}
                WHERE user_id = {meNow!.UserId} AND revoked_at IS NULL AND retired_at IS NULL
                """);
        }
        var noStepUp = await client.PostAsJsonAsync("/api/operator/partners", req);
        Assert.Equal(HttpStatusCode.Forbidden, noStepUp.StatusCode);
        Assert.Contains("step_up_required", await noStepUp.Content.ReadAsStringAsync());
        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);

        // No reason.
        var noReason = await client.PostAsJsonAsync("/api/operator/partners", req with { Reason = "  " });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Contains("reason_required", await noReason.Content.ReadAsStringAsync());

        // No CSRF header on the authenticated, stepped-up operator session.
        client.DefaultRequestHeaders.Remove("X-CSRF-Token");
        var csrfDenied = await client.PostAsJsonAsync("/api/operator/partners", req);
        Assert.Equal(HttpStatusCode.Forbidden, csrfDenied.StatusCode);

        await using var verify = fx.CreateMigratorDbContext();
        Assert.Equal(baseline, await verify.Tenants.LongCountAsync());
    }

    [Fact]
    public async Task AccountSetup_UniformInvalidSessionConflictAndPasswordRules()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var adminEmail = $"admin.{Guid.NewGuid():N}@test.local";
        var created = (await PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), adminEmail))).Response!;
        var rawToken = ExtractRawToken(created.SetupLink);
        using var customerFactory = fx.CreateApiFactory();

        async Task<HttpStatusCode> RedeemRaw(string token, string password, HttpClient? existing = null)
        {
            var anon = existing ?? customerFactory.CreateClient();
            anon.DefaultRequestHeaders.Remove("Origin");
            anon.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            var csrf = await (await anon.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/account-setup")
            {
                Content = JsonContent.Create(new AccountSetupRequest(token, password))
            };
            req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
            var res = await anon.SendAsync(req);
            return res.StatusCode;
        }

        // Unknown token.
        Assert.Equal(HttpStatusCode.BadRequest, await RedeemRaw("not-a-real-token", Password));
        // Weak password -> invalid_password, token stays live.
        Assert.Equal(HttpStatusCode.BadRequest, await RedeemRaw(rawToken, "short"));
        // Expired token is uniformly invalid.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE identity.account_setup_tokens SET expires_at_utc = {DateTimeOffset.UtcNow.AddMinutes(-1)}
                WHERE user_id = {created.AdminUserId}
                """);
        }
        Assert.Equal(HttpStatusCode.BadRequest, await RedeemRaw(rawToken, Password));
        // Restore expiry: redemption succeeds; signed-in redemption conflicts.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE identity.account_setup_tokens SET expires_at_utc = {DateTimeOffset.UtcNow.AddHours(70)}
                WHERE user_id = {created.AdminUserId}
                """);
        }

        var plainEmail = $"plain.{Guid.NewGuid():N}@test.local";
        await fx.CreateTestUserAsync(plainEmail, "Plain User", Password);
        using var signedIn = await TestAuthFlow.SignInAsync(customerFactory, plainEmail, Password);
        Assert.Equal(HttpStatusCode.Conflict, await RedeemRaw(rawToken, Password, signedIn));

        Assert.Equal(HttpStatusCode.NoContent, await RedeemRaw(rawToken, Password));

        // Re-issue revokes earlier live tokens (direct primitive test on real PG).
        var now = DateTimeOffset.UtcNow;
        await using var mdb = fx.CreateMigratorDbContext();
        await using var tx = await mdb.Database.BeginTransactionAsync();
        var (_, raw1) = await OperatorConsoleMutationEndpoints.IssueSetupTokenAsync(mdb, created.AdminUserId, null, "SETUP", now, CancellationToken.None);
        var (_, raw2) = await OperatorConsoleMutationEndpoints.IssueSetupTokenAsync(mdb, created.AdminUserId, null, "SETUP", now, CancellationToken.None);
        await tx.CommitAsync();
        Assert.Equal(HttpStatusCode.BadRequest, await RedeemRaw(raw1, "Another!Pass123"));
        // The newest token is live.
        Assert.Equal(HttpStatusCode.NoContent, await RedeemRaw(raw2, "Another!Pass123"));
    }

    [Fact]
    public async Task SuspendResumeBlocksTenantAndProfileEnforcesVersion()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var adminEmail = $"admin.{Guid.NewGuid():N}@test.local";
        var created = (await PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), adminEmail))).Response!;
        using var customerFactory = fx.CreateApiFactory();
        await TestAuthFlow.RedeemAccountSetupAsync(customerFactory, ExtractRawToken(created.SetupLink), Password);
        using var admin = await TestAuthFlow.SignInAsync(customerFactory, adminEmail, Password);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/me")).StatusCode);

        // Suspend: member blocked, audit rows written.
        var suspend = await client.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/suspend",
            new OperatorLifecycleRequest("Customer requested pause."));
        Assert.Equal(HttpStatusCode.OK, suspend.StatusCode);
        var suspendResult = await suspend.Content.ReadFromJsonAsync<OperatorLifecycleResponse>(JsonOptions);
        Assert.True(suspendResult!.Changed);
        var overviewPath = $"/api/workspaces/{created.TenantId}/entities/{created.EntityId}/admin/overview";
        var blocked = await admin.GetAsync(overviewPath);
        Assert.NotEqual(HttpStatusCode.OK, blocked.StatusCode);

        // Another tenant is unaffected.
        var otherEmail = $"other.{Guid.NewGuid():N}@test.local";
        var other = (await PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), otherEmail))).Response!;
        await TestAuthFlow.RedeemAccountSetupAsync(customerFactory, ExtractRawToken(other.SetupLink), Password);
        using var otherAdmin = await TestAuthFlow.SignInAsync(customerFactory, otherEmail, Password);
        Assert.Equal(HttpStatusCode.OK, (await otherAdmin.GetAsync($"/api/workspaces/{other.TenantId}/entities/{other.EntityId}/admin/overview")).StatusCode);

        // Idempotent no-op writes nothing.
        long auditBefore;
        await using (var db = fx.CreateMigratorDbContext())
        {
            auditBefore = await db.Database.SqlQuery<long>($"SELECT count(*) AS \"Value\" FROM operator.audit_events").SingleAsync();
        }
        var again = await client.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/suspend",
            new OperatorLifecycleRequest("Repeat attempt."));
        var againResult = await again.Content.ReadFromJsonAsync<OperatorLifecycleResponse>(JsonOptions);
        Assert.False(againResult!.Changed);
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(auditBefore, await db.Database.SqlQuery<long>($"SELECT count(*) AS \"Value\" FROM operator.audit_events").SingleAsync());
        }

        // Archived tenants refuse lifecycle changes.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE platform.tenants SET status = 'ARCHIVED' WHERE tenant_id = {created.TenantId}");
        }
        var archived = await client.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/resume",
            new OperatorLifecycleRequest("Try to resume archived."));
        Assert.Equal(HttpStatusCode.Conflict, archived.StatusCode);
        Assert.Contains("partner_archived", await archived.Content.ReadAsStringAsync());
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE platform.tenants SET status = 'SUSPENDED' WHERE tenant_id = {created.TenantId}");
        }

        // Resume restores access.
        var resume = await client.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/resume",
            new OperatorLifecycleRequest("Customer paid; resume service."));
        Assert.Equal(HttpStatusCode.OK, resume.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(overviewPath)).StatusCode);

        // Profile upsert + version conflict.
        var update = new UpdateOperatorProfileRequest("Legal", "Contact", "c@example.com", null, null, null, 1, "Updating billing contact.");
        var put = await client.PutAsJsonAsync($"/api/operator/partners/{created.TenantId}/profile", update);
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        var stale = await client.PutAsJsonAsync($"/api/operator/partners/{created.TenantId}/profile", update);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Contains("concurrency_conflict", await stale.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AddEntityAdmin_EnforcesNoAdminRuleAndSerializesRace()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var created = (await PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), $"admin.{Guid.NewGuid():N}@test.local"))).Response!;

        // Entity already has an admin: refused.
        var body = new AddOperatorEntityAdminRequest($"second.{Guid.NewGuid():N}@test.local", "Second Admin", "Recovery access.");
        var refused = await client.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/entities/{created.EntityId}/admins", body);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("entity_has_admin", await refused.Content.ReadAsStringAsync());

        // Remove the admin's grants (simulating a departed admin) then add is allowed.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE identity.entity_access_grants SET status = 'REVOKED', revoked_at_utc = {DateTimeOffset.UtcNow}
                WHERE tenant_id = {created.TenantId} AND legal_entity_id = {created.EntityId}
                """);
        }

        var first = client.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/entities/{created.EntityId}/admins", body);
        var second = client.PostAsJsonAsync($"/api/operator/partners/{created.TenantId}/entities/{created.EntityId}/admins",
            body with { Email = $"third.{Guid.NewGuid():N}@test.local" });
        var results = await Task.WhenAll(first, second);
        var statuses = results.Select(r => (int)r.StatusCode).OrderBy(x => x).ToArray();
        Assert.Equal(new[] { 201, 409 }, statuses);
    }

    [Fact]
    public async Task OperatorMigration_M58DownUpUpRestoresThePlane()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using var db = fx.CreateMigratorDbContext();

        await db.Database.MigrateAsync("20261207134545_M57_OperatorPlane");
        var setupGone = await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'identity' AND table_name = 'account_setup_tokens') AS \"Value\"").SingleAsync();
        Assert.False(setupGone);
        var profilesGone = await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'operator' AND table_name = 'workspace_profiles') AS \"Value\"").SingleAsync();
        Assert.False(profilesGone);

        await db.Database.MigrateAsync();
        var setupBack = await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'identity' AND table_name = 'account_setup_tokens') AS \"Value\"").SingleAsync();
        Assert.True(setupBack);
        await db.Database.MigrateAsync();
        var fn = await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace WHERE n.nspname = 'platform' AND p.proname = 'current_setup_token_hash') AS \"Value\"").SingleAsync();
        Assert.True(fn);
    }

    [Fact]
    public async Task AppRoleReadsSetupTokenOnlyWithMatchingGuc()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);
        var created = (await PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), $"admin.{Guid.NewGuid():N}@test.local"))).Response!;

        string hash;
        await using (var db = fx.CreateMigratorDbContext())
        {
            hash = await db.Database.SqlQuery<string>($"SELECT token_hash AS \"Value\" FROM identity.account_setup_tokens WHERE user_id = {created.AdminUserId}").SingleAsync();
        }

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        async Task<long> CountWithGuc(string? tokenHash)
        {
            await using var set = conn.CreateCommand();
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.setup_token_hash', @h, true), set_config('app.actor_user_id', '', true)";
            set.Parameters.AddWithValue("h", tokenHash ?? string.Empty);
            await set.ExecuteNonQueryAsync();
            await using var count = conn.CreateCommand();
            count.Transaction = tx;
            count.CommandText = "SELECT count(*) FROM identity.account_setup_tokens";
            return (long)(await count.ExecuteScalarAsync())!;
        }

        Assert.Equal(0L, await CountWithGuc(null));
        Assert.Equal(0L, await CountWithGuc("deadbeef"));
        Assert.Equal(1L, await CountWithGuc(hash));
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task AccountSetup_ParallelRedemptionsExactlyOneWins()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        // The production limiter deliberately serializes same-source redemptions; the
        // race under test is the database claim, so this factory relaxes only that.
        void RelaxLimiter(IServiceCollection services)
        {
            services.RemoveAll<Orphac.Athera.Api.Security.LoginAttemptLimiter>();
            services.AddSingleton(new Orphac.Athera.Api.Security.LoginAttemptLimiter(
                accountConcurrencyLimit: 8, sourcePermitLimit: 60, concurrencyPermitLimit: 8,
                concurrencyQueueLimit: 64, window: TimeSpan.FromMinutes(1)));
        }

        using var factory = fx.CreateOperatorPlaneFactory(configureServices: RelaxLimiter);
        using var customerFactory = fx.CreateApiFactory(configureServices: RelaxLimiter);
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var adminEmail = $"admin.{Guid.NewGuid():N}@test.local";
        var created = (await PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), adminEmail))).Response!;
        var rawToken = ExtractRawToken(created.SetupLink);

        const int attempts = 5;
        var passwords = Enumerable.Range(0, attempts).Select(i => $"Race!Pass{i}{Guid.NewGuid():N}"[..20]).ToArray();
        var clients = new List<HttpClient>();
        var tasks = new List<Task<(string Password, HttpStatusCode Status, string Body)>>();
        for (var i = 0; i < attempts; i++)
        {
            var anon = customerFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
            anon.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            clients.Add(anon);
        }

        foreach (var (anon, index) in clients.Select((c, i) => (c, i)))
        {
            var csrf = await (await anon.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
            var password = passwords[index];
            tasks.Add(Task.Run(async () =>
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/account-setup")
                {
                    Content = JsonContent.Create(new AccountSetupRequest(rawToken, password))
                };
                req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
                var res = await anon.SendAsync(req);
                return (password, res.StatusCode, await res.Content.ReadAsStringAsync());
            }));
        }

        var results = await Task.WhenAll(tasks);
        foreach (var anon in clients) anon.Dispose();

        var winners = results.Where(r => r.Status == HttpStatusCode.NoContent).ToArray();
        Assert.Single(winners);
        foreach (var loser in results.Where(r => r.Status != HttpStatusCode.NoContent))
        {
            Assert.Equal(HttpStatusCode.BadRequest, loser.Status);
            Assert.Contains("setup_link_invalid", loser.Body);
        }

        await using (var db = fx.CreateMigratorDbContext())
        {
            var events = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM audit.account_security_events WHERE user_id = {created.AdminUserId} AND event_type = 'ACCOUNT_SETUP_COMPLETED'").SingleAsync();
            Assert.Equal(1, events);
        }

        // The winning password signs in; a losing password does not.
        using var winner = await TestAuthFlow.SignInAsync(customerFactory, adminEmail, winners[0].Password);
        Assert.Equal(HttpStatusCode.OK, (await winner.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task CreatePartner_ParallelSameCodeExactlyOneWins()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var code = $"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        var first = PostCreateAsync(client, ValidRequest(code, $"a.{Guid.NewGuid():N}@test.local"));
        var second = PostCreateAsync(client, ValidRequest(code, $"b.{Guid.NewGuid():N}@test.local"));
        var results = await Task.WhenAll(first, second);

        Assert.Equal(1, results.Count(r => r.Status == HttpStatusCode.Created));
        var loser = results.Single(r => r.Status != HttpStatusCode.Created);
        Assert.Equal(HttpStatusCode.Conflict, loser.Status);
        Assert.Contains("partner_code_taken", loser.Body);

        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(1, await db.Tenants.CountAsync(t => t.Code == code.ToUpperInvariant()));
    }

    [Fact]
    public async Task CreatePartner_ParallelSameAdminEmailExactlyOneWins()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var op = await SeedOperatorAsync(fx);
        using var client = await SignInOperatorWithMfaAsync(factory, op.Email);

        var adminEmail = $"shared.{Guid.NewGuid():N}@test.local";
        var first = PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), adminEmail));
        var second = PostCreateAsync(client, ValidRequest($"PT{Guid.NewGuid():N}"[..8].ToUpperInvariant(), adminEmail));
        var results = await Task.WhenAll(first, second);

        Assert.Equal(1, results.Count(r => r.Status == HttpStatusCode.Created));
        var loser = results.Single(r => r.Status != HttpStatusCode.Created);
        Assert.Equal(HttpStatusCode.Conflict, loser.Status);
        Assert.Contains("admin_account_exists", loser.Body);

        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == adminEmail));
    }
}
