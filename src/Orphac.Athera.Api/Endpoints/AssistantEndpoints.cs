using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Assistant;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static class AssistantEndpoints
{
    private const string BasePath = "/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/assistant";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapAssistantEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(BasePath + "/status", async (
            Guid tenantId,
            Guid entityId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            IOptions<AssistantOptions> assistantOptions,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            var result = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                requiredPermission: null,
                ct);

            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
            }

            return Results.Ok(new AssistantStatusResponse(
                assistantOptions.Value.Enabled,
                result.Value!.EffectivePermissions.Contains(PermissionCodes.AssistantUse, StringComparer.Ordinal)));
        })
        .RequireAuthorization()
        .WithName("GetAssistantStatus")
        .Produces<AssistantStatusResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost(BasePath + "/runs", async (
            Guid tenantId,
            Guid entityId,
            [FromBody] StartAssistantRunRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            AssistantRunToken runTokens,
            AssistantServiceClient serviceClient,
            IOptions<AssistantOptions> assistantOptions,
            TimeProvider timeProvider,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            var validationError = ValidateStartRequest(request);
            if (validationError is not null)
            {
                return EndpointSupport.BadRequest(httpContext, "assistant_message_invalid", validationError);
            }

            var options = assistantOptions.Value;
            if (!options.Enabled)
            {
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status503ServiceUnavailable,
                    "assistant_disabled",
                    "Assistant unavailable",
                    "Ask Athera is not enabled for this installation.");
            }

            var nowUtc = timeProvider.GetUtcNow();
            StartTxResult start;
            try
            {
                var startResult = await scopeExecutor.ExecuteInEntityAsync(
                    actorUserId,
                    tenantId,
                    entityId,
                    PermissionCodes.AssistantUse,
                    async (scope, innerCt) =>
                    {
                        if (request.ThreadId.HasValue)
                        {
                            var threadExists = await db.AssistantRuns.AsNoTracking()
                                .AnyAsync(r => r.TenantId == tenantId
                                    && r.LegalEntityId == entityId
                                    && r.ActorUserId == actorUserId
                                    && r.ThreadId == request.ThreadId.Value,
                                    innerCt);
                            if (!threadExists)
                            {
                                return StartTxResult.MissingThread;
                            }
                        }

                        var staleBefore = nowUtc.AddSeconds(-(options.TimeoutSeconds + 60));
                        await db.AssistantRuns
                            .Where(r => r.TenantId == tenantId
                                && r.LegalEntityId == entityId
                                && r.ActorUserId == actorUserId
                                && r.Status == AssistantRunStatuses.Running
                                && r.StartedAtUtc < staleBefore)
                            .ExecuteUpdateAsync(s => s
                                .SetProperty(r => r.Status, AssistantRunStatuses.Failed)
                                .SetProperty(r => r.ErrorCode, "abandoned")
                                .SetProperty(r => r.CompletedAtUtc, nowUtc),
                                innerCt);

                        var run = AssistantRun.Start(
                            tenantId,
                            entityId,
                            Guid.NewGuid(),
                            request.ThreadId ?? Guid.NewGuid(),
                            actorUserId,
                            request.Locale,
                            request.Message,
                            request.Context?.RecordType,
                            request.Context?.RecordId,
                            nowUtc);
                        db.AssistantRuns.Add(run);
                        await db.SaveChangesAsync(innerCt);

                        var history = await db.AssistantRuns.AsNoTracking()
                            .Where(r => r.TenantId == tenantId
                                && r.LegalEntityId == entityId
                                && r.ActorUserId == actorUserId
                                && r.ThreadId == run.ThreadId
                                && r.Status == AssistantRunStatuses.Completed)
                            .OrderByDescending(r => r.StartedAtUtc)
                            .Take(8)
                            .Select(r => new AssistantHistoryTurnDto(r.Question, r.Answer!))
                            .ToListAsync(innerCt);
                        history.Reverse();

                        return new StartTxResult(run, history, scope.EffectivePermissions.ToArray(), false);
                    },
                    ct);

                if (!startResult.IsAllowed)
                {
                    return EndpointSupport.MapScopeDenial(httpContext, startResult.DenialReason, startResult.ErrorCode);
                }

                start = startResult.Value!;
                if (start.ThreadMissing)
                {
                    return EndpointSupport.NotFound(
                        httpContext,
                        "assistant_thread_not_found",
                        "The assistant thread does not exist in this legal entity.");
                }
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return EndpointSupport.Conflict(
                    httpContext,
                    "assistant_run_in_progress",
                    "Another assistant run is already in progress for you in this legal entity.");
            }
            finally
            {
                db.ChangeTracker.Clear();
            }

            var runToken = runTokens.Protect(
                new AssistantRunTokenPayload(start.Run!.RunId, actorUserId, tenantId, entityId),
                TimeSpan.FromSeconds(options.TimeoutSeconds + 30));

            var serviceRequest = new AssistantServiceRunRequest(
                start.Run.RunId,
                runToken,
                tenantId,
                entityId,
                start.Run.Locale,
                start.Run.Question,
                start.Run.ContextRecordType is null || start.Run.ContextRecordId is null
                    ? null
                    : new AssistantRecordContextDto(start.Run.ContextRecordType, start.Run.ContextRecordId.Value),
                start.History,
                start.Permissions,
                AssistantReadableEndpoints.All);

            AssistantServiceCallResult serviceResult;
            var clientCancelled = false;
            try
            {
                serviceResult = await serviceClient.RunAsync(serviceRequest, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                serviceResult = new AssistantServiceCallResult(AssistantServiceCallStatus.ServiceUnavailable, null);
                clientCancelled = true;
            }
            catch (TaskCanceledException)
            {
                serviceResult = new AssistantServiceCallResult(AssistantServiceCallStatus.ServiceTimeout, null);
            }
            catch (HttpRequestException)
            {
                serviceResult = new AssistantServiceCallResult(AssistantServiceCallStatus.ServiceUnavailable, null);
            }
            catch (JsonException)
            {
                serviceResult = new AssistantServiceCallResult(AssistantServiceCallStatus.ServiceUnavailable, null);
            }

            var completion = PrepareCompletion(serviceResult, clientCancelled);
            var finishNow = timeProvider.GetUtcNow();
            var finishResult = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                requiredPermission: null,
                async (_, _) =>
                {
                    db.ChangeTracker.Clear();
                    var storedRun = await db.AssistantRuns.SingleAsync(r =>
                        r.TenantId == tenantId
                        && r.LegalEntityId == entityId
                        && r.RunId == start.Run.RunId
                        && r.ActorUserId == actorUserId,
                        CancellationToken.None);

                    if (completion.Succeeded)
                    {
                        storedRun.Complete(
                            completion.Answer!,
                            completion.CitationsJson!,
                            completion.TranscriptJson!,
                            completion.ModelId!,
                            completion.PromptVersion!,
                            completion.InputTokens,
                            completion.OutputTokens,
                            completion.ModelRequests,
                            finishNow);
                    }
                    else
                    {
                        storedRun.Fail(completion.RunErrorCode!, finishNow);
                    }

                    var readCount = await db.AssistantRunReads.CountAsync(r =>
                        r.TenantId == tenantId
                        && r.LegalEntityId == entityId
                        && r.RunId == start.Run.RunId,
                        CancellationToken.None);

                    var payload = JsonSerializer.Serialize(new
                    {
                        runId = start.Run.RunId,
                        threadId = start.Run.ThreadId,
                        modelId = completion.ModelId,
                        promptVersion = completion.PromptVersion,
                        readCount,
                        inputTokens = completion.Succeeded ? completion.InputTokens : (int?)null,
                        outputTokens = completion.Succeeded ? completion.OutputTokens : (int?)null,
                        errorCode = completion.Succeeded ? null : completion.RunErrorCode
                    }, JsonOptions);

                    db.AuditEvents.Add(AuditEvent.Append(
                        Guid.NewGuid(),
                        tenantId,
                        entityId,
                        actorUserId,
                        completion.Succeeded ? "ASSISTANT_RUN_COMPLETED" : "ASSISTANT_RUN_FAILED",
                        "ASSISTANT_RUN",
                        start.Run.RunId.ToString("D"),
                        completion.Succeeded ? "Assistant run completed" : "Assistant run failed",
                        payload,
                        finishNow));
                    await db.SaveChangesAsync(CancellationToken.None);
                    db.ChangeTracker.Clear();
                    return true;
                },
                CancellationToken.None);

            if (!finishResult.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, finishResult.DenialReason, finishResult.ErrorCode);
            }

            if (clientCancelled)
            {
                throw new OperationCanceledException(ct);
            }

            if (!completion.Succeeded)
            {
                return ProblemResults.Create(
                    httpContext,
                    completion.ResponseStatusCode,
                    completion.ResponseErrorCode!,
                    completion.ResponseStatusCode == StatusCodes.Status422UnprocessableEntity ? "Assistant step limit reached" : "Assistant unavailable",
                    completion.ResponseStatusCode == StatusCodes.Status422UnprocessableEntity
                        ? "The assistant reached its step limit before it could answer."
                        : "The assistant service could not complete this run.");
            }

            return Results.Ok(new AssistantRunResponse(
                start.Run.RunId,
                start.Run.ThreadId,
                completion.Answer!,
                completion.Citations!));
        })
        .RequireAuthorization()
        .WithName("StartAssistantRun")
        .Produces<AssistantRunResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
        .Produces<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)
        .Produces<ProblemDetails>(StatusCodes.Status503ServiceUnavailable);

        app.MapGet(BasePath + "/threads/{threadId:guid}", async (
            Guid tenantId,
            Guid entityId,
            Guid threadId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            var result = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                PermissionCodes.AssistantUse,
                async (_, innerCt) =>
                {
                    var rows = await db.AssistantRuns.AsNoTracking()
                        .Where(r => r.TenantId == tenantId
                            && r.LegalEntityId == entityId
                            && r.ActorUserId == actorUserId
                            && r.ThreadId == threadId)
                        .OrderBy(r => r.StartedAtUtc)
                        .ToListAsync(innerCt);
                    return rows;
                },
                ct);

            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
            }

            if (result.Value!.Count == 0)
            {
                return EndpointSupport.NotFound(
                    httpContext,
                    "assistant_thread_not_found",
                    "The assistant thread does not exist in this legal entity.");
            }

            var turns = result.Value.Select(r => new AssistantThreadTurnDto(
                r.RunId,
                r.Status,
                r.Question,
                r.Answer,
                DeserializeCitations(r.CitationsJson),
                r.ErrorCode,
                r.StartedAtUtc,
                r.CompletedAtUtc)).ToList();
            return Results.Ok(new AssistantThreadResponse(threadId, turns));
        })
        .RequireAuthorization()
        .WithName("GetAssistantThread")
        .Produces<AssistantThreadResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        return app;
    }

    private static string? ValidateStartRequest(StartAssistantRunRequest? request)
    {
        if (request is null)
        {
            return "A question is required.";
        }

        var messageLength = request.Message?.Trim().Length ?? 0;
        if (messageLength is < 1 or > 4000)
        {
            return "Question must be between 1 and 4000 characters.";
        }

        if (request.Locale is not ("id-ID" or "en-US"))
        {
            return "Locale must be id-ID or en-US.";
        }

        if (request.Context is not null)
        {
            var recordType = request.Context.RecordType?.Trim().ToUpperInvariant() ?? string.Empty;
            if (recordType is not (AssistantRecordTypes.PurchaseOrder or AssistantRecordTypes.SalesOrder)
                || request.Context.RecordId == Guid.Empty)
            {
                return "Context record type must be PURCHASE_ORDER or SALES_ORDER with a non-empty record id.";
            }
        }

        return null;
    }

    private static CompletionPlan PrepareCompletion(AssistantServiceCallResult serviceResult, bool clientCancelled)
    {
        if (clientCancelled)
        {
            return CompletionPlan.Failure("cancelled", StatusCodes.Status503ServiceUnavailable, "assistant_unavailable");
        }

        if (serviceResult.Status == AssistantServiceCallStatus.Succeeded && serviceResult.Response is not null)
        {
            var response = serviceResult.Response;
            var answer = response.Answer?.Trim() ?? string.Empty;
            if (answer.Length is < 1 or > 20_000
                || response.Transcript.ValueKind != JsonValueKind.Array
                || string.IsNullOrWhiteSpace(response.ModelId)
                || response.ModelId.Length > 120
                || string.IsNullOrWhiteSpace(response.PromptVersion)
                || response.PromptVersion.Length > 40
                || response.Usage.InputTokens < 0
                || response.Usage.OutputTokens < 0
                || response.Usage.Requests < 0)
            {
                return CompletionPlan.Failure("service_unavailable", StatusCodes.Status503ServiceUnavailable, "assistant_unavailable");
            }

            var citations = SanitizeCitations(response.Citations);
            return CompletionPlan.Success(
                answer,
                citations,
                JsonSerializer.Serialize(citations, JsonOptions),
                response.Transcript.GetRawText(),
                response.ModelId.Trim(),
                response.PromptVersion.Trim(),
                response.Usage.InputTokens,
                response.Usage.OutputTokens,
                response.Usage.Requests);
        }

        return serviceResult.Status switch
        {
            AssistantServiceCallStatus.StepLimitExceeded => CompletionPlan.Failure(
                "step_limit_exceeded", StatusCodes.Status422UnprocessableEntity, "assistant_step_limit"),
            AssistantServiceCallStatus.RunTimeout or AssistantServiceCallStatus.ServiceTimeout => CompletionPlan.Failure(
                "service_timeout", StatusCodes.Status503ServiceUnavailable, "assistant_unavailable"),
            AssistantServiceCallStatus.ModelUnavailable => CompletionPlan.Failure(
                "model_unavailable", StatusCodes.Status503ServiceUnavailable, "assistant_unavailable"),
            _ => CompletionPlan.Failure(
                "service_unavailable", StatusCodes.Status503ServiceUnavailable, "assistant_unavailable")
        };
    }

    private static IReadOnlyList<AssistantCitationDto> SanitizeCitations(IReadOnlyList<AssistantCitationDto>? citations)
    {
        if (citations is null)
        {
            return [];
        }

        var accepted = new List<AssistantCitationDto>();
        foreach (var citation in citations)
        {
            if (accepted.Count == 20)
            {
                break;
            }

            var recordType = citation.RecordType?.Trim().ToUpperInvariant() ?? string.Empty;
            var number = citation.Number?.Trim() ?? string.Empty;
            if (!AssistantRecordTypes.KnownCitationTypes.Contains(recordType, StringComparer.Ordinal)
                || citation.RecordId == Guid.Empty
                || number.Length is < 1 or > 80)
            {
                continue;
            }

            var label = citation.Label?.Trim();
            if (label is { Length: 0 } or { Length: > 160 })
            {
                label = null;
            }

            accepted.Add(new AssistantCitationDto(recordType, citation.RecordId, number, label));
        }

        return accepted;
    }

    private static IReadOnlyList<AssistantCitationDto> DeserializeCitations(string citationsJson)
    {
        try
        {
            return JsonSerializer.Deserialize<List<AssistantCitationDto>>(citationsJson, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private sealed record StartTxResult(
        AssistantRun? Run,
        IReadOnlyList<AssistantHistoryTurnDto> History,
        IReadOnlyList<string> Permissions,
        bool ThreadMissing)
    {
        public static StartTxResult MissingThread { get; } = new(null, [], [], true);
    }

    private sealed record CompletionPlan(
        bool Succeeded,
        string? Answer,
        IReadOnlyList<AssistantCitationDto>? Citations,
        string? CitationsJson,
        string? TranscriptJson,
        string? ModelId,
        string? PromptVersion,
        int InputTokens,
        int OutputTokens,
        int ModelRequests,
        string? RunErrorCode,
        int ResponseStatusCode,
        string? ResponseErrorCode)
    {
        public static CompletionPlan Success(
            string answer,
            IReadOnlyList<AssistantCitationDto> citations,
            string citationsJson,
            string transcriptJson,
            string modelId,
            string promptVersion,
            int inputTokens,
            int outputTokens,
            int modelRequests) =>
            new(true, answer, citations, citationsJson, transcriptJson, modelId, promptVersion,
                inputTokens, outputTokens, modelRequests, null, StatusCodes.Status200OK, null);

        public static CompletionPlan Failure(string runErrorCode, int responseStatusCode, string responseErrorCode) =>
            new(false, null, null, null, null, null, null, 0, 0, 0,
                runErrorCode, responseStatusCode, responseErrorCode);
    }
}
