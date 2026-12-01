using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record DimensionValueDto(
        Guid DimensionValueId,
        string DimensionType,
        string Code,
        string Name,
        string EntityScope,
        string Status,
        bool IsEligibleForCurrentEntity,
        DateTimeOffset UpdatedAtUtc);

    public sealed record DimensionsOverviewResponse(
        bool CanManage,
        bool RequireDepartmentOnPnl,
        IReadOnlyList<DimensionValueDto> Items);

    public sealed record CreateDimensionValueRequest(
        string DimensionType,
        string Code,
        string Name,
        string? EntityScope,
        bool? IsEligibleForCurrentEntity);

    public sealed record UpdateDimensionValueRequest(
        string Name,
        string? EntityScope,
        string? Status,
        bool? IsEligibleForCurrentEntity);

    public sealed record UpdateDimensionPolicyRequest(bool RequireDepartmentOnPnl);

    private static void MapDimensionsEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/dimensions").RequireAuthorization();
        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage];
        string[] manage = [PermissionCodes.FinanceConfigManage];

        group.MapGet("/", (
            Guid tenantId,
            Guid entityId,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (scope, _, innerCt) =>
            {
                var requireDept = await db.LegalEntities.AsNoTracking()
                    .Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId)
                    .Select(e => e.RequireDepartmentOnPnl)
                    .SingleAsync(innerCt);
                var dims = await db.DimensionValues.AsNoTracking()
                    .Where(d => d.TenantId == tenantId)
                    .OrderBy(d => d.DimensionType).ThenBy(d => d.Code)
                    .ToListAsync(innerCt);
                var eligs = await db.DimensionEntityEligibilities.AsNoTracking()
                    .Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId)
                    .ToDictionaryAsync(e => e.DimensionValueId, innerCt);

                var items = dims.Select(d => new DimensionValueDto(
                    d.DimensionValueId,
                    d.DimensionType,
                    d.Code,
                    d.Name,
                    d.EntityScope,
                    d.Status,
                    DimensionEligibilityEvaluator.IsEligible(d, eligs.GetValueOrDefault(d.DimensionValueId)),
                    d.UpdatedAtUtc)).ToList();

                return Results.Ok(new DimensionsOverviewResponse(
                    scope.EffectivePermissions.Contains(PermissionCodes.FinanceConfigManage, StringComparer.Ordinal),
                    requireDept,
                    items));
            }, ct))
            .WithName("GetDimensionsOverview")
            .Produces<DimensionsOverviewResponse>();

        group.MapPost("/", (
            Guid tenantId,
            Guid entityId,
            [FromBody] CreateDimensionValueRequest body,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                DimensionValue dim;
                try
                {
                    dim = DimensionValue.Create(Guid.NewGuid(), tenantId, body.DimensionType, body.Code, body.Name, body.EntityScope, scope.EvaluatedAtUtc);
                }
                catch (ArgumentException ex)
                {
                    throw new ReportsProblemException(400, "dimension_validation_failed", ex.Message);
                }

                var duplicate = await db.DimensionValues.AsNoTracking()
                    .AnyAsync(d => d.TenantId == tenantId && d.DimensionType == dim.DimensionType && d.Code == dim.Code, innerCt);
                Abort(!duplicate, 409, "dimension_code_exists", $"Dimension {dim.DimensionType} '{dim.Code}' already exists.");

                db.DimensionValues.Add(dim);
                DimensionEntityEligibility? elig = null;
                if (body.IsEligibleForCurrentEntity.HasValue)
                {
                    elig = DimensionEntityEligibility.Create(Guid.NewGuid(), tenantId, entityId, dim.DimensionValueId,
                        body.IsEligibleForCurrentEntity.Value, scope.EvaluatedAtUtc);
                    db.DimensionEntityEligibilities.Add(elig);
                }

                db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actor,
                    "GL_DIMENSION_CREATED", "DIMENSION_VALUE", dim.DimensionValueId.ToString("D"),
                    $"Created {dim.DimensionType} {dim.Code}", JsonSerializer.Serialize(new { dim.DimensionType, dim.Code, dim.Name, dim.EntityScope }), scope.EvaluatedAtUtc));
                await db.SaveChangesAsync(innerCt);

                return Results.Created(
                    $"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/dimensions/{dim.DimensionValueId:D}",
                    new DimensionValueDto(dim.DimensionValueId, dim.DimensionType, dim.Code, dim.Name, dim.EntityScope, dim.Status,
                        DimensionEligibilityEvaluator.IsEligible(dim, elig), dim.UpdatedAtUtc));
            }, ct))
            .WithName("CreateDimensionValue")
            .Produces<DimensionValueDto>(StatusCodes.Status201Created);

        group.MapPut("/{dimensionValueId:guid}", (
            Guid tenantId,
            Guid entityId,
            Guid dimensionValueId,
            [FromBody] UpdateDimensionValueRequest body,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var dim = await db.DimensionValues.SingleOrDefaultAsync(
                    d => d.TenantId == tenantId && d.DimensionValueId == dimensionValueId, innerCt);
                Abort(dim is not null, 404, "dimension_not_found", "Dimension value was not found.");

                try
                {
                    dim!.Update(body.Name, body.EntityScope, body.Status, scope.EvaluatedAtUtc);
                }
                catch (ArgumentException ex)
                {
                    throw new ReportsProblemException(400, "dimension_validation_failed", ex.Message);
                }

                var elig = await db.DimensionEntityEligibilities.SingleOrDefaultAsync(
                    e => e.TenantId == tenantId && e.LegalEntityId == entityId && e.DimensionValueId == dimensionValueId, innerCt);
                if (body.IsEligibleForCurrentEntity.HasValue)
                {
                    if (elig is null)
                    {
                        elig = DimensionEntityEligibility.Create(Guid.NewGuid(), tenantId, entityId, dimensionValueId,
                            body.IsEligibleForCurrentEntity.Value, scope.EvaluatedAtUtc);
                        db.DimensionEntityEligibilities.Add(elig);
                    }
                    else
                    {
                        elig.SetEligible(body.IsEligibleForCurrentEntity.Value, scope.EvaluatedAtUtc);
                    }
                }

                db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actor,
                    "GL_DIMENSION_UPDATED", "DIMENSION_VALUE", dim.DimensionValueId.ToString("D"),
                    $"Updated {dim.DimensionType} {dim.Code}", JsonSerializer.Serialize(new { dim.Name, dim.EntityScope, dim.Status, body.IsEligibleForCurrentEntity }), scope.EvaluatedAtUtc));
                await db.SaveChangesAsync(innerCt);

                return Results.Ok(new DimensionValueDto(dim.DimensionValueId, dim.DimensionType, dim.Code, dim.Name, dim.EntityScope, dim.Status,
                    DimensionEligibilityEvaluator.IsEligible(dim, elig), dim.UpdatedAtUtc));
            }, ct))
            .WithName("UpdateDimensionValue")
            .Produces<DimensionValueDto>();

        group.MapPut("/policy", (
            Guid tenantId,
            Guid entityId,
            [FromBody] UpdateDimensionPolicyRequest body,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var entity = await db.LegalEntities.SingleAsync(e => e.TenantId == tenantId && e.LegalEntityId == entityId, innerCt);
                entity.SetRequireDepartmentOnPnl(body.RequireDepartmentOnPnl, scope.EvaluatedAtUtc);
                db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actor,
                    "GL_DIMENSION_POLICY_UPDATED", "LEGAL_ENTITY", entityId.ToString("D"),
                    $"Set RequireDepartmentOnPnl={body.RequireDepartmentOnPnl}",
                    JsonSerializer.Serialize(new { body.RequireDepartmentOnPnl }), scope.EvaluatedAtUtc));
                await db.SaveChangesAsync(innerCt);
                return Results.NoContent();
            }, ct))
            .WithName("UpdateDimensionPolicy")
            .Produces(StatusCodes.Status204NoContent);
    }
}
