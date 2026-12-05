using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orphac.Athera.Modules.Assistant;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Security;

public sealed class AssistantRunMiddleware(RequestDelegate next)
{
    private const string Scheme = "AtheraRun";
    public const string TokenPayloadItemKey = "Athera.AssistantRunTokenPayload";

    public async Task InvokeAsync(HttpContext context)
    {
        var authorization = context.Request.Headers.Authorization.ToString();
        if (!authorization.StartsWith(Scheme + " ", StringComparison.Ordinal))
        {
            await next(context);
            return;
        }

        var runTokens = context.RequestServices.GetRequiredService<AssistantRunToken>();
        var protectedToken = authorization[(Scheme.Length + 1)..].Trim();
        if (protectedToken.Length == 0 || !runTokens.TryUnprotect(protectedToken, out var payload) || payload is null)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status401Unauthorized,
                "assistant_run_token_invalid",
                "Assistant run token invalid",
                "The assistant run token is invalid or expired.");
            return;
        }

        context.Items[TokenPayloadItemKey] = payload;
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, payload.ActorUserId.ToString("D"))],
            Scheme));

        var outcome = DecideInitialOutcome(context, payload);
        var endpointName = context.GetEndpoint()?.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName;
        var pathAndQuery = context.Request.Path.Value + context.Request.QueryString.Value;
        if (pathAndQuery.Length > 1000)
        {
            pathAndQuery = pathAndQuery[..1000];
        }

        var method = context.Request.Method.Length <= 8
            ? context.Request.Method
            : context.Request.Method[..8];

        var scopeExecutor = context.RequestServices.GetRequiredService<TenantScopeExecutor>();
        var db = context.RequestServices.GetRequiredService<AtheraDbContext>();
        var timeProvider = context.RequestServices.GetRequiredService<TimeProvider>();

        var logResult = await scopeExecutor.ExecuteInEntityAsync(
            payload.ActorUserId,
            payload.TenantId,
            payload.EntityId,
            PermissionCodes.AssistantUse,
            async (_, innerCt) =>
            {
                db.ChangeTracker.Clear();
                var runStatus = await db.AssistantRuns.AsNoTracking()
                    .Where(r => r.TenantId == payload.TenantId
                        && r.LegalEntityId == payload.EntityId
                        && r.RunId == payload.RunId
                        && r.ActorUserId == payload.ActorUserId)
                    .Select(r => r.Status)
                    .SingleOrDefaultAsync(innerCt);

                if (runStatus is null)
                {
                    return new RunGateState(false, outcome);
                }

                if (runStatus != AssistantRunStatuses.Running)
                {
                    outcome = AssistantReadOutcomes.DeniedRunState;
                }

                db.AssistantRunReads.Add(AssistantRunRead.Create(
                    payload.TenantId,
                    payload.EntityId,
                    Guid.NewGuid(),
                    payload.RunId,
                    payload.ActorUserId,
                    method,
                    endpointName,
                    pathAndQuery,
                    outcome,
                    timeProvider.GetUtcNow()));
                try
                {
                    await db.SaveChangesAsync(innerCt);
                }
                finally
                {
                    db.ChangeTracker.Clear();
                }

                return new RunGateState(true, outcome);
            },
            context.RequestAborted);

        if (!logResult.IsAllowed)
        {
            db.ChangeTracker.Clear();
            await WriteProblemAsync(
                context,
                StatusCodes.Status403Forbidden,
                "assistant_read_not_permitted",
                "Assistant read not permitted",
                "This assistant run cannot read the requested resource.");
            return;
        }

        var gateState = logResult.Value!;
        outcome = gateState.Outcome;
        if (!gateState.RunFound || outcome != AssistantReadOutcomes.Allowed)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status403Forbidden,
                "assistant_read_not_permitted",
                "Assistant read not permitted",
                "This assistant run cannot read the requested resource.");
            return;
        }

        await next(context);
    }

    private sealed record RunGateState(bool RunFound, string Outcome);

    private static string DecideInitialOutcome(HttpContext context, AssistantRunTokenPayload payload)
    {
        if (!HttpMethods.IsGet(context.Request.Method))
        {
            return AssistantReadOutcomes.DeniedMethod;
        }

        var tenantMatches = context.Request.RouteValues.TryGetValue("tenantId", out var tenantRaw)
            && Guid.TryParse(Convert.ToString(tenantRaw), out var tenantId)
            && tenantId == payload.TenantId;
        var entityMatches = context.Request.RouteValues.TryGetValue("entityId", out var entityRaw)
            && Guid.TryParse(Convert.ToString(entityRaw), out var entityId)
            && entityId == payload.EntityId;
        if (!tenantMatches || !entityMatches)
        {
            return AssistantReadOutcomes.DeniedScope;
        }

        var endpointName = context.GetEndpoint()?.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName;
        return AssistantReadableEndpoints.Contains(endpointName)
            ? AssistantReadOutcomes.Allowed
            : AssistantReadOutcomes.DeniedEndpoint;
    }

    private static Task WriteProblemAsync(HttpContext context, int statusCode, string errorCode, string title, string detail)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        context.Response.Headers.CacheControl = "no-store, no-cache, private";
        return context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Extensions =
            {
                ["errorCode"] = errorCode,
                ["traceId"] = context.TraceIdentifier
            }
        });
    }
}
