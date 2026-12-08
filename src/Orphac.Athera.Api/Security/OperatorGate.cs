using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Endpoints;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Server-side gate for the internal operator plane. It validates the durable
/// session, active account, active operator roster row and second-factor
/// evidence before any operator query runs.
/// </summary>
public static class OperatorGate
{
    public static RouteHandlerBuilder RequireOperator(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter(RequireOperatorAsync);

    private static async ValueTask<object?> RequireOperatorAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var sessionId))
        {
            return Forbidden(httpContext);
        }

        var db = httpContext.RequestServices.GetRequiredService<AtheraDbContext>();
        var now = httpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        var gate = await ActorScope.InActorScopeAsync<(bool ActiveOperator, bool HasMfa)>(db, userId, async ct =>
        {
            var accountActive = await db.UserAccounts.AsNoTracking()
                .AnyAsync(u => u.UserId == userId && u.IsActive, ct);
            if (!accountActive)
            {
                return (ActiveOperator: false, HasMfa: false);
            }

            var operatorStatus = await db.Database
                .SqlQuery<string>($"""
                    SELECT status AS "Value"
                    FROM operator.operators
                    WHERE user_id = {userId}
                    """)
                .SingleOrDefaultAsync(ct);
            var activeOperator = operatorStatus == "ACTIVE";
            var hasMfa = await db.UserSessions.AsNoTracking()
                .Where(s => s.SessionId == sessionId
                    && s.UserId == userId
                    && s.RevokedAt == null
                    && s.RetiredAt == null
                    && s.IdleExpiry > now
                    && s.AbsoluteExpiry > now)
                .Select(s => s.Amr.Contains("mfa"))
                .SingleOrDefaultAsync(ct);
            return (activeOperator, hasMfa);
        }, CancellationToken.None);

        if (!gate.ActiveOperator)
        {
            return Forbidden(httpContext);
        }

        // S51 access-proxy binding: when the assertion is configured the gate middleware
        // always leaves a non-empty email item; a missing item here is itself a mismatch.
        var accessOptions = httpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Options.IOptions<OperatorAccessOptions>>().Value;
        if (accessOptions.ProxyAssertion.IsComplete)
        {
            var accountEmail = await ActorScope.InActorScopeAsync<string?>(db, userId, async ct =>
                await db.Database
                    .SqlQuery<string?>($"""
                        SELECT u."Email" AS "Value"
                        FROM identity.asp_net_users u
                        WHERE u."Id" = {userId}
                        """)
                    .SingleOrDefaultAsync(ct),
                CancellationToken.None);
            if (httpContext.Items[OperatorAccessGate.AssertedEmailItemKey] is not string assertedEmail
                || !string.Equals(assertedEmail, accountEmail, StringComparison.OrdinalIgnoreCase))
            {
                return Forbidden(httpContext);
            }
        }

        if (!gate.HasMfa)
        {
            return ProblemResults.Create(
                httpContext,
                StatusCodes.Status403Forbidden,
                "operator_mfa_required",
                "Multi-factor authentication required",
                "Operator access requires a session authenticated with a second factor.");
        }

        return await next(context);
    }

    /// <summary>
    /// S50 role enforcement for operator mutations. Runs after RequireOperator and
    /// reads the actor's roster role; a missing or unlisted role fails closed with
    /// 403 operator_role_forbidden. The database enforces the escalation-critical
    /// surface (roster and promotion); this filter covers the application-level
    /// Sales/Support split recorded in the ADR.
    /// </summary>
    public static RouteHandlerBuilder RequireOperatorRole(this RouteHandlerBuilder builder, params string[] roles)
        => builder.AddEndpointFilter(async (context, next) =>
        {
            var httpContext = context.HttpContext;
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out _))
            {
                return Forbidden(httpContext);
            }

            var db = httpContext.RequestServices.GetRequiredService<AtheraDbContext>();
            var role = await ActorScope.InActorScopeAsync<string?>(db, userId, async ct =>
                await db.Database
                    .SqlQuery<string?>($"""
                        SELECT role AS "Value"
                        FROM operator.operators
                        WHERE user_id = {userId} AND status = 'ACTIVE'
                        """)
                    .SingleOrDefaultAsync(ct),
                CancellationToken.None);

            if (role is null || !roles.Contains(role, StringComparer.Ordinal))
            {
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status403Forbidden,
                    "operator_role_forbidden",
                    "Operator role required",
                    "Your operator role does not allow this action.");
            }

            return await next(context);
        });

    private static IResult Forbidden(HttpContext httpContext) =>
        EndpointSupport.Forbidden(
            httpContext,
            "operator_forbidden",
            "The signed-in account is not an active Orphac operator.");
}
