namespace Orphac.Athera.Modules.Identity;

/// <summary>
/// One-use server-side proof of a completed password grant awaiting MFA. It is
/// bound to the user's security stamp at issue time so rotating the stamp
/// invalidates outstanding challenges. Rows expire server-side; a consumed
/// challenge is deleted when MFA login completes.
/// </summary>
public sealed class LoginChallenge
{
    public Guid ChallengeId { get; private set; }
    public Guid UserId { get; private set; }
    public string SecurityStamp { get; private set; } = string.Empty;
    public bool RememberMe { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }

    private LoginChallenge()
    {
    }

    public static LoginChallenge Create(
        Guid challengeId,
        Guid userId,
        string securityStamp,
        bool rememberMe,
        DateTimeOffset expiresAtUtc)
    {
        return new LoginChallenge
        {
            ChallengeId = challengeId,
            UserId = userId,
            SecurityStamp = securityStamp,
            RememberMe = rememberMe,
            ExpiresAtUtc = expiresAtUtc
        };
    }
}
