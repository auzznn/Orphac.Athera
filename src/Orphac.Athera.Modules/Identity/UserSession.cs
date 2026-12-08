using System.Net;

namespace Orphac.Athera.Modules.Identity;

/// <summary>
/// Durable server-side cookie session row owned by a single actor. The row is
/// the source of truth for session powers: authentication methods (amr),
/// step-up (sudo_until) and revocation. protected_ticket holds the
/// Data-Protection-sealed ASP.NET Core authentication ticket; the browser
/// cookie only carries an opaque key. passkey_* columns reserve one-use
/// WebAuthn ceremony state for this session.
/// </summary>
public sealed class UserSession
{
    public Guid SessionId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }
    public DateTimeOffset AbsoluteExpiry { get; private set; }
    public DateTimeOffset IdleExpiry { get; private set; }
    public DateTimeOffset AuthTime { get; private set; }
    public string[] Amr { get; private set; } = [];
    public DateTimeOffset? SudoUntil { get; private set; }
    public IPAddress? Ip { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public DateTimeOffset? RetiredAt { get; private set; }
    public Guid? ReplacedBySessionId { get; private set; }
    public byte[] ProtectedTicket { get; private set; } = [];
    public string Plane { get; private set; } = "CUSTOMER";
    public string? PasskeyState { get; private set; }
    public string? PasskeyOperation { get; private set; }
    public DateTimeOffset? PasskeyExpiresAt { get; private set; }

    private UserSession()
    {
    }
}
