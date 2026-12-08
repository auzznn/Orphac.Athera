using System.Net;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// First middleware on the operator plane (S51). Two independent checks hide the
/// console from the internet: a CIDR allowlist over the raw connection remote
/// address (X-Forwarded-For is never trusted) and, when configured, the access
/// proxy's signed JWT assertion. Every failure is a bare 404 with no body,
/// logged without header values. The asserted email is stored in
/// HttpContext.Items for the sign-in and operator gates to bind against.
/// </summary>
public sealed class OperatorAccessGate
{
    public const string AssertedEmailItemKey = "athera.ops.asserted-email";

    private readonly RequestDelegate _next;
    private readonly OperatorAccessOptions _options;
    private readonly JwksCache _jwks;
    private readonly ILogger<OperatorAccessGate> _logger;
    private readonly IPNetwork[] _networks;

    public OperatorAccessGate(
        RequestDelegate next,
        IOptions<OperatorAccessOptions> options,
        JwksCache jwks,
        ILogger<OperatorAccessGate> logger)
    {
        _next = next;
        _options = options.Value;
        _jwks = jwks;
        _logger = logger;
        // Empty means the Development default: loopback only. Outside Development/Testing
        // the startup guard refuses an empty list, so this never weakens production.
        // Entries are already validated at startup; Parse here cannot throw for configured hosts.
        var networks = _options.AllowedNetworks.Length == 0 ? ["127.0.0.1/32", "::1/128"] : _options.AllowedNetworks;
        _networks = networks.Select(n => IPNetwork.Parse(n.Trim())).ToArray();
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsAllowedNetwork(context.Connection.RemoteIpAddress))
        {
            await Deny(context, "network");
            return;
        }

        if (_options.ProxyAssertion.IsComplete)
        {
            var email = await ValidateAssertionAsync(context);
            if (email is null)
            {
                await Deny(context, "assertion");
                return;
            }

            context.Items[AssertedEmailItemKey] = email;
        }

        await _next(context);
    }

    private bool IsAllowedNetwork(IPAddress? remote)
    {
        if (remote is null)
        {
            return false;
        }

        if (remote.IsIPv4MappedToIPv6)
        {
            remote = remote.MapToIPv4();
        }

        foreach (var network in _networks)
        {
            if (network.Contains(remote))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<string?> ValidateAssertionAsync(HttpContext context)
    {
        var assertion = _options.ProxyAssertion;
        var header = context.Request.Headers[assertion.Header!].ToString();
        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        string? kid = null;
        try
        {
            var handler = new JsonWebTokenHandler();
            if (!handler.CanReadToken(header))
            {
                return null;
            }

            var unvalidated = handler.ReadJsonWebToken(header);
            kid = unvalidated.Kid;
            var key = await _jwks.ResolveAsync(assertion.JwksUrl!, kid, context.RequestAborted);
            if (key is null)
            {
                return null;
            }

            var result = await handler.ValidateTokenAsync(header, new TokenValidationParameters
            {
                ValidIssuer = assertion.Issuer,
                ValidAudience = assertion.Audience,
                ValidAlgorithms = assertion.Algorithms,
                IssuerSigningKey = key,
                ClockSkew = TimeSpan.FromSeconds(60),
                ValidateLifetime = true,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
            });

            if (!result.IsValid)
            {
                return null;
            }

            // A configured assertion must carry a non-empty email claim; without it the
            // email binding in the sign-in and operator gates would be meaningless, so
            // the request is denied outright.
            if (result.ClaimsIdentity?.FindFirst(assertion.EmailClaim)?.Value is { Length: > 0 } email)
            {
                return email;
            }

            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogInformation("Operator access assertion validation failed for kid {KidLength}", kid?.Length ?? 0);
            return null;
        }
    }

    private async Task Deny(HttpContext context, string check)
    {
        // Bare 404 with no body. No header values are ever logged; the console
        // shows nothing to an unauthenticated network.
        _logger.LogInformation("Operator access gate denied a request at the {Check} check", check);
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        context.Response.ContentLength = 0;
        await context.Response.CompleteAsync();
    }

}
