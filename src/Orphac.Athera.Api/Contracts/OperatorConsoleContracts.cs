namespace Orphac.Athera.Api.Contracts;

public sealed record OperatorPartnerListItem(
    Guid TenantId,
    string Code,
    string Name,
    string Status,
    int EntityCount,
    int SeatsUsed,
    DateTimeOffset? LastSignInAtUtc,
    DateTimeOffset CreatedAtUtc);

public sealed record OperatorPartnerListResponse(
    IReadOnlyList<OperatorPartnerListItem> Partners,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record OperatorEntityItem(
    Guid EntityId,
    string Code,
    string Name,
    string Status,
    string OperationalStatus,
    DateTimeOffset CreatedAtUtc);

public sealed record OperatorMemberItem(
    Guid UserId,
    string Email,
    string DisplayName,
    bool AccountActive,
    string MembershipStatus,
    IReadOnlyList<string> RoleSummaries,
    bool MfaEnabled,
    DateTimeOffset? LastSignInAtUtc);

public sealed record OperatorInvitationItem(
    string Email,
    string EntityCode,
    string RoleTemplate,
    DateTimeOffset ExpiresAtUtc);

public sealed record OperatorPartnerDetailResponse(
    Guid TenantId,
    string Code,
    string Name,
    string Status,
    int EntityCount,
    int SeatsUsed,
    DateTimeOffset? LastSignInAtUtc,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<OperatorEntityItem> Entities,
    IReadOnlyList<OperatorMemberItem> Members,
    IReadOnlyList<OperatorInvitationItem> PendingInvitations);

public sealed record OperatorUserListItem(
    Guid UserId,
    string Email,
    string DisplayName,
    bool IsActive,
    bool MfaEnabled,
    DateTimeOffset? LastSignInAtUtc,
    int WorkspaceCount,
    bool IsOperator);

public sealed record OperatorUserListResponse(
    IReadOnlyList<OperatorUserListItem> Users,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record OperatorMembershipItem(
    string TenantCode,
    string TenantName,
    string Status);

public sealed record OperatorLiveSessionItem(
    Guid SessionId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastSeenAtUtc,
    string? IpAddress,
    string? UserAgent);

public sealed record OperatorUserDetailResponse(
    Guid UserId,
    string Email,
    string DisplayName,
    bool IsActive,
    bool MfaEnabled,
    DateTimeOffset? LastSignInAtUtc,
    int WorkspaceCount,
    bool IsOperator,
    bool LockedOut,
    IReadOnlyList<OperatorMembershipItem> Memberships,
    IReadOnlyList<OperatorLiveSessionItem> LiveSessions);

public sealed record OperatorActivityItem(
    Guid EventId,
    string EventType,
    Guid? OperatorUserId,
    string? OperatorEmail,
    Guid? TenantId,
    string SubjectType,
    string SubjectId,
    string? Reason,
    string PayloadJson,
    string? IpAddress,
    string? UserAgent,
    DateTimeOffset OccurredAtUtc);

public sealed record OperatorActivityResponse(
    IReadOnlyList<OperatorActivityItem> Events,
    int TotalCount,
    int Page,
    int PageSize);
