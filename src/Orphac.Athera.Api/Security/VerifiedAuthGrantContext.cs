namespace Orphac.Athera.Api.Security;

/// <summary>
/// Server-side record of which authentication factors the current request
/// actually completed. Only approved auth endpoints may set it; it is never
/// populated from request body, headers or user-editable Identity claims.
/// </summary>
public sealed record VerifiedAuthGrant(IReadOnlyList<string> Amr)
{
    public const string PasswordFactor = "pwd";
    public const string MfaFactor = "mfa";
    public const string RecoveryFactor = "recovery";

    public static readonly VerifiedAuthGrant PasswordOnly = new([PasswordFactor]);
    public static readonly VerifiedAuthGrant PasswordAndMfa = new([PasswordFactor, MfaFactor]);

    // Recovery-code completion is a weaker proof than a live second factor:
    // it deliberately does not earn the "mfa" method needed for guarded
    // approvals; the user can still elevate later with TOTP or passkey.
    public static readonly VerifiedAuthGrant PasswordAndRecovery = new([PasswordFactor, RecoveryFactor]);
}

/// <summary>
/// Request-owned bridge between the auth endpoint that verified factors and
/// the session ticket store that records them. Stored in HttpContext.Items so
/// it can never leak across requests or requests on a different context.
/// </summary>
public static class VerifiedAuthGrantContext
{
    private const string ItemKey = "athera.verified-auth-grant";

    public static void Set(HttpContext httpContext, VerifiedAuthGrant grant)
        => httpContext.Items[ItemKey] = grant;

    public static bool TryGet(HttpContext? httpContext, out VerifiedAuthGrant grant)
    {
        if (httpContext is not null
            && httpContext.Items.TryGetValue(ItemKey, out var value)
            && value is VerifiedAuthGrant found)
        {
            grant = found;
            return true;
        }

        grant = null!;
        return false;
    }

    public static void Clear(HttpContext httpContext)
        => httpContext.Items.Remove(ItemKey);
}
