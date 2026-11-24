using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Sign-in-only cookie scheme that rotates the session handle after a
/// credential or privilege change. It shares the application scheme's cookie
/// name, ticket protector and ticket store, but never authenticates incoming
/// cookies (the request cookie is always invisible to it) and cannot delete
/// cookies. Issued replacement cookies are appended to the response only
/// after the ambient actor transaction commits, so a rolled-back mutation can
/// never publish a session handle it did not finish.
/// </summary>
public static class SessionRotation
{
    public const string Scheme = "Athera.SessionRotation";

    /// <summary>
    /// The single place that proves the request's session authority inside an
    /// ambient actor transaction: user row first, then the session row — the
    /// consistent lock order everywhere both are touched. The reloaded user's
    /// security stamp is compared against the authenticated principal's stamp
    /// claim so a stale principal cannot be upgraded. Throws
    /// <see cref="SessionRotationException"/> when authority is gone or, for
    /// <paramref name="requireRecent"/>, when sudo elevation has lapsed.
    /// </summary>
    public static async Task<(ApplicationUser User, UserSession Session)> LockCurrentAsync(
        HttpContext http,
        AtheraDbContext db,
        UserManager<ApplicationUser> users,
        TimeProvider clock,
        bool requireRecent,
        CancellationToken ct)
    {
        if (!StepUpRequirement.TryGetValidatedSession(http, out var userId, out var sessionId))
        {
            throw new SessionRotationException("No validated session is bound to this request.");
        }

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM identity.asp_net_users WHERE \"Id\" = {userId} FOR UPDATE", ct);
        var user = await users.FindByIdAsync(userId.ToString("D"));
        if (user is not null)
        {
            // The request may hold a stale tracked entity; reload under the
            // row lock so the stamp comparison sees committed state.
            await db.Entry(user).ReloadAsync(ct);
        }

        var session = await db.UserSessions
            .FromSqlInterpolated($"""
                SELECT * FROM identity.user_sessions
                WHERE user_id = {userId}
                  AND session_id = {sessionId}
                  AND retired_at IS NULL
                  AND revoked_at IS NULL
                FOR UPDATE
                """)
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);

        var now = clock.GetUtcNow();
        var accountActive = user is not null && await db.UserAccounts.AsNoTracking()
            .AnyAsync(x => x.UserId == userId && x.IsActive, ct);
        if (user is null
            || string.IsNullOrEmpty(user.SecurityStamp)
            || !accountActive
            || !string.Equals(user.SecurityStamp,
                http.User.FindFirstValue(PostgresTicketStore.SecurityStampClaim),
                StringComparison.Ordinal)
            || await users.IsLockedOutAsync(user)
            || session is null
            || session.IdleExpiry <= now
            || session.AbsoluteExpiry <= now)
        {
            throw new SessionRotationException("The session authority is no longer valid.");
        }

        if (requireRecent && (session.SudoUntil is null || session.SudoUntil <= now))
        {
            throw new SessionRotationException("Step-up proof has expired.", staleSudo: true);
        }

        return (user, session);
    }

    /// <summary>
    /// Issues a replacement session cookie carrying a new session id cloned
    /// from the caller's locked session row. Must run as the last successful
    /// operation inside an ambient actor transaction: the ticket store
    /// performs the row replacement atomically and the cookie manager defers
    /// the response cookie until commit. The replacement keeps the original
    /// persistence flag and is bounded by the original absolute expiry — it
    /// is never a fresh 12h login.
    /// </summary>
    public static async Task SignInAsync(
        HttpContext http,
        SignInManager<ApplicationUser> signInManager,
        ApplicationUser user,
        UserSession session)
    {
        var existing = await http.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        if (!existing.Succeeded || existing.Properties is null)
        {
            throw new SessionRotationException(
                "The authenticated session could not be re-read for rotation.");
        }

        var properties = existing.Properties.Clone();
        properties.RedirectUri = null;
        properties.ExpiresUtc = session.AbsoluteExpiry;
        var principal = await signInManager.CreateUserPrincipalAsync(user);
        await http.SignInAsync(Scheme, principal, properties);
    }
}

/// <summary>
/// Failure of the session authority or the atomic handle replacement during
/// rotation. The ambient actor transaction rolls back and the caller maps
/// this to an authentication problem without emitting a replacement cookie.
/// </summary>
public sealed class SessionRotationException : Exception
{
    public bool StaleSudo { get; }

    public SessionRotationException(string message, bool staleSudo = false)
        : base(message)
    {
        StaleSudo = staleSudo;
    }

    public IResult ToResult(HttpContext http) => StaleSudo
        ? ProblemResults.Create(http, StatusCodes.Status403Forbidden,
            "step_up_required", "Step-up required",
            "Complete step-up authentication to continue.")
        : ProblemResults.Create(http, StatusCodes.Status401Unauthorized,
            "session_expired", "Session expired",
            "Your session is no longer active.");
}

/// <summary>
/// Cookie manager for the rotation scheme: reads no request cookies, refuses
/// deletion and queues response cookies onto the ambient actor transaction's
/// post-commit hook.
/// </summary>
public sealed class RotationCookieManager(ICookieManager inner) : ICookieManager
{
    public string? GetRequestCookie(HttpContext context, string key) => null;

    public void AppendResponseCookie(HttpContext context, string key, string? value, CookieOptions options)
    {
        if (!AmbientActorScope.TryGet(context, out var ambient))
        {
            throw new SessionRotationException(
                "Session rotation requires an ambient actor transaction.");
        }
        if (ambient.AfterCommit is not null)
        {
            throw new SessionRotationException(
                "Only one session handle may be issued per actor transaction.");
        }
        ambient.AfterCommit = () => inner.AppendResponseCookie(context, key, value, options);
    }

    public void DeleteCookie(HttpContext context, string key, CookieOptions options)
        => throw new InvalidOperationException(
            "The session rotation scheme cannot delete cookies.");
}
