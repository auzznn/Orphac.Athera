using Microsoft.AspNetCore.Identity;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record IntercompanyHierarchyInput(Guid ParentEntityId);
    public sealed record IntercompanyCorrectionInput(Guid RequestId, DateOnly PostingDate, string Reason);

    private static void MapIntercompanyEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/intercompany").RequireAuthorization();

        group.MapGet("", (Guid tenantId, Guid entityId, int? page, int? pageSize, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunIntercompany(tenantId, entityId, PermissionCodes.FinanceRead, users, executor, db, http,
                async (service, inner) => Results.Ok(await service.ReadAsync(entityId, page, pageSize, inner)), ct))
            .WithName("ListIntercompanyRegister").Produces<IntercompanyRegister>();

        group.MapGet("/calendar", (Guid tenantId, Guid entityId, DateOnly date, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunIntercompany(tenantId, entityId, PermissionCodes.FinanceRead, users, executor, db, http,
                (_, _) => Task.FromResult(Results.Ok(TenantCalendarMonth.ForDate(date))), ct))
            .WithName("GetIntercompanyCalendarMonth").Produces<TenantCalendarMonth>();

        group.MapPost("/hierarchy", (Guid tenantId, Guid entityId, IntercompanyHierarchyInput input, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunIntercompany(tenantId, entityId, PermissionCodes.FinanceConfigManage, users, executor, db, http,
                async (service, inner) => Results.Ok(await service.LinkHierarchyAsync(entityId, input.ParentEntityId, inner)), ct))
            .RequireRecentAuth().WithName("LinkIntercompanyHierarchy").Produces<EntityHierarchyLink>();

        group.MapPost("/orders", (Guid tenantId, Guid entityId, IntercompanyOrderInput input, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunIntercompany(tenantId, entityId, PermissionCodes.FinanceConfigManage, users, executor, db, http, async (service, inner) =>
            {
                Abort(input.BuyerEntityId == entityId, 400, "intercompany_buyer_scope_required", "Use the buyer workspace to link orders.");
                return Results.Ok(await service.LinkOrdersAsync(input, inner));
            }, ct)).RequireRecentAuth().WithName("LinkIntercompanyOrders").Produces<IntercompanyOrderPair>();

        group.MapPost("/journals", (Guid tenantId, Guid entityId, IntercompanyJournalInput input, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunIntercompany(tenantId, entityId, PermissionCodes.FinanceJournalPost, users, executor, db, http, async (service, inner) =>
            {
                Abort(input.ReceivableEntityId == entityId || input.PayableEntityId == entityId, 400,
                    "intercompany_entity_scope_required", "The active entity must be one side of the journal pair.");
                return Results.Ok(await service.PrepareAsync(input, inner));
            }, ct)).WithName("PrepareIntercompanyJournal").Produces<IntercompanyJournalRequest>();

        group.MapPost("/journals/{requestId:guid}/approve", (Guid tenantId, Guid entityId, Guid requestId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunIntercompany(tenantId, entityId, PermissionCodes.FinanceJournalApprove, users, executor, db, http,
                async (service, inner) => Results.Ok(await service.ApproveAsync(entityId, requestId, inner)), ct))
            .RequireRecentAuth().WithName("ApproveIntercompanyJournal").Produces<IntercompanyJournalRequest>();

        group.MapPost("/journals/{requestId:guid}/withdraw", (Guid tenantId, Guid entityId, Guid requestId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunIntercompany(tenantId, entityId, PermissionCodes.FinanceJournalPost, users, executor, db, http,
                async (service, inner) => Results.Ok(await service.WithdrawAsync(entityId, requestId, inner)), ct))
            .WithName("WithdrawIntercompanyJournal").Produces<IntercompanyJournalRequest>();

        group.MapPost("/journals/{originalId:guid}/corrections", (Guid tenantId, Guid entityId, Guid originalId, IntercompanyCorrectionInput input,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunIntercompany(tenantId, entityId, PermissionCodes.FinanceJournalPost, users, executor, db, http,
                async (service, inner) => Results.Ok(await service.PrepareCorrectionAsync(entityId, originalId, input.RequestId,
                    input.PostingDate, input.Reason, inner)), ct)).WithName("PrepareIntercompanyCorrection").Produces<IntercompanyJournalRequest>();
    }

    private static Task<IResult> RunIntercompany(Guid tenantId, Guid entityId, string permission, UserManager<ApplicationUser> users,
        TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, Func<IntercompanyService, CancellationToken, Task<IResult>> action,
        CancellationToken ct) => ExecuteAsync(tenantId, entityId, [permission], users, executor, http, async (scope, actor, inner) =>
    {
        try
        {
            return await action(new IntercompanyService(db, executor, new(scope.Tenant, actor, scope.EvaluatedAtUtc)), inner);
        }
        catch (IntercompanyException ex)
        {
            throw new ReportsProblemException(ex.Status, ex.Code, ex.Message);
        }
        catch (ArgumentException ex)
        {
            throw new ReportsProblemException(400, "intercompany_invalid", ex.Message);
        }
    }, ct);
}
