using System.ComponentModel.DataAnnotations;

namespace Orphac.Athera.Api.Contracts;

public sealed record DevConsoleEntityDto(
    Guid EntityId,
    string Code,
    string Name);

public sealed record DevConsoleWorkspaceDto(
    Guid TenantId,
    string Code,
    string Name,
    bool SubscriptionActive,
    IReadOnlyList<DevConsoleEntityDto> Entities);

public sealed record DevConsoleWorkspacesResponse(
    IReadOnlyList<DevConsoleWorkspaceDto> Workspaces,
    IReadOnlyList<string> RoleTemplates);

public sealed record UpdateDevSubscriptionRequest(
    [property: Required] bool? Active);

public sealed record DevSubscriptionResponse(
    bool Active);

public sealed record CreateDevUserRequest(
    string Alias,
    string DisplayName,
    string Password,
    string RoleTemplateCode);

public sealed record CreateDevUserResponse(
    Guid UserId,
    string Email,
    string RoleTemplateCode);
