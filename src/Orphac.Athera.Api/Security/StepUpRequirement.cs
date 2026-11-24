using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Endpoint filter demanding recent step-up proof on the current validated
/// session row. Returns 403 step_up_required before the handler mutates
/// anything; it complements RBAC, CSRF and four-eyes, never replaces them.
/// </summary>
public static class StepUpRequirement
{
    public static RouteHandlerBuilder RequireRecentAuth(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter(RequireRecentAuthAsync);

    public static bool TryGetValidatedSession(HttpContext httpContext, out Guid userId, out Guid sessionId)
    {
        userId = Guid.Empty;
        sessionId = Guid.Empty;
        if (!AtheraSession.TryGet(httpContext, out var sessionUserId, out var sid))
        {
            return false;
        }

        var principalUserId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(principalUserId, out var principalId) || principalId != sessionUserId)
        {
            return false;
        }

        userId = sessionUserId;
        sessionId = sid;
        return true;
    }

    /// <summary>
    /// The server-validated session id for the current request, only when it
    /// belongs to the acting user. Never reads identifiers from the request.
    /// </summary>
    public static Guid? TrustedSessionId(HttpContext httpContext, Guid actorUserId)
        => AtheraSession.TryGet(httpContext, out var sessionUserId, out var sid)
            && sessionUserId == actorUserId
            ? sid
            : null;

    private static async ValueTask<object?> RequireRecentAuthAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (!TryGetValidatedSession(httpContext, out var userId, out var sessionId))
        {
            return StepUpRequired(httpContext);
        }

        var db = httpContext.RequestServices.GetRequiredService<AtheraDbContext>();
        var now = httpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        var elevated = await ActorScope.InActorScopeAsync(db, userId, async ct =>
            await db.UserSessions.AsNoTracking().AnyAsync(
                s => s.SessionId == sessionId
                    && s.UserId == userId
                    && s.RevokedAt == null
                    && s.RetiredAt == null
                    && s.IdleExpiry > now
                    && s.AbsoluteExpiry > now
                    && s.SudoUntil != null
                    && s.SudoUntil > now,
                ct),
            CancellationToken.None);

        if (!elevated)
        {
            return StepUpRequired(httpContext);
        }

        return await next(context);
    }

    private static IResult StepUpRequired(HttpContext httpContext)
        => ProblemResults.Create(
            httpContext,
            StatusCodes.Status403Forbidden,
            "step_up_required",
            "Step-up authentication required",
            "This action requires recent authentication proof. Complete step-up and retry the request.");
}
