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
    public sealed record CreateStatisticalAccountRequest(string Code, string Name, string UnitLabel);
    public sealed record CreateStatisticalEntryRequest(Guid StatisticalAccountId, Guid PeriodId, DateOnly EntryDate, Guid? DepartmentId, Guid? BranchId, Guid? ProjectId, decimal Quantity, string Description);
    public sealed record CreateRecurringTemplateRequest(string Code, string Name, string Description, string Cadence, DateOnly NextRunDate, IReadOnlyList<RecurringAllocationStatisticalService.TemplateLineInput> Lines);
    public sealed record RunForPeriodRequest(Guid PeriodId, DateOnly PostingDate);
    public sealed record CreateAllocationScheduleRequest(string Code, string Name, Guid SourceAccountId, Guid? SourceDepartmentId, string WeightMode, Guid? StatisticalAccountId, IReadOnlyList<RecurringAllocationStatisticalService.AllocationTargetInput> Targets);
    public sealed record RecurringRunResponse(RecurringJournalRun Run, JournalRequest Request);
    public sealed record AllocationRunResponse(AllocationRun Run, JournalRequest Request);

    private static void CheckS26(RecurringAllocationStatisticalService.ServiceError? error)
    {
        if (error is not null) Abort(false, error.Status, error.Code, error.Message);
    }

    private static void MapRecurringAllocationEndpoints(IEndpointRouteBuilder app)
    {
        var fin = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance").RequireAuthorization();
        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage];
        string[] manage = [PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage];

        // Statistical accounts & entries
        fin.MapGet("/statistical-accounts", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.StatisticalAccounts.AsNoTracking()
                    .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId)
                    .OrderBy(a => a.Code).ToListAsync(innerCt)), ct))
            .WithName("ListStatisticalAccounts").Produces<StatisticalAccount[]>();

        fin.MapPost("/statistical-accounts", (
            Guid tenantId, Guid entityId, [FromBody] CreateStatisticalAccountRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, _, innerCt) =>
            {
                StatisticalAccount acc;
                try { acc = StatisticalAccount.Create(Guid.NewGuid(), tenantId, entityId, body.Code, body.Name, body.UnitLabel, scope.EvaluatedAtUtc); }
                catch (ArgumentException ex) { throw new ReportsProblemException(400, "statistical_account_invalid", ex.Message); }
                db.StatisticalAccounts.Add(acc);
                await db.SaveChangesAsync(innerCt);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/statistical-accounts/{acc.StatisticalAccountId:D}", acc);
            }, ct)).WithName("CreateStatisticalAccount").Produces<StatisticalAccount>(StatusCodes.Status201Created);

        fin.MapGet("/statistical-entries", (
            Guid tenantId, Guid entityId, [FromQuery] Guid? periodId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.StatisticalEntries.AsNoTracking()
                    .Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId && (!periodId.HasValue || e.PeriodId == periodId.Value))
                    .OrderByDescending(e => e.EntryDate).ToListAsync(innerCt)), ct))
            .WithName("ListStatisticalEntries").Produces<StatisticalEntry[]>();

        fin.MapPost("/statistical-entries", (
            Guid tenantId, Guid entityId, [FromBody] CreateStatisticalEntryRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var exists = await db.StatisticalAccounts.AsNoTracking().AnyAsync(
                    a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.StatisticalAccountId == body.StatisticalAccountId, innerCt);
                Abort(exists, 404, "statistical_account_not_found", "Statistical account not found.");
                StatisticalEntry entry;
                try
                {
                    entry = StatisticalEntry.Create(Guid.NewGuid(), tenantId, entityId, body.StatisticalAccountId, body.PeriodId,
                        body.EntryDate, body.DepartmentId, body.BranchId, body.ProjectId, body.Quantity, body.Description, actor, scope.EvaluatedAtUtc);
                }
                catch (ArgumentException ex) { throw new ReportsProblemException(400, "statistical_entry_invalid", ex.Message); }
                db.StatisticalEntries.Add(entry);
                await db.SaveChangesAsync(innerCt);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/statistical-entries/{entry.StatisticalEntryId:D}", entry);
            }, ct)).WithName("CreateStatisticalEntry").Produces<StatisticalEntry>(StatusCodes.Status201Created);

        // Recurring journal templates
        fin.MapGet("/recurring-templates", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.RecurringJournalTemplates.AsNoTracking()
                    .Where(t => t.TenantId == tenantId && t.LegalEntityId == entityId)
                    .OrderBy(t => t.Code).ToListAsync(innerCt)), ct))
            .WithName("ListRecurringTemplates").Produces<RecurringJournalTemplate[]>();

        fin.MapPost("/recurring-templates", (
            Guid tenantId, Guid entityId, [FromBody] CreateRecurringTemplateRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (tpl, err) = await RecurringAllocationStatisticalService.CreateRecurringTemplateAsync(
                    db, tenantId, entityId, body.Code, body.Name, body.Description, body.Cadence, body.NextRunDate, body.Lines, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS26(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/recurring-templates/{tpl!.TemplateId:D}", tpl);
            }, ct)).WithName("CreateRecurringTemplate").Produces<RecurringJournalTemplate>(StatusCodes.Status201Created);

        fin.MapPost("/recurring-templates/{templateId:guid}/run", (
            Guid tenantId, Guid entityId, Guid templateId, [FromBody] RunForPeriodRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (run, req, err) = await RecurringAllocationStatisticalService.RunRecurringTemplateAsync(
                    db, tenantId, entityId, templateId, body.PeriodId, body.PostingDate, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS26(err);
                return Results.Ok(new RecurringRunResponse(run!, req!));
            }, ct)).WithName("RunRecurringTemplate").Produces<RecurringRunResponse>();

        // Allocation schedules
        fin.MapGet("/allocations", (
            Guid tenantId, Guid entityId,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
                Results.Ok(await db.AllocationSchedules.AsNoTracking()
                    .Where(s => s.TenantId == tenantId && s.LegalEntityId == entityId)
                    .OrderBy(s => s.Code).ToListAsync(innerCt)), ct))
            .WithName("ListAllocationSchedules").Produces<AllocationSchedule[]>();

        fin.MapPost("/allocations", (
            Guid tenantId, Guid entityId, [FromBody] CreateAllocationScheduleRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (sched, err) = await RecurringAllocationStatisticalService.CreateAllocationScheduleAsync(
                    db, tenantId, entityId, body.Code, body.Name, body.SourceAccountId, body.SourceDepartmentId,
                    body.WeightMode, body.StatisticalAccountId, body.Targets, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS26(err);
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/allocations/{sched!.ScheduleId:D}", sched);
            }, ct)).WithName("CreateAllocationSchedule").Produces<AllocationSchedule>(StatusCodes.Status201Created);

        fin.MapPost("/allocations/{scheduleId:guid}/run", (
            Guid tenantId, Guid entityId, Guid scheduleId, [FromBody] RunForPeriodRequest body,
            [FromServices] UserManager<ApplicationUser> users, [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (run, req, err) = await RecurringAllocationStatisticalService.RunAllocationAsync(
                    db, tenantId, entityId, scheduleId, body.PeriodId, body.PostingDate, actor, scope.EvaluatedAtUtc, innerCt);
                CheckS26(err);
                return Results.Ok(new AllocationRunResponse(run!, req!));
            }, ct)).WithName("RunAllocationSchedule").Produces<AllocationRunResponse>();
    }
}
