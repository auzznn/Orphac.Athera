using Microsoft.AspNetCore.Identity;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Recognition;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record RecognitionDecisionInput(bool Approve, string? Reason);
    public sealed record RecognitionRegisterDto(Guid RequestId, string Kind, string Status, Guid PeriodId, DateOnly PostingDate,
        Guid? SourceJournalId, DateOnly? BeginsOn, DateOnly? EndsOn, decimal Amount, decimal RecognizedAmount,
        Guid? ReversesRequestId, Guid? JournalId, Guid? ReversalJournalId, Guid PreparedByUserId, string Evidence);

    private static void MapRecognitionEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/recognition").RequireAuthorization();
        string[] readers = [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceJournalApprove];
        string[] preparers = [PermissionCodes.FinanceJournalPost];
        string[] decisionMakers = [PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceJournalApprove];

        group.MapGet("", (Guid tenantId, Guid entityId, UserManager<ApplicationUser> users, TenantScopeExecutor executor,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunRecognition(tenantId, entityId, readers, users, executor, db, http, async (service, _, inner) =>
                Results.Ok((await service.RegisterAsync(inner)).Select(r => RecognitionDto(r.Request, r.RecognizedAmount)).ToArray()), ct))
            .WithName("ListRecognitionRequests").Produces<RecognitionRegisterDto[]>();

        group.MapGet("/sources", (Guid tenantId, Guid entityId, string? search, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunRecognition(tenantId, entityId, preparers, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(await service.SourcesAsync(search, inner)), ct))
            .WithName("ListRecognitionSources").Produces<RecognitionSource[]>();

        group.MapGet("/periods/{periodId:guid}/preview", (Guid tenantId, Guid entityId, Guid periodId,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunRecognition(tenantId, entityId, readers, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(await service.PreviewAsync(periodId, inner)), ct))
            .WithName("GetRecognitionPeriodPreview").Produces<RecognitionPeriodPreview>();

        group.MapPost("", (Guid tenantId, Guid entityId, RecognitionInput input, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunRecognition(tenantId, entityId, preparers, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(RecognitionDto(await service.PrepareAsync(input, inner))), ct))
            .WithName("PrepareRecognitionRequest").Produces<RecognitionRegisterDto>();

        group.MapPost("/{requestId:guid}/decision", (Guid tenantId, Guid entityId, Guid requestId, RecognitionDecisionInput input,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            RunRecognition(tenantId, entityId, decisionMakers, users, executor, db, http, async (service, scope, inner) =>
            {
                Abort(scope.EffectivePermissions.Contains(input.Approve ? PermissionCodes.FinanceJournalApprove : PermissionCodes.FinanceJournalPost),
                    403, "insufficient_entity_permission", "Your active grants do not permit this recognition decision.");
                return Results.Ok(RecognitionDto(await service.DecideAsync(requestId, input.Approve, input.Reason, inner)));
            }, ct)).RequireRecentAuth().WithName("DecideRecognitionRequest").Produces<RecognitionRegisterDto>();
    }

    private static Task<IResult> RunRecognition(Guid tenantId, Guid entityId, string[] permissions, UserManager<ApplicationUser> users,
        TenantScopeExecutor executor, AtheraDbContext db, HttpContext http,
        Func<RecognitionService, AuthorizedEntityScope, CancellationToken, Task<IResult>> action, CancellationToken ct) =>
        ExecuteAsync(tenantId, entityId, permissions, users, executor, http, async (scope, actor, inner) =>
        {
            try
            {
                return await action(new RecognitionService(db, tenantId, entityId, actor, scope.EvaluatedAtUtc), scope, inner);
            }
            catch (RecognitionException e)
            {
                throw new ReportsProblemException(e.Status, e.Code, e.Message);
            }
            catch (ArgumentException e)
            {
                throw new ReportsProblemException(400, "recognition_invalid", e.Message);
            }
        }, ct);

    private static RecognitionRegisterDto RecognitionDto(RecognitionRequest row, decimal recognized = 0m) =>
        new(row.RequestId, row.Kind, row.Status, row.PeriodId, row.PostingDate, row.SourceJournalId, row.BeginsOn, row.EndsOn,
            row.Amount, recognized, row.ReversesRequestId, row.JournalId, row.ReversalJournalId, row.PreparedByUserId, row.Evidence);
}
