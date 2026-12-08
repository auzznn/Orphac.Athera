using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;

namespace Orphac.Athera.IntegrationTests.Infrastructure;

public static class TestAuthFlow
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Completes a genuine API password step-up on a signed-in client.</summary>
    public static async Task StepUpWithPasswordAsync(HttpClient client, string password)
    {
        var res = await client.PostAsJsonAsync("/api/auth/step-up",
            new StepUpRequest("password", password, null, null));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    public static async Task RequireSessionMfaForDecisionAsync<T>(PostgresTestDatabaseFixture fixture,
        HttpClient approver, Guid tenantId, Guid entityId, string policyCode, string path, T decision, string password)
    {
        await using var db = fixture.CreateMigratorDbContext();
        var policy = db.ApprovalPolicies.Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PolicyCode == policyCode);
        Assert.Equal(1, await policy.ExecuteUpdateAsync(s => s.SetProperty(p => p.RequiresApproverMfa, true)));

        await StepUpWithPasswordAsync(approver, password);
        var setup = await approver.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var factor = (await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions))!;
        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsJsonAsync("/api/auth/mfa/verify",
            new MfaVerifyRequest(ComputeTotpCode(factor.SharedKey)))).StatusCode);

        // Keep enrollment enabled; remove just this session's MFA evidence.
        var me = (await approver.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me", JsonOptions))!;
        Assert.True(me.MfaEnabled);
        var sessions = (await approver.GetFromJsonAsync<AuthSessionListResponse>("/api/auth/sessions", JsonOptions))!;
        var sid = sessions.Sessions.Single(x => x.IsCurrent).SessionId;
        Assert.Equal(1, await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE identity.user_sessions SET amr = ARRAY['pwd'] WHERE user_id = {me.UserId} AND session_id = {sid}"));
        var denied = await approver.PostAsJsonAsync(path, decision);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Contains("mfa_required", await denied.Content.ReadAsStringAsync());

        var proof = await approver.PostAsJsonAsync("/api/auth/step-up",
            new StepUpRequest("totp", Code: ComputeTotpCode(factor.SharedKey)));
        Assert.Equal(HttpStatusCode.OK, proof.StatusCode);
    }

    /// <summary>Signs in through the real login endpoint including CSRF.</summary>
    public static async Task<HttpClient> SignInAsync(
        WebApplicationFactory<Program> factory, string email, string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrfPayload = await (await client.GetAsync("/api/auth/csrf"))
            .Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password, false))
        };
        loginReq.Headers.Add(csrfPayload!.HeaderName, csrfPayload.RequestToken);
        var loginRes = await client.SendAsync(loginReq);
        var loginBody = await loginRes.Content.ReadAsStringAsync();
        Assert.True(loginRes.StatusCode == HttpStatusCode.OK,
            $"login status {(int)loginRes.StatusCode}; body: [{loginBody}]");
        var session = JsonSerializer.Deserialize<AuthSessionResponse>(loginBody, JsonOptions);
        if (session is not null)
        {
            client.DefaultRequestHeaders.Add("X-CSRF-Token", session.CsrfToken);
        }

        return client;
    }

    /// <summary>Signs in to the pending-MFA state; returns client + anonymous CSRF token.</summary>
    public static async Task<(HttpClient Client, string CsrfToken)> SignInPendingMfaAsync(
        WebApplicationFactory<Program> factory, string email, string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await (await client.GetAsync("/api/auth/csrf"))
            .Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password, false))
        };
        loginReq.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        var pending = await client.SendAsync(loginReq);
        Assert.Equal(HttpStatusCode.Unauthorized, pending.StatusCode);
        Assert.Contains("mfa_challenge_required", await pending.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Add("X-CSRF-Token", csrf.RequestToken);
        return (client, csrf.RequestToken);
    }

    /// <summary>Attempts the real MFA challenge endpoint on a pending client.</summary>
    public static async Task<HttpResponseMessage> CompleteMfaChallengeAsync(HttpClient client, string code)
        => await client.PostAsJsonAsync("/api/auth/mfa/challenge", new MfaChallengeRequest(code));

    /// <summary>Computes an RFC 6238 TOTP code for the current step.</summary>
    public static string ComputeTotpCode(string base32Secret)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var cleaned = base32Secret.Replace(" ", string.Empty).Trim().ToUpperInvariant();
        var bytes = new List<byte>();
        var buffer = 0;
        var bitsLeft = 0;
        foreach (var c in cleaned)
        {
            var val = alphabet.IndexOf(c);
            if (val < 0) continue;
            buffer = (buffer << 5) | val;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bytes.Add((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                bitsLeft -= 8;
            }
        }

        var timestep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        Span<byte> counter = stackalloc byte[8];
        for (var i = 7; i >= 0; i--)
        {
            counter[i] = (byte)(timestep & 0xFF);
            timestep >>= 8;
        }

        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(bytes.ToArray(), counter, hash);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24)
            | ((hash[offset + 1] & 0xFF) << 16)
            | ((hash[offset + 2] & 0xFF) << 8)
            | (hash[offset + 3] & 0xFF);
        return (binary % 1_000_000).ToString("D6");
    }
    /// <summary>Redeems an account-setup token through the real anonymous endpoint including CSRF.</summary>
    public static async Task RedeemAccountSetupAsync(
        WebApplicationFactory<Program> factory, string rawToken, string newPassword)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await (await client.GetAsync("/api/auth/csrf"))
            .Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/account-setup")
        {
            Content = JsonContent.Create(new AccountSetupRequest(rawToken, newPassword))
        };
        req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        client.Dispose();
    }

}
