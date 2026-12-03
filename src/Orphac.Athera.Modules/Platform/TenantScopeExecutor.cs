using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Platform;

public enum ScopeDenialReason
{
    None = 0,
    TenantNotFound = 1,
    EntityNotFound = 2,
    InsufficientPermission = 3
}

public sealed record ScopeResult<T>(
    bool IsAllowed,
    ScopeDenialReason DenialReason,
    string? ErrorCode,
    T? Value)
{
    public static ScopeResult<T> Success(T value) => new(true, ScopeDenialReason.None, null, value);

    public static ScopeResult<T> Denied(ScopeDenialReason reason, string errorCode) =>
        new(false, reason, errorCode, default);
}

public sealed record TenantScopeContext(
    Tenant Tenant,
    Guid ActorUserId,
    DateTimeOffset EvaluatedAtUtc);

public sealed record AuthorizedEntityScope(
    Tenant Tenant,
    LegalEntity Entity,
    IReadOnlyList<string> EffectivePermissions,
    DateTimeOffset EvaluatedAtUtc);

public sealed record AuthorizedEntitySummary(
    LegalEntity Entity,
    IReadOnlyList<string> Permissions);

public sealed record AuthorizedTenantSummary(
    Tenant Tenant,
    IReadOnlyList<AuthorizedEntitySummary> Entities);

/// <summary>
/// Server-authoritative runner that resolves actor membership before setting
/// transaction-local PostgreSQL session context (app.tenant_id / app.actor_user_id).
/// </summary>
public sealed class TenantScopeExecutor(AtheraDbContext db, TimeProvider? timeProvider = null)
{
    private readonly AtheraDbContext _db = db;
    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;

    public async Task<IReadOnlyList<AuthorizedTenantSummary>> DiscoverWorkspacesForUserAsync(
        Guid userId,
        CancellationToken ct)
    {
        if (userId == Guid.Empty)
        {
            return [];
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var accountActive = await _db.UserAccounts
            .AsNoTracking()
            .AnyAsync(u => u.UserId == userId && u.IsActive, ct);

        if (!accountActive)
        {
            await tx.RollbackAsync(ct);
            return [];
        }

        await SetLocalScopeAsync(userId, tenantId: null, ct);

        var nowUtc = _clock.GetUtcNow();

        var activeTenants = await (
            from membership in _db.TenantMemberships.AsNoTracking()
            join tenant in _db.Tenants.AsNoTracking().AccessibleForBusiness()
                on membership.TenantId equals tenant.TenantId
            where membership.UserId == userId
                && membership.Status == MembershipStatuses.Active
            orderby tenant.Code
            select tenant)
            .ToListAsync(ct);

        var summaries = new List<AuthorizedTenantSummary>(activeTenants.Count);

        foreach (var tenant in activeTenants)
        {
            await SetLocalScopeAsync(userId, tenant.TenantId, ct);

            var rows = await (
                from grant in _db.EntityAccessGrants.AsNoTracking()
                join entity in _db.LegalEntities.AsNoTracking()
                    on new { grant.TenantId, grant.LegalEntityId } equals new { entity.TenantId, entity.LegalEntityId }
                where grant.TenantId == tenant.TenantId
                    && grant.UserId == userId
                    && grant.Status == GrantStatuses.Active
                    && grant.ValidFromUtc <= nowUtc
                    && (grant.ValidUntilUtc == null || grant.ValidUntilUtc > nowUtc)
                    && entity.Status == LegalEntityStatuses.Active
                select new { Entity = entity, grant.PermissionCode })
                .ToListAsync(ct);

            var grouped = rows
                .GroupBy(x => x.Entity.LegalEntityId)
                .Select(g => new AuthorizedEntitySummary(
                    g.First().Entity,
                    g.Select(x => x.PermissionCode)
                        .Distinct(StringComparer.Ordinal)
                        .OrderBy(p => p, StringComparer.Ordinal)
                        .ToList()))
                .OrderBy(e => e.Entity.Code, StringComparer.Ordinal)
                .ToList();

            if (grouped.Count > 0)
            {
                summaries.Add(new AuthorizedTenantSummary(tenant, grouped));
            }
        }

        await tx.CommitAsync(ct);
        return summaries;
    }

    public async Task<ScopeResult<T>> ExecuteInTenantAsync<T>(
        Guid userId,
        Guid requestedTenantId,
        Func<TenantScopeContext, CancellationToken, Task<T>> action,
        CancellationToken ct)
    {
        if (userId == Guid.Empty || requestedTenantId == Guid.Empty)
        {
            return ScopeResult<T>.Denied(ScopeDenialReason.TenantNotFound, "workspace_not_found");
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var accountActive = await _db.UserAccounts
            .AsNoTracking()
            .AnyAsync(u => u.UserId == userId && u.IsActive, ct);

        if (!accountActive)
        {
            await tx.RollbackAsync(ct);
            return ScopeResult<T>.Denied(ScopeDenialReason.TenantNotFound, "workspace_not_found");
        }

        await SetLocalScopeAsync(userId, tenantId: null, ct);

        var tenant = await (
            from membership in _db.TenantMemberships.AsNoTracking()
            join t in _db.Tenants.AsNoTracking().AccessibleForBusiness()
                on membership.TenantId equals t.TenantId
            where membership.TenantId == requestedTenantId
                && membership.UserId == userId
                && membership.Status == MembershipStatuses.Active
            select t)
            .SingleOrDefaultAsync(ct);

        if (tenant is null)
        {
            await tx.RollbackAsync(ct);
            return ScopeResult<T>.Denied(ScopeDenialReason.TenantNotFound, "workspace_not_found");
        }

        await SetLocalScopeAsync(userId, tenant.TenantId, ct);

        var scopeContext = new TenantScopeContext(tenant, userId, _clock.GetUtcNow());
        var value = await action(scopeContext, ct);

        await tx.CommitAsync(ct);
        return ScopeResult<T>.Success(value);
    }

    public Task<ScopeResult<AuthorizedEntityScope>> ExecuteInEntityAsync(
        Guid userId,
        Guid requestedTenantId,
        Guid requestedEntityId,
        string? requiredPermission,
        CancellationToken ct) =>
        ExecuteInEntityAsync(
            userId,
            requestedTenantId,
            requestedEntityId,
            requiredPermission,
            static (scope, _) => Task.FromResult(scope),
            ct);

    public Task<ScopeResult<T>> ExecuteInEntityAsync<T>(
        Guid userId,
        Guid requestedTenantId,
        Guid requestedEntityId,
        string? requiredPermission,
        Func<AuthorizedEntityScope, CancellationToken, Task<T>> action,
        CancellationToken ct) =>
        ExecuteInEntityCoreAsync(
            userId,
            requestedTenantId,
            requestedEntityId,
            string.IsNullOrWhiteSpace(requiredPermission) ? null : [requiredPermission],
            action,
            ct);

    public Task<ScopeResult<T>> ExecuteInEntityWithAnyPermissionAsync<T>(
        Guid userId,
        Guid requestedTenantId,
        Guid requestedEntityId,
        IReadOnlyCollection<string> requiredPermissions,
        Func<AuthorizedEntityScope, CancellationToken, Task<T>> action,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(requiredPermissions);
        if (requiredPermissions.Count == 0)
        {
            throw new ArgumentException("At least one required permission must be supplied.", nameof(requiredPermissions));
        }

        return ExecuteInEntityCoreAsync(
            userId,
            requestedTenantId,
            requestedEntityId,
            requiredPermissions,
            action,
            ct);
    }

    private async Task<ScopeResult<T>> ExecuteInEntityCoreAsync<T>(
        Guid userId,
        Guid requestedTenantId,
        Guid requestedEntityId,
        IReadOnlyCollection<string>? requiredAnyPermissions,
        Func<AuthorizedEntityScope, CancellationToken, Task<T>> action,
        CancellationToken ct)
    {
        if (requestedEntityId == Guid.Empty)
        {
            return ScopeResult<T>.Denied(ScopeDenialReason.EntityNotFound, "entity_not_found");
        }

        var innerResult = await ExecuteInTenantAsync(
            userId,
            requestedTenantId,
            async (tenantScope, innerCt) =>
            {
                var resolved = await ResolveEntityWithAnyPermissionAsync(
                    tenantScope,
                    requestedEntityId,
                    requiredAnyPermissions,
                    innerCt);
                if (!resolved.IsAllowed)
                    return ScopeResult<T>.Denied(resolved.DenialReason, resolved.ErrorCode!);
                var entityScope = resolved.Value!;

                _db.ActiveEntityScope = entityScope;
                try
                {
                    var value = await action(entityScope, innerCt);
                    return ScopeResult<T>.Success(value);
                }
                finally
                {
                    _db.ActiveEntityScope = null;
                }
            },
            ct);

        return innerResult.IsAllowed
            ? innerResult.Value!
            : ScopeResult<T>.Denied(innerResult.DenialReason, innerResult.ErrorCode!);
    }

    internal Task<ScopeResult<AuthorizedEntityScope>> ResolveEntityAsync(
        TenantScopeContext scope, Guid entityId, string? requiredPermission, CancellationToken ct) =>
        ResolveEntityWithAnyPermissionAsync(
            scope,
            entityId,
            string.IsNullOrWhiteSpace(requiredPermission) ? null : [requiredPermission],
            ct);

    private async Task<ScopeResult<AuthorizedEntityScope>> ResolveEntityWithAnyPermissionAsync(
        TenantScopeContext scope,
        Guid entityId,
        IReadOnlyCollection<string>? requiredAnyPermissions,
        CancellationToken ct)
    {
        var entity = await _db.LegalEntities.AsNoTracking()
            .SingleOrDefaultAsync(e => e.TenantId == scope.Tenant.TenantId
                && e.LegalEntityId == entityId && e.Status == LegalEntityStatuses.Active, ct);
        if (entity is null)
            return ScopeResult<AuthorizedEntityScope>.Denied(ScopeDenialReason.EntityNotFound, "entity_not_found");

        var now = scope.EvaluatedAtUtc;
        var permissions = await _db.EntityAccessGrants.AsNoTracking()
            .Where(g => g.TenantId == scope.Tenant.TenantId && g.LegalEntityId == entityId
                && g.UserId == scope.ActorUserId && g.Status == GrantStatuses.Active
                && g.ValidFromUtc <= now && (g.ValidUntilUtc == null || g.ValidUntilUtc > now))
            .Select(g => g.PermissionCode).Distinct().OrderBy(p => p).ToListAsync(ct);
        if (permissions.Count == 0)
            return ScopeResult<AuthorizedEntityScope>.Denied(ScopeDenialReason.EntityNotFound, "entity_not_found");

        var normalizedRequiredPermissions = requiredAnyPermissions?
            .Select(PermissionCodes.Normalize)
            .ToHashSet(StringComparer.Ordinal);
        if (normalizedRequiredPermissions is not null
            && !permissions.Any(normalizedRequiredPermissions.Contains))
            return ScopeResult<AuthorizedEntityScope>.Denied(
                ScopeDenialReason.InsufficientPermission, "insufficient_entity_permission");
        return ScopeResult<AuthorizedEntityScope>.Success(new AuthorizedEntityScope(scope.Tenant, entity, permissions, now));
    }

    private Task SetLocalScopeAsync(Guid userId, Guid? tenantId, CancellationToken ct)
    {
        var userIdStr = userId.ToString("D");
        var tenantIdStr = tenantId?.ToString("D") ?? string.Empty;

        return _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT set_config('app.actor_user_id', {userIdStr}, true), set_config('app.tenant_id', {tenantIdStr}, true)",
            ct);
    }
}
