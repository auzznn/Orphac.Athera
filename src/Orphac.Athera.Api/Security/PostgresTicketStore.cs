using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// PostgreSQL-backed cookie ticket store. The browser cookie carries only the
/// ASP.NET-protected "{userId}.{sessionId}" handle; the serialized ticket is
/// sealed with Data Protection into identity.user_sessions, which is the row-
/// backed source of truth for revocation, expiry, amr and step-up evidence.
/// Writes join the request's ambient actor transaction when one is open so a
/// session row can never outlive the endpoint's password/factor/audit work;
/// otherwise they run in a fresh short actor transaction. Missing verified
/// grant evidence fails closed.
/// </summary>
public sealed class PostgresTicketStore(
    IServiceScopeFactory scopeFactory,
    IDataProtectionProvider dataProtection,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider clock,
    AtheraPlaneKind plane,
    ILogger<PostgresTicketStore> logger) : ITicketStore
{
    private const string TicketPurpose = "athera.session-ticket";
    private const string TicketPurposeVersion = "v1";
    private static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(12);
    private static readonly TimeSpan IdleLifetime = TimeSpan.FromMinutes(30);
    internal const string SecurityStampClaim = "AspNet.Identity.SecurityStamp";
    internal const string SessionIdClaim = "sid";

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly IDataProtectionProvider _dataProtection = dataProtection;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly TimeProvider _clock = clock;
    private readonly ILogger<PostgresTicketStore> _logger = logger;
    private readonly string _plane = plane.SessionPlaneValue();

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("Session issuance requires an active request context.");
        if (string.Equals(ticket.AuthenticationScheme, SessionRotation.Scheme, StringComparison.Ordinal))
        {
            return await StoreRotatedHandleAsync(ticket, httpContext);
        }

        var userId = PrincipalUserId(ticket);
        if (userId == Guid.Empty
            || !string.Equals(ticket.AuthenticationScheme, IdentityConstants.ApplicationScheme, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Session issuance requires an application-scheme principal with an authenticated user id.");
        }

        if (!VerifiedAuthGrantContext.TryGet(httpContext, out var grant))
        {
            throw new InvalidOperationException(
                "Session issuance requires a verified authentication grant context; refusing to assume factors.");
        }

        var sid = Guid.NewGuid();
        SetSessionClaim(ticket.Principal, sid);
        var now = _clock.GetUtcNow();
        var amr = grant.Amr.ToArray();
        var (ip, userAgent) = RequestContext();
        var protectedTicket = Seal(ticket, userId, sid);

        await ExecuteSessionWorkAsync(httpContext, userId, async (db, ct) =>
        {
            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            await using var cmd = (NpgsqlCommand)conn.CreateCommand();
            cmd.Transaction = (NpgsqlTransaction)db.Database.CurrentTransaction!.GetDbTransaction();
            cmd.CommandText = """
                INSERT INTO identity.user_sessions
                  (session_id, user_id, created_at, last_seen_at, absolute_expiry,
                   idle_expiry, auth_time, amr, sudo_until, ip, user_agent, protected_ticket, plane)
                VALUES
                  (@sid, @uid, @now, @now, @absolute, @idle, @now, @amr, NULL, @ip, @ua, @ticket, @plane)
                """;
            cmd.Parameters.AddWithValue("sid", sid);
            cmd.Parameters.AddWithValue("uid", userId);
            cmd.Parameters.AddWithValue("now", now);
            cmd.Parameters.AddWithValue("absolute", now.Add(AbsoluteLifetime));
            cmd.Parameters.AddWithValue("idle", now.Add(IdleLifetime));
            cmd.Parameters.AddWithValue("amr", amr);
            cmd.Parameters.AddWithValue("ip", ip is null ? DBNull.Value : ip);
            cmd.Parameters.AddWithValue("ua", userAgent is null ? DBNull.Value : userAgent);
            cmd.Parameters.AddWithValue("ticket", protectedTicket);
            cmd.Parameters.AddWithValue("plane", _plane);
            await cmd.ExecuteNonQueryAsync(ct);

            AccountSecurityEvents.Append(
                db, userId, sid, AccountSecurityEvents.SessionCreated, ip, userAgent, now);
            await db.SaveChangesAsync(ct);
        });

        return FormatKey(userId, sid);
    }

    /// <summary>
    /// Atomic session-handle replacement driven by the rotation cookie scheme.
    /// Runs inside the caller's ambient actor transaction: the live row is
    /// retired and cloned under a new sid in one guarded statement, so the
    /// account never holds two usable handles and a concurrent rotation of
    /// the same row fails closed. Passkey ceremony state is deliberately not
    /// carried over. Any failure rolls the endpoint transaction back; the
    /// cookie manager only appends the response cookie after a commit.
    /// </summary>
    private async Task<string> StoreRotatedHandleAsync(
        AuthenticationTicket ticket, HttpContext httpContext)
    {
        var userId = PrincipalUserId(ticket);
        if (userId == Guid.Empty
            || !AmbientActorScope.TryGet(httpContext, out var ambient)
            || ambient.ActorUserId != userId
            || ambient.Db.Database.CurrentTransaction is null
            || !AtheraSession.TryGet(httpContext, out var sessionUserId, out var oldSid)
            || sessionUserId != userId)
        {
            throw new SessionRotationException(
                "Session rotation requires an ambient actor transaction and a validated live session.");
        }

        var db = ambient.Db;
        var newSid = Guid.NewGuid();
        SetSessionClaim(ticket.Principal, newSid);
        // The stored ticket is normalized to the application scheme so the
        // application cookie handler accepts it on the next request.
        var stored = new AuthenticationTicket(
            ticket.Principal, ticket.Properties, IdentityConstants.ApplicationScheme);
        var now = _clock.GetUtcNow();
        var protectedTicket = Seal(stored, userId, newSid);

        var replaced = await db.Database.ExecuteSqlInterpolatedAsync($"""
            WITH old AS (
                UPDATE identity.user_sessions
                SET retired_at = {now}, replaced_by_session_id = {newSid}
                WHERE session_id = {oldSid}
                  AND user_id = {userId}
                  AND revoked_at IS NULL
                  AND retired_at IS NULL
                  AND idle_expiry > {now}
                  AND absolute_expiry > {now}
                RETURNING user_id, created_at, absolute_expiry, auth_time, amr, sudo_until, ip, user_agent, plane)
            INSERT INTO identity.user_sessions
              (session_id, user_id, created_at, last_seen_at, absolute_expiry,
               idle_expiry, auth_time, amr, sudo_until, ip, user_agent, protected_ticket, plane)
            SELECT {newSid}, user_id, created_at, {now}, absolute_expiry,
                   LEAST(absolute_expiry, {now} + {IdleLifetime}), auth_time, amr,
                   sudo_until, ip, user_agent, {protectedTicket}, plane
            FROM old
            """, CancellationToken.None);
        if (replaced != 1)
        {
            throw new SessionRotationException("The live session row could not be rotated.");
        }
        return FormatKey(userId, newSid);
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        if (!TryParseKey(key, out var userId, out var sid))
        {
            return null;
        }

        var now = _clock.GetUtcNow();
        var (requestIp, requestUserAgent) = RequestContext();
        byte[]? ticketBytes = null;
        IPAddress? storedIp = null;
        string? storedUserAgent = null;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtheraDbContext>();
        await ActorScope.InActorScopeAsync(db, userId, async ct =>
        {
            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            await using var cmd = (NpgsqlCommand)conn.CreateCommand();
            cmd.Transaction = (NpgsqlTransaction)db.Database.CurrentTransaction!.GetDbTransaction();
            // A rotation committed while this lookup waits must deny the old
            // handle, not report reuse. Both branches share the same snapshot.
            cmd.CommandText = """
                WITH live AS (
                    UPDATE identity.user_sessions s
                    SET last_seen_at = @now,
                        idle_expiry = LEAST(@now + @idleWindow, s.absolute_expiry)
                    WHERE s.session_id = @sid
                      AND s.user_id = @uid
                      AND s.plane = @plane
                      AND s.revoked_at IS NULL
                      AND s.retired_at IS NULL
                      AND s.absolute_expiry > @now
                      AND s.idle_expiry > @now
                      AND EXISTS (
                        SELECT 1 FROM identity.user_accounts ua
                        WHERE ua.user_id = s.user_id AND ua.is_active)
                      AND NOT EXISTS (
                        SELECT 1 FROM identity.asp_net_users u
                        WHERE u."Id" = s.user_id
                          AND u."LockoutEnd" IS NOT NULL
                          AND u."LockoutEnd" > @now)
                    RETURNING s.protected_ticket, s.ip, s.user_agent
                )
                SELECT protected_ticket, ip, user_agent, false AS replay
                FROM live
                UNION ALL
                SELECT NULL::bytea, NULL::inet, NULL::text, true
                FROM identity.user_sessions tomb
                WHERE tomb.session_id = @sid
                  AND tomb.user_id = @uid
                  AND tomb.plane = @plane
                  AND tomb.retired_at IS NOT NULL
                  AND tomb.revoked_at IS NULL
                  AND tomb.absolute_expiry > @now
                """;
            cmd.Parameters.AddWithValue("sid", sid);
            cmd.Parameters.AddWithValue("uid", userId);
            cmd.Parameters.AddWithValue("now", now);
            cmd.Parameters.AddWithValue("idleWindow", IdleLifetime);
            cmd.Parameters.AddWithValue("plane", _plane);

            var replay = false;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                replay = reader.GetBoolean(3);
                if (!replay)
                {
                    ticketBytes = reader.GetFieldValue<byte[]>(0);
                    storedIp = reader.IsDBNull(1) ? null : reader.GetFieldValue<IPAddress>(1);
                    storedUserAgent = reader.IsDBNull(2) ? null : reader.GetString(2);
                }
            }
            await reader.CloseAsync();

            if (ticketBytes is not null
                && (!Equals(storedIp, requestIp) || storedUserAgent != requestUserAgent))
            {
                await using var update = (NpgsqlCommand)conn.CreateCommand();
                update.Transaction = (NpgsqlTransaction)db.Database.CurrentTransaction!.GetDbTransaction();
                update.CommandText = """
                    UPDATE identity.user_sessions
                    SET ip = @ip, user_agent = @ua
                    WHERE session_id = @sid
                    """;
                update.Parameters.AddWithValue("sid", sid);
                update.Parameters.AddWithValue("ip", requestIp is null ? DBNull.Value : requestIp);
                update.Parameters.AddWithValue("ua", requestUserAgent is null ? DBNull.Value : requestUserAgent);
                await update.ExecuteNonQueryAsync(ct);

                AccountSecurityEvents.Append(
                    db, userId, sid, AccountSecurityEvents.SessionContextChanged,
                    requestIp, requestUserAgent, now);
                await db.SaveChangesAsync(ct);
            }

            if (replay)
            {
                await DetectRetiredHandleReuseAsync(
                    db, userId, sid, now, requestIp, requestUserAgent, ct);
            }
        }, CancellationToken.None);

        if (ticketBytes is null)
        {
            return null;
        }

        AuthenticationTicket? ticket;
        try
        {
            ticket = TicketSerializer.Default.Deserialize(Unseal(ticketBytes, userId, sid));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Stored session ticket for user {UserId} failed to unseal; treating as absent.", userId);
            return null;
        }

        if (ticket is null
            || !string.Equals(ticket.AuthenticationScheme, IdentityConstants.ApplicationScheme, StringComparison.Ordinal)
            || PrincipalUserId(ticket) != userId)
        {
            _logger.LogWarning("Stored session ticket did not match its session key owner; rejecting.");
            return null;
        }

        if (_httpContextAccessor.HttpContext is { } httpContext)
        {
            AtheraSession.Set(httpContext, userId, sid);
        }

        SetSessionClaim(ticket.Principal, sid);
        return ticket;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        if (!TryParseKey(key, out var userId, out var sid)
            || PrincipalUserId(ticket) != userId)
        {
            return;
        }

        var now = _clock.GetUtcNow();
        var stamp = ticket.Principal.FindFirstValue(SecurityStampClaim) ?? string.Empty;
        SetSessionClaim(ticket.Principal, sid);
        var protectedTicket = Seal(ticket, userId, sid);
        var httpContext = _httpContextAccessor.HttpContext;

        await ExecuteSessionWorkAsync(httpContext, userId, async (db, ct) =>
        {
            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            await using var cmd = (NpgsqlCommand)conn.CreateCommand();
            cmd.Transaction = (NpgsqlTransaction)db.Database.CurrentTransaction!.GetDbTransaction();
            cmd.CommandText = """
                UPDATE identity.user_sessions s
                SET protected_ticket = @ticket
                WHERE s.session_id = @sid
                  AND s.user_id = @uid
                  AND s.revoked_at IS NULL
                  AND s.retired_at IS NULL
                  AND s.idle_expiry > @now
                  AND s.absolute_expiry > @now
                  AND EXISTS (
                    SELECT 1 FROM identity.asp_net_users u
                    WHERE u."Id" = s.user_id AND u."SecurityStamp" = @stamp)
                """;
            cmd.Parameters.AddWithValue("sid", sid);
            cmd.Parameters.AddWithValue("uid", userId);
            cmd.Parameters.AddWithValue("now", now);
            cmd.Parameters.AddWithValue("stamp", stamp);
            cmd.Parameters.AddWithValue("ticket", protectedTicket);
            cmd.Parameters.AddWithValue("plane", _plane);
            await cmd.ExecuteNonQueryAsync(ct);
        });
    }

    public async Task RemoveAsync(string key)
    {
        if (!TryParseKey(key, out var userId, out var sid))
        {
            return;
        }

        var now = _clock.GetUtcNow();
        var (ip, userAgent) = RequestContext();
        var httpContext = _httpContextAccessor.HttpContext;

        await ExecuteSessionWorkAsync(httpContext, userId, async (db, ct) =>
        {
            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            await using var cmd = (NpgsqlCommand)conn.CreateCommand();
            cmd.Transaction = (NpgsqlTransaction)db.Database.CurrentTransaction!.GetDbTransaction();
            cmd.CommandText = """
                UPDATE identity.user_sessions s
                SET revoked_at = @now
                WHERE s.session_id = @sid
                  AND s.user_id = @uid
                  AND s.revoked_at IS NULL
                  AND s.retired_at IS NULL
                """;
            cmd.Parameters.AddWithValue("sid", sid);
            cmd.Parameters.AddWithValue("uid", userId);
            cmd.Parameters.AddWithValue("now", now);
            var affected = await cmd.ExecuteNonQueryAsync(ct);

            if (affected == 1)
            {
                AccountSecurityEvents.Append(
                    db, userId, sid, AccountSecurityEvents.SessionRevoked, ip, userAgent, now);
                await db.SaveChangesAsync(ct);
            }
        });
    }

    /// <summary>
    /// A presented handle matching a retired-but-still-valid session row means
    /// a pre-rotation cookie was replayed after its replacement was issued.
    /// Consume it once: the account row lock serializes detection against a
    /// concurrent rotation, then one guarded statement revokes every remaining
    /// handle for the user — the tombstone included, so replaying the same
    /// stale cookie again later cannot wipe a fresh login. Missing, merely
    /// revoked or expired rows never trigger this.
    /// </summary>
    private static async Task DetectRetiredHandleReuseAsync(
        AtheraDbContext db, Guid userId, Guid sid, DateTimeOffset now,
        IPAddress? ip, string? userAgent, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM identity.asp_net_users WHERE \"Id\" = {userId} FOR UPDATE", ct);
        var consumed = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE identity.user_sessions
            SET revoked_at = {now}
            WHERE user_id = {userId}
              AND revoked_at IS NULL
              AND EXISTS (
                  SELECT 1 FROM identity.user_sessions tomb
                  WHERE tomb.session_id = {sid}
                    AND tomb.user_id = {userId}
                    AND tomb.retired_at IS NOT NULL
                    AND tomb.revoked_at IS NULL
                    AND tomb.absolute_expiry > {now})
            """, ct);
        if (consumed > 0)
        {
            AccountSecurityEvents.Append(
                db, userId, sid, AccountSecurityEvents.SessionReuseDetected,
                ip, userAgent, now);
            await db.SaveChangesAsync(ct);
        }
    }

    internal static void SetSessionClaim(ClaimsPrincipal principal, Guid sid)
    {
        foreach (var identity in principal.Identities)
        {
            foreach (var claim in identity.FindAll(SessionIdClaim).ToArray())
            {
                identity.RemoveClaim(claim);
            }
        }
        ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(SessionIdClaim, sid.ToString("D")));
    }

    public static string FormatKey(Guid userId, Guid sid) => $"{userId:N}.{sid:N}";

    public static bool TryParseKey(string key, out Guid userId, out Guid sid)
    {
        userId = Guid.Empty;
        sid = Guid.Empty;
        var parts = (key ?? string.Empty).Split('.');
        return parts.Length == 2
            && Guid.TryParseExact(parts[0], "N", out userId)
            && Guid.TryParseExact(parts[1], "N", out sid);
    }

    /// <summary>
    /// Runs the session write on the request's ambient actor transaction when
    /// one is open for this owner, otherwise in a fresh short actor scope on a
    /// dedicated scoped DbContext.
    /// </summary>
    private async Task ExecuteSessionWorkAsync(
        HttpContext? httpContext,
        Guid userId,
        Func<AtheraDbContext, CancellationToken, Task> work)
    {
        if (httpContext is not null
            && AmbientActorScope.TryGet(httpContext, out var ambient)
            && ambient.ActorUserId == userId
            && ambient.Db.Database.CurrentTransaction is not null)
        {
            await work(ambient.Db, CancellationToken.None);
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtheraDbContext>();
        await ActorScope.InActorScopeAsync(db, userId, ct => work(db, ct), CancellationToken.None);
    }

    private IDataProtector TicketProtector(Guid userId, Guid sid)
        => _dataProtection.CreateProtector(
            TicketPurpose, TicketPurposeVersion, userId.ToString("D"), sid.ToString("N"));

    private byte[] Seal(AuthenticationTicket ticket, Guid userId, Guid sid)
        => TicketProtector(userId, sid).Protect(TicketSerializer.Default.Serialize(ticket));

    private byte[] Unseal(byte[] stored, Guid userId, Guid sid)
        => TicketProtector(userId, sid).Unprotect(stored);

    private (IPAddress? Ip, string? UserAgent) RequestContext()
    {
        var http = _httpContextAccessor.HttpContext;
        if (http is null)
        {
            return (null, null);
        }

        var userAgent = http.Request.Headers.UserAgent.ToString();
        return (http.Connection.RemoteIpAddress,
            userAgent.Length > AccountSecurityEvent.MaxUserAgentLength
                ? userAgent[..AccountSecurityEvent.MaxUserAgentLength]
                : userAgent);
    }

    private static Guid PrincipalUserId(AuthenticationTicket ticket)
        => Guid.TryParse(ticket.Principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : Guid.Empty;
}
