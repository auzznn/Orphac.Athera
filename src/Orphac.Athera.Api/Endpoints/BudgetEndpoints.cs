using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record CreateBudgetVersionRequest(int FiscalYear, string Code, string Name, string? Category);

    private static void CheckS27(BudgetService.ServiceError? error)
    {
        if (error is not null) Abort(false, error.Status, error.Code, error.Message);
    }

    private static void MapBudgetEndpoints(IEndpointRouteBuilder app)
    {
        var fin = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/budgets").RequireAuthorization();
        var rep = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/reports").RequireAuthorization();

        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage];
        string[] manage = [PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost];

        fin.MapGet("/", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.BudgetVersions.AsNoTracking()
                    .Where(b => b.TenantId == tenantId && b.LegalEntityId == entityId)
                    .OrderByDescending(b => b.FiscalYear).ThenBy(b => b.Code).ToListAsync(innerCt)), ct))
            .WithName("ListBudgetVersions").Produces<BudgetVersion[]>();

        fin.MapPost("/", (
            Guid tenantId, Guid entityId, [FromBody] CreateBudgetVersionRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                BudgetVersion ver;
                try { ver = BudgetVersion.Create(Guid.NewGuid(), tenantId, entityId, body.FiscalYear, body.Code, body.Name, body.Category, actor, scope.EvaluatedAtUtc); }
                catch (ArgumentException ex) { throw new ReportsProblemException(400, "budget_version_invalid", ex.Message); }
                var dup = await db.BudgetVersions.AsNoTracking().AnyAsync(
                    b => b.TenantId == tenantId && b.LegalEntityId == entityId && b.FiscalYear == ver.FiscalYear && b.Code == ver.Code, innerCt);
                Abort(!dup, 409, "budget_code_exists", $"Budget '{ver.Code}' already exists for {ver.FiscalYear}.");
                db.BudgetVersions.Add(ver);
                await db.SaveChangesAsync(innerCt);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/budgets/{ver.BudgetVersionId:D}", ver);
            }, ct)).WithName("CreateBudgetVersion").Produces<BudgetVersion>(StatusCodes.Status201Created);

        fin.MapPut("/{budgetVersionId:guid}/lines", (
            Guid tenantId, Guid entityId, Guid budgetVersionId, [FromBody] BudgetService.BudgetLineInput[] lines,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (_, _, innerCt) =>
            {
                var ver = await db.BudgetVersions.SingleOrDefaultAsync(b => b.TenantId == tenantId && b.LegalEntityId == entityId && b.BudgetVersionId == budgetVersionId, innerCt);
                Abort(ver is not null, 404, "budget_version_not_found", "Budget version not found.");
                CheckS27(await BudgetService.ReplaceLinesAsync(db, ver!, lines, innerCt));
                return Results.NoContent();
            }, ct)).WithName("ReplaceBudgetLines").Produces(StatusCodes.Status204NoContent);

        fin.MapPost("/{budgetVersionId:guid}/lock", (
            Guid tenantId, Guid entityId, Guid budgetVersionId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, _, innerCt) =>
            {
                var ver = await db.BudgetVersions.SingleOrDefaultAsync(b => b.TenantId == tenantId && b.LegalEntityId == entityId && b.BudgetVersionId == budgetVersionId, innerCt);
                Abort(ver is not null, 404, "budget_version_not_found", "Budget version not found.");
                ver!.Lock(scope.EvaluatedAtUtc);
                await db.SaveChangesAsync(innerCt);
                return Results.Ok(ver);
            }, ct)).WithName("LockBudgetVersion").Produces<BudgetVersion>();

        rep.MapGet("/budget-vs-actual", (
            Guid tenantId, Guid entityId,
            [FromQuery] Guid budgetVersionId,
            [FromQuery] int? fromPeriodNumber,
            [FromQuery] int? toPeriodNumber,
            [FromQuery] Guid? departmentId,
            [FromQuery] Guid? branchId,
            [FromQuery] Guid? projectId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
            {
                var (report, err) = await BudgetService.BuildBudgetVsActualAsync(
                    db, tenantId, entityId, budgetVersionId, fromPeriodNumber ?? 1, toPeriodNumber ?? 12,
                    departmentId, branchId, projectId, innerCt);
                CheckS27(err);
                return Results.Ok(report);
            }, ct)).WithName("GetBudgetVsActualReport").Produces<BudgetService.BudgetVsActualReport>();
    }
}
