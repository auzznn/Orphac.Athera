namespace Orphac.Athera.Api.Contracts;

public sealed record OperatorPartnerListItem(
    Guid TenantId,
    string Code,
    string Name,
    string Status,
    int EntityCount,
    int SeatsUsed,
    DateTimeOffset? LastSignInAtUtc,
    DateTimeOffset CreatedAtUtc,
    OperatorSubscriptionItem? Subscription);

public sealed record OperatorSubscriptionItem(
    int Version,
    string PlanName,
    string Status,
    string BillingCycle,
    decimal PriceAmount,
    string CurrencyCode,
    int? SeatLimit,
    DateOnly StartsOn,
    DateOnly? PaidThrough,
    bool Overdue);

public sealed record OperatorSubscriptionHistoryItem(
    int Version,
    string PlanName,
    string Status,
    string BillingCycle,
    decimal PriceAmount,
    string CurrencyCode,
    int? SeatLimit,
    DateOnly StartsOn,
    DateOnly? PaidThrough,
    string? Notes,
    string Reason,
    string RecordedByDisplayName,
    DateTimeOffset RecordedAtUtc);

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
    DateTimeOffset CreatedAtUtc,
    bool HasActiveAdmin);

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
    IReadOnlyList<OperatorInvitationItem> PendingInvitations,
    OperatorWorkspaceProfile? Profile,
    OperatorSubscriptionItem? Subscription,
    IReadOnlyList<OperatorSubscriptionHistoryItem> SubscriptionHistory,
    int? SeatLimit,
    int PendingInvitationSeats);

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

public sealed record OperatorProfilePayload(
    string LegalName,
    string ContactName,
    string ContactEmail,
    string? ContactPhone,
    Guid? AccountOwnerUserId,
    string? Notes);

public sealed record CreateOperatorPartnerRequest(
    string TenantCode,
    string TenantName,
    string EntityCode,
    string EntityName,
    string? Npwp,
    OperatorProfilePayload Profile,
    CreateOperatorPartnerAdmin Admin,
    string Reason);

public sealed record CreateOperatorPartnerAdmin(
    string Email,
    string DisplayName);

public sealed record CreateOperatorPartnerResponse(
    Guid TenantId,
    Guid EntityId,
    Guid AdminUserId,
    string SetupLink);

public sealed record OperatorLifecycleRequest(string Reason);

public sealed record OperatorLifecycleResponse(Guid TenantId, string Status, bool Changed);

public sealed record UpdateOperatorProfileRequest(
    string LegalName,
    string ContactName,
    string ContactEmail,
    string? ContactPhone,
    Guid? AccountOwnerUserId,
    string? Notes,
    long ExpectedVersion,
    string Reason);

public sealed record OperatorWorkspaceProfile(
    string LegalName,
    string ContactName,
    string ContactEmail,
    string? ContactPhone,
    Guid? AccountOwnerUserId,
    string? AccountOwnerDisplayName,
    string? Notes,
    long Version);

public sealed record AddOperatorEntityAdminRequest(
    string Email,
    string DisplayName,
    string Reason);

public sealed record AddOperatorEntityAdminResponse(
    Guid UserId,
    string SetupLink);

public sealed record OperatorDirectoryItem(
    Guid UserId,
    string DisplayName,
    string Email);

public sealed record OperatorDirectoryResponse(IReadOnlyList<OperatorDirectoryItem> Operators);

public sealed record AccountSetupRequest(string Token, string NewPassword);

public sealed record OperatorUserActionRequest(string Reason);

public sealed record OperatorUserActionResponse(Guid UserId, bool Changed);

public sealed record OperatorRevokeSessionsResponse(Guid UserId, int RevokedCount);

public sealed record OperatorUserSetupLinkResponse(Guid UserId, string SetupLink);

public sealed record OperatorRosterItem(
    Guid UserId,
    string DisplayName,
    string Email,
    string Role,
    string Status,
    bool MfaEnrolled,
    DateTimeOffset? LastSignedInAtUtc,
    DateTimeOffset CreatedAtUtc,
    string CreatedBy,
    long Version);

public sealed record SuperAdminRequestItem(
    Guid RequestId,
    Guid TargetUserId,
    string TargetDisplayName,
    Guid RequestedByUserId,
    string RequestedByDisplayName,
    string Reason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc);

public sealed record OperatorRosterResponse(
    IReadOnlyList<OperatorRosterItem> Operators,
    IReadOnlyList<SuperAdminRequestItem> PendingRequests);

public sealed record CreateOperatorRequest(string Email, string DisplayName, string Role, string Reason);

public sealed record CreateOperatorResponse(Guid UserId, string SetupLink, DateTimeOffset ExpiresAtUtc);

public sealed record ChangeOperatorRoleRequest(string Role, long ExpectedVersion, string Reason);

public sealed record OperatorStateChangeRequest(long ExpectedVersion, string Reason);

public sealed record OperatorActionDoneResponse(Guid UserId, bool Changed);

public sealed record OperatorSetupLinkResponse(Guid UserId, string SetupLink, DateTimeOffset ExpiresAtUtc);

public sealed record CreateSuperAdminRequestRequest(string Reason);

public sealed record CreateSuperAdminRequestResponse(Guid RequestId);

public sealed record DecideSuperAdminRequestRequest(string Reason);

public sealed record RecordOperatorSubscriptionRequest(
    string PlanName,
    string Status,
    string BillingCycle,
    decimal PriceAmount,
    string? CurrencyCode,
    int? SeatLimit,
    DateOnly StartsOn,
    DateOnly? PaidThrough,
    string? Notes,
    int ExpectedCurrentVersion,
    string Reason);

public sealed record RecordOperatorSubscriptionResponse(
    Guid TermId,
    int Version);
