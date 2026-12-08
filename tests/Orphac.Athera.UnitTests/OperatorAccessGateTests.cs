using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Orphac.Athera.Api.Security;
using Xunit;

namespace Orphac.Athera.UnitTests;

/// <summary>
/// S51 operator access gate: CIDR allowlist over the raw remote address and the
/// signed-JWT proxy assertion, with local RSA/EC keys behind a fake JWKS endpoint.
/// Every failure is a bare 404 with no body.
/// </summary>
public sealed class OperatorAccessGateTests
{
    private const string JwksUrl = "https://access.test.local/certs";
    private const string Issuer = "https://access.test.local";
    private const string Audience = "athera-operator-console";
    private const string Header = "Cf-Access-Jwt-Assertion";

    private sealed class FakeJwksHandler(JsonWebKey[] keys) : HttpMessageHandler
    {
        public int FetchCount;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            FetchCount++;
            var keysJson = string.Join(",", keys.Select(k => SerializeJwk(k)));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"keys":[{{keysJson}}]}""", System.Text.Encoding.UTF8, "application/json")
            });
        }

        private static string SerializeJwk(JsonWebKey key)
        {
            var parts = new System.Text.StringBuilder("{");
            parts.Append($"\"kty\":\"{key.Kty}\",\"kid\":\"{key.Kid}\",\"use\":\"sig\",\"alg\":\"{key.Alg}\"");
            if (key.Kty == "RSA")
            {
                parts.Append($",\"n\":\"{key.N}\",\"e\":\"{key.E}\"");
            }
            else
            {
                parts.Append($",\"crv\":\"{key.Crv}\",\"x\":\"{key.X}\",\"y\":\"{key.Y}\"");
            }
            parts.Append('}');
            return parts.ToString();
        }
    }

    private sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static (RSA Key, JsonWebKey PublicJwk) CreateRsaKey(string kid)
    {
        var rsa = RSA.Create(2048);
        var parameters = rsa.ExportParameters(false);
        var jwk = new JsonWebKey
        {
            Kty = "RSA",
            Kid = kid,
            Use = "sig",
            Alg = SecurityAlgorithms.RsaSha256,
            N = Base64UrlEncoder.Encode(parameters.Modulus),
            E = Base64UrlEncoder.Encode(parameters.Exponent)
        };
        return (rsa, jwk);
    }

    private static (ECDsa Key, JsonWebKey PublicJwk) CreateEcKey(string kid)
    {
        var ec = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = ec.ExportParameters(false);
        var jwk = new JsonWebKey
        {
            Kty = "EC",
            Kid = kid,
            Use = "sig",
            Alg = SecurityAlgorithms.EcdsaSha256,
            X = Base64UrlEncoder.Encode(parameters.Q.X),
            Y = Base64UrlEncoder.Encode(parameters.Q.Y),
            Crv = "P-256"
        };
        return (ec, jwk);
    }

    private static string SignJwt(SecurityKey key, string kid, string alg, string email, DateTime? expires = null, string? issuer = Issuer, string? audience = Audience, bool includeEmailClaim = true)
    {
        var credentials = new SigningCredentials(key, alg);
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: includeEmailClaim ? new List<Claim> { new("email", email) } : new List<Claim>(),
            expires: expires ?? DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);
        token.Header["kid"] = kid;
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static OperatorAccessOptions Options(bool withAssertion, string[]? networks = null, string[]? algorithms = null) => new()
    {
        AllowedNetworks = networks ?? [],
        ProxyAssertion = withAssertion
            ? new OperatorAccessOptions.ProxyAssertionOptions
            {
                Header = Header,
                JwksUrl = JwksUrl,
                Issuer = Issuer,
                Audience = Audience,
                Algorithms = algorithms ?? [SecurityAlgorithms.RsaSha256, SecurityAlgorithms.EcdsaSha256],
                EmailClaim = "email"
            }
            : new OperatorAccessOptions.ProxyAssertionOptions()
    };

    private sealed class Flag { public bool Value; }

    private static OperatorAccessGate BuildGate(OperatorAccessOptions options, HttpMessageHandler? jwksHandler, out Flag nextCalled)
    {
        var flag = new Flag();
        nextCalled = flag;
        var cache = new JwksCache(new FakeHttpClientFactory(jwksHandler ?? new FakeJwksHandler([])), TimeProvider.System);
        return new OperatorAccessGate(
            context =>
            {
                flag.Value = true;
                return Task.CompletedTask;
            },
            Microsoft.Extensions.Options.Options.Create(options),
            cache,
            NullLogger<OperatorAccessGate>.Instance);
    }

    private static DefaultHttpContext Context(IPAddress? remote, string? assertionHeader = null)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = remote;
        if (assertionHeader is not null)
        {
            context.Request.Headers[Header] = assertionHeader;
        }
        return context;
    }

    [Fact]
    public async Task NullRemoteAddress_IsDeniedEvenOnLoopbackOnlyList()
    {
        var gate = BuildGate(Options(withAssertion: false), null, out var nextCalledFlag);
        var context = Context(null);
        await gate.InvokeAsync(context);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        Assert.False(nextCalledFlag.Value);
    }

    [Fact]
    public async Task EmptyNetworkList_DefaultsToLoopbackOnly()
    {
        var gate = BuildGate(Options(withAssertion: false), null, out _);

        var loopback = Context(IPAddress.Loopback);
        await gate.InvokeAsync(loopback);
        Assert.NotEqual(StatusCodes.Status404NotFound, loopback.Response.StatusCode);

        var remote = Context(IPAddress.Parse("203.0.113.10"));
        await gate.InvokeAsync(remote);
        Assert.Equal(StatusCodes.Status404NotFound, remote.Response.StatusCode);
    }

    [Fact]
    public async Task CidrAllowlist_MatchesV4AndV6()
    {
        var gate = BuildGate(Options(withAssertion: false, networks: ["10.0.0.0/8", "fd00::/8"]), null, out _);
        foreach (var (ip, expected) in new[]
        {
            ("10.1.2.3", true), ("10.255.255.255", true), ("11.0.0.1", false),
            ("fd00::1234", true), ("2001:db8::1", false)
        })
        {
            var context = Context(IPAddress.Parse(ip));
            await gate.InvokeAsync(context);
            Assert.Equal(!expected, context.Response.StatusCode == StatusCodes.Status404NotFound);
        }
    }

    [Fact]
    public async Task ValidRsaAssertion_PassesAndBindsEmail()
    {
        var (rsa, jwk) = CreateRsaKey("rsa-1");
        var handler = new FakeJwksHandler([jwk]);
        var gate = BuildGate(Options(withAssertion: true), handler, out _);
        var jwt = SignJwt(new RsaSecurityKey(rsa), "rsa-1", SecurityAlgorithms.RsaSha256, "op@athera.local");

        var context = Context(IPAddress.Loopback, jwt);
        await gate.InvokeAsync(context);

        Assert.NotEqual(StatusCodes.Status404NotFound, context.Response.StatusCode);
        Assert.Equal("op@athera.local", context.Items[OperatorAccessGate.AssertedEmailItemKey]);
        Assert.Equal(1, handler.FetchCount);
    }

    [Fact]
    public async Task ValidEcAssertion_PassesAndCachesKeys()
    {
        var (ec, jwk) = CreateEcKey("ec-1");
        var handler = new FakeJwksHandler([jwk]);
        var gate = BuildGate(Options(withAssertion: true), handler, out _);
        var jwt = SignJwt(new ECDsaSecurityKey(ec), "ec-1", SecurityAlgorithms.EcdsaSha256, "op@athera.local");

        var first = Context(IPAddress.Loopback, jwt);
        await gate.InvokeAsync(first);
        Assert.NotEqual(StatusCodes.Status404NotFound, first.Response.StatusCode);

        var second = Context(IPAddress.Loopback, jwt);
        await gate.InvokeAsync(second);
        Assert.NotEqual(StatusCodes.Status404NotFound, second.Response.StatusCode);
        Assert.Equal(1, handler.FetchCount);
    }

    [Fact]
    public async Task WrongIssuerAudienceExpiryAndAlg_AreDenied()
    {
        var (rsa, jwk) = CreateRsaKey("rsa-1");
        var handler = new FakeJwksHandler([jwk]);
        var gate = BuildGate(Options(withAssertion: true), handler, out _);
        var key = new RsaSecurityKey(rsa);

        var cases = new[]
        {
            SignJwt(key, "rsa-1", SecurityAlgorithms.RsaSha256, "op@athera.local", issuer: "https://evil.local"),
            SignJwt(key, "rsa-1", SecurityAlgorithms.RsaSha256, "op@athera.local", audience: "other-audience"),
            SignJwt(key, "rsa-1", SecurityAlgorithms.RsaSha256, "op@athera.local", expires: DateTime.UtcNow.AddMinutes(-10))
        };
        foreach (var jwt in cases)
        {
            var context = Context(IPAddress.Loopback, jwt);
            await gate.InvokeAsync(context);
            Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        }

        // Algorithm outside the configured allowlist is refused even when the key matches.
        var ecAlgOnly = BuildGate(Options(withAssertion: true, algorithms: [SecurityAlgorithms.EcdsaSha256]), handler, out _);
        var rsaJwt = SignJwt(key, "rsa-1", SecurityAlgorithms.RsaSha256, "op@athera.local");
        var algContext = Context(IPAddress.Loopback, rsaJwt);
        await ecAlgOnly.InvokeAsync(algContext);
        Assert.Equal(StatusCodes.Status404NotFound, algContext.Response.StatusCode);
    }

    [Fact]
    public async Task UnknownKid_RefetchesAtMostOncePerMinute()
    {
        var (rsa, jwk) = CreateRsaKey("rsa-1");
        var handler = new FakeJwksHandler([jwk]);
        var gate = BuildGate(Options(withAssertion: true), handler, out _);

        var (otherRsa, _) = CreateRsaKey("rsa-unknown");
        var unknownJwt = SignJwt(new RsaSecurityKey(otherRsa), "rsa-unknown", SecurityAlgorithms.RsaSha256, "op@athera.local");

        for (var i = 0; i < 3; i++)
        {
            var context = Context(IPAddress.Loopback, unknownJwt);
            await gate.InvokeAsync(context);
            Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        }

        // First resolve fills the cache (1 fetch); first unknown kid triggers one refetch;
        // further unknown kids within the minute do not refetch again.
        Assert.True(handler.FetchCount <= 2, $"fetch count {handler.FetchCount}");
    }

    [Fact]
    public async Task ValidAssertionWithoutEmailClaim_IsDenied()
    {
        var (rsa, jwk) = CreateRsaKey("rsa-1");
        var handler = new FakeJwksHandler([jwk]);
        var gate = BuildGate(Options(withAssertion: true), handler, out var nextCalledFlag);
        var jwt = SignJwt(new RsaSecurityKey(rsa), "rsa-1", SecurityAlgorithms.RsaSha256, "", includeEmailClaim: false);

        var context = Context(IPAddress.Loopback, jwt);
        await gate.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        Assert.False(nextCalledFlag.Value);
        Assert.False(context.Items.ContainsKey(OperatorAccessGate.AssertedEmailItemKey));
    }

    [Fact]
    public async Task MissingAssertionHeader_IsDeniedWhenConfigured()
    {
        var (rsa, jwk) = CreateRsaKey("rsa-1");
        var handler = new FakeJwksHandler([jwk]);
        var gate = BuildGate(Options(withAssertion: true), handler, out _);
        var context = Context(IPAddress.Loopback);
        await gate.InvokeAsync(context);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }
}
