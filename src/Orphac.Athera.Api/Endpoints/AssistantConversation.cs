using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Modules.Assistant;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class AssistantEndpoints
{
    private const string Helpful = "ASSISTANT_RUN_RATED_HELPFUL";
    private const string Unhelpful = "ASSISTANT_RUN_RATED_UNHELPFUL";
    private static readonly ConcurrentDictionary<Guid, CancellationTokenSource> ActiveRuns = new();

    private static void MapAssistantRunControls(IEndpointRouteBuilder app)
    {
        app.MapPost(BasePath + "/runs/{runId:guid}/cancel", async (
            Guid tenantId, Guid entityId, Guid runId,
            UserManager<ApplicationUser> users, TenantScopeExecutor scopeExecutor, AtheraDbContext db,
            TimeProvider time, HttpContext http, CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(http);
            if (!EndpointSupport.TryGetActorUserId(users, http, out var actorId))
            {
                return EndpointSupport.Unauthenticated(http);
            }

            var result = await scopeExecutor.ExecuteInEntityAsync(actorId, tenantId, entityId,
                PermissionCodes.AssistantUse, async (_, innerCt) =>
                {
                    var run = await LockRunAsync(db, tenantId, entityId, actorId, runId, innerCt);
                    if (run?.Status == AssistantRunStatuses.Running)
                    {
                        CancelRun(db, run, time.GetUtcNow());
                        await db.SaveChangesAsync(innerCt);
                    }
                    return run?.Status;
                }, ct);
            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(http, result.DenialReason, result.ErrorCode);
            }
            if (result.Value is null)
            {
                return MissingRun(http);
            }
            if (result.Value != AssistantRunStatuses.Cancelled)
            {
                return EndpointSupport.Conflict(http, "assistant_run_finished", "This response has already finished.");
            }

            if (ActiveRuns.TryGetValue(runId, out var active))
            {
                try
                {
                    await active.CancelAsync();
                }
                catch (ObjectDisposedException)
                {
                    // The run finished while the cancellation request committed.
                }
            }
            return Results.NoContent();
        })
        .RequireAuthorization()
        .WithName("CancelAssistantRun")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost(BasePath + "/runs/{runId:guid}/rating", async (
            Guid tenantId, Guid entityId, Guid runId, [FromBody] RateAssistantRunRequest request,
            UserManager<ApplicationUser> users, TenantScopeExecutor scopeExecutor, AtheraDbContext db,
            TimeProvider time, HttpContext http, CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(http);
            if (!EndpointSupport.TryGetActorUserId(users, http, out var actorId))
            {
                return EndpointSupport.Unauthenticated(http);
            }
            var eventType = request.Rating switch
            {
                "helpful" => Helpful,
                "unhelpful" => Unhelpful,
                _ => null
            };
            if (eventType is null)
            {
                return EndpointSupport.BadRequest(http, "assistant_rating_invalid", "Choose helpful or unhelpful.");
            }

            var result = await scopeExecutor.ExecuteInEntityAsync(actorId, tenantId, entityId,
                PermissionCodes.AssistantUse, async (_, innerCt) =>
                {
                    var run = await LockRunAsync(db, tenantId, entityId, actorId, runId, innerCt);
                    if (run is null)
                    {
                        return (int?)null;
                    }
                    if (run.Status != AssistantRunStatuses.Completed)
                    {
                        return StatusCodes.Status409Conflict;
                    }

                    var subjectId = runId.ToString("D");
                    var existing = await RunRatings(db, tenantId, entityId, actorId)
                        .Where(a => a.SubjectId == subjectId).Select(a => a.EventType).SingleOrDefaultAsync(innerCt);
                    if (existing is not null)
                    {
                        return existing == eventType ? StatusCodes.Status204NoContent : StatusCodes.Status409Conflict;
                    }

                    db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actorId, eventType,
                        "ASSISTANT_RUN", subjectId, "Assistant response rated " + request.Rating, "{}", time.GetUtcNow()));
                    await db.SaveChangesAsync(innerCt);
                    return StatusCodes.Status204NoContent;
                }, ct);
            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(http, result.DenialReason, result.ErrorCode);
            }
            return result.Value switch
            {
                null => MissingRun(http),
                StatusCodes.Status409Conflict => EndpointSupport.Conflict(
                    http, "assistant_rating_conflict", "Only completed responses can be rated, once per response."),
                _ => Results.NoContent()
            };
        })
        .RequireAuthorization()
        .WithName("RateAssistantRun")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);
    }

    private static IResult MissingRun(HttpContext http) =>
        EndpointSupport.NotFound(http, "assistant_run_not_found", "The assistant run does not exist in your conversation.");

    private static Task<AssistantRun?> LockRunAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid actorId, Guid runId, CancellationToken ct) =>
        db.AssistantRuns.FromSqlInterpolated($"""
            SELECT * FROM assistant.runs
            WHERE tenant_id = {tenantId} AND legal_entity_id = {entityId}
                AND actor_user_id = {actorId} AND run_id = {runId}
            FOR UPDATE
            """).SingleOrDefaultAsync(ct);

    private static void CancelRun(AtheraDbContext db, AssistantRun run, DateTimeOffset now)
    {
        run.Cancel(now);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), run.TenantId, run.LegalEntityId, run.ActorUserId,
            "ASSISTANT_RUN_CANCELLED", "ASSISTANT_RUN", run.RunId.ToString("D"), "Assistant run cancelled", "{}", now));
    }

    private static IQueryable<AuditEvent> RunRatings(AtheraDbContext db, Guid tenantId, Guid entityId, Guid actorId) =>
        db.AuditEvents.AsNoTracking().Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId
            && a.ActorUserId == actorId && a.SubjectType == "ASSISTANT_RUN"
            && (a.EventType == Helpful || a.EventType == Unhelpful));

    private static IQueryable<AssistantRun> ActorRuns(AtheraDbContext db, Guid tenantId, Guid entityId, Guid actorId) =>
        db.AssistantRuns.AsNoTracking().Where(r =>
            r.TenantId == tenantId && r.LegalEntityId == entityId && r.ActorUserId == actorId);

    private static async Task<Conversation> ReadConversationAsync(
        IQueryable<AssistantRun> ownedRuns, Guid threadId, CancellationToken ct)
    {
        var segments = new Stack<List<ConversationRun>>();
        var visited = new HashSet<Guid>();
        Guid? parent = null;
        Guid? cutoff = null;
        while (visited.Add(threadId))
        {
            var rows = await ownedRuns.Where(r => r.ThreadId == threadId)
                .OrderBy(r => r.StartedAtUtc).ThenBy(r => r.RunId)
                .Select(r => new ConversationRun(r.RunId, r.ThreadId, r.ReplacesRunId, r.Status, r.Question,
                    r.Answer, r.CitationsJson, r.ErrorCode, r.StartedAtUtc, r.CompletedAtUtc,
                    r.ContextRecordType, r.ContextRecordId, r.AttachmentId))
                .ToListAsync(ct);

            var replacement = rows.FirstOrDefault(r => r.ReplacesRunId.HasValue)?.ReplacesRunId;
            if (cutoff.HasValue)
            {
                var position = rows.FindIndex(r => r.RunId == cutoff.Value);
                if (position < 0) break;
                rows.RemoveRange(position, rows.Count - position);
            }
            segments.Push(rows);
            if (!replacement.HasValue) break;
            var source = await ownedRuns.Where(r => r.RunId == replacement.Value)
                .Select(r => (Guid?)r.ThreadId).SingleOrDefaultAsync(ct);
            if (!source.HasValue) break;
            parent ??= source;
            cutoff = replacement;
            threadId = source.Value;
        }

        var ownIds = segments.Count == 0 ? [] : segments.Last().Select(r => r.RunId).ToArray();
        return new Conversation(segments.SelectMany(rows => rows).ToList(), ownIds, parent);
    }

    private static async Task<ILookup<Guid, ReadStep>> ReadStepsAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid actorId, Guid[] runIds, CancellationToken ct)
    {
        var reads = await db.AssistantRunReads.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.ActorUserId == actorId
                && runIds.Contains(r.RunId) && r.Outcome == AssistantReadOutcomes.Allowed)
            .OrderBy(r => r.OccurredAtUtc).ThenBy(r => r.ReadId)
            .Select(r => new ReadStep(r.RunId, r.EndpointName, r.OccurredAtUtc))
            .ToListAsync(ct);
        return reads.ToLookup(r => r.RunId);
    }

    private static AssistantRunActivityDto? Activity(DateTimeOffset started, DateTimeOffset? ended, IEnumerable<ReadStep> reads) =>
        ended.HasValue ? new AssistantRunActivityDto(
            Math.Max(0, (long)(ended.Value - started).TotalMilliseconds),
            reads.Select(r => new AssistantRunStepDto(StepKind(r.Endpoint),
                Math.Max(0, (long)(r.OccurredAtUtc - started).TotalMilliseconds))).ToArray()) : null;

    private static string StepKind(string? endpoint) => endpoint switch
    {
        "GetEntityWorkspaceDetail" => "workspace",
        "GetAssistantAttachmentContent" => "attachment",
        "ListPurchaseOrders" or "GetPurchaseOrderDetail" or "ListGoodsReceipts" or "GetGoodsReceiptDetail"
            or "ListValuedAcceptances" or "GetValuedAcceptanceDetail" or "GetReturnsOverview"
            or "GetSupplierReturnDetail" => "purchasing",
        "GetInventoryOverview" or "GetItemStockDetail" or "GetItemValuationLedger" => "inventory",
        "ListSalesOrders" or "GetSalesOrderDetail" or "GetSalesOrdersReferenceData" or "GetFulfillmentOverview"
            or "GetBillingOverview" or "GetCustomerInvoice" => "sales",
        "GetPayablesOverview" or "GetSupplierBillDetail" or "GetPaymentsOverview" or "GetSupplierPaymentDetail"
            or "GetReceivablesOverview" or "GetCustomerCreditExposure" or "ListFinancialPeriods" or "ListGlAccounts"
            or "GetAccountLedgerDrilldown" or "ListJournals" or "GetJournalDetail" or "GetAccountingReportsOverview"
            or "GetPeriodCloseChecklist" or "ListBudgetVersions" or "GetBudgetVsActualReport" => "finance",
        _ => "record"
    };

    private static void ConfigureRunStream(HttpContext http)
    {
        http.Response.ContentType = "text/event-stream";
        http.Response.Headers["X-Accel-Buffering"] = "no";
        http.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
    }

    private static async Task WriteRunEventAsync(HttpContext http, string type, object? data, CancellationToken ct)
    {
        var frame = type == "keepalive" ? ": keepalive\n\n"
            : $"data: {JsonSerializer.Serialize(new { type, data }, JsonOptions)}\n\n";
        await http.Response.WriteAsync(frame, ct);
        await http.Response.Body.FlushAsync(ct);
    }

    private sealed record ConversationRun(Guid RunId, Guid ThreadId, Guid? ReplacesRunId, string Status, string Question,
        string? Answer, string CitationsJson, string? ErrorCode, DateTimeOffset StartedAtUtc, DateTimeOffset? CompletedAtUtc,
        string? ContextRecordType, Guid? ContextRecordId, Guid? AttachmentId);
    private sealed record Conversation(List<ConversationRun> Turns, Guid[] OwnRunIds, Guid? ParentThreadId);
    private sealed record ReadStep(Guid RunId, string? Endpoint, DateTimeOffset OccurredAtUtc);
}
