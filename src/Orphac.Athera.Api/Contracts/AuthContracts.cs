using System.Text.Json;

namespace Orphac.Athera.Api.Contracts;

public sealed record HealthResponse(
    string Status,
    string Service,
    DateTimeOffset TimestampUtc);

public sealed record CsrfTokenResponse(
    string HeaderName,
    string RequestToken);

public sealed record LoginRequest(
    string Email,
    string Password,
    bool RememberMe);

public sealed record CurrentUserResponse(
    Guid UserId,
    string Email,
    string DisplayName,
    string PreferredLocale,
    DateTimeOffset? LastSignedInAtUtc,
    string WorkspaceAccessStatus,
    int AuthorizedWorkspaceCount,
    bool MfaEnabled,
    bool IsOperator,
    bool? CanUseDevConsole = null,
    string? OperatorRole = null);

public sealed record AuthSessionResponse(
    CurrentUserResponse User,
    string CsrfToken);

public sealed record LogoutResponse(
    bool SignedOut,
    string CsrfToken);

public sealed record MfaSetupResponse(
    string SharedKey,
    string OtpauthUri);

public sealed record MfaVerifyRequest(
    string Code);

public sealed record MfaVerifyResponse(
    bool MfaEnabled);

public sealed record MfaChallengeRequest(
    string? Code = null,
    string? RecoveryCode = null);

public sealed record StepUpRequest(
    string Method,
    string? Password = null,
    string? Code = null,
    JsonElement? Credential = null);

public sealed record StepUpResponse(
    bool Elevated,
    DateTimeOffset SudoUntilUtc);

public sealed record AuthSessionItemResponse(
    Guid SessionId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastSeenAtUtc,
    DateTimeOffset AbsoluteExpiryUtc,
    string? IpAddress,
    string? UserAgent,
    bool IsCurrent);

public sealed record AuthSessionListResponse(
    IReadOnlyList<AuthSessionItemResponse> Sessions);

public sealed record SecurityEventItemResponse(
    string EventType,
    DateTimeOffset OccurredAtUtc,
    string? IpAddress);

public sealed record SecurityEventListResponse(
    IReadOnlyList<SecurityEventItemResponse> Events);

public sealed record PasskeyOptionsResponse(
    string Options);

public sealed record PasskeyRegistrationRequest(
    JsonElement Credential);

public sealed record PasskeyRegistrationResponse(
    bool Registered);

public sealed record PasswordChangeRequest(
    string CurrentPassword,
    string NewPassword);

public sealed record EmailChangeRequest(
    string NewEmail);

public sealed record EmailCodeRequest(
    string Code);

public sealed record MfaResetConfirmRequest(
    string Code);

public sealed record RecoveryCodesResponse(
    string[] Codes);

public sealed record PasskeyItemResponse(
    string Id,
    string? Name,
    DateTimeOffset CreatedAtUtc);

public sealed record PasskeyListResponse(
    bool Configured,
    IReadOnlyList<PasskeyItemResponse> Passkeys);

public sealed record RevokeSessionResponse(
    bool Revoked);

public sealed record RevokeOtherSessionsResponse(
    int RevokedCount);
