using System.Net;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Audit;

/// <summary>
/// Append-only actor-scoped account security event (login, session creation,
/// revocation, context change). Holds no secrets, tickets or token material.
/// UPDATE and DELETE are denied to the runtime role by grant revocation and a
/// database trigger; RLS scopes reads to the owning actor.
/// </summary>
public sealed class AccountSecurityEvent
{
    public const int MaxUserAgentLength = 256;
    public const int MaxEventTypeLength = 48;

    public Guid EventId { get; private set; }
    public Guid? UserId { get; private set; }
    public Guid? SessionId { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public IPAddress? Ip { get; private set; }
    public string? UserAgent { get; private set; }

    private AccountSecurityEvent()
    {
    }

    public static AccountSecurityEvent Append(
        Guid eventId,
        Guid? userId,
        Guid? sessionId,
        string eventType,
        IPAddress? ip,
        string? userAgent,
        DateTimeOffset occurredAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        return new AccountSecurityEvent
        {
            EventId = eventId,
            UserId = userId,
            SessionId = sessionId,
            EventType = eventType.Length > MaxEventTypeLength
                ? eventType[..MaxEventTypeLength]
                : eventType,
            Ip = ip,
            UserAgent = userAgent?.Length > MaxUserAgentLength
                ? userAgent[..MaxUserAgentLength]
                : userAgent,
            OccurredAtUtc = occurredAtUtc
        };
    }
}

public static class AccountSecurityEvents
{
    public const string SessionCreated = "SESSION_CREATED";
    public const string SessionRevoked = "SESSION_REVOKED";
    public const string SessionReuseDetected = "SESSION_REUSE_DETECTED";
    public const string SessionContextChanged = "SESSION_CONTEXT_CHANGED";
    public const string LoginFailed = "LOGIN_FAILED";
    public const string MfaFailed = "MFA_FAILED";
    public const string MfaEnrolled = "MFA_ENROLLED";
    public const string StepUpSucceeded = "STEP_UP_SUCCEEDED";
    public const string StepUpFailed = "STEP_UP_FAILED";
    public const string PasskeyRegistered = "PASSKEY_REGISTERED";
    public const string PasskeyRevoked = "PASSKEY_REVOKED";
    public const string PasswordChanged = "PASSWORD_CHANGED";
    public const string EmailChangeRequested = "EMAIL_CHANGE_REQUESTED";
    public const string EmailChanged = "EMAIL_CHANGED";
    public const string EmailChangeRevoked = "EMAIL_CHANGE_REVOKED";
    public const string MfaReset = "MFA_RESET";
    public const string MfaDisabled = "MFA_DISABLED";
    public const string RecoveryCodesGenerated = "RECOVERY_CODES_GENERATED";
    public const string AccountSetupCompleted = "ACCOUNT_SETUP_COMPLETED";
    public const string PasswordResetCompleted = "PASSWORD_RESET_COMPLETED";
    public const string DeactivatedByOrphac = "DEACTIVATED_BY_ORPHAC";
    public const string ReactivatedByOrphac = "REACTIVATED_BY_ORPHAC";
    public const string SessionsRevokedByOrphac = "SESSIONS_REVOKED_BY_ORPHAC";
    public const string ResetLinkIssuedByOrphac = "RESET_LINK_ISSUED_BY_ORPHAC";

    /// <summary>
    /// Appends an account security event bound to the scoped actor/session and
    /// normalized IP/user-agent. Runs inside the caller's actor transaction.
    /// </summary>
    public static AccountSecurityEvent Append(
        AtheraDbContext db,
        Guid? userId,
        Guid? sessionId,
        string eventType,
        IPAddress? ip,
        string? userAgent,
        DateTimeOffset occurredAtUtc)
    {
        var row = AccountSecurityEvent.Append(
            Guid.NewGuid(), userId, sessionId, eventType, ip, userAgent, occurredAtUtc);
        db.AccountSecurityEvents.Add(row);
        return row;
    }
}
