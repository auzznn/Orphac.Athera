using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Endpoints;

/// <summary>
/// S50 operator team management: roster read (all roles), and super-admin-only
/// mutations — create operator, change role, disable/enable, resend setup link
/// and the two-person super-admin promotion flow. Every roster write takes the
/// operator-roster advisory lock, checks optimistic concurrency and writes one
/// operator audit event in a single transaction. The database trigger on
/// operator.operators backs the promotion rule even if an endpoint is wrong.
/// </summary>
public static class OperatorTeamEndpoints
{
    private static readonly TimeSpan SuperAdminRequestLifetime = TimeSpan.FromDays(7);

    public static IEndpointRouteBuilder MapOperatorTeamEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/operator/operators", async (
            OperatorDb operatorDb,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out _))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            var result = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                var items = new List<OperatorRosterItem>();
                await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                    SELECT o.user_id, o.display_name, COALESCE(u."Email", ''), o.role, o.status,
                           u."TwoFactorEnabled", ua.last_signed_in_at_utc, o.created_at_utc, o.created_by, o.version
                    FROM operator.operators o
                    JOIN identity.asp_net_users u ON u."Id" = o.user_id
                    JOIN identity.user_accounts ua ON ua.user_id = o.user_id
                    ORDER BY o.display_name
                    """))
                {
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        items.Add(new OperatorRosterItem(
                            reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
                            reader.GetBoolean(5), reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                            reader.GetDateTime(7), reader.GetString(8), reader.GetInt64(9)));
                    }
                }

                var pending = new List<SuperAdminRequestItem>();
                await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                    SELECT r.request_id, r.target_user_id, t.display_name, r.requested_by_user_id, b.display_name,
                           r.reason, r.created_at_utc, r.expires_at_utc
                    FROM operator.super_admin_requests r
                    JOIN operator.operators t ON t.user_id = r.target_user_id
                    JOIN operator.operators b ON b.user_id = r.requested_by_user_id
                    WHERE r.status = 'PENDING' AND r.expires_at_utc > now()
                    ORDER BY r.created_at_utc
                    """))
                {
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        pending.Add(new SuperAdminRequestItem(
                            reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.GetGuid(3), reader.GetString(4),
                            reader.GetString(5), reader.GetDateTime(6), reader.GetDateTime(7)));
                    }
                }

                return new OperatorRosterResponse(items, pending);
            }, ct);

            return Results.Ok(result);
        })
        .RequireAuthorization()
        .RequireOperator()
        .WithName("ListOperatorOperators")
        .Produces<OperatorRosterResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapPost("/api/operator/operators", async (
            CreateOperatorRequest? request,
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

            var validationError = ValidateCreateRequest(request);
            if (validationError is not null)
            {
                return EndpointSupport.BadRequest(httpContext, "validation_error", validationError);
            }

            var now = clock.GetUtcNow();
            var normalizedEmail = request!.Email.Trim().ToUpperInvariant();
            try
            {
                var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
                {
                    await TakeRosterLockAsync(db, innerCt);
                    await using (var exists = OperatorConsoleMutationEndpoints.CreateCommand(db,
                        "SELECT 1 FROM identity.asp_net_users WHERE \"NormalizedEmail\" = @em"))
                    {
                        exists.Parameters.AddWithValue("em", normalizedEmail);
                        if (await exists.ExecuteScalarAsync(innerCt) is not null)
                        {
                            return Outcome.Fail("account_exists", StatusCodes.Status409Conflict, "That email already has an account. Operators are always new, dedicated accounts.");
                        }
                    }

                    var userId = Guid.NewGuid();
                    await OperatorConsoleMutationEndpoints.InsertPasswordlessUserAsync(db, userId, normalizedEmail, request.Email, now, innerCt);
                    db.UserAccounts.Add(UserAccount.Create(userId, request.DisplayName.Trim(), SupportedLocales.Indonesian, now));
                    await db.SaveChangesAsync(innerCt);

                    await using (var insert = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                        INSERT INTO operator.operators (user_id, display_name, role, status, created_at_utc, created_by, disabled_at_utc, version)
                        VALUES (@id, @name, @role, 'ACTIVE', @now, 'console', NULL, 1)
                        """))
                    {
                        insert.Parameters.AddWithValue("id", userId);
                        insert.Parameters.AddWithValue("name", request.DisplayName.Trim());
                        insert.Parameters.AddWithValue("role", request.Role.Trim().ToUpperInvariant());
                        insert.Parameters.AddWithValue("now", now);
                        await insert.ExecuteNonQueryAsync(innerCt);
                    }

                    var (_, rawToken) = await OperatorConsoleMutationEndpoints.IssueSetupTokenAsync(db, userId, actorId, "SETUP", now, innerCt);
                    var expiresAt = now.AddHours(72);

                    var payload = JsonSerializer.Serialize(new { email = normalizedEmail, role = request.Role.Trim().ToUpperInvariant() });
                    await OperatorConsoleMutationEndpoints.InsertOperatorAuditAsync(db, actorId, sessionId, "OPERATOR_CREATED", null,
                        "Operator", userId.ToString("D"), request.Reason.Trim(), payload, httpContext, now, innerCt);

                    return Outcome.Ok(new CreateOperatorResponse(userId, OperatorConsoleMutationEndpoints.BuildSetupLink(configuration, rawToken, forOperator: true), expiresAt));
                }, ct);

                return outcome.ErrorCode is not null
                    ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Operator creation failed", outcome.Message!)
                    : Results.Created($"/api/operator/operators/{((CreateOperatorResponse)outcome.Response!).UserId}", outcome.Response);
            }
            catch (Exception ex) when (IsUniqueViolation(ex, "UserNameIndex"))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict,
                    "account_exists", "Operator creation failed", "That email already has an account. Operators are always new, dedicated accounts.");
            }
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("CreateOperator")
        .Produces<CreateOperatorResponse>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/operators/{userId:guid}/role", async (
            Guid userId,
            ChangeOperatorRoleRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (request is null || !IsValidReason(request.Reason))
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
            }

            var newRole = request.Role?.Trim().ToUpperInvariant() ?? string.Empty;
            if (newRole == "SUPER_ADMIN")
            {
                return EndpointSupport.BadRequest(httpContext, "validation_error", "Promotion to super admin needs an approved promotion request.");
            }

            if (newRole is not ("SALES" or "SUPPORT"))
            {
                return EndpointSupport.BadRequest(httpContext, "validation_error", "Role must be SALES or SUPPORT.");
            }

            return await RunRosterWriteAsync(userId, request.Reason, operatorDb, clock, httpContext, ct,
                "OPERATOR_ROLE_CHANGED", async (db, target, now, innerCt) =>
                {
                    if (target.Role == "SUPER_ADMIN" && target.Status == "ACTIVE" && await CountActiveSuperAdminsAsync(db, innerCt) <= 1)
                    {
                        return Outcome.Fail("last_super_admin", StatusCodes.Status409Conflict, "The last active super admin cannot be demoted. Create or promote another super admin first.");
                    }

                    int changed;
                    await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                        UPDATE operator.operators
                        SET role = @role, version = version + 1
                        WHERE user_id = @u AND version = @version
                        """))
                    {
                        cmd.Parameters.AddWithValue("role", newRole);
                        cmd.Parameters.AddWithValue("u", userId);
                        cmd.Parameters.AddWithValue("version", request.ExpectedVersion);
                        changed = await cmd.ExecuteNonQueryAsync(innerCt);
                    }

                    return changed == 0
                        ? Outcome.Fail("concurrency_conflict", StatusCodes.Status409Conflict, "This operator row changed since it was loaded. Reload and try again.")
                        : Outcome.Ok(new OperatorActionDoneResponse(userId, true));
                });
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("ChangeOperatorRole")
        .Produces<OperatorActionDoneResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/operators/{userId:guid}/disable", async (
            Guid userId,
            OperatorStateChangeRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (request is null || !IsValidReason(request.Reason))
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
            }

            return await RunRosterWriteAsync(userId, request.Reason, operatorDb, clock, httpContext, ct,
                "OPERATOR_DISABLED", async (db, target, now, innerCt) =>
                {
                    if (target.Status == "DISABLED")
                    {
                        return Outcome.Ok(new OperatorActionDoneResponse(userId, false));
                    }

                    if (target.Role == "SUPER_ADMIN" && await CountActiveSuperAdminsAsync(db, innerCt) <= 1)
                    {
                        return Outcome.Fail("last_super_admin", StatusCodes.Status409Conflict, "The last active super admin cannot be disabled. Create or promote another super admin first.");
                    }

                    int changed;
                    await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                        UPDATE operator.operators
                        SET status = 'DISABLED', disabled_at_utc = @now, version = version + 1
                        WHERE user_id = @u AND version = @version AND status = 'ACTIVE'
                        """))
                    {
                        cmd.Parameters.AddWithValue("now", now);
                        cmd.Parameters.AddWithValue("u", userId);
                        cmd.Parameters.AddWithValue("version", request.ExpectedVersion);
                        changed = await cmd.ExecuteNonQueryAsync(innerCt);
                    }

                    if (changed == 0)
                    {
                        return Outcome.Fail("concurrency_conflict", StatusCodes.Status409Conflict, "This operator row changed since it was loaded. Reload and try again.");
                    }

                    await RevokeLiveSessionsAsync(db, userId, now, innerCt);
                    await RevokeLiveSetupTokensAsync(db, userId, now, innerCt);
                    return Outcome.Ok(new OperatorActionDoneResponse(userId, true));
                });
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("DisableOperator")
        .Produces<OperatorActionDoneResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/operators/{userId:guid}/enable", async (
            Guid userId,
            OperatorStateChangeRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (request is null || !IsValidReason(request.Reason))
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
            }

            return await RunRosterWriteAsync(userId, request.Reason, operatorDb, clock, httpContext, ct,
                "OPERATOR_ENABLED", async (db, target, now, innerCt) =>
                {
                    if (target.Status == "ACTIVE")
                    {
                        return Outcome.Ok(new OperatorActionDoneResponse(userId, false));
                    }

                    if (target.Role == "SUPER_ADMIN")
                    {
                        return Outcome.Fail("super_admin_approval_required", StatusCodes.Status409Conflict, "Re-enabling a super admin counts as a promotion and needs a second super admin's approval. Use a promotion request.");
                    }

                    int changed;
                    await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                        UPDATE operator.operators
                        SET status = 'ACTIVE', disabled_at_utc = NULL, version = version + 1
                        WHERE user_id = @u AND version = @version AND status = 'DISABLED'
                        """))
                    {
                        cmd.Parameters.AddWithValue("u", userId);
                        cmd.Parameters.AddWithValue("version", request.ExpectedVersion);
                        changed = await cmd.ExecuteNonQueryAsync(innerCt);
                    }

                    return changed == 0
                        ? Outcome.Fail("concurrency_conflict", StatusCodes.Status409Conflict, "This operator row changed since it was loaded. Reload and try again.")
                        : Outcome.Ok(new OperatorActionDoneResponse(userId, true));
                });
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("EnableOperator")
        .Produces<OperatorActionDoneResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/operators/{userId:guid}/setup-link", async (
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

            if (request is null || !IsValidReason(request.Reason))
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
            }

            var now = clock.GetUtcNow();
            var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                await TakeRosterLockAsync(db, innerCt);
                var target = await LoadRosterRowAsync(db, userId, innerCt);
                if (target is null)
                {
                    return Outcome.Fail("operator_not_found", StatusCodes.Status404NotFound, "That operator does not exist.");
                }

                if (target.Status == "DISABLED")
                {
                    return Outcome.Fail("account_inactive", StatusCodes.Status409Conflict, "A disabled operator cannot receive a setup link. Enable the account first.");
                }

                var (_, rawToken) = await OperatorConsoleMutationEndpoints.IssueSetupTokenAsync(db, userId, actorId, "SETUP", now, innerCt);
                var expiresAt = now.AddHours(72);
                var payload = JsonSerializer.Serialize(new { userId });
                await OperatorConsoleMutationEndpoints.InsertOperatorAuditAsync(db, actorId, sessionId, "OPERATOR_SETUP_LINK_ISSUED", null,
                    "Operator", userId.ToString("D"), request.Reason.Trim(), payload, httpContext, now, innerCt);

                return Outcome.Ok(new OperatorSetupLinkResponse(userId, OperatorConsoleMutationEndpoints.BuildSetupLink(configuration, rawToken, forOperator: true), expiresAt));
            }, ct);

            return outcome.ErrorCode is not null
                ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Setup link failed", outcome.Message!)
                : Results.Ok(outcome.Response);
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("IssueOperatorSetupLink")
        .Produces<OperatorSetupLinkResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/operators/{userId:guid}/super-admin-requests", async (
            Guid userId,
            CreateSuperAdminRequestRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out var sessionId))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            if (request is null || !IsValidReason(request.Reason))
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
            }

            if (userId == actorId)
            {
                return EndpointSupport.Forbidden(httpContext, "operator_self_action_forbidden", "You cannot request your own promotion.");
            }

            var now = clock.GetUtcNow();
            try
            {
                var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
                {
                    await TakeRosterLockAsync(db, innerCt);
                    var target = await LoadRosterRowAsync(db, userId, innerCt);
                    if (target is null)
                    {
                        return Outcome.Fail("operator_not_found", StatusCodes.Status404NotFound, "That operator does not exist.");
                    }

                    if (target.Role == "SUPER_ADMIN" && target.Status == "ACTIVE")
                    {
                        return Outcome.Fail("validation_error", StatusCodes.Status400BadRequest, "That operator is already an active super admin.");
                    }

                    await using (var expire = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                        UPDATE operator.super_admin_requests
                        SET status = 'EXPIRED', decided_at_utc = now(), version = version + 1
                        WHERE target_user_id = @t AND status = 'PENDING' AND expires_at_utc <= now()
                        """))
                    {
                        expire.Parameters.AddWithValue("t", userId);
                        await expire.ExecuteNonQueryAsync(innerCt);
                    }

                    var requestId = Guid.NewGuid();
                    await using (var insert = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                        INSERT INTO operator.super_admin_requests
                          (request_id, target_user_id, requested_by_user_id, reason, status, created_at_utc, expires_at_utc, decided_by_user_id, decided_at_utc, decision_reason, version)
                        VALUES
                          (@id, @target, @requester, @reason, 'PENDING', @now, @expires, NULL, NULL, NULL, 1)
                        """))
                    {
                        insert.Parameters.AddWithValue("id", requestId);
                        insert.Parameters.AddWithValue("target", userId);
                        insert.Parameters.AddWithValue("requester", actorId);
                        insert.Parameters.AddWithValue("reason", request.Reason.Trim());
                        insert.Parameters.AddWithValue("now", now);
                        insert.Parameters.AddWithValue("expires", now.Add(SuperAdminRequestLifetime));
                        await insert.ExecuteNonQueryAsync(innerCt);
                    }

                    var payload = JsonSerializer.Serialize(new { userId, requestId });
                    await OperatorConsoleMutationEndpoints.InsertOperatorAuditAsync(db, actorId, sessionId, "SUPER_ADMIN_REQUESTED", null,
                        "Operator", userId.ToString("D"), request.Reason.Trim(), payload, httpContext, now, innerCt);

                    return Outcome.Ok(new CreateSuperAdminRequestResponse(requestId));
                }, ct);

                return outcome.ErrorCode is not null
                    ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Promotion request failed", outcome.Message!)
                    : Results.Created($"/api/operator/super-admin-requests/{((CreateSuperAdminRequestResponse)outcome.Response!).RequestId}", outcome.Response);
            }
            catch (Exception ex) when (IsUniqueViolation(ex, "uq_super_admin_requests_pending_target"))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict,
                    "request_already_pending", "Promotion request failed", "A pending promotion request already exists for that operator.");
            }
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("CreateSuperAdminRequest")
        .Produces<CreateSuperAdminRequestResponse>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/super-admin-requests/{requestId:guid}/approve", async (
            Guid requestId,
            DecideSuperAdminRequestRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
            await DecideRequestAsync(requestId, request, "APPROVED", "SUPER_ADMIN_APPROVED", operatorDb, clock, httpContext, ct))
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("ApproveSuperAdminRequest")
        .Produces<OperatorActionDoneResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/super-admin-requests/{requestId:guid}/reject", async (
            Guid requestId,
            DecideSuperAdminRequestRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
            await DecideRequestAsync(requestId, request, "REJECTED", "SUPER_ADMIN_REJECTED", operatorDb, clock, httpContext, ct))
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("RejectSuperAdminRequest")
        .Produces<OperatorActionDoneResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/super-admin-requests/{requestId:guid}/cancel", async (
            Guid requestId,
            DecideSuperAdminRequestRequest? request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
            await DecideRequestAsync(requestId, request, "CANCELLED", "SUPER_ADMIN_CANCELLED", operatorDb, clock, httpContext, ct))
        .RequireAuthorization()
        .RequireOperator()
        .RequireOperatorRole(OperatorRoles.TeamManagement)
        .RequireRecentAuth()
        .WithName("CancelSuperAdminRequest")
        .Produces<OperatorActionDoneResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        return app;
    }

    private sealed record Outcome(string? ErrorCode, int Status, string? Message, object? Response)
    {
        public static Outcome Fail(string code, int status, string message) => new(code, status, message, null);
        public static Outcome Ok(object response) => new(null, 0, null, response);
    }

    private sealed record RosterRow(string Role, string Status, long Version);

    private static async Task<IResult> RunRosterWriteAsync(
        Guid userId,
        string reason,
        OperatorDb operatorDb,
        TimeProvider clock,
        HttpContext httpContext,
        CancellationToken ct,
        string eventType,
        Func<AtheraDbContext, RosterRow, DateTimeOffset, CancellationToken, Task<Outcome>> apply)
    {
        HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
        if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out var sessionId))
        {
            return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
        }

        if (userId == actorId)
        {
            return EndpointSupport.Forbidden(httpContext, "operator_self_action_forbidden", "You cannot change your own operator account.");
        }

        var now = clock.GetUtcNow();
        var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
        {
            await TakeRosterLockAsync(db, innerCt);
            var target = await LoadRosterRowAsync(db, userId, innerCt);
            if (target is null)
            {
                return Outcome.Fail("operator_not_found", StatusCodes.Status404NotFound, "That operator does not exist.");
            }

            var result = await apply(db, target, now, innerCt);
            if (result.ErrorCode is not null)
            {
                return result;
            }

            if (((OperatorActionDoneResponse)result.Response!).Changed)
            {
                var payload = JsonSerializer.Serialize(new { userId });
                await OperatorConsoleMutationEndpoints.InsertOperatorAuditAsync(db, actorId, sessionId, eventType, null,
                    "Operator", userId.ToString("D"), reason.Trim(), payload, httpContext, now, innerCt);
            }

            return result;
        }, ct);

        return outcome.ErrorCode is not null
            ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Operator change failed", outcome.Message!)
            : Results.Ok(outcome.Response);
    }

    private static async Task<IResult> DecideRequestAsync(
        Guid requestId,
        DecideSuperAdminRequestRequest? request,
        string decision,
        string eventType,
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

        if (request is null || !IsValidReason(request.Reason))
        {
            return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
        }

        var now = clock.GetUtcNow();
        var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
        {
            await TakeRosterLockAsync(db, innerCt);

            Guid targetId = Guid.Empty;
            Guid requesterId = Guid.Empty;
            string? status = null;
            DateTimeOffset expiresAt = default;
            await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db,
                "SELECT target_user_id, requested_by_user_id, status, expires_at_utc FROM operator.super_admin_requests WHERE request_id = @id"))
            {
                cmd.Parameters.AddWithValue("id", requestId);
                await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                if (await reader.ReadAsync(innerCt))
                {
                    targetId = reader.GetGuid(0);
                    requesterId = reader.GetGuid(1);
                    status = reader.GetString(2);
                    expiresAt = reader.GetDateTime(3);
                }
            }

            if (status is null)
            {
                return Outcome.Fail("request_not_found", StatusCodes.Status404NotFound, "That promotion request does not exist.");
            }

            if (decision == "APPROVED" && (requesterId == actorId || targetId == actorId))
            {
                return Outcome.Fail("operator_self_action_forbidden", StatusCodes.Status403Forbidden, "A promotion must be approved by a second super admin who is neither the requester nor the target.");
            }

            if (decision == "CANCELLED" && requesterId != actorId)
            {
                return Outcome.Fail("operator_self_action_forbidden", StatusCodes.Status403Forbidden, "Only the requester can cancel a promotion request.");
            }

            // Claim-first: exactly one concurrent decision wins; expiry is part of the claim.
            int claimed;
            await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                UPDATE operator.super_admin_requests
                SET status = @decision, decided_by_user_id = @actor, decided_at_utc = now(), decision_reason = @reason, version = version + 1
                WHERE request_id = @id AND status = 'PENDING' AND expires_at_utc > now()
                """))
            {
                cmd.Parameters.AddWithValue("decision", decision);
                cmd.Parameters.AddWithValue("actor", actorId);
                cmd.Parameters.AddWithValue("reason", request.Reason.Trim());
                cmd.Parameters.AddWithValue("id", requestId);
                claimed = await cmd.ExecuteNonQueryAsync(innerCt);
            }

            if (claimed == 0)
            {
                return Outcome.Fail("request_not_pending", StatusCodes.Status409Conflict, "That promotion request is already decided or has expired.");
            }

            if (decision == "APPROVED")
            {
                await using var promote = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                    UPDATE operator.operators
                    SET role = 'SUPER_ADMIN', status = 'ACTIVE', disabled_at_utc = NULL, version = version + 1
                    WHERE user_id = @target
                    """);
                promote.Parameters.AddWithValue("target", targetId);
                await promote.ExecuteNonQueryAsync(innerCt);
            }

            var payload = JsonSerializer.Serialize(new { requestId, targetUserId = targetId });
            await OperatorConsoleMutationEndpoints.InsertOperatorAuditAsync(db, actorId, sessionId, eventType, null,
                "Operator", targetId.ToString("D"), request.Reason.Trim(), payload, httpContext, now, innerCt);

            return Outcome.Ok(new OperatorActionDoneResponse(targetId, true));
        }, ct);

        return outcome.ErrorCode is not null
            ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Promotion decision failed", outcome.Message!)
            : Results.Ok(outcome.Response);
    }

    private static async Task TakeRosterLockAsync(AtheraDbContext db, CancellationToken ct)
    {
        await using var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db,
            "SELECT pg_advisory_xact_lock(hashtextextended('operator-roster', 0))");
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task<RosterRow?> LoadRosterRowAsync(AtheraDbContext db, Guid userId, CancellationToken ct)
    {
        await using var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db,
            "SELECT role, status, version FROM operator.operators WHERE user_id = @u");
        cmd.Parameters.AddWithValue("u", userId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return new RosterRow(reader.GetString(0), reader.GetString(1), reader.GetInt64(2));
    }

    private static async Task<int> CountActiveSuperAdminsAsync(AtheraDbContext db, CancellationToken ct)
    {
        await using var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db,
            "SELECT count(*)::int FROM operator.operators WHERE role = 'SUPER_ADMIN' AND status = 'ACTIVE'");
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    private static async Task RevokeLiveSessionsAsync(AtheraDbContext db, Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        await using var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
            UPDATE identity.user_sessions
            SET revoked_at = @now
            WHERE user_id = @u AND revoked_at IS NULL AND retired_at IS NULL
            """);
        cmd.Parameters.AddWithValue("now", now);
        cmd.Parameters.AddWithValue("u", userId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task RevokeLiveSetupTokensAsync(AtheraDbContext db, Guid userId, DateTimeOffset now, CancellationToken ct)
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

    private static string? ValidateCreateRequest(CreateOperatorRequest? request)
    {
        if (request is null)
        {
            return "A request body is required.";
        }

        if (!IsValidReason(request.Reason))
        {
            return "A written reason of 1–500 characters is required.";
        }

        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@') || request.Email.Length > 320)
        {
            return "A valid email is required.";
        }

        if (string.IsNullOrWhiteSpace(request.DisplayName) || request.DisplayName.Trim().Length > 160)
        {
            return "A display name of 1–160 characters is required.";
        }

        var role = request.Role?.Trim().ToUpperInvariant() ?? string.Empty;
        if (role == "SUPER_ADMIN")
        {
            return "Super admin is never granted on creation; it is reachable only through an approved promotion.";
        }

        if (role is not ("SALES" or "SUPPORT"))
        {
            return "Role must be SALES or SUPPORT.";
        }

        return null;
    }

    private static bool IsValidReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        return trimmed.Length is >= 1 and <= 500;
    }

    private static bool IsUniqueViolation(Exception exception, string constraintName)
    {
        var postgres = exception as PostgresException
            ?? (exception as DbUpdateException)?.InnerException as PostgresException;
        return postgres?.SqlState == PostgresErrorCodes.UniqueViolation
            && postgres.ConstraintName == constraintName;
    }
}
