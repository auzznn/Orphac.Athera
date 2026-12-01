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
    public sealed record RunFxRevaluationRequest(Guid PeriodId, string? IdempotencyKey = null);

    public sealed record FxRevaluationRunDto(
        Guid RunId,
        Guid PeriodId,
        int CloseCycle,
        DateOnly RevaluationDate,
        DateOnly ReversalDate,
        string Status,
        string SnapshotHash,
        Guid? RevaluationJournalId,
        Guid? ReversalJournalId,
        Guid? UndoRevaluationJournalId,
        Guid? UndoReversalJournalId,
        decimal TotalUnrealizedGain,
        decimal TotalUnrealizedLoss,
        decimal NetUnrealizedAmount,
        Guid CreatedByUserId,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset? SupersededAtUtc,
        string? SupersededReason,
        bool IdempotentReplay);

    private static void MapFxRevaluationEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/fx-revaluation").RequireAuthorization();
        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage];
        string[] runPerm = [PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage];

        group.MapGet("/preview", (
            Guid tenantId,
            Guid entityId,
            [FromQuery] Guid periodId,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
            {
                var preview = await FxRevaluationService.PreviewAsync(db, tenantId, entityId, periodId, innerCt);
                Abort(preview is not null, 404, "period_not_found", "Financial period was not found in this legal entity.");
                return Results.Ok(preview);
            }, ct))
            .WithName("PreviewFxRevaluation")
            .Produces<FxRevaluationPreview>();

        group.MapPost("/run", (
            Guid tenantId,
            Guid entityId,
            [FromBody] RunFxRevaluationRequest body,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, runPerm, users, executor, http, async (scope, actor, innerCt) =>
            {
                var outcome = await FxRevaluationService.RunAsync(db, tenantId, entityId, body.PeriodId, body.IdempotencyKey, actor, scope.EvaluatedAtUtc, innerCt);
                if (!outcome.Succeeded || outcome.Run is null)
                    throw new ReportsProblemException(outcome.StatusCode, outcome.ErrorCode ?? "fx_revaluation_failed", outcome.ErrorDetail ?? "FX revaluation failed.");

                var dto = ToDto(outcome.Run, outcome.IdempotentReplay);
                return outcome.IdempotentReplay ? Results.Ok(dto) : Results.Created(string.Empty, dto);
            }, ct))
            .WithName("RunFxRevaluation")
            .Produces<FxRevaluationRunDto>(StatusCodes.Status201Created)
            .Produces<FxRevaluationRunDto>(StatusCodes.Status200OK);

        group.MapGet("/runs", (
            Guid tenantId,
            Guid entityId,
            [FromQuery] Guid? periodId,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (_, _, innerCt) =>
            {
                var query = db.FxRevaluationRuns.AsNoTracking()
                    .Where(r => r.TenantId == tenantId && r.LegalEntityId == entityId);
                if (periodId.HasValue) query = query.Where(r => r.PeriodId == periodId.Value);
                var runs = await query.OrderByDescending(r => r.CreatedAtUtc).Take(100).ToListAsync(innerCt);
                return Results.Ok(runs.Select(r => ToDto(r, false)).ToList());
            }, ct))
            .WithName("ListFxRevaluationRuns")
            .Produces<IReadOnlyList<FxRevaluationRunDto>>();
    }

    private static FxRevaluationRunDto ToDto(FxRevaluationRun r, bool replay) => new(
        r.RunId,
        r.PeriodId,
        r.CloseCycle,
        r.RevaluationDate,
        r.ReversalDate,
        r.Status,
        r.SnapshotHash,
        r.RevaluationJournalId,
        r.ReversalJournalId,
        r.UndoRevaluationJournalId,
        r.UndoReversalJournalId,
        r.TotalUnrealizedGain,
        r.TotalUnrealizedLoss,
        r.NetUnrealizedAmount,
        r.CreatedByUserId,
        r.CreatedAtUtc,
        r.SupersededAtUtc,
        r.SupersededReason,
        replay);
}
