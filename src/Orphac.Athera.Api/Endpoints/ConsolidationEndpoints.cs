using Microsoft.AspNetCore.Identity;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    private static void MapConsolidationEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/consolidation").RequireAuthorization();
        group.MapGet("/setup", (Guid tenantId, Guid entityId, UserManager<ApplicationUser> users, TenantScopeExecutor executor,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunConsolidation(tenantId, entityId, PermissionCodes.FinanceConfigManage, users, executor, db, http,
                async (svc, inner) => Results.Ok(await svc.WorkspaceAsync(entityId, PermissionCodes.FinanceConfigManage, inner)), ct))
            .WithName("GetConsolidationSetup").Produces<ConsolidationWorkspace>();
        group.MapGet("/runs", (Guid tenantId, Guid entityId, DateOnly month, int? page, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunConsolidation(tenantId, entityId, PermissionCodes.FinanceRead, users, executor, db, http,
                async (svc, inner) => Results.Ok(await svc.ListAsync(entityId, month, page ?? 1, 25, inner)), ct))
            .WithName("ListConsolidationRuns").Produces<ConsolidationRegister>();
        group.MapGet("/runs/{runId:guid}", (Guid tenantId, Guid entityId, Guid runId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunConsolidation(tenantId, entityId, PermissionCodes.FinanceRead, users, executor, db, http,
                async (svc, inner) => Results.Ok(await svc.ReadAsync(entityId, runId, PermissionCodes.FinanceRead, inner)), ct))
            .WithName("GetConsolidationRun").Produces<ConsolidationPackage>();
        group.MapGet("/runs/{runId:guid}/review", (Guid tenantId, Guid entityId, Guid runId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunConsolidation(tenantId, entityId, PermissionCodes.FinancePeriodApprove, users, executor, db, http,
                async (svc, inner) => Results.Ok(await svc.ReadAsync(entityId, runId, PermissionCodes.FinancePeriodApprove, inner)), ct))
            .WithName("ReviewConsolidationRun").Produces<ConsolidationPackage>();
        group.MapPost("/preview", (Guid tenantId, Guid entityId, ConsolidationInput input, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunConsolidation(tenantId, entityId, PermissionCodes.FinanceConfigManage, users, executor, db, http,
                async (svc, inner) => Results.Ok(await svc.PreviewAsync(entityId, input, inner)), ct))
            .WithName("PreviewConsolidation").Produces<ConsolidationReport>();
        group.MapPost("/runs", (Guid tenantId, Guid entityId, ConsolidationInput input, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunConsolidation(tenantId, entityId, PermissionCodes.FinanceConfigManage, users, executor, db, http,
                async (svc, inner) => Results.Ok(await svc.PrepareAsync(entityId, input, inner)), ct))
            .WithName("PrepareConsolidation").Produces<ConsolidationPackage>();
        group.MapPost("/runs/{runId:guid}/publish", (Guid tenantId, Guid entityId, Guid runId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunConsolidation(tenantId, entityId, PermissionCodes.FinancePeriodApprove, users, executor, db, http,
                async (svc, inner) => Results.Ok(await svc.PublishAsync(entityId, runId, inner)), ct))
            .RequireRecentAuth().WithName("PublishConsolidation").Produces<ConsolidationPackage>();
    }

    private static Task<IResult> RunConsolidation(Guid tenantId, Guid root, string permission, UserManager<ApplicationUser> users,
        TenantScopeExecutor executor, AtheraDbContext db, HttpContext http,
        Func<ConsolidationService, CancellationToken, Task<IResult>> action, CancellationToken ct) =>
        ExecuteAsync(tenantId, root, [permission], users, executor, http, async (authorized, actor, inner) =>
        {
            try
            {
                return await action(new(db, executor, new(authorized.Tenant, actor, authorized.EvaluatedAtUtc)), inner);
            }
            catch (ConsolidationException ex)
            {
                throw new ReportsProblemException(ex.Status, ex.Code, ex.Message);
            }
            catch (OverflowException)
            {
                throw new ReportsProblemException(409, "consolidation_precision_exceeded", "The consolidation amounts exceed supported decimal precision.");
            }
        }, ct);
}
