using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Identity;

/// <summary>
/// Read helpers against identity.user_sessions for guarded actions. All reads
/// run inside the caller's existing RLS actor transaction; the row policy
/// already restricts visibility to the session owner.
/// </summary>
public static class SessionAccess
{
    /// <summary>
    /// True only when the session row exists, is unrevoked, still within both
    /// idle and absolute expiry at <paramref name="now"/>, and carries the
    /// server-side "mfa" authentication-method evidence. A null session id
    /// always returns false; MFA is never assumed.
    /// </summary>
    public static Task<bool> HasActiveMfaAsync(
        AtheraDbContext db,
        Guid userId,
        Guid? sid,
        DateTimeOffset now,
        CancellationToken ct)
    {
        if (sid is null)
        {
            return Task.FromResult(false);
        }

        return db.UserSessions
            .AsNoTracking()
            .AnyAsync(
                s => s.SessionId == sid.Value
                    && s.UserId == userId
                    && s.RevokedAt == null
                    && s.RetiredAt == null
                    && s.IdleExpiry > now
                    && s.AbsoluteExpiry > now
                    && s.Amr.Contains("mfa"),
                ct);
    }
}
