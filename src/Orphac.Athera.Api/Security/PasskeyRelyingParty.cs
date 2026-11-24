namespace Orphac.Athera.Api.Security;

/// <summary>
/// Trusted WebAuthn relying-party origin from Security:Passkeys:Origin.
/// Endpoints fail closed when it is not configured; ServerDomain is derived
/// from the configured host, never from inbound request headers.
/// </summary>
public sealed record PasskeyRelyingParty(string Origin, string Host)
{
    public bool IsConfigured => Origin.Length > 0;

    public static readonly PasskeyRelyingParty Unconfigured = new(string.Empty, string.Empty);
}
