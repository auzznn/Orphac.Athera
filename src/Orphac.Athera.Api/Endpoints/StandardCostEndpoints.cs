using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record PrepareStandardCostRequest(Guid ItemId, DateOnly EffectiveFrom, decimal UnitCost, string EvidenceReference);
    public sealed record ApproveStandardCostRequest(Guid? DepartmentId);
    public sealed record StandardCostVersionDto(Guid StandardCostVersionId, Guid ItemId, DateOnly EffectiveFrom,
        decimal StandardUnitCost, string EvidenceReference, string Status, Guid PreparedByUserId,
        Guid? ApprovedByUserId, Guid? RevaluationJournalId, Guid? VarianceDepartmentId);

    public sealed record StandardCostListRowDto(StandardCostVersionDto Version, string ItemCode, string ItemName, string BaseUomCode);

    private static StandardCostVersionDto ToStandardCostDto(StandardCostVersion version) => new(
        version.StandardCostVersionId, version.ItemId, version.EffectiveFrom, version.StandardUnitCost, version.EvidenceReference,
        version.Status, version.PreparedByUserId, version.ApprovedByUserId, version.RevaluationJournalId, version.VarianceDepartmentId);

    private static void MapStandardCostEndpoints(RouteGroupBuilder inventory)
    {
        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.InventoryRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalApprove];
        string[] prepare = [PermissionCodes.FinanceConfigManage];
        string[] approve = [PermissionCodes.FinanceJournalApprove];

        inventory.MapGet("/standard-costs", (Guid tenantId, Guid entityId, Guid? itemId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
            {
                var versions = await (
                    from version in db.Set<StandardCostVersion>().AsNoTracking()
                    join item in db.Items.AsNoTracking() on new { version.TenantId, version.ItemId } equals new { item.TenantId, item.ItemId }
                    join uom in db.UnitsOfMeasure.AsNoTracking()
                        on new { item.TenantId, UomId = item.BaseUomId } equals new { uom.TenantId, uom.UomId }
                    where version.TenantId == tenantId && version.LegalEntityId == entityId &&
                        (!itemId.HasValue || version.ItemId == itemId)
                    orderby version.Status == StandardCostVersionStatuses.Draft descending, version.EffectiveFrom descending, version.StandardCostVersionId
                    select new { Version = version, item.ItemCode, ItemName = item.Name, BaseUomCode = uom.UomCode })
                    .Take(100).ToListAsync(innerCt);
                return Results.Ok(versions.Select(row => new StandardCostListRowDto(ToStandardCostDto(row.Version),
                    row.ItemCode, row.ItemName, row.BaseUomCode)));
            }, ct)).WithName("ListStandardCostVersions").Produces<StandardCostListRowDto[]>();

        inventory.MapPost("/standard-costs", (Guid tenantId, Guid entityId, [FromBody] PrepareStandardCostRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, prepare, users, executor, http, async (scope, actor, innerCt) =>
            {
                var version = await ExecuteStandardCostAsync(() => StandardCostService.PrepareAsync(db, tenantId, entityId,
                    body.ItemId, body.EffectiveFrom, body.UnitCost, body.EvidenceReference, actor, scope.EvaluatedAtUtc, innerCt));
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/inventory/standard-costs?itemId={version.ItemId:D}", ToStandardCostDto(version));
            }, ct)).WithName("PrepareStandardCost").Produces<StandardCostVersionDto>(StatusCodes.Status201Created);

        inventory.MapPost("/standard-costs/{versionId:guid}/approve", (Guid tenantId, Guid entityId, Guid versionId,
            [FromBody] ApproveStandardCostRequest body, [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor, [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, approve, users, executor, http, async (scope, actor, innerCt) =>
                Results.Ok(ToStandardCostDto(await ExecuteStandardCostAsync(() => StandardCostService.ApproveAsync(db, tenantId, entityId,
                    versionId, body.DepartmentId, actor, scope.EvaluatedAtUtc, innerCt)))), ct))
            .RequireRecentAuth().WithName("ApproveStandardCost").Produces<StandardCostVersionDto>();
    }

    private static async Task<StandardCostVersion> ExecuteStandardCostAsync(Func<Task<StandardCostVersion>> action)
    {
        try
        {
            return await action();
        }
        catch (ArgumentException ex)
        {
            Abort(false, 400, "invalid_standard_cost", ex.Message);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            var separator = ex.Message.IndexOf(':', StringComparison.Ordinal);
            var code = separator < 0 ? "standard_cost_blocked" : ex.Message[..separator];
            var detail = separator < 0 ? ex.Message : ex.Message[(separator + 1)..].Trim();
            Abort(false, code switch { "standard_cost_not_found" => 404, "four_eyes_violation" => 403, _ => 409 }, code, detail);
            throw;
        }
    }
}
