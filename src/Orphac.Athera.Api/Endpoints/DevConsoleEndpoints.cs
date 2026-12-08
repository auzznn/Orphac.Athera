using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Cli;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static class DevConsoleEndpoints
{
    private static readonly Guid[] PinnedTenantIds =
    [
        DemoDataSeeder.TenantNusaId,
        DemoDataSeeder.TenantSamudraId
    ];

    private static readonly HashSet<(Guid TenantId, Guid EntityId)> PinnedEntityPairs =
    [
        (DemoDataSeeder.TenantNusaId, DemoDataSeeder.EntityNusaJakartaId),
        (DemoDataSeeder.TenantNusaId, DemoDataSeeder.EntityNusaSurabayaId),
        (DemoDataSeeder.TenantSamudraId, DemoDataSeeder.EntitySamudraBandungId)
    ];

    private static readonly Regex AliasPattern = new("^[a-z][a-z0-9-]{0,31}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static IEndpointRouteBuilder MapDevConsoleEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dev-admin/workspaces", async (
            UserManager<ApplicationUser> userManager,
            AtheraDbContext db,
            IHostEnvironment environment,
            IConfiguration configuration,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!TryGetOperator(userManager, httpContext, environment, configuration, out var operatorId))
            {
                return EndpointSupport.Forbidden(httpContext, "dev_console_forbidden", "The signed-in account is not the local development operator.");
            }

            var workspaces = await ActorScope.InActorScopeAsync(db, operatorId, async innerCt =>
            {
                if (!await IsActiveAccountAsync(db, operatorId, innerCt))
                {
                    return (IReadOnlyList<DevConsoleWorkspaceDto>?)null;
                }

                var tenants = await VerifiedOperatorTenants(db, operatorId)
                    .OrderBy(t => t.Code)
                    .ToListAsync(innerCt);

                var result = new List<DevConsoleWorkspaceDto>(tenants.Count);
                foreach (var tenant in tenants)
                {
                    await SetTenantScopeAsync(db, operatorId, tenant.TenantId, innerCt);
                    var entityRows = await db.LegalEntities.AsNoTracking()
                        .Where(e => e.TenantId == tenant.TenantId && e.Status == LegalEntityStatuses.Active)
                        .OrderBy(e => e.Code)
                        .Select(e => new DevConsoleEntityDto(e.LegalEntityId, e.Code, e.Name))
                        .ToListAsync(innerCt);
                    var entities = entityRows
                        .Where(e => PinnedEntityPairs.Contains((tenant.TenantId, e.EntityId)))
                        .ToList();

                    if (entities.Count > 0)
                    {
                        result.Add(new DevConsoleWorkspaceDto(
                            tenant.TenantId,
                            tenant.Code,
                            tenant.Name,
                            !tenant.DevSubscriptionPaused,
                            entities));
                    }
                }

                return (IReadOnlyList<DevConsoleWorkspaceDto>?)result;
            }, ct, httpContext);

            if (workspaces is null)
            {
                return EndpointSupport.Forbidden(httpContext, "dev_console_forbidden", "The local development operator account is inactive.");
            }

            return Results.Ok(new DevConsoleWorkspacesResponse(workspaces, NonSensitiveRoleTemplates()));
        })
        .RequireAuthorization()
        .WithName("ListDevConsoleWorkspaces")
        .Produces<DevConsoleWorkspacesResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapPost("/api/dev-admin/workspaces/{tenantId:guid}/subscription", async (
            Guid tenantId,
            UpdateDevSubscriptionRequest request,
            UserManager<ApplicationUser> userManager,
            AtheraDbContext db,
            ITenantOutboxSignal outboxSignal,
            IHostEnvironment environment,
            IConfiguration configuration,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!TryGetOperator(userManager, httpContext, environment, configuration, out var operatorId))
            {
                return EndpointSupport.Forbidden(httpContext, "dev_console_forbidden", "The signed-in account is not the local development operator.");
            }

            if (request.Active is null)
            {
                return EndpointSupport.BadRequest(httpContext, "validation_error", "The active subscription flag is required.");
            }

            if (!PinnedTenantIds.Contains(tenantId))
            {
                return EndpointSupport.NotFound(httpContext, "workspace_not_found", "The requested development workspace does not exist.");
            }

            var nextActive = request.Active.Value;
            var outcome = await ActorScope.InActorScopeAsync(db, operatorId, async innerCt =>
            {
                if (!await IsActiveAccountAsync(db, operatorId, innerCt))
                {
                    return (Error: (IResult?)EndpointSupport.Forbidden(httpContext, "dev_console_forbidden", "The local development operator account is inactive."), Changed: false);
                }

                var tenant = await VerifiedOperatorTenants(db, operatorId)
                    .SingleOrDefaultAsync(t => t.TenantId == tenantId, innerCt);
                if (tenant is null)
                {
                    return (Error: (IResult?)EndpointSupport.NotFound(httpContext, "workspace_not_found", "The requested development workspace does not exist or is outside operator scope."), Changed: false);
                }

                await SetTenantScopeAsync(db, operatorId, tenant.TenantId, innerCt);
                var auditEntityIds = await db.LegalEntities.AsNoTracking()
                    .Where(e => e.TenantId == tenantId && e.Status == LegalEntityStatuses.Active)
                    .OrderBy(e => e.Code)
                    .Select(e => e.LegalEntityId)
                    .ToListAsync(innerCt);
                var auditEntityId = auditEntityIds
                    .Where(id => PinnedEntityPairs.Contains((tenantId, id)))
                    .Cast<Guid?>()
                    .FirstOrDefault();
                if (auditEntityId is null)
                {
                    return (Error: (IResult?)EndpointSupport.NotFound(httpContext, "entity_not_found", "No active pinned demo legal entity is available for this workspace."), Changed: false);
                }

                var nextPaused = !nextActive;
                var changed = await db.Tenants
                    .Where(t => t.TenantId == tenantId && t.DevSubscriptionPaused != nextPaused)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.DevSubscriptionPaused, nextPaused), innerCt);

                if (changed == 1)
                {
                    var nowUtc = clock.GetUtcNow();
                    var eventId = Guid.NewGuid();
                    EndpointSupport.RecordAuditAndOutbox(
                        db,
                        tenantId,
                        auditEntityId.Value,
                        operatorId,
                        "DEV_WORKSPACE_SUBSCRIPTION_CHANGED",
                        "Tenant",
                        tenantId.ToString("D"),
                        $"Development subscription for {tenant.Code} changed from {(nextActive ? "paused" : "active")} to {(nextActive ? "active" : "paused")}",
                        "platform.dev_workspace_subscription.changed.v1",
                        $"dev-subscription:{tenantId:N}:{eventId:N}",
                        new { tenantId, tenant.Code, Active = nextActive },
                        nowUtc);
                    await db.SaveChangesAsync(innerCt);
                }

                return (Error: (IResult?)null, Changed: changed == 1);
            }, ct, httpContext);

            if (outcome.Error is not null)
            {
                return outcome.Error;
            }

            if (outcome.Changed)
            {
                outboxSignal.NotifyTenant(tenantId);
            }

            return Results.Ok(new DevSubscriptionResponse(nextActive));
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("UpdateDevConsoleWorkspaceSubscription")
        .Produces<DevSubscriptionResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/dev-admin/workspaces/{tenantId:guid}/entities/{entityId:guid}/users", async (
            Guid tenantId,
            Guid entityId,
            CreateDevUserRequest request,
            UserManager<ApplicationUser> userManager,
            AtheraDbContext db,
            ITenantOutboxSignal outboxSignal,
            IHostEnvironment environment,
            IConfiguration configuration,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!TryGetOperator(userManager, httpContext, environment, configuration, out var operatorId))
            {
                return EndpointSupport.Forbidden(httpContext, "dev_console_forbidden", "The signed-in account is not the local development operator.");
            }

            var alias = request.Alias?.Trim() ?? string.Empty;
            var displayName = request.DisplayName?.Trim() ?? string.Empty;
            var roleTemplateCode = request.RoleTemplateCode?.Trim().ToUpperInvariant() ?? string.Empty;
            if (!AliasPattern.IsMatch(alias))
            {
                return EndpointSupport.BadRequest(httpContext, "invalid_alias", "Alias must start with a lowercase ASCII letter and contain only lowercase letters, digits, or hyphens (maximum 32 characters).");
            }

            if (displayName.Length is < 1 or > 160)
            {
                return EndpointSupport.BadRequest(httpContext, "invalid_display_name", "Display name must be between 1 and 160 characters.");
            }

            if (request.Password is null || request.Password.Length is < 12 or > 128)
            {
                return EndpointSupport.BadRequest(httpContext, "invalid_password", "Password must be between 12 and 128 characters.");
            }

            if (!RoleTemplates.IsKnown(roleTemplateCode)
                || RoleTemplates.GetPermissions(roleTemplateCode).Any(PermissionCodes.IsSensitive))
            {
                return EndpointSupport.BadRequest(httpContext, "invalid_role_template", "Select a non-sensitive base role template.");
            }

            if (!PinnedEntityPairs.Contains((tenantId, entityId)))
            {
                return EndpointSupport.NotFound(httpContext, "entity_not_found", "The requested development entity does not exist.");
            }

            var tenantCode = tenantId == DemoDataSeeder.TenantNusaId ? "nusa" : "smdr";
            var email = $"qa.{tenantCode}.{alias}@demo.athera.local";
            CreateDevUserResponse? created = null;
            IResult? failure = null;
            try
            {
                await ActorScope.InActorScopeAsync(db, operatorId, async innerCt =>
                {
                    if (!await IsActiveAccountAsync(db, operatorId, innerCt))
                    {
                        failure = EndpointSupport.Forbidden(httpContext, "dev_console_forbidden", "The local development operator account is inactive.");
                        return;
                    }

                    var membershipActive = await db.TenantMemberships.AsNoTracking().AnyAsync(
                        m => m.TenantId == tenantId && m.UserId == operatorId && m.Status == MembershipStatuses.Active,
                        innerCt);
                    var tenant = await db.Tenants.AsNoTracking().SingleOrDefaultAsync(
                        t => t.TenantId == tenantId && t.Status == TenantStatuses.Active,
                        innerCt);
                    if (!membershipActive || tenant is null)
                    {
                        failure = EndpointSupport.NotFound(httpContext, "workspace_not_found", "The requested development workspace does not exist or is outside operator scope.");
                        return;
                    }

                    if (tenant.DevSubscriptionPaused)
                    {
                        failure = EndpointSupport.Conflict(httpContext, "subscription_paused", "Resume the development subscription before creating test users for this workspace.");
                        return;
                    }

                    await SetTenantScopeAsync(db, operatorId, tenant.TenantId, innerCt);
                    var entity = await db.LegalEntities.AsNoTracking().SingleOrDefaultAsync(
                        e => e.TenantId == tenantId && e.LegalEntityId == entityId && e.Status == LegalEntityStatuses.Active,
                        innerCt);
                    if (entity is null)
                    {
                        failure = EndpointSupport.NotFound(httpContext, "entity_not_found", "The requested development entity does not exist or is inactive.");
                        return;
                    }

                    if (await userManager.FindByEmailAsync(email) is not null)
                    {
                        failure = EndpointSupport.Conflict(httpContext, "duplicate_user", "A test login with that alias already exists for this workspace.");
                        return;
                    }

                    // S48 seat enforcement: dev-console creation always adds a membership.
                    if (tenant.SeatLimit is { } devSeatLimit)
                    {
                        await SeatOccupancy.TakeSeatLockAsync(db, tenantId, innerCt);
                        var activeMemberships = await SeatOccupancy.CountActiveMembershipsAsync(db, tenantId, innerCt);
                        if (activeMemberships >= devSeatLimit)
                        {
                            failure = EndpointSupport.Conflict(httpContext, "seat_limit_reached", "This workspace uses all its seats.");
                            return;
                        }
                    }

                    var nowUtc = clock.GetUtcNow();
                    var userId = Guid.NewGuid();
                    var user = new ApplicationUser
                    {
                        Id = userId,
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true
                    };
                    var identityResult = await userManager.CreateAsync(user, request.Password);
                    if (!identityResult.Succeeded)
                    {
                        if (identityResult.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
                        {
                            failure = EndpointSupport.Conflict(httpContext, "duplicate_user", "A test login with that alias already exists for this workspace.");
                        }
                        else
                        {
                            failure = EndpointSupport.BadRequest(
                                httpContext,
                                "invalid_password",
                                string.Join(" ", identityResult.Errors.Select(e => e.Description)));
                        }
                        return;
                    }

                    db.UserAccounts.Add(UserAccount.Create(userId, displayName, SupportedLocales.Indonesian, nowUtc));
                    db.TenantMemberships.Add(TenantMembership.Create(Guid.NewGuid(), tenantId, userId, nowUtc));
                    foreach (var permission in RoleTemplates.GetPermissions(roleTemplateCode))
                    {
                        db.EntityAccessGrants.Add(EntityAccessGrant.Create(
                            Guid.NewGuid(),
                            tenantId,
                            entityId,
                            userId,
                            permission,
                            nowUtc.AddMinutes(-1),
                            null,
                            nowUtc));
                    }

                    EndpointSupport.RecordAuditAndOutbox(
                        db,
                        tenantId,
                        entityId,
                        operatorId,
                        "DEV_TEST_USER_CREATED",
                        "UserAccount",
                        userId.ToString("D"),
                        $"Created development test login {email} for {entity.Code} as {roleTemplateCode}",
                        "identity.dev_test_user.created.v1",
                        $"dev-test-user:{userId:N}",
                        new { userId, email, entityId, roleTemplateCode },
                        nowUtc);
                    await db.SaveChangesAsync(innerCt);
                    created = new CreateDevUserResponse(userId, email, roleTemplateCode);
                }, ct, httpContext);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return EndpointSupport.Conflict(httpContext, "duplicate_user", "A test login with that alias already exists for this workspace.");
            }

            if (failure is not null)
            {
                return failure;
            }

            outboxSignal.NotifyTenant(tenantId);
            return Results.Json(created, statusCode: StatusCodes.Status201Created);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("CreateDevConsoleUser")
        .Produces<CreateDevUserResponse>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        return app;
    }

    private static bool TryGetOperator(
        UserManager<ApplicationUser> userManager,
        HttpContext httpContext,
        IHostEnvironment environment,
        IConfiguration configuration,
        out Guid operatorId)
    {
        operatorId = Guid.Empty;
        if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorId)
            || !DevConsole.CanUse(environment, configuration, actorId))
        {
            return false;
        }

        operatorId = actorId;
        return true;
    }

    private static IQueryable<Tenant> VerifiedOperatorTenants(AtheraDbContext db, Guid operatorId) =>
        from membership in db.TenantMemberships.AsNoTracking()
        join tenant in db.Tenants.AsNoTracking()
            on membership.TenantId equals tenant.TenantId
        where membership.UserId == operatorId
            && membership.Status == MembershipStatuses.Active
            && PinnedTenantIds.Contains(tenant.TenantId)
            && tenant.Status == TenantStatuses.Active
        select tenant;

    private static Task<bool> IsActiveAccountAsync(AtheraDbContext db, Guid userId, CancellationToken ct) =>
        db.UserAccounts.AsNoTracking().AnyAsync(u => u.UserId == userId && u.IsActive, ct);

    private static Task SetTenantScopeAsync(AtheraDbContext db, Guid actorId, Guid tenantId, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT set_config('app.actor_user_id', {actorId.ToString("D")}, true), set_config('app.tenant_id', {tenantId.ToString("D")}, true)",
            ct);

    private static IReadOnlyList<string> NonSensitiveRoleTemplates() =>
        RoleTemplates.AllCodes
            .Where(code => !RoleTemplates.GetPermissions(code).Any(PermissionCodes.IsSensitive))
            .ToArray();
}
