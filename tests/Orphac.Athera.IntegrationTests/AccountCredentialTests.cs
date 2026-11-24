using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Identity;

namespace Orphac.Athera.IntegrationTests;

public sealed class AccountCredentialTests : IClassFixture<PostgresTestDatabaseFixture>
{
    private const string Password = "CorrectHorse7!";
    private static readonly JsonSerializerOptions JsonOptions = TestAuthFlow.JsonOptions;
    private readonly PostgresTestDatabaseFixture fx;

    public AccountCredentialTests(PostgresTestDatabaseFixture fixture) => fx = fixture;

    private sealed class CapturingAccountSecurityMail : IAccountSecurityMail
    {
        public List<(string To, string Body)> Sent { get; } = [];
        public bool FailAll { get; set; }

        public Task<bool> SendAsync(string toEmail, string subject, string body, CancellationToken ct)
        {
            if (FailAll)
            {
                return Task.FromResult(false);
            }

            Sent.Add((toEmail, body));
            return Task.FromResult(true);
        }

        public static string ExtractCode(string body)
            => body[(body.LastIndexOf(": ", StringComparison.Ordinal) + 2)..].Trim();
    }

    private WebApplicationFactory<Program> FactoryWithMail(out CapturingAccountSecurityMail mail)
    {
        var factory = fx.CreateApiFactory(services =>
        {
            services.RemoveAll<IAccountSecurityMail>();
            services.AddSingleton<CapturingAccountSecurityMail>();
            services.AddSingleton<IAccountSecurityMail>(
                sp => sp.GetRequiredService<CapturingAccountSecurityMail>());
        });
        mail = factory.Services.GetRequiredService<CapturingAccountSecurityMail>();
        return factory;
    }

    private async Task<MfaSetupResponse> EnrollMfaAsync(HttpClient client, string password)
    {
        await TestAuthFlow.StepUpWithPasswordAsync(client, password);
        var setup = await client.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var body = (await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions))!;
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/mfa/verify",
            new MfaVerifyRequest(TestAuthFlow.ComputeTotpCode(body.SharedKey)))).StatusCode);
        return body;
    }

    private static async Task<string> ProblemCodeAsync(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.False(string.IsNullOrEmpty(body));
        return body;
    }

    [Fact]
    public async Task M20_API_01_credential_mutations_require_step_up()
    {
        using var factory = FactoryWithMail(out _);
        var user = await fx.CreateTestUserAsync("cred-guard@athera.test", "Guard", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            "/api/auth/password/change", new PasswordChangeRequest(Password, "NewPass1!"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            "/api/auth/email/change", new EmailChangeRequest("guard2@athera.test"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            "/api/auth/email/confirm", new EmailCodeRequest("x"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            "/api/auth/email/revoke", new EmailCodeRequest("x"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/auth/mfa/reset", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            "/api/auth/mfa/reset/confirm", new MfaResetConfirmRequest("123456"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/auth/mfa/disable", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/auth/mfa/recovery-codes", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/auth/passkeys/AAAA")).StatusCode);

        Assert.Contains("step_up_required", await ProblemCodeAsync(
            await client.PostAsJsonAsync("/api/auth/password/change",
                new PasswordChangeRequest(Password, "NewPass1!"))));

        // Settings read needs only authentication.
        var passkeys = await client.GetFromJsonAsync<PasskeyListResponse>("/api/auth/passkeys", JsonOptions);
        Assert.NotNull(passkeys);
        Assert.Empty(passkeys!.Passkeys);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
            Assert.Equal(user.Email, stored.Email);
        }
    }

    [Fact]
    public async Task M20_API_02_password_change_invalidates_old_and_revokes_others()
    {
        using var factory = FactoryWithMail(out _);
        var user = await fx.CreateTestUserAsync("cred-pw@athera.test", "Pw", Password);
        using var clientA = await TestAuthFlow.SignInAsync(factory, user.Email, Password);
        using var clientB = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(clientA, Password);
        var res = await clientA.PostAsJsonAsync("/api/auth/password/change",
            new PasswordChangeRequest(Password, "RotatedHorse9!"));
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);

        // Wrong current password is refused without touching anything.
        using var clientC = await TestAuthFlow.SignInAsync(factory, user.Email, "RotatedHorse9!");
        await TestAuthFlow.StepUpWithPasswordAsync(clientC, "RotatedHorse9!");
        var bad = await clientC.PostAsJsonAsync("/api/auth/password/change",
            new PasswordChangeRequest("NotThePassword1!", "AnotherHorse9!"));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var identityUser = await um.FindByIdAsync(user.UserId.ToString("D"));
            Assert.Equal(1, identityUser!.AccessFailedCount);
        }

        // Other pre-change session is dead, this session still works.
        Assert.Equal(HttpStatusCode.Unauthorized, (await clientB.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync("/api/auth/me")).StatusCode);

        // Own sudo was cleared by the credential change.
        var stale = await clientA.PostAsJsonAsync("/api/auth/password/change",
            new PasswordChangeRequest("RotatedHorse9!", "ThirdHorse9!"));
        Assert.Equal(HttpStatusCode.Forbidden, stale.StatusCode);
        Assert.Contains("step_up_required", await stale.Content.ReadAsStringAsync());

        // Old password no longer signs in.
        using var oldLogin = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false, HandleCookies = true
        });
        oldLogin.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await oldLogin.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf", JsonOptions);
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(user.Email, Password, false))
        };
        req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await oldLogin.SendAsync(req)).StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(1, await db.AccountSecurityEvents.CountAsync(
            e => e.UserId == user.UserId && e.EventType == "PASSWORD_CHANGED"));
    }

    [Fact]
    public async Task M20_API_03_email_change_dual_channel_then_post_confirm_veto()
    {
        using var factory = FactoryWithMail(out var mail);
        var user = await fx.CreateTestUserAsync("cred-mail@athera.test", "Mail", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var res = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("new-mail@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        Assert.Equal(string.Empty, (await res.Content.ReadAsStringAsync()).Trim());

        var oldMail = mail.Sent.Where(m => m.To == user.Email).ToList();
        var newMail = mail.Sent.Where(m => m.To == "new-mail@athera.test").ToList();
        Assert.Single(oldMail);
        Assert.Single(newMail);
        var revokeCode = CapturingAccountSecurityMail.ExtractCode(oldMail[0].Body);
        var confirmCode = CapturingAccountSecurityMail.ExtractCode(newMail[0].Body);
        Assert.DoesNotContain(confirmCode, oldMail[0].Body);
        Assert.DoesNotContain(revokeCode, newMail[0].Body);

        var confirmed = await client.PostAsJsonAsync("/api/auth/email/confirm",
            new EmailCodeRequest(confirmCode));
        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);
        await using (var db = fx.CreateMigratorDbContext())
        {
            var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
            Assert.Equal("new-mail@athera.test", stored.Email);
            Assert.Equal("new-mail@athera.test", stored.UserName);
        }

        // Old-inbox veto inside the window reverts to the previous address.
        // The confirm consumed this session's elevation; step up again.
        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var revoked = await client.PostAsJsonAsync("/api/auth/email/revoke",
            new EmailCodeRequest(revokeCode));
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        await using var db2 = fx.CreateMigratorDbContext();
        var reverted = await db2.Users.SingleAsync(u => u.Id == user.UserId);
        Assert.Equal(user.Email, reverted.Email);

        // One-time: a second veto attempt is refused. The successful veto
        // cleared elevation, so re-prove before retrying.
        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var replay = await client.PostAsJsonAsync("/api/auth/email/revoke",
            new EmailCodeRequest(revokeCode));
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
    }

    [Fact]
    public async Task M20_API_04_email_veto_before_confirm_cancels_pending()
    {
        using var factory = FactoryWithMail(out var mail);
        var user = await fx.CreateTestUserAsync("cred-veto@athera.test", "Veto", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var res = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("veto-new@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);

        var confirmCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == "veto-new@athera.test").Body);
        var revokeCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == user.Email).Body);

        var revoked = await client.PostAsJsonAsync("/api/auth/email/revoke",
            new EmailCodeRequest(revokeCode));
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var confirm = await client.PostAsJsonAsync("/api/auth/email/confirm",
            new EmailCodeRequest(confirmCode));
        Assert.Equal(HttpStatusCode.BadRequest, confirm.StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
        Assert.Equal(user.Email, stored.Email);
    }

    [Fact]
    public async Task M20_API_05_email_codes_reject_wrong_channel_and_wrong_account()
    {
        using var factory = FactoryWithMail(out var mail);
        var user = await fx.CreateTestUserAsync("cred-swap@athera.test", "Swap", Password);
        var other = await fx.CreateTestUserAsync("cred-other@athera.test", "Other", Password);
        using var clientA = await TestAuthFlow.SignInAsync(factory, user.Email, Password);
        using var clientB = await TestAuthFlow.SignInAsync(factory, other.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(clientA, Password);
        var res = await clientA.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("swap-new@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var confirmCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == "swap-new@athera.test").Body);
        var revokeCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == user.Email).Body);

        // Revocation code in the confirmation channel is rejected.
        Assert.Equal(HttpStatusCode.BadRequest, (await clientA.PostAsJsonAsync(
            "/api/auth/email/confirm", new EmailCodeRequest(revokeCode))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await clientA.PostAsJsonAsync(
            "/api/auth/email/revoke", new EmailCodeRequest(confirmCode))).StatusCode);

        // Another account cannot consume the pending change.
        await TestAuthFlow.StepUpWithPasswordAsync(clientB, Password);
        Assert.Equal(HttpStatusCode.BadRequest, (await clientB.PostAsJsonAsync(
            "/api/auth/email/confirm", new EmailCodeRequest(confirmCode))).StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
        Assert.Equal(user.Email, stored.Email);
    }

    [Fact]
    public async Task M20_API_06_email_change_mail_failure_rolls_back()
    {
        using var factory = FactoryWithMail(out var mail);
        mail.FailAll = true;
        var user = await fx.CreateTestUserAsync("cred-fail@athera.test", "Fail", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var res = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("fail-new@athera.test"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, res.StatusCode);
        Assert.Empty(mail.Sent);

        await using var db = fx.CreateMigratorDbContext();
        var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
        Assert.Equal(user.Email, stored.Email);
    }

    [Fact]
    public async Task M20_API_07_mfa_reset_wrong_code_preserves_valid_confirm_rotates()
    {
        using var factory = FactoryWithMail(out _);
        var user = await fx.CreateTestUserAsync("cred-reset@athera.test", "Reset", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);
        var enrolled = await EnrollMfaAsync(client, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var codes = await client.PostAsync("/api/auth/mfa/recovery-codes", null);
        Assert.Equal(HttpStatusCode.OK, codes.StatusCode);
        var rotatedCodes = (await codes.Content.ReadFromJsonAsync<RecoveryCodesResponse>(JsonOptions))!.Codes;

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var reset = await client.PostAsync("/api/auth/mfa/reset", null);
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        var staged = (await reset.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions))!;
        Assert.NotEqual(enrolled.SharedKey, staged.SharedKey);

        var wrong = await client.PostAsJsonAsync("/api/auth/mfa/reset/confirm",
            new MfaResetConfirmRequest("000000"));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var identityUser = await um.FindByIdAsync(user.UserId.ToString("D"));
            Assert.Equal(1, identityUser!.AccessFailedCount);
        }

        // Existing factor still proves step-up while the reset is pending.
        var stepUp = await client.PostAsJsonAsync("/api/auth/step-up",
            new StepUpRequest("totp", Code: TestAuthFlow.ComputeTotpCode(enrolled.SharedKey)));
        Assert.Equal(HttpStatusCode.OK, stepUp.StatusCode);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var confirm = await client.PostAsJsonAsync("/api/auth/mfa/reset/confirm",
            new MfaResetConfirmRequest(TestAuthFlow.ComputeTotpCode(staged.SharedKey)));
        Assert.Equal(HttpStatusCode.NoContent, confirm.StatusCode);
        using (var scope2 = factory.Services.CreateScope())
        {
            var um = scope2.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var identityUser = await um.FindByIdAsync(user.UserId.ToString("D"));
            Assert.Equal(0, identityUser!.AccessFailedCount);
        }

        // Recovery codes issued before the reset were invalidated by it.
        var (stalePending, _) = await TestAuthFlow.SignInPendingMfaAsync(factory, user.Email, Password);
        var staleCode = await stalePending.PostAsJsonAsync("/api/auth/mfa/challenge",
            new MfaChallengeRequest(RecoveryCode: rotatedCodes[0]));
        Assert.Equal(HttpStatusCode.Unauthorized, staleCode.StatusCode);

        // Old key is dead, new key proves step-up.
        var oldKey = await client.PostAsJsonAsync("/api/auth/step-up",
            new StepUpRequest("totp", Code: TestAuthFlow.ComputeTotpCode(enrolled.SharedKey)));
        Assert.Equal(HttpStatusCode.Forbidden, oldKey.StatusCode);
        var newKey = await client.PostAsJsonAsync("/api/auth/step-up",
            new StepUpRequest("totp", Code: TestAuthFlow.ComputeTotpCode(staged.SharedKey)));
        Assert.Equal(HttpStatusCode.OK, newKey.StatusCode);
    }

    [Fact]
    public async Task M20_API_08_recovery_codes_rotate_and_redeem_once()
    {
        using var factory = FactoryWithMail(out _);
        var user = await fx.CreateTestUserAsync("cred-rc@athera.test", "Rc", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);
        await EnrollMfaAsync(client, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var first = (await (await client.PostAsync("/api/auth/mfa/recovery-codes", null))
            .Content.ReadFromJsonAsync<RecoveryCodesResponse>(JsonOptions))!;
        // Each issuance clears elevation; re-prove before the next rotation.
        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var second = (await (await client.PostAsync("/api/auth/mfa/recovery-codes", null))
            .Content.ReadFromJsonAsync<RecoveryCodesResponse>(JsonOptions))!;
        Assert.Equal(10, second.Codes.Length);
        Assert.NotEqual(first.Codes, second.Codes);

        // Rotated-out code is refused; tampered code is refused.
        var (pending1, _) = await TestAuthFlow.SignInPendingMfaAsync(factory, user.Email, Password);
        var stale = await pending1.PostAsJsonAsync("/api/auth/mfa/challenge",
            new MfaChallengeRequest(RecoveryCode: first.Codes[0]));
        Assert.Equal(HttpStatusCode.Unauthorized, stale.StatusCode);
        var tampered = await pending1.PostAsJsonAsync("/api/auth/mfa/challenge",
            new MfaChallengeRequest(RecoveryCode: "AAAAA-BBBBB"));
        Assert.Equal(HttpStatusCode.Unauthorized, tampered.StatusCode);

        var ok = await pending1.PostAsJsonAsync("/api/auth/mfa/challenge",
            new MfaChallengeRequest(RecoveryCode: second.Codes[0]));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

        // Recovery grant deliberately excludes 'mfa' evidence.
        await using (var db = fx.CreateMigratorDbContext())
        {
            var row = await db.UserSessions
                .Where(s => s.UserId == user.UserId)
                .OrderByDescending(s => s.CreatedAt)
                .FirstAsync();
            Assert.Equal(new[] { "pwd", "recovery" }, row.Amr);
        }

        // The same code cannot be redeemed twice.
        var (pending2, _) = await TestAuthFlow.SignInPendingMfaAsync(factory, user.Email, Password);
        var replay = await pending2.PostAsJsonAsync("/api/auth/mfa/challenge",
            new MfaChallengeRequest(RecoveryCode: second.Codes[0]));
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task M20_API_09_mfa_disable_downgrades_amr_and_clears_factor()
    {
        using var factory = FactoryWithMail(out _);
        var user = await fx.CreateTestUserAsync("cred-disable@athera.test", "Disable", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);
        var enrolled = await EnrollMfaAsync(client, Password);

        // Complete a real MFA login so this session carries mfa evidence.
        var (pending, _) = await TestAuthFlow.SignInPendingMfaAsync(factory, user.Email, Password);
        var done = await pending.PostAsJsonAsync("/api/auth/mfa/challenge",
            new MfaChallengeRequest(TestAuthFlow.ComputeTotpCode(enrolled.SharedKey)));
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        var session = await done.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
        pending.DefaultRequestHeaders.Remove("X-CSRF-Token");
        pending.DefaultRequestHeaders.Add("X-CSRF-Token", session!.CsrfToken);

        await TestAuthFlow.StepUpWithPasswordAsync(pending, Password);
        var res = await pending.PostAsync("/api/auth/mfa/disable", null);
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
        Assert.False(stored.TwoFactorEnabled);
        var rows = await db.UserSessions.Where(s => s.UserId == user.UserId).ToListAsync();
        Assert.All(rows.Where(r => r.RevokedAt == null && r.RetiredAt == null), r => Assert.DoesNotContain("mfa", r.Amr));

        // Re-enrolling afterwards produces a different shared secret.
        await TestAuthFlow.StepUpWithPasswordAsync(pending, Password);
        var setup = await pending.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var fresh = (await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions))!;
        Assert.NotEqual(enrolled.SharedKey, fresh.SharedKey);
    }

    [Fact]
    public async Task M20_API_10_passkey_list_and_revoke_actor_scoped()
    {
        using var factory = FactoryWithMail(out _);
        var user = await fx.CreateTestUserAsync("cred-pass@athera.test", "Pass", Password);
        var other = await fx.CreateTestUserAsync("cred-pass2@athera.test", "Pass2", Password);
        using var clientA = await TestAuthFlow.SignInAsync(factory, user.Email, Password);
        using var clientB = await TestAuthFlow.SignInAsync(factory, other.Email, Password);

        var credentialId = Guid.NewGuid().ToByteArray();
        using (var scope = factory.Services.CreateScope())
        {
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var db = scope.ServiceProvider.GetRequiredService<Orphac.Athera.Modules.Persistence.AtheraDbContext>();
            var identityUser = await um.FindByIdAsync(user.UserId.ToString("D"));
            var passkey = new UserPasskeyInfo(
                credentialId, new byte[77], DateTimeOffset.UtcNow, 0u,
                null, false, false, false, new byte[37], new byte[120])
            {
                Name = "seeded-key"
            };
            await ActorScope.InActorScopeAsync(db, user.UserId, async ct =>
            {
                var added = await um.AddOrUpdatePasskeyAsync(identityUser!, passkey);
                Assert.True(added.Succeeded);
                await db.SaveChangesAsync(ct);
            }, CancellationToken.None);
        }

        var list = await clientA.GetFromJsonAsync<PasskeyListResponse>("/api/auth/passkeys", JsonOptions);
        Assert.Single(list!.Passkeys);
        Assert.Equal("seeded-key", list.Passkeys[0].Name);

        var otherList = await clientB.GetFromJsonAsync<PasskeyListResponse>("/api/auth/passkeys", JsonOptions);
        Assert.Empty(otherList!.Passkeys);

        // Foreign account cannot delete the credential.
        await TestAuthFlow.StepUpWithPasswordAsync(clientB, Password);
        var foreign = await clientB.DeleteAsync(
            $"/api/auth/passkeys/{Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(credentialId)}");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);

        // Owner can.
        await TestAuthFlow.StepUpWithPasswordAsync(clientA, Password);
        var del = await clientA.DeleteAsync(
            $"/api/auth/passkeys/{Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(credentialId)}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);
        var after = await clientA.GetFromJsonAsync<PasskeyListResponse>("/api/auth/passkeys", JsonOptions);
        Assert.Empty(after!.Passkeys);
    }

    [Fact]
    public async Task M20_API_11_sessions_exclude_expired()
    {
        using var factory = FactoryWithMail(out _);
        var user = await fx.CreateTestUserAsync("cred-sess@athera.test", "Sess", Password);
        using var clientA = await TestAuthFlow.SignInAsync(factory, user.Email, Password);
        using var clientB = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        var before = await clientA.GetFromJsonAsync<AuthSessionListResponse>("/api/auth/sessions", JsonOptions);
        Assert.Equal(2, before!.Sessions.Count);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var staleSid = before.Sessions.Single(s => !s.IsCurrent).SessionId;
            Assert.Equal(1, await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE identity.user_sessions
                SET idle_expiry = now() - interval '1 minute'
                WHERE session_id = {staleSid}
                """));
        }

        var after = await clientA.GetFromJsonAsync<AuthSessionListResponse>("/api/auth/sessions", JsonOptions);
        Assert.Single(after!.Sessions);
        Assert.True(after.Sessions[0].IsCurrent);
    }

    [Fact]
    public async Task M20_API_12_pending_change_blocks_second_request_and_replaced_codes()
    {
        using var factory = FactoryWithMail(out var mail);
        var user = await fx.CreateTestUserAsync("cred-pend@athera.test", "Pend", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var first = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("pend-new@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);

        // An unexpired pending change cannot be superseded.
        var second = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("pend-other@athera.test"));
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(2, mail.Sent.Count);

        // Old-inbox veto cancels; a fresh request is then allowed.
        var revokeCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == user.Email).Body);
        var firstConfirmCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == "pend-new@athera.test").Body);
        var revoked = await client.PostAsJsonAsync("/api/auth/email/revoke",
            new EmailCodeRequest(revokeCode));
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var third = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("pend-new@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, third.StatusCode);

        // The cancelled request's confirmation code no longer binds.
        var replay = await client.PostAsJsonAsync("/api/auth/email/confirm",
            new EmailCodeRequest(firstConfirmCode));
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
        await using var db = fx.CreateMigratorDbContext();
        var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
        Assert.Equal(user.Email, stored.Email);
    }

    [Fact]
    public async Task M20_API_13_post_confirm_veto_survives_stamp_change()
    {
        using var factory = FactoryWithMail(out var mail);
        var user = await fx.CreateTestUserAsync("cred-veto2@athera.test", "Veto2", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var res = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("veto2-new@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var confirmCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == "veto2-new@athera.test").Body);
        var revokeCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == user.Email).Body);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(
            "/api/auth/email/confirm", new EmailCodeRequest(confirmCode))).StatusCode);

        // An unrelated credential change rotates the stamp but must not kill
        // the old channel's veto inside its window.
        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var pw = await client.PostAsJsonAsync("/api/auth/password/change",
            new PasswordChangeRequest(Password, "VetoRotated12!"));
        Assert.Equal(HttpStatusCode.NoContent, pw.StatusCode);

        await TestAuthFlow.StepUpWithPasswordAsync(client, "VetoRotated12!");
        var revoked = await client.PostAsJsonAsync("/api/auth/email/revoke",
            new EmailCodeRequest(revokeCode));
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);

        // Old address is restored and confirmed again: sign-in works.
        using var client2 = await TestAuthFlow.SignInAsync(factory, user.Email, "VetoRotated12!");
        Assert.Equal(HttpStatusCode.OK, (await client2.GetAsync("/api/auth/me")).StatusCode);
        await using var db = fx.CreateMigratorDbContext();
        var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
        Assert.Equal(user.Email, stored.Email);
        Assert.True(stored.EmailConfirmed);
    }

    [Fact]
    public async Task M20_API_14_expired_pending_change_rejects_both_codes()
    {
        using var factory = FactoryWithMail(out var mail);
        var user = await fx.CreateTestUserAsync("cred-exp@athera.test", "Exp", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var res = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("exp-new@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var confirmCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == "exp-new@athera.test").Body);
        var revokeCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == user.Email).Body);

        // Backdate the sealed pending record past its deadline through the
        // protected token store inside an actor scope.
        using (var scope = factory.Services.CreateScope())
        {
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var scopedDb = scope.ServiceProvider.GetRequiredService<Orphac.Athera.Modules.Persistence.AtheraDbContext>();
            var identityUser = await um.FindByIdAsync(user.UserId.ToString("D"));
            await ActorScope.InActorScopeAsync(scopedDb, user.UserId, async innerCt =>
            {
                var json = await um.GetAuthenticationTokenAsync(
                    identityUser!, "Athera.AccountSettings", "pending-email-change");
                Assert.False(string.IsNullOrEmpty(json));
                var node = System.Text.Json.Nodes.JsonNode.Parse(json!)!;
                node["ExpiresAtUtc"] = System.Text.Json.Nodes.JsonValue.Create(
                    DateTimeOffset.UtcNow.AddMinutes(-5));
                var saved = await um.SetAuthenticationTokenAsync(
                    identityUser!, "Athera.AccountSettings", "pending-email-change",
                    node.ToJsonString());
                Assert.True(saved.Succeeded);
                await scopedDb.SaveChangesAsync(innerCt);
            }, CancellationToken.None);
        }

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(
            "/api/auth/email/confirm", new EmailCodeRequest(confirmCode))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(
            "/api/auth/email/revoke", new EmailCodeRequest(revokeCode))).StatusCode);

        // A fresh request is allowed once the previous pending expired.
        var again = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("exp-new@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, again.StatusCode);
    }

    [Fact]
    public async Task M20_API_15_confirmed_deadline_outlives_issuance_cutoff()
    {
        using var factory = FactoryWithMail(out var mail);
        var user = await fx.CreateTestUserAsync("cred-dl@athera.test", "Dl", Password);
        using var client = await TestAuthFlow.SignInAsync(factory, user.Email, Password);

        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var res = await client.PostAsJsonAsync("/api/auth/email/change",
            new EmailChangeRequest("dl-new@athera.test"));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var confirmCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == "dl-new@athera.test").Body);
        var revokeCode = CapturingAccountSecurityMail.ExtractCode(
            mail.Sent.Single(m => m.To == user.Email).Body);

        // Bring the issued record right up to its cutoff: confirmation just
        // before the deadline is still valid.
        await RewritePendingEmailAsync(factory, user,
            node => node["ExpiresAtUtc"] = System.Text.Json.Nodes.JsonValue.Create(
                DateTimeOffset.UtcNow.AddSeconds(3)));

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(
            "/api/auth/email/confirm", new EmailCodeRequest(confirmCode))).StatusCode);

        // The confirmed record's single deadline is rebased to now+24h, well
        // past the backdated issuance cutoff.
        await AssertPendingEmailAsync(factory, user, node =>
        {
            Assert.Equal("confirmed", node["Stage"]!.GetValue<string>());
            var deadline = node["ExpiresAtUtc"]!.GetValue<DateTimeOffset>();
            Assert.True(deadline > DateTimeOffset.UtcNow.AddHours(23),
                $"expected rebased deadline, got {deadline:o}");
        });

        // Once the original issuance cutoff has passed, the veto window keeps
        // a re-request rejected while the old-inbox proof still works.
        await Task.Delay(TimeSpan.FromSeconds(5));
        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(
            "/api/auth/email/change", new EmailChangeRequest("dl-other@athera.test"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(
            "/api/auth/email/revoke", new EmailCodeRequest(revokeCode))).StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        var stored = await db.Users.SingleAsync(u => u.Id == user.UserId);
        Assert.Equal(user.Email, stored.Email);
        Assert.True(stored.EmailConfirmed);
    }

    private static async Task RewritePendingEmailAsync(
        WebApplicationFactory<Program> factory,
        (Guid UserId, string Email, string Password) user,
        Action<System.Text.Json.Nodes.JsonObject> mutate)
    {
        using var scope = factory.Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var scopedDb = scope.ServiceProvider.GetRequiredService<Orphac.Athera.Modules.Persistence.AtheraDbContext>();
        var identityUser = await um.FindByIdAsync(user.UserId.ToString("D"));
        await ActorScope.InActorScopeAsync(scopedDb, user.UserId, async innerCt =>
        {
            var json = await um.GetAuthenticationTokenAsync(
                identityUser!, "Athera.AccountSettings", "pending-email-change");
            Assert.False(string.IsNullOrEmpty(json));
            var node = System.Text.Json.Nodes.JsonNode.Parse(json!)!.AsObject();
            mutate(node);
            var saved = await um.SetAuthenticationTokenAsync(
                identityUser!, "Athera.AccountSettings", "pending-email-change",
                node.ToJsonString());
            Assert.True(saved.Succeeded);
            await scopedDb.SaveChangesAsync(innerCt);
        }, CancellationToken.None);
    }

    private static async Task AssertPendingEmailAsync(
        WebApplicationFactory<Program> factory,
        (Guid UserId, string Email, string Password) user,
        Action<System.Text.Json.Nodes.JsonObject> assert)
    {
        using var scope = factory.Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var scopedDb = scope.ServiceProvider.GetRequiredService<Orphac.Athera.Modules.Persistence.AtheraDbContext>();
        var identityUser = await um.FindByIdAsync(user.UserId.ToString("D"));
        await ActorScope.InActorScopeAsync(scopedDb, user.UserId, async innerCt =>
        {
            var json = await um.GetAuthenticationTokenAsync(
                identityUser!, "Athera.AccountSettings", "pending-email-change");
            Assert.False(string.IsNullOrEmpty(json));
            assert(System.Text.Json.Nodes.JsonNode.Parse(json!)!.AsObject());
            await Task.CompletedTask;
        }, CancellationToken.None);
    }
}
