using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Endpoints;

/// <summary>
/// S49 operator-plane user account actions: deactivate/reactivate, revoke all
/// sessions and issue a once-shown reset link. Every write is one transaction
/// on the operator connection behind the operator gate, step-up proof, CSRF
/// middleware and a mandatory written reason; each change appends an operator
/// audit row, an account security event visible to the target user, and one
/// tenant audit row per tenant where the target is an active member (OD-33).
/// Operators can never be targets: they are managed only by the deployment CLI.
/// </summary>
public static class OperatorConsoleUserActionEndpoints
{
    public static IEndpointRouteBuilder MapOperatorConsoleUserActionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/operator/users/{userId:guid}/deactivate", async (
            Guid userId,
            OperatorUserActionRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
            await RunUserActionAsync(userId, request, "USER_DEACTIVATED",
                "Orphac operator deactivated this account; active sessions were signed out.",
                AccountSecurityEvents.DeactivatedByOrphac, operatorDb, clock, httpContext, ct,
                async (db, now, innerCt) =>
                {
                    int changed;
                    await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                        UPDATE identity.user_accounts
                        SET is_active = FALSE, updated_at_utc = @now, version = version + 1
                        WHERE user_id = @u AND is_active = TRUE
                        """))
                    {
                        cmd.Parameters.AddWithValue("now", now);
                        cmd.Parameters.AddWithValue("u", userId);
                        changed = await cmd.ExecuteNonQueryAsync(innerCt);
                    }

                    if (changed == 0)
                    {
                        return false;
                    }

                    await RevokeLiveSessionsAsync(db, userId, now, innerCt);
                    await RevokeLiveSetupTokensAsync(db, userId, now, innerCt);
                    return true;
                }))
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.CustomerUserActions)
        .RequireRecentAuth()
        .Produces<OperatorUserActionResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/operator/users/{userId:guid}/reactivate", async (
            Guid userId,
            OperatorUserActionRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
            await RunUserActionAsync(userId, request, "USER_REACTIVATED",
                "Orphac operator reactivated this account.",
                AccountSecurityEvents.ReactivatedByOrphac, operatorDb, clock, httpContext, ct,
                async (db, now, innerCt) =>
                {
                    int changed;
                    await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                        UPDATE identity.user_accounts
                        SET is_active = TRUE, updated_at_utc = @now, version = version + 1
                        WHERE user_id = @u AND is_active = FALSE
                        """))
                    {
                        cmd.Parameters.AddWithValue("now", now);
                        cmd.Parameters.AddWithValue("u", userId);
                        changed = await cmd.ExecuteNonQueryAsync(innerCt);
                    }

                    return changed > 0;
                }))
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.CustomerUserActions)
        .RequireRecentAuth()
        .Produces<OperatorUserActionResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/operator/users/{userId:guid}/revoke-sessions", async (
            Guid userId,
            OperatorUserActionRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await RunCountedAsync(userId, request, operatorDb, clock, httpContext, ct);
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.CustomerUserActions)
        .RequireRecentAuth()
        .Produces<OperatorRevokeSessionsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/operator/users/{userId:guid}/setup-link", async (
            Guid userId,
            OperatorUserActionRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            IConfiguration configuration,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out var sessionId))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            if (!IsValidReason(request?.Reason))
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
            }

            var now = clock.GetUtcNow();
            var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                var target = await LoadTargetAsync(db, userId, innerCt);
                if (target is null)
                {
                    return CountedOutcome.Fail("user_not_found", StatusCodes.Status404NotFound, "The requested user account does not exist.");
                }

                if (target.Value.IsOperator)
                {
                    return CountedOutcome.Fail("operator_target_forbidden", StatusCodes.Status403Forbidden, "Operator accounts are managed only by the deployment CLI.");
                }

                if (!target.Value.IsActive)
                {
                    return CountedOutcome.Fail("account_inactive", StatusCodes.Status409Conflict, "A deactivated account cannot receive a reset link. Reactivate it first.");
                }

                var (_, rawToken) = await OperatorConsoleMutationEndpoints.IssueSetupTokenAsync(db, userId, actorId, "RESET", now, innerCt);
                var link = OperatorConsoleMutationEndpoints.BuildSetupLink(configuration, rawToken);

                await InsertSecurityEventAsync(db, userId, AccountSecurityEvents.ResetLinkIssuedByOrphac, httpContext, now, innerCt);
                var payload = JsonSerializer.Serialize(new { userId });
                await OperatorConsoleMutationEndpoints.InsertOperatorAuditAsync(db, actorId, sessionId, "USER_RESET_LINK_ISSUED", null,
                    "User", userId.ToString("D"), request!.Reason.Trim(), payload, httpContext, now, innerCt);
                await InsertTenantAuditRowsAsync(db, userId, actorId, "OPERATOR_USER_RESET_LINK_ISSUED",
                    "Orphac operator issued a password reset link for this account.", payload, now, innerCt);

                return CountedOutcome.LinkResult(link);
            }, ct);

            return outcome.ErrorCode is not null
                ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Reset link failed", outcome.Message!)
                : Results.Ok(new OperatorUserSetupLinkResponse(userId, outcome.Link!));
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.CustomerUserActions)
        .RequireRecentAuth()
        .Produces<OperatorUserSetupLinkResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> RunCountedAsync(
        Guid userId,
        OperatorUserActionRequest? request,
        OperatorDb operatorDb,
        TimeProvider clock,
        HttpContext httpContext,
        CancellationToken ct)
    {
        HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
        if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out var sessionId))
        {
            return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
        }

        if (!IsValidReason(request?.Reason))
        {
            return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
        }

        var now = clock.GetUtcNow();
        var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
        {
            var target = await LoadTargetAsync(db, userId, innerCt);
            if (target is null)
            {
                return CountedOutcome.Fail("user_not_found", StatusCodes.Status404NotFound, "The requested user account does not exist.");
            }

            if (target.Value.IsOperator)
            {
                return CountedOutcome.Fail("operator_target_forbidden", StatusCodes.Status403Forbidden, "Operator accounts are managed only by the deployment CLI.");
            }

            var count = await RevokeLiveSessionsAsync(db, userId, now, innerCt);
            await InsertSecurityEventAsync(db, userId, AccountSecurityEvents.SessionsRevokedByOrphac, httpContext, now, innerCt);
            var payload = JsonSerializer.Serialize(new { userId, revokedCount = count });
            await OperatorConsoleMutationEndpoints.InsertOperatorAuditAsync(db, actorId, sessionId, "USER_SESSIONS_REVOKED", null,
                "User", userId.ToString("D"), request!.Reason.Trim(), payload, httpContext, now, innerCt);
            await InsertTenantAuditRowsAsync(db, userId, actorId, "OPERATOR_USER_SESSIONS_REVOKED",
                "Orphac operator signed this account out of all sessions.", payload, now, innerCt);

            return CountedOutcome.CountResult(count);
        }, ct);

        return outcome.ErrorCode is not null
            ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "User action failed", outcome.Message!)
            : Results.Ok(new OperatorRevokeSessionsResponse(userId, outcome.Count));
    }

    private static async Task<IResult> RunUserActionAsync(
        Guid userId,
        OperatorUserActionRequest? request,
        string eventType,
        string tenantSummary,
        string securityEventType,
        OperatorDb operatorDb,
        TimeProvider clock,
        HttpContext httpContext,
        CancellationToken ct,
        Func<AtheraDbContext, DateTimeOffset, CancellationToken, Task<bool>> apply)
    {
        HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
        if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out var sessionId))
        {
            return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
        }

        if (!IsValidReason(request?.Reason))
        {
            return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
        }

        var now = clock.GetUtcNow();
        var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
        {
            var target = await LoadTargetAsync(db, userId, innerCt);
            if (target is null)
            {
                return CountedOutcome.Fail("user_not_found", StatusCodes.Status404NotFound, "The requested user account does not exist.");
            }

            if (target.Value.IsOperator)
            {
                return CountedOutcome.Fail("operator_target_forbidden", StatusCodes.Status403Forbidden, "Operator accounts are managed only by the deployment CLI.");
            }

            var changed = await apply(db, now, innerCt);
            if (!changed)
            {
                return CountedOutcome.CountResult(-1);
            }

            await InsertSecurityEventAsync(db, userId, securityEventType, httpContext, now, innerCt);
            var payload = JsonSerializer.Serialize(new { userId });
            await OperatorConsoleMutationEndpoints.InsertOperatorAuditAsync(db, actorId, sessionId, eventType, null,
                "User", userId.ToString("D"), request!.Reason.Trim(), payload, httpContext, now, innerCt);
            await InsertTenantAuditRowsAsync(db, userId, actorId, $"OPERATOR_{eventType}", tenantSummary, payload, now, innerCt);

            return CountedOutcome.CountResult(1);
        }, ct);

        if (outcome.ErrorCode is not null)
        {
            return ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "User action failed", outcome.Message!);
        }

        return Results.Ok(new OperatorUserActionResponse(userId, outcome.Count == 1));
    }

    private sealed record CountedOutcome(string? ErrorCode, int Status, string? Message, int Count, string? Link)
    {
        public static CountedOutcome Fail(string code, int status, string message) => new(code, status, message, 0, null);
        public static CountedOutcome CountResult(int count) => new(null, 0, null, count, null);
        public static CountedOutcome LinkResult(string link) => new(null, 0, null, 0, link);
    }

    private static async Task<(bool IsActive, bool IsOperator)?> LoadTargetAsync(
        AtheraDbContext db, Guid userId, CancellationToken ct)
    {
        await using var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
            SELECT ua.is_active, operator.is_operator(u."Id")
            FROM identity.asp_net_users u
            JOIN identity.user_accounts ua ON ua.user_id = u."Id"
            WHERE u."Id" = @u
            """);
        cmd.Parameters.AddWithValue("u", userId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return (reader.GetBoolean(0), reader.GetBoolean(1));
    }

    private static async Task<int> RevokeLiveSessionsAsync(
        AtheraDbContext db, Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        await using var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
            UPDATE identity.user_sessions
            SET revoked_at = @now
            WHERE user_id = @u AND revoked_at IS NULL AND retired_at IS NULL
            """);
        cmd.Parameters.AddWithValue("now", now);
        cmd.Parameters.AddWithValue("u", userId);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task RevokeLiveSetupTokensAsync(
        AtheraDbContext db, Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        await using var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
            UPDATE identity.account_setup_tokens
            SET revoked_at_utc = @now
            WHERE user_id = @u AND used_at_utc IS NULL AND revoked_at_utc IS NULL
            """);
        cmd.Parameters.AddWithValue("now", now);
        cmd.Parameters.AddWithValue("u", userId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertSecurityEventAsync(
        AtheraDbContext db, Guid userId, string eventType,
        HttpContext httpContext, DateTimeOffset now, CancellationToken ct)
    {
        await using var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
            INSERT INTO audit.account_security_events
              (event_id, user_id, session_id, occurred_at_utc, event_type, ip, user_agent)
            VALUES
              (@id, @user, NULL, @now, @type, @ip, @ua)
            """);
        cmd.Parameters.AddWithValue("id", Guid.NewGuid());
        cmd.Parameters.AddWithValue("user", userId);
        cmd.Parameters.AddWithValue("now", now);
        cmd.Parameters.AddWithValue("type", eventType);
        var ip = httpContext.Connection.RemoteIpAddress;
        cmd.Parameters.Add(new Npgsql.NpgsqlParameter("ip", NpgsqlTypes.NpgsqlDbType.Inet) { Value = (object?)ip ?? DBNull.Value });
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();
        cmd.Parameters.AddWithValue("ua", userAgent.Length > 0 ? userAgent[..Math.Min(userAgent.Length, 256)] : (object)DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertTenantAuditRowsAsync(
        AtheraDbContext db, Guid userId, Guid actorId, string eventType,
        string summary, string payload, DateTimeOffset now, CancellationToken ct)
    {
        var tenantIds = new List<Guid>();
        await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db,
            "SELECT tenant_id FROM identity.tenant_memberships WHERE user_id = @u AND status = 'ACTIVE' ORDER BY tenant_id"))
        {
            cmd.Parameters.AddWithValue("u", userId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                tenantIds.Add(reader.GetGuid(0));
            }
        }

        var added = false;
        foreach (var tenantId in tenantIds)
        {
            Guid? lowestEntityId = null;
            await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db,
                "SELECT legal_entity_id FROM platform.legal_entities WHERE tenant_id = @t ORDER BY code LIMIT 1"))
            {
                cmd.Parameters.AddWithValue("t", tenantId);
                var value = await cmd.ExecuteScalarAsync(ct);
                if (value is Guid g)
                {
                    lowestEntityId = g;
                }
            }

            if (lowestEntityId is not { } auditEntity)
            {
                continue;
            }

            db.AuditEvents.Add(AuditEvent.Append(
                Guid.NewGuid(), tenantId, auditEntity, actorId, eventType,
                "User", userId.ToString("D"), summary, payload, now));
            added = true;
        }

        if (added)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static bool IsValidReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        return trimmed.Length is >= 1 and <= 500;
    }
}
