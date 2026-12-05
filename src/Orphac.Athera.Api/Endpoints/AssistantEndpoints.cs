using System.Security.Cryptography;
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
using Orphac.Athera.Modules.Documents;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Sales;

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

                        AssistantAttachment? attachment = null;
                        if (request.AttachmentId.HasValue)
                        {
                            attachment = await db.AssistantAttachments.AsNoTracking()
                                .SingleOrDefaultAsync(a => a.TenantId == tenantId
                                    && a.LegalEntityId == entityId
                                    && a.ActorUserId == actorUserId
                                    && a.AttachmentId == request.AttachmentId.Value,
                                    innerCt);
                            if (attachment is null)
                            {
                                return StartTxResult.MissingAttachment;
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
                            request.AttachmentId.HasValue && string.IsNullOrWhiteSpace(request.Message)
                                ? attachment!.FileName
                                : request.Message,
                            request.Context?.RecordType,
                            request.Context?.RecordId,
                            nowUtc,
                            request.AttachmentId);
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

                        var proposalRows = await db.AssistantProposals.AsNoTracking()
                            .Where(p => p.TenantId == tenantId
                                && p.LegalEntityId == entityId
                                && p.ActorUserId == actorUserId
                                && db.AssistantRuns.Any(r => r.TenantId == tenantId
                                    && r.LegalEntityId == entityId
                                    && r.ActorUserId == actorUserId
                                    && r.RunId == p.RunId
                                    && r.ThreadId == run.ThreadId))
                            .OrderByDescending(p => p.CreatedAtUtc)
                            .Take(5)
                            .Select(p => new { p.Status, p.ProposedPayloadJson, p.ResultRecordNumber })
                            .ToListAsync(innerCt);
                        var threadProposals = proposalRows
                            .Select(p => new AssistantThreadProposalDto(p.Status, ReadPayloadString(p.ProposedPayloadJson, "draft", "customerReference"), p.ResultRecordNumber))
                            .ToList();

                        return new StartTxResult(run, history, scope.EffectivePermissions.ToArray(), false, false, attachment, threadProposals);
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
                if (start.AttachmentMissing)
                {
                    return EndpointSupport.NotFound(
                        httpContext,
                        "assistant_attachment_not_found",
                        "The assistant attachment does not exist in this legal entity.");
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
                AssistantReadableEndpoints.All,
                start.Attachment is null ? null : new AssistantAttachmentReferenceDto(start.Attachment.AttachmentId, start.Attachment.FileName),
                start.ThreadProposals);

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
            AssistantProposalSummaryDto? proposalSummary = null;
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

                    if (completion.Succeeded
                        && completion.ProposalJson is not null
                        && storedRun.AttachmentId.HasValue)
                    {
                        var proposal = AssistantProposal.Create(
                            tenantId,
                            entityId,
                            Guid.NewGuid(),
                            storedRun.RunId,
                            storedRun.AttachmentId.Value,
                            actorUserId,
                            AssistantProposalKinds.SalesOrderDraft,
                            completion.ProposalJson,
                            finishNow);
                        db.AssistantProposals.Add(proposal);
                        proposalSummary = BuildProposalSummary(proposal);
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
                completion.Citations!,
                proposalSummary));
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

        app.MapPost(BasePath + "/attachments", async (
            Guid tenantId,
            Guid entityId,
            [FromBody] UploadAssistantAttachmentRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            TimeProvider timeProvider,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            byte[] contentBytes;
            try
            {
                contentBytes = Convert.FromBase64String(request.ContentBase64 ?? string.Empty);
            }
            catch (FormatException)
            {
                return EndpointSupport.BadRequest(httpContext, "assistant_attachment_invalid", "Attachment content is not valid base64.");
            }

            var validation = DocumentSecurity.ValidateFilePayload(request.FileName, request.ContentType, contentBytes);
            if (!validation.IsValid)
            {
                return ProblemResults.Create(
                    httpContext,
                    validation.ErrorCode == "file_too_large" ? StatusCodes.Status413PayloadTooLarge : StatusCodes.Status422UnprocessableEntity,
                    validation.ErrorCode ?? "assistant_attachment_invalid",
                    "Attachment validation failed",
                    validation.Message ?? "Invalid attachment.");
            }

            if (!string.Equals(request.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase)
                || contentBytes.Length < 5
                || contentBytes[0] != (byte)'%'
                || contentBytes[1] != (byte)'P'
                || contentBytes[2] != (byte)'D'
                || contentBytes[3] != (byte)'F'
                || contentBytes[4] != (byte)'-')
            {
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status422UnprocessableEntity,
                    "assistant_attachment_not_pdf",
                    "Attachment validation failed",
                    "Assistant attachments must be PDF files.");
            }

            var attachment = AssistantAttachment.Create(
                tenantId,
                entityId,
                Guid.NewGuid(),
                actorUserId,
                request.FileName,
                request.ContentType,
                contentBytes,
                Convert.ToHexString(SHA256.HashData(contentBytes)),
                timeProvider.GetUtcNow());

            var result = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                PermissionCodes.AssistantUse,
                async (_, innerCt) =>
                {
                    db.AssistantAttachments.Add(attachment);
                    await db.SaveChangesAsync(innerCt);
                    return true;
                },
                ct);

            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
            }

            return Results.Ok(new AssistantAttachmentDto(
                attachment.AttachmentId,
                attachment.FileName,
                attachment.ByteSize,
                attachment.Sha256Hash));
        })
        .RequireAuthorization()
        .WithName("UploadAssistantAttachment")
        .Produces<AssistantAttachmentDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)
        .Produces<ProblemDetails>(StatusCodes.Status422UnprocessableEntity);

        app.MapGet(BasePath + "/attachments/{attachmentId:guid}/content", async (
            Guid tenantId,
            Guid entityId,
            Guid attachmentId,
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

            var tokenPayload = httpContext.Items[AssistantRunMiddleware.TokenPayloadItemKey] as AssistantRunTokenPayload;
            var result = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                PermissionCodes.AssistantUse,
                async (_, innerCt) =>
                {
                    var attachment = await db.AssistantAttachments.AsNoTracking()
                        .SingleOrDefaultAsync(a => a.TenantId == tenantId
                            && a.LegalEntityId == entityId
                            && a.ActorUserId == actorUserId
                            && a.AttachmentId == attachmentId,
                            innerCt);
                    if (attachment is null || tokenPayload is null)
                    {
                        return (Attachment: attachment, RunAttachmentId: (Guid?)null);
                    }

                    var runAttachmentId = await db.AssistantRuns.AsNoTracking()
                        .Where(r => r.TenantId == tenantId
                            && r.LegalEntityId == entityId
                            && r.ActorUserId == actorUserId
                            && r.RunId == tokenPayload.RunId)
                        .Select(r => r.AttachmentId)
                        .SingleOrDefaultAsync(innerCt);
                    return (Attachment: attachment, RunAttachmentId: runAttachmentId);
                },
                ct);

            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
            }

            var value = result.Value;
            if (value.Attachment is null
                || (tokenPayload is not null && value.RunAttachmentId != attachmentId))
            {
                return EndpointSupport.NotFound(
                    httpContext,
                    "assistant_attachment_not_found",
                    "The assistant attachment does not exist in this legal entity.");
            }

            httpContext.Response.Headers.ContentDisposition = "inline";
            httpContext.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(value.Attachment.ContentBytes, "application/pdf");
        })
        .RequireAuthorization()
        .WithName("GetAssistantAttachmentContent")
        .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapGet(BasePath + "/proposals/{proposalId:guid}", async (
            Guid tenantId,
            Guid entityId,
            Guid proposalId,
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
                async (_, innerCt) => await (
                    from proposal in db.AssistantProposals.AsNoTracking()
                    join attachment in db.AssistantAttachments.AsNoTracking()
                        on new { proposal.TenantId, proposal.LegalEntityId, proposal.AttachmentId }
                        equals new { attachment.TenantId, attachment.LegalEntityId, attachment.AttachmentId }
                    where proposal.TenantId == tenantId
                        && proposal.LegalEntityId == entityId
                        && proposal.ActorUserId == actorUserId
                        && proposal.ProposalId == proposalId
                    select new { Proposal = proposal, attachment.FileName })
                    .SingleOrDefaultAsync(innerCt),
                ct);

            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
            }

            if (result.Value is null)
            {
                return EndpointSupport.NotFound(
                    httpContext,
                    "assistant_proposal_not_found",
                    "The assistant proposal does not exist in this legal entity.");
            }

            JsonElement proposed;
            try
            {
                using var document = JsonDocument.Parse(result.Value.Proposal.ProposedPayloadJson);
                proposed = document.RootElement.Clone();
            }
            catch (JsonException)
            {
                proposed = JsonDocument.Parse("{}").RootElement.Clone();
            }

            var proposalRow = result.Value.Proposal;
            return Results.Ok(new AssistantProposalDto(
                proposalRow.ProposalId,
                proposalRow.Kind,
                proposalRow.Status,
                proposalRow.AttachmentId,
                result.Value.FileName,
                proposed,
                proposalRow.ResultRecordType,
                proposalRow.ResultRecordId,
                proposalRow.ResultRecordNumber,
                proposalRow.CreatedAtUtc,
                proposalRow.DecidedAtUtc));
        })
        .RequireAuthorization()
        .WithName("GetAssistantProposal")
        .Produces<AssistantProposalDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost(BasePath + "/proposals/{proposalId:guid}/confirm", async (
            Guid tenantId,
            Guid entityId,
            Guid proposalId,
            [FromBody] CreateSalesOrderRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            TimeProvider timeProvider,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            try
            {
                var result = await scopeExecutor.ExecuteInEntityAsync(
                    actorUserId,
                    tenantId,
                    entityId,
                    PermissionCodes.AssistantUse,
                    async (scope, innerCt) =>
                    {
                        if (!scope.EffectivePermissions.Contains(PermissionCodes.SalesManage, StringComparer.Ordinal))
                        {
                            return ConfirmTxResult.Forbidden;
                        }

                        var proposal = await db.AssistantProposals
                            .FromSqlInterpolated($"""
                                SELECT * FROM assistant.proposals
                                WHERE tenant_id = {tenantId}
                                  AND legal_entity_id = {entityId}
                                  AND actor_user_id = {actorUserId}
                                  AND proposal_id = {proposalId}
                                FOR UPDATE
                                """)
                            .SingleOrDefaultAsync(innerCt);
                        if (proposal is null)
                        {
                            return ConfirmTxResult.NotFound;
                        }

                        if (proposal.Status != AssistantProposalStatuses.Pending)
                        {
                            return ConfirmTxResult.AlreadyDecided(proposal);
                        }

                        var outcome = await SalesOrderCoordinator.CreateDraftAsync(
                            db,
                            new CreateSoDraftCommand(
                                tenantId,
                                entityId,
                                scope.Entity.FunctionalCurrencyCode,
                                request.CurrencyCode,
                                request.CustomerPartnerId,
                                request.OrderDate,
                                request.RequestedDeliveryDate,
                                request.DeliveryAddressSnapshot,
                                request.PaymentTermsDays,
                                request.CustomerReference,
                                request.CreditLimitOverrideRequested,
                                request.Notes,
                                SalesOrdersEndpoints.MapLineInputs(request.Lines),
                                actorUserId,
                                DateTimeOffset.UtcNow),
                            innerCt);
                        if (!outcome.Succeeded || outcome.SalesOrder is null)
                        {
                            throw new AbortedSalesWorkflowException(outcome);
                        }

                        var attachment = await db.AssistantAttachments.AsNoTracking()
                            .SingleAsync(a => a.TenantId == tenantId
                                && a.LegalEntityId == entityId
                                && a.AttachmentId == proposal.AttachmentId,
                                innerCt);
                        var resultNumber = outcome.SalesOrder.SoNumber ?? outcome.SalesOrder.DraftCode;
                        var upload = await DocumentsService.UploadAndLinkAsync(
                            db,
                            tenantId,
                            entityId,
                            attachment.FileName,
                            attachment.ContentType,
                            attachment.ContentBytes,
                            DocumentCategories.Contract,
                            "SALES",
                            "SALES_ORDER",
                            outcome.SalesOrder.SalesOrderId.ToString("D"),
                            resultNumber,
                            "Customer purchase order attached through Ask Athera",
                            actorUserId,
                            timeProvider.GetUtcNow(),
                            innerCt);
                        if (!upload.Succeeded)
                        {
                            throw new AbortedDocumentUploadException(upload);
                        }

                        var decidedAt = timeProvider.GetUtcNow();
                        proposal.Confirm(
                            JsonSerializer.Serialize(request, JsonOptions),
                            actorUserId,
                            decidedAt,
                            outcome.SalesOrder.SalesOrderId,
                            resultNumber);
                        db.AuditEvents.Add(AuditEvent.Append(
                            Guid.NewGuid(),
                            tenantId,
                            entityId,
                            actorUserId,
                            "ASSISTANT_PROPOSAL_CONFIRMED",
                            "ASSISTANT_PROPOSAL",
                            proposal.ProposalId.ToString("D"),
                            $"Confirmed assistant proposal {proposal.ProposalId} as {resultNumber}",
                            JsonSerializer.Serialize(new
                            {
                                proposalId = proposal.ProposalId,
                                runId = proposal.RunId,
                                attachmentId = proposal.AttachmentId,
                                attachmentSha256Hash = attachment.Sha256Hash,
                                resultRecordId = outcome.SalesOrder.SalesOrderId,
                                resultRecordNumber = resultNumber
                            }, JsonOptions),
                            decidedAt));
                        await db.SaveChangesAsync(innerCt);

                        var detail = await SalesOrdersEndpoints.LoadSalesOrderDetailDtoAsync(db, tenantId, entityId, outcome.SalesOrder.SalesOrderId, innerCt);
                        return ConfirmTxResult.Success(detail!, outcome.SalesOrder.SalesOrderId);
                    },
                    ct);

                if (!result.IsAllowed)
                {
                    return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
                }

                var value = result.Value!;
                if (value.IsForbidden)
                {
                    return EndpointSupport.Forbidden(
                        httpContext,
                        "insufficient_entity_permission",
                        "Your active grants for this legal entity do not permit this sales order operation.");
                }

                if (value.IsNotFound)
                {
                    return EndpointSupport.NotFound(
                        httpContext,
                        "assistant_proposal_not_found",
                        "The assistant proposal does not exist in this legal entity.");
                }

                if (value.IsAlreadyDecided)
                {
                    return AlreadyDecidedProblem(httpContext, value.Status!, value.ResultRecordId, value.ResultRecordNumber);
                }

                outboxSignal.NotifyTenant(tenantId);
                return Results.Created(
                    $"/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{value.ResultSalesOrderId}",
                    value.Detail);
            }
            catch (AbortedSalesWorkflowException aborted)
            {
                return SalesOrdersEndpoints.MapWorkflowFailure(httpContext, aborted.Outcome);
            }
            catch (AbortedDocumentUploadException aborted)
            {
                return ProblemResults.Create(
                    httpContext,
                    aborted.Outcome.StatusCode,
                    aborted.Outcome.ErrorCode ?? "document_upload_failed",
                    aborted.Outcome.Title ?? "Document upload failed",
                    aborted.Outcome.Detail ?? "The source document could not be linked.");
            }
        })
        .RequireAuthorization()
        .WithName("ConfirmAssistantProposal")
        .Produces<SalesOrderDetailDto>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
        .Produces<ProblemDetails>(StatusCodes.Status422UnprocessableEntity);

        app.MapPost(BasePath + "/proposals/{proposalId:guid}/dismiss", async (
            Guid tenantId,
            Guid entityId,
            Guid proposalId,
            [FromBody] DismissAssistantProposalRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            TimeProvider timeProvider,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            if (request.Reason?.Trim().Length > 300)
            {
                return EndpointSupport.BadRequest(httpContext, "assistant_proposal_dismissal_reason_invalid", "Dismissal reason must be at most 300 characters.");
            }

            var result = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                PermissionCodes.AssistantUse,
                async (_, innerCt) =>
                {
                    var proposal = await db.AssistantProposals
                        .FromSqlInterpolated($"""
                            SELECT * FROM assistant.proposals
                            WHERE tenant_id = {tenantId}
                              AND legal_entity_id = {entityId}
                              AND actor_user_id = {actorUserId}
                              AND proposal_id = {proposalId}
                            FOR UPDATE
                            """)
                        .SingleOrDefaultAsync(innerCt);
                    if (proposal is null)
                    {
                        return ConfirmTxResult.NotFound;
                    }

                    if (proposal.Status != AssistantProposalStatuses.Pending)
                    {
                        return ConfirmTxResult.AlreadyDecided(proposal);
                    }

                    var decidedAt = timeProvider.GetUtcNow();
                    proposal.Dismiss(request.Reason, actorUserId, decidedAt);
                    db.AuditEvents.Add(AuditEvent.Append(
                        Guid.NewGuid(),
                        tenantId,
                        entityId,
                        actorUserId,
                        "ASSISTANT_PROPOSAL_DISMISSED",
                        "ASSISTANT_PROPOSAL",
                        proposal.ProposalId.ToString("D"),
                        $"Dismissed assistant proposal {proposal.ProposalId}",
                        JsonSerializer.Serialize(new
                        {
                            proposalId = proposal.ProposalId,
                            runId = proposal.RunId,
                            attachmentId = proposal.AttachmentId,
                            reason = proposal.DismissalReason
                        }, JsonOptions),
                        decidedAt));
                    await db.SaveChangesAsync(innerCt);
                    return ConfirmTxResult.Dismissed;
                },
                ct);

            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
            }

            var value = result.Value!;
            if (value.IsNotFound)
            {
                return EndpointSupport.NotFound(
                    httpContext,
                    "assistant_proposal_not_found",
                    "The assistant proposal does not exist in this legal entity.");
            }

            if (value.IsAlreadyDecided)
            {
                return AlreadyDecidedProblem(httpContext, value.Status!, value.ResultRecordId, value.ResultRecordNumber);
            }

            return Results.NoContent();
        })
        .RequireAuthorization()
        .WithName("DismissAssistantProposal")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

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
                    var runIds = rows.Select(r => r.RunId).ToArray();
                    var proposals = await db.AssistantProposals.AsNoTracking()
                        .Where(p => p.TenantId == tenantId
                            && p.LegalEntityId == entityId
                            && p.ActorUserId == actorUserId
                            && runIds.Contains(p.RunId))
                        .ToListAsync(innerCt);
                    return (Rows: rows, Proposals: proposals);
                },
                ct);

            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
            }

            if (result.Value!.Rows.Count == 0)
            {
                return EndpointSupport.NotFound(
                    httpContext,
                    "assistant_thread_not_found",
                    "The assistant thread does not exist in this legal entity.");
            }

            var proposalsByRun = result.Value.Proposals.ToDictionary(p => p.RunId);
            var turns = result.Value.Rows.Select(r => new AssistantThreadTurnDto(
                r.RunId,
                r.Status,
                r.Question,
                r.Answer,
                DeserializeCitations(r.CitationsJson),
                r.ErrorCode,
                r.StartedAtUtc,
                r.CompletedAtUtc,
                proposalsByRun.TryGetValue(r.RunId, out var proposal) ? BuildProposalSummary(proposal) : null)).ToList();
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
        if (messageLength > 4000 || (!request.AttachmentId.HasValue && messageLength < 1))
        {
            return "Question must be between 1 and 4000 characters, or empty only with an attachment.";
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
                response.Usage.Requests,
                response.Proposal?.GetRawText());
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

    private static string? ValidateProposalShape(string? payloadJson)
    {
        if (string.IsNullOrWhiteSpace(payloadJson) || System.Text.Encoding.UTF8.GetByteCount(payloadJson) > 256 * 1024)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payloadJson);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("kind", out var kind)
                || kind.ValueKind != JsonValueKind.String
                || kind.GetString() != AssistantProposalKinds.SalesOrderDraft)
            {
                return null;
            }

            if (root.TryGetProperty("draft", out var draft)
                && draft.ValueKind == JsonValueKind.Object
                && draft.TryGetProperty("lines", out var lines)
                && lines.ValueKind == JsonValueKind.Array
                && lines.GetArrayLength() > 100)
            {
                return null;
            }

            return payloadJson;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadPayloadString(string payloadJson, string parentName, string propertyName)
    {
        try
        {
            using var document = JsonDocument.Parse(payloadJson);
            if (!document.RootElement.TryGetProperty(parentName, out var parent) || parent.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            return value.GetString();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static AssistantProposalSummaryDto BuildProposalSummary(AssistantProposal proposal)
    {
        string? customerReference = null;
        string? customerName = null;
        var lineCount = 0;
        var attentionCount = 0;

        try
        {
            using var document = JsonDocument.Parse(proposal.ProposedPayloadJson);
            var root = document.RootElement;
            if (root.TryGetProperty("document", out var documentNode)
                && documentNode.ValueKind == JsonValueKind.Object
                && documentNode.TryGetProperty("buyerName", out var buyerName)
                && buyerName.ValueKind == JsonValueKind.String)
            {
                customerName = buyerName.GetString();
            }

            if (root.TryGetProperty("warnings", out var warnings) && warnings.ValueKind == JsonValueKind.Array)
            {
                attentionCount += warnings.GetArrayLength();
            }

            if (root.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.Object)
            {
                if (draft.TryGetProperty("customerReference", out var reference) && reference.ValueKind == JsonValueKind.String)
                {
                    customerReference = reference.GetString();
                }

                Guid? customerPartnerId = null;
                if (draft.TryGetProperty("customerPartnerId", out var customerId)
                    && customerId.ValueKind == JsonValueKind.String
                    && Guid.TryParse(customerId.GetString(), out var parsedCustomerId))
                {
                    customerPartnerId = parsedCustomerId;
                }

                if (customerPartnerId.HasValue
                    && draft.TryGetProperty("customerCandidates", out var candidates)
                    && candidates.ValueKind == JsonValueKind.Array)
                {
                    foreach (var candidate in candidates.EnumerateArray())
                    {
                        if (candidate.ValueKind == JsonValueKind.Object
                            && candidate.TryGetProperty("partnerId", out var partnerId)
                            && partnerId.ValueKind == JsonValueKind.String
                            && Guid.TryParse(partnerId.GetString(), out var parsedPartnerId)
                            && parsedPartnerId == customerPartnerId.Value
                            && candidate.TryGetProperty("name", out var candidateName)
                            && candidateName.ValueKind == JsonValueKind.String)
                        {
                            customerName = candidateName.GetString();
                            break;
                        }
                    }
                }

                if (draft.TryGetProperty("lines", out var lines) && lines.ValueKind == JsonValueKind.Array)
                {
                    lineCount = lines.GetArrayLength();
                    foreach (var line in lines.EnumerateArray())
                    {
                        if (line.ValueKind == JsonValueKind.Object
                            && line.TryGetProperty("flags", out var flags)
                            && flags.ValueKind == JsonValueKind.Array
                            && flags.GetArrayLength() > 0)
                        {
                            attentionCount++;
                        }
                    }
                }
            }
        }
        catch (JsonException)
        {
        }

        return new AssistantProposalSummaryDto(
            proposal.ProposalId,
            proposal.Kind,
            proposal.Status,
            customerReference,
            customerName,
            lineCount,
            attentionCount,
            proposal.ResultRecordNumber);
    }

    private static IResult AlreadyDecidedProblem(HttpContext httpContext, string status, Guid? resultRecordId, string? resultRecordNumber)
    {
        var extensions = new Dictionary<string, object?>
        {
            ["errorCode"] = "assistant_proposal_already_decided",
            ["traceId"] = httpContext.TraceIdentifier,
            ["status"] = status
        };
        if (resultRecordId.HasValue)
        {
            extensions["resultRecordId"] = resultRecordId.Value;
        }
        if (!string.IsNullOrWhiteSpace(resultRecordNumber))
        {
            extensions["resultRecordNumber"] = resultRecordNumber;
        }

        return Results.Problem(
            detail: "The assistant proposal has already been decided.",
            statusCode: StatusCodes.Status409Conflict,
            title: "Assistant proposal already decided",
            extensions: extensions);
    }

    private sealed record ConfirmTxResult(
        bool IsForbidden,
        bool IsNotFound,
        bool IsAlreadyDecided,
        bool IsDismissed,
        string? Status,
        Guid? ResultRecordId,
        string? ResultRecordNumber,
        SalesOrderDetailDto? Detail,
        Guid? ResultSalesOrderId)
    {
        public static ConfirmTxResult Forbidden { get; } = new(true, false, false, false, null, null, null, null, null);
        public static ConfirmTxResult NotFound { get; } = new(false, true, false, false, null, null, null, null, null);
        public static ConfirmTxResult Dismissed { get; } = new(false, false, false, true, null, null, null, null, null);

        public static ConfirmTxResult AlreadyDecided(AssistantProposal proposal) =>
            new(false, false, true, false, proposal.Status, proposal.ResultRecordId, proposal.ResultRecordNumber, null, null);

        public static ConfirmTxResult Success(SalesOrderDetailDto detail, Guid salesOrderId) =>
            new(false, false, false, false, null, null, null, detail, salesOrderId);
    }

    private sealed class AbortedSalesWorkflowException(SalesWorkflowOutcome outcome) : Exception
    {
        public SalesWorkflowOutcome Outcome { get; } = outcome;
    }

    private sealed class AbortedDocumentUploadException(DocumentUploadOutcome outcome) : Exception
    {
        public DocumentUploadOutcome Outcome { get; } = outcome;
    }

    private sealed record StartTxResult(
        AssistantRun? Run,
        IReadOnlyList<AssistantHistoryTurnDto> History,
        IReadOnlyList<string> Permissions,
        bool ThreadMissing,
        bool AttachmentMissing,
        AssistantAttachment? Attachment,
        IReadOnlyList<AssistantThreadProposalDto> ThreadProposals)
    {
        public static StartTxResult MissingThread { get; } = new(null, [], [], true, false, null, []);
        public static StartTxResult MissingAttachment { get; } = new(null, [], [], false, true, null, []);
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
        string? ProposalJson,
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
            int modelRequests,
            string? proposalJson) =>
            new(true, answer, citations, citationsJson, transcriptJson, modelId, promptVersion,
                inputTokens, outputTokens, modelRequests, ValidateProposalShape(proposalJson), null, StatusCodes.Status200OK, null);

        public static CompletionPlan Failure(string runErrorCode, int responseStatusCode, string responseErrorCode) =>
            new(false, null, null, null, null, null, null, 0, 0, 0, null,
                runErrorCode, responseStatusCode, responseErrorCode);
    }
}
