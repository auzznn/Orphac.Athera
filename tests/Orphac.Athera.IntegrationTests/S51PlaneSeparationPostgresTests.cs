using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;

namespace Orphac.Athera.IntegrationTests;

/// <summary>
/// S51 plane separation: one codebase serves the public customer plane and the
/// hidden operator plane. These tests prove that sign-in, setup tokens and
/// sessions are plane-bound, and that each plane maps only its own routes.
/// </summary>
public sealed class S51PlaneSeparationPostgresTests
{
    private const string Password = "Pass!word1234";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static async Task<(PostgresTestDatabaseFixture Fx, Guid UserId, string Email)> SeedUserAsync(bool withOperatorRow)
    {
        var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var email = $"{(withOperatorRow ? "operator" : "customer")}.{Guid.NewGuid():N}@test.local";
        var (userId, _, _) = await fx.CreateTestUserAsync(email, withOperatorRow ? "Op" : "Cust", Password);
        if (withOperatorRow)
        {
            await using var db = fx.CreateMigratorDbContext();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO operator.operators (user_id, display_name, role, status, created_at_utc, created_by, disabled_at_utc, version)
                VALUES ({userId}, 'Op', 'SUPER_ADMIN', 'ACTIVE', {DateTimeOffset.UtcNow}, 'test', NULL, 1)
                """);
        }

        return (fx, userId, email);
    }

    private static async Task<(HttpStatusCode Status, string Body)> TryLoginAsync(
        WebApplicationFactory<Program> factory, string email, string password)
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
        return (res.StatusCode, await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task WrongPlaneSignIn_IsIndistinguishableFromWrongPassword()
    {
        var (fx, _, operatorEmail) = await SeedUserAsync(withOperatorRow: true);
        await using (fx)
        {
            using var customerHost = fx.CreateApiFactory();
            using var operatorHost = fx.CreateOperatorPlaneFactory();

            // Operator on the customer plane: invalid_credentials, same shape as a wrong password.
            var (wrongPlaneStatus, wrongPlaneBody) = await TryLoginAsync(customerHost, operatorEmail, Password);
            Assert.Equal(HttpStatusCode.Unauthorized, wrongPlaneStatus);
            Assert.Contains("invalid_credentials", wrongPlaneBody);

            var (wrongPasswordStatus, wrongPasswordBody) = await TryLoginAsync(customerHost, operatorEmail, "Wrong!Pass9999");
            Assert.Equal(HttpStatusCode.Unauthorized, wrongPasswordStatus);
            Assert.Contains("invalid_credentials", wrongPasswordBody);

            // Customer on the operator plane: same uniform refusal.
            var customerEmail = $"plain.{Guid.NewGuid():N}@test.local";
            await fx.CreateTestUserAsync(customerEmail, "Plain", Password);
            var (customerOnOpsStatus, customerOnOpsBody) = await TryLoginAsync(operatorHost, customerEmail, Password);
            Assert.Equal(HttpStatusCode.Unauthorized, customerOnOpsStatus);
            Assert.Contains("invalid_credentials", customerOnOpsBody);

            // Correct-plane sign-ins still work.
            Assert.Equal(HttpStatusCode.OK, (await TryLoginAsync(operatorHost, operatorEmail, Password)).Status);
            Assert.Equal(HttpStatusCode.OK, (await TryLoginAsync(customerHost, customerEmail, Password)).Status);
        }
    }

    [Fact]
    public async Task PlaneCookies_AndSessionRows_ArePlaneBound()
    {
        var (fx, operatorUserId, operatorEmail) = await SeedUserAsync(withOperatorRow: true);
        await using (fx)
        {
            using var operatorHost = fx.CreateOperatorPlaneFactory();
            using var customerHost = fx.CreateApiFactory();
            var customerEmail = $"plain.{Guid.NewGuid():N}@test.local";
            var (customerUserId, _, _) = await fx.CreateTestUserAsync(customerEmail, "Plain", Password);

            // Cookie names differ per plane.
            using var probe = operatorHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
            probe.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            var csrf = await (await probe.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
            using var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginRequest(operatorEmail, Password, false))
            };
            loginReq.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
            var loginRes = await probe.SendAsync(loginReq);
            Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
            var setCookies = loginRes.Headers.GetValues("Set-Cookie");
            Assert.Contains(setCookies, c => c.StartsWith("athera.ops.session=", StringComparison.Ordinal));
            Assert.DoesNotContain(setCookies, c => c.StartsWith("athera.session=", StringComparison.Ordinal));

            // Session rows carry the plane.
            await using (var db = fx.CreateMigratorDbContext())
            {
                var operatorPlane = await db.Database.SqlQuery<string>($"SELECT plane AS \"Value\" FROM identity.user_sessions WHERE user_id = {operatorUserId} AND revoked_at IS NULL").SingleAsync();
                Assert.Equal("OPERATOR", operatorPlane);
            }

            // Cross-plane forged cookie: the operator session value presented to the
            // customer host under the customer cookie name is unauthenticated, because
            // the session row plane does not match the host plane.
            var opsCookie = setCookies.Single(c => c.StartsWith("athera.ops.session=", StringComparison.Ordinal));
            var opsTicket = opsCookie.Split(';')[0][("athera.ops.session=".Length)..];
            using var forgedOnCustomer = customerHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
            forgedOnCustomer.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            forgedOnCustomer.DefaultRequestHeaders.Add("Cookie", $"athera.session={opsTicket}");
            Assert.Equal(HttpStatusCode.Unauthorized, (await forgedOnCustomer.GetAsync("/api/auth/me")).StatusCode);

            // And the reverse direction: a customer session presented as an operator cookie.
            using var customerProbe = customerHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
            customerProbe.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            var csrf2 = await (await customerProbe.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
            using var loginReq2 = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginRequest(customerEmail, Password, false))
            };
            loginReq2.Headers.Add(csrf2!.HeaderName, csrf2.RequestToken);
            var loginRes2 = await customerProbe.SendAsync(loginReq2);
            Assert.Equal(HttpStatusCode.OK, loginRes2.StatusCode);
            var customerCookie = loginRes2.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("athera.session=", StringComparison.Ordinal));
            var customerTicket = customerCookie.Split(';')[0][("athera.session=".Length)..];

            await using (var db = fx.CreateMigratorDbContext())
            {
                var customerPlane = await db.Database.SqlQuery<string>($"SELECT plane AS \"Value\" FROM identity.user_sessions WHERE user_id = {customerUserId} AND revoked_at IS NULL").SingleAsync();
                Assert.Equal("CUSTOMER", customerPlane);
            }

            using var forgedOnOperator = operatorHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
            forgedOnOperator.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            forgedOnOperator.DefaultRequestHeaders.Add("Cookie", $"athera.ops.session={customerTicket}");
            Assert.Equal(HttpStatusCode.Unauthorized, (await forgedOnOperator.GetAsync("/api/auth/me")).StatusCode);

            // Sanity: the cookies authenticate on their own plane.
            using var legitCustomer = customerHost.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
            legitCustomer.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            legitCustomer.DefaultRequestHeaders.Add("Cookie", $"athera.session={customerTicket}");
            Assert.Equal(HttpStatusCode.OK, (await legitCustomer.GetAsync("/api/auth/me")).StatusCode);
        }
    }

    [Fact]
    public async Task SessionRowPlaneFlip_IsRejectedAsUnauthenticated()
    {
        var (fx, userId, email) = await SeedUserAsync(withOperatorRow: true);
        await using (fx)
        {
            using var operatorHost = fx.CreateOperatorPlaneFactory();
            using var client = await TestAuthFlow.SignInAsync(operatorHost, email, Password);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

            // An attacker who could flip the row gains nothing: validation rejects the mismatch.
            await using (var db = fx.CreateMigratorDbContext())
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE identity.user_sessions SET plane = 'CUSTOMER' WHERE user_id = {userId} AND revoked_at IS NULL
                    """);
            }
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        }
    }

    [Fact]
    public async Task WrongPlaneSetupToken_IsInvalidWithoutBeingConsumed()
    {
        var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using (fx)
        {
            using var customerHost = fx.CreateApiFactory();
            using var operatorHost = fx.CreateOperatorPlaneFactory();

            // Customer-subject setup token, issued directly.
            var customerEmail = $"cust.{Guid.NewGuid():N}@test.local";
            var (customerUserId, _, _) = await fx.CreateTestUserAsync(customerEmail, "Cust", Password);
            var now = DateTimeOffset.UtcNow;
            string customerToken;
            await using (var db = fx.CreateMigratorDbContext())
            {
                await using var tx = await db.Database.BeginTransactionAsync();
                var (_, raw) = await Orphac.Athera.Api.Endpoints.OperatorConsoleMutationEndpoints.IssueSetupTokenAsync(
                    db, customerUserId, null, "RESET", now, CancellationToken.None);
                await tx.CommitAsync();
                customerToken = raw;
            }

            // Redeeming it on the operator plane: uniformly invalid — and NOT consumed.
            async Task<HttpStatusCode> RedeemAsync(WebApplicationFactory<Program> host, string token, string password)
            {
                using var anon = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
                anon.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
                var csrf = await (await anon.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
                using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/account-setup")
                {
                    Content = JsonContent.Create(new AccountSetupRequest(token, password))
                };
                req.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
                return (await anon.SendAsync(req)).StatusCode;
            }

            var wrongPlane = await RedeemAsync(operatorHost, customerToken, "New!Pass12345");
            Assert.Equal(HttpStatusCode.BadRequest, wrongPlane);

            // Still redeemable on the customer plane: the wrong-plane attempt did not consume it.
            Assert.Equal(HttpStatusCode.NoContent, await RedeemAsync(customerHost, customerToken, "New!Pass12345"));
        }
    }

    [Fact]
    public async Task OperatorPlane_DoesNotMapCustomerRoutes_AndCustomerPlaneOmitsOperatorRoutes()
    {
        var (fx, _, operatorEmail) = await SeedUserAsync(withOperatorRow: true);
        await using (fx)
        {
            using var operatorHost = fx.CreateOperatorPlaneFactory();
            using var customerHost = fx.CreateApiFactory();

            using var operatorClient = await TestAuthFlow.SignInAsync(operatorHost, operatorEmail, Password);

            // Authenticated operator: customer routes simply do not exist here.
            Assert.Equal(HttpStatusCode.NotFound, (await operatorClient.GetAsync("/api/workspaces")).StatusCode);

            // Customer plane: operator routes absent. The app challenges unauthenticated
            // unmatched routes application-wide, so probe with a signed-in customer.
            var customerEmail2 = $"plain.{Guid.NewGuid():N}@test.local";
            await fx.CreateTestUserAsync(customerEmail2, "Plain", Password);
            using var anonCustomer = customerHost.CreateClient();
            using var signedInCustomer = await TestAuthFlow.SignInAsync(customerHost, customerEmail2, Password);
            Assert.Equal(HttpStatusCode.NotFound, (await signedInCustomer.GetAsync("/api/operator/partners")).StatusCode);

            // Auth family exists on both planes.
            using var anonOperator = operatorHost.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
            anonOperator.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
            Assert.Equal(HttpStatusCode.OK, (await anonOperator.GetAsync("/api/auth/csrf")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await anonCustomer.GetAsync("/api/auth/csrf")).StatusCode);
        }
    }

    [Fact]
    public async Task AuthMe_OnCustomerPlane_NeverClaimsOperator()
    {
        var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using (fx)
        {
            using var customerHost = fx.CreateApiFactory();
            var customerEmail = $"plain.{Guid.NewGuid():N}@test.local";
            await fx.CreateTestUserAsync(customerEmail, "Plain", Password);
            using var client = await TestAuthFlow.SignInAsync(customerHost, customerEmail, Password);
            var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me", JsonOptions);
            Assert.NotNull(me);
            Assert.False(me!.IsOperator);
            Assert.Null(me.OperatorRole);
        }
    }

    [Fact]
    public async Task OperatorAccount_OnCustomerPlane_GetsNoSessionAtAll()
    {
        var (fx, operatorUserId, operatorEmail) = await SeedUserAsync(withOperatorRow: true);
        await using (fx)
        {
            using var customerHost = fx.CreateApiFactory();
            var (status, body) = await TryLoginAsync(customerHost, operatorEmail, Password);
            Assert.Equal(HttpStatusCode.Unauthorized, status);
            Assert.Contains("invalid_credentials", body);

            // Not merely a refused response: no session row exists for any plane,
            // so there is nothing an attacker could replay.
            await using var db = fx.CreateMigratorDbContext();
            var sessionCount = await db.Database
                .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM identity.user_sessions WHERE user_id = {operatorUserId}")
                .SingleAsync();
            Assert.Equal(0, sessionCount);
        }
    }

    [Fact]
    public async Task OperatorPlane_OutsideDevTesting_RefusesStartWithoutAssertionAndNetworks()
    {
        var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using (fx)
        {
            var ex = Assert.ThrowsAny<Exception>(() =>
                fx.CreateOperatorPlaneFactory(environment: "Production").CreateClient());
            Assert.Contains("ProxyAssertion", ex.ToString());
        }
    }
}
