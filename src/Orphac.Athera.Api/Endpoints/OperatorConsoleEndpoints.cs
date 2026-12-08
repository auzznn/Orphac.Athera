using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static class OperatorConsoleEndpoints
{
    public static IEndpointRouteBuilder MapOperatorConsoleEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/operator/partners", async (
            string? search,
            string? status,
            string? subscription,
            int? page,
            int? pageSize,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out _))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            var paging = NormalizePaging(page, pageSize);
            var normalizedStatus = NormalizeStatus(status);
            if (normalizedStatus is null)
            {
                return EndpointSupport.BadRequest(httpContext, "invalid_status", "Status must be ACTIVE, SUSPENDED or ARCHIVED.");
            }

            var subscriptionFilter = NormalizeSubscriptionFilter(subscription);
            if (subscriptionFilter is null)
            {
                return EndpointSupport.BadRequest(httpContext, "invalid_subscription_filter", "Subscription must be none, trial, active, overdue or cancelled.");
            }

            var jakartaToday = JakartaToday(clock);
            var result = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                const string where = """
                    WHERE (@search = '' OR t.code ILIKE '%' || @search || '%' OR t.name ILIKE '%' || @search || '%')
                      AND (@status = '' OR t.status = @status)
                      AND (@sub = ''
                        OR (@sub = 'none' AND s.tenant_id IS NULL)
                        OR (@sub = 'trial' AND s.status = 'TRIAL')
                        OR (@sub = 'active' AND s.status = 'ACTIVE')
                        OR (@sub = 'cancelled' AND s.status = 'CANCELLED')
                        OR (@sub = 'overdue' AND s.status = 'ACTIVE' AND s.paid_through IS NOT NULL AND s.paid_through < @today))
                    """;
                int total;
                await using (var countCmd = CreateCommand(db, $"""
                    SELECT count(*)::int
                    FROM platform.tenants t
                    LEFT JOIN ({LatestTermsSql}) s ON s.tenant_id = t.tenant_id
                    {where}
                    """))
                {
                    AddDirectoryParameters(countCmd, normalizedStatus, search);
                    AddSubscriptionParameters(countCmd, subscriptionFilter, jakartaToday);
                    total = Convert.ToInt32(await countCmd.ExecuteScalarAsync(innerCt));
                }

                var rows = new List<OperatorPartnerListItem>();
                await using (var cmd = CreateCommand(db, $"""
                    SELECT t.tenant_id, t.code, t.name, t.status, t.created_at_utc,
                           count(DISTINCT le.legal_entity_id)::int AS entity_count,
                           count(DISTINCT tm.user_id) FILTER (WHERE tm.status = 'ACTIVE')::int AS seats_used,
                           max(ua.last_signed_in_at_utc) AS last_signin,
                           s.version, s.plan_name, s.status, s.billing_cycle, s.price_amount, s.currency_code,
                           s.seat_limit, s.starts_on, s.paid_through
                    FROM platform.tenants t
                    LEFT JOIN ({LatestTermsSql}) s ON s.tenant_id = t.tenant_id
                    LEFT JOIN platform.legal_entities le ON le.tenant_id = t.tenant_id
                    LEFT JOIN identity.tenant_memberships tm ON tm.tenant_id = t.tenant_id
                    LEFT JOIN identity.user_accounts ua ON ua.user_id = tm.user_id
                    {where}
                    GROUP BY t.tenant_id, t.code, t.name, t.status, t.created_at_utc,
                             s.version, s.plan_name, s.status, s.billing_cycle, s.price_amount, s.currency_code,
                             s.seat_limit, s.starts_on, s.paid_through
                    ORDER BY t.code
                    LIMIT @limit OFFSET @offset
                    """))
                {
                    AddDirectoryParameters(cmd, normalizedStatus, search);
                    AddSubscriptionParameters(cmd, subscriptionFilter, jakartaToday);
                    cmd.Parameters.AddWithValue("limit", paging.PageSize);
                    cmd.Parameters.AddWithValue("offset", paging.Offset);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        rows.Add(new OperatorPartnerListItem(
                            reader.GetGuid(0),
                            reader.GetString(1),
                            reader.GetString(2),
                            reader.GetString(3),
                            reader.GetInt32(5),
                            reader.GetInt32(6),
                            GetNullableTimestamp(reader, 7),
                            GetTimestamp(reader, 4),
                            ReadSubscriptionItem(reader, 8, jakartaToday)));
                    }
                }

                return new OperatorPartnerListResponse(rows, total, paging.Page, paging.PageSize);
            }, ct);

            return Results.Ok(result);
        })
        .RequireAuthorization()
        .RequireOperator()
        .WithName("ListOperatorPartners")
        .Produces<OperatorPartnerListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapGet("/api/operator/partners/{tenantId:guid}", async (
            Guid tenantId,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out _))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            var detail = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                OperatorPartnerDetailResponse? response = null;
                await using (var cmd = CreateCommand(db, """
                    SELECT t.tenant_id, t.code, t.name, t.status, t.created_at_utc,
                           count(DISTINCT le.legal_entity_id)::int,
                           count(DISTINCT tm.user_id) FILTER (WHERE tm.status = 'ACTIVE')::int,
                           max(ua.last_signed_in_at_utc)
                    FROM platform.tenants t
                    LEFT JOIN platform.legal_entities le ON le.tenant_id = t.tenant_id
                    LEFT JOIN identity.tenant_memberships tm ON tm.tenant_id = t.tenant_id
                    LEFT JOIN identity.user_accounts ua ON ua.user_id = tm.user_id
                    WHERE t.tenant_id = @tenant
                    GROUP BY t.tenant_id, t.code, t.name, t.status, t.created_at_utc
                    """))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    if (await reader.ReadAsync(innerCt))
                    {
                        response = new OperatorPartnerDetailResponse(
                            reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                            reader.GetInt32(5), reader.GetInt32(6), GetNullableTimestamp(reader, 7), GetTimestamp(reader, 4),
                            [], [], [], null, null, [], null, 0);
                    }
                }

                if (response is null)
                {
                    return (OperatorPartnerDetailResponse?)null;
                }

                var entities = new List<OperatorEntityItem>();
                await using (var cmd = CreateCommand(db, """
                    SELECT le.legal_entity_id, le.code, le.name, le.status, le.operational_status, le.created_at_utc,
                           EXISTS (SELECT 1 FROM identity.entity_access_grants g
                                   WHERE g.tenant_id = le.tenant_id AND g.legal_entity_id = le.legal_entity_id
                                     AND g.status = 'ACTIVE' AND g.permission_code = 'admin.manage')
                    FROM platform.legal_entities le
                    WHERE le.tenant_id = @tenant
                    ORDER BY le.code
                    """))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        entities.Add(new OperatorEntityItem(
                            reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), GetTimestamp(reader, 5), reader.GetBoolean(6)));
                    }
                }

                OperatorWorkspaceProfile? profile = null;
                await using (var cmd = CreateCommand(db, """
                    SELECT wp.legal_name, wp.contact_name, wp.contact_email, wp.contact_phone,
                           wp.account_owner_user_id, o.display_name, wp.notes, wp.version
                    FROM operator.workspace_profiles wp
                    LEFT JOIN operator.operators o ON o.user_id = wp.account_owner_user_id
                    WHERE wp.tenant_id = @tenant
                    """))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    if (await reader.ReadAsync(innerCt))
                    {
                        profile = new OperatorWorkspaceProfile(
                            reader.GetString(0), reader.GetString(1), reader.GetString(2),
                            reader.IsDBNull(3) ? null : reader.GetString(3),
                            reader.IsDBNull(4) ? null : reader.GetGuid(4),
                            reader.IsDBNull(5) ? null : reader.GetString(5),
                            reader.IsDBNull(6) ? null : reader.GetString(6),
                            reader.GetInt64(7));
                    }
                }

                var members = new List<(Guid UserId, string Email, string Name, bool Active, string Membership, bool Mfa, DateTimeOffset? SignIn)>();
                await using (var cmd = CreateCommand(db, """
                    SELECT u."Id", COALESCE(u."Email", u."UserName", ''), ua.display_name, ua.is_active,
                           tm.status, u."TwoFactorEnabled", ua.last_signed_in_at_utc
                    FROM identity.tenant_memberships tm
                    JOIN identity.asp_net_users u ON u."Id" = tm.user_id
                    JOIN identity.user_accounts ua ON ua.user_id = tm.user_id
                    WHERE tm.tenant_id = @tenant
                    ORDER BY COALESCE(u."Email", u."UserName", '')
                    """))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        members.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetBoolean(3), reader.GetString(4), reader.GetBoolean(5), GetNullableTimestamp(reader, 6)));
                    }
                }

                var grantSummaries = new Dictionary<Guid, List<string>>();
                await using (var cmd = CreateCommand(db, """
                    SELECT g.user_id, le.code, count(*)::int
                    FROM identity.entity_access_grants g
                    JOIN platform.legal_entities le
                      ON le.tenant_id = g.tenant_id AND le.legal_entity_id = g.legal_entity_id
                    WHERE g.tenant_id = @tenant AND g.status = 'ACTIVE'
                    GROUP BY g.user_id, le.code
                    ORDER BY le.code
                    """))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        var list = grantSummaries.TryGetValue(reader.GetGuid(0), out var existing) ? existing : [];
                        list.Add($"{reader.GetString(1)} ({reader.GetInt32(2)} permissions)");
                        grantSummaries[reader.GetGuid(0)] = list;
                    }
                }

                var invitations = new List<OperatorInvitationItem>();
                await using (var cmd = CreateCommand(db, """
                    SELECT i.invited_email, le.code, i.role_template_code, i.expires_at_utc
                    FROM identity.user_invitations i
                    JOIN platform.legal_entities le
                      ON le.tenant_id = i.tenant_id AND le.legal_entity_id = i.legal_entity_id
                    WHERE i.tenant_id = @tenant AND i.status = 'PENDING'
                    ORDER BY i.expires_at_utc
                    """))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        invitations.Add(new OperatorInvitationItem(reader.GetString(0), reader.GetString(1), reader.GetString(2), GetTimestamp(reader, 3)));
                    }
                }

                var jakartaToday = JakartaToday(clock);
                OperatorSubscriptionItem? subscription = null;
                var history = new List<OperatorSubscriptionHistoryItem>();
                int? seatLimit = null;
                var seatSql = "SELECT t.seat_limit, s.version, s.plan_name, s.status, s.billing_cycle, s.price_amount, s.currency_code, s.seat_limit, s.starts_on, s.paid_through "
                    + "FROM platform.tenants t LEFT JOIN (" + LatestTermsSql + ") s ON s.tenant_id = t.tenant_id "
                    + "WHERE t.tenant_id = @tenant";
                await using (var cmd = CreateCommand(db, seatSql))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    if (await reader.ReadAsync(innerCt))
                    {
                        seatLimit = reader.IsDBNull(0) ? null : reader.GetInt32(0);
                        subscription = ReadSubscriptionItem(reader, 1, jakartaToday);
                    }
                }

                await using (var cmd = CreateCommand(db, """
                    SELECT st.version, st.plan_name, st.status, st.billing_cycle, st.price_amount, st.currency_code,
                           st.seat_limit, st.starts_on, st.paid_through, st.notes, st.reason,
                           COALESCE(o.display_name, ''), st.recorded_at_utc
                    FROM operator.subscription_terms st
                    LEFT JOIN operator.operators o ON o.user_id = st.recorded_by_user_id
                    WHERE st.tenant_id = @tenant
                    ORDER BY st.version DESC
                    """))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        history.Add(new OperatorSubscriptionHistoryItem(
                            reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                            reader.GetDecimal(4), reader.GetString(5),
                            reader.IsDBNull(6) ? null : reader.GetInt32(6),
                            reader.GetFieldValue<DateOnly>(7),
                            reader.IsDBNull(8) ? null : reader.GetFieldValue<DateOnly>(8),
                            reader.IsDBNull(9) ? null : reader.GetString(9),
                            reader.GetString(10), reader.GetString(11), GetTimestamp(reader, 12)));
                    }
                }

                // Pending invitation seats: PENDING, unexpired invitations whose email is not an active member.
                int pendingInvitationSeats;
                await using (var cmd = CreateCommand(db, """
                    SELECT count(*)::int
                    FROM identity.user_invitations i
                    WHERE i.tenant_id = @tenant AND i.status = 'PENDING' AND i.expires_at_utc > now()
                      AND NOT EXISTS (
                        SELECT 1
                        FROM identity.tenant_memberships tm
                        JOIN identity.asp_net_users u ON u."Id" = tm.user_id
                        WHERE tm.tenant_id = i.tenant_id AND tm.status = 'ACTIVE'
                          AND lower(u."Email") = lower(i.invited_email))
                    """))
                {
                    cmd.Parameters.AddWithValue("tenant", tenantId);
                    pendingInvitationSeats = Convert.ToInt32(await cmd.ExecuteScalarAsync(innerCt));
                }

                return (OperatorPartnerDetailResponse?)response! with
                {
                    Subscription = subscription,
                    SubscriptionHistory = history,
                    SeatLimit = seatLimit,
                    PendingInvitationSeats = pendingInvitationSeats,
                    Entities = entities,
                    Members = members.Select(m => new OperatorMemberItem(
                        m.UserId, m.Email, m.Name, m.Active, m.Membership,
                        grantSummaries.TryGetValue(m.UserId, out var roles) ? roles : [],
                        m.Mfa, m.SignIn)).ToArray(),
                    PendingInvitations = invitations,
                    Profile = profile
                };
            }, ct);

            return detail is null
                ? EndpointSupport.NotFound(httpContext, "partner_not_found", "The requested partner workspace does not exist.")
                : Results.Ok(detail);
        })
        .RequireAuthorization()
        .RequireOperator()
        .WithName("GetOperatorPartner")
        .Produces<OperatorPartnerDetailResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapGet("/api/operator/users", async (
            string? search,
            int? page,
            int? pageSize,
            OperatorDb operatorDb,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out _))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            var paging = NormalizePaging(page, pageSize);
            var result = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                const string where = """
                    WHERE (@search = '' OR COALESCE(u."Email", '') ILIKE '%' || @search || '%' OR ua.display_name ILIKE '%' || @search || '%')
                    """;
                var total = await ScalarIntAsync(db, $"""
                    SELECT count(*)::int
                    FROM identity.asp_net_users u
                    JOIN identity.user_accounts ua ON ua.user_id = u."Id"
                    {where}
                    """, null, search, innerCt);

                var users = new List<OperatorUserListItem>();
                await using (var cmd = CreateCommand(db, $"""
                    SELECT u."Id", COALESCE(u."Email", u."UserName", ''), ua.display_name, ua.is_active,
                           u."TwoFactorEnabled", ua.last_signed_in_at_utc,
                           (SELECT count(DISTINCT tm.tenant_id)::int FROM identity.tenant_memberships tm WHERE tm.user_id = u."Id" AND tm.status = 'ACTIVE'),
                           operator.is_operator(u."Id")
                    FROM identity.asp_net_users u
                    JOIN identity.user_accounts ua ON ua.user_id = u."Id"
                    {where}
                    ORDER BY COALESCE(u."Email", u."UserName", '')
                    LIMIT @limit OFFSET @offset
                    """))
                {
                    AddDirectoryParameters(cmd, null, search);
                    cmd.Parameters.AddWithValue("limit", paging.PageSize);
                    cmd.Parameters.AddWithValue("offset", paging.Offset);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        users.Add(new OperatorUserListItem(
                            reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetBoolean(3),
                            reader.GetBoolean(4), GetNullableTimestamp(reader, 5), reader.GetInt32(6), reader.GetBoolean(7)));
                    }
                }

                return new OperatorUserListResponse(users, total, paging.Page, paging.PageSize);
            }, ct);

            return Results.Ok(result);
        })
        .RequireAuthorization()
        .RequireOperator()
        .WithName("ListOperatorUsers")
        .Produces<OperatorUserListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapGet("/api/operator/users/{userId:guid}", async (
            Guid userId,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out _))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            var now = clock.GetUtcNow();
            var detail = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                OperatorUserDetailResponse? response = null;
                await using (var cmd = CreateCommand(db, """
                    SELECT u."Id", COALESCE(u."Email", u."UserName", ''), ua.display_name, ua.is_active,
                           u."TwoFactorEnabled", ua.last_signed_in_at_utc,
                           (SELECT count(DISTINCT tm.tenant_id)::int FROM identity.tenant_memberships tm WHERE tm.user_id = u."Id" AND tm.status = 'ACTIVE'),
                           operator.is_operator(u."Id"), u."LockoutEnd"
                    FROM identity.asp_net_users u
                    JOIN identity.user_accounts ua ON ua.user_id = u."Id"
                    WHERE u."Id" = @user
                    """))
                {
                    cmd.Parameters.AddWithValue("user", userId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    if (await reader.ReadAsync(innerCt))
                    {
                        var lockoutEnd = reader.IsDBNull(8) ? (DateTimeOffset?)null : GetTimestamp(reader, 8);
                        response = new OperatorUserDetailResponse(
                            reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetBoolean(3),
                            reader.GetBoolean(4), GetNullableTimestamp(reader, 5), reader.GetInt32(6), reader.GetBoolean(7),
                            lockoutEnd is not null && lockoutEnd > now, [], []);
                    }
                }

                if (response is null)
                {
                    return (OperatorUserDetailResponse?)null;
                }

                var memberships = new List<OperatorMembershipItem>();
                await using (var cmd = CreateCommand(db, """
                    SELECT t.code, t.name, tm.status
                    FROM identity.tenant_memberships tm
                    JOIN platform.tenants t ON t.tenant_id = tm.tenant_id
                    WHERE tm.user_id = @user
                    ORDER BY t.code
                    """))
                {
                    cmd.Parameters.AddWithValue("user", userId);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        memberships.Add(new OperatorMembershipItem(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
                    }
                }

                var sessions = new List<OperatorLiveSessionItem>();
                await using (var cmd = CreateCommand(db, """
                    SELECT session_id, created_at, last_seen_at, ip, user_agent
                    FROM identity.user_sessions
                    WHERE user_id = @user
                      AND revoked_at IS NULL
                      AND retired_at IS NULL
                      AND idle_expiry > @now
                      AND absolute_expiry > @now
                    ORDER BY last_seen_at DESC
                    """))
                {
                    cmd.Parameters.AddWithValue("user", userId);
                    cmd.Parameters.AddWithValue("now", now);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        sessions.Add(new OperatorLiveSessionItem(
                            reader.GetGuid(0), GetTimestamp(reader, 1), GetTimestamp(reader, 2),
                            reader.IsDBNull(3) ? null : reader.GetFieldValue<IPAddress>(3).ToString(),
                            reader.IsDBNull(4) ? null : reader.GetString(4)));
                    }
                }

                return (OperatorUserDetailResponse?)response! with
                {
                    Memberships = memberships,
                    LiveSessions = sessions
                };
            }, ct);

            return detail is null
                ? EndpointSupport.NotFound(httpContext, "user_not_found", "The requested user account does not exist.")
                : Results.Ok(detail);
        })
        .RequireAuthorization()
        .RequireOperator()
        .WithName("GetOperatorUser")
        .Produces<OperatorUserDetailResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapGet("/api/operator/activity", async (
            int? page,
            int? pageSize,
            OperatorDb operatorDb,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out _))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            var paging = NormalizePaging(page, pageSize);
            var result = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                var total = await ScalarIntAsync(db, "SELECT count(*)::int FROM operator.audit_events", null, null, innerCt);
                var events = new List<OperatorActivityItem>();
                await using (var cmd = CreateCommand(db, """
                    SELECT e.event_id, e.event_type, e.operator_user_id, u."Email", e.tenant_id,
                           e.subject_type, e.subject_id, e.reason, e.payload_json::text,
                           e.ip, e.user_agent, e.occurred_at_utc
                    FROM operator.audit_events e
                    LEFT JOIN identity.asp_net_users u ON u."Id" = e.operator_user_id
                    ORDER BY e.occurred_at_utc DESC, e.event_id DESC
                    LIMIT @limit OFFSET @offset
                    """))
                {
                    cmd.Parameters.AddWithValue("limit", paging.PageSize);
                    cmd.Parameters.AddWithValue("offset", paging.Offset);
                    await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                    while (await reader.ReadAsync(innerCt))
                    {
                        events.Add(new OperatorActivityItem(
                            reader.GetGuid(0), reader.GetString(1),
                            reader.IsDBNull(2) ? null : reader.GetGuid(2),
                            reader.IsDBNull(3) ? null : reader.GetString(3),
                            reader.IsDBNull(4) ? null : reader.GetGuid(4),
                            reader.GetString(5), reader.GetString(6),
                            reader.IsDBNull(7) ? null : reader.GetString(7),
                            reader.GetString(8),
                            reader.IsDBNull(9) ? null : reader.GetFieldValue<IPAddress>(9).ToString(),
                            reader.IsDBNull(10) ? null : reader.GetString(10),
                            GetTimestamp(reader, 11)));
                    }
                }

                return new OperatorActivityResponse(events, total, paging.Page, paging.PageSize);
            }, ct);

            return Results.Ok(result);
        })
        .RequireAuthorization()
        .RequireOperator()
        .WithName("ListOperatorActivity")
        .Produces<OperatorActivityResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        return app;
    }

    private static (int Page, int PageSize, int Offset) NormalizePaging(int? page, int? pageSize)
    {
        var actualPage = Math.Max(1, page ?? 1);
        var actualPageSize = Math.Clamp(pageSize ?? 25, 1, 100);
        return (actualPage, actualPageSize, (actualPage - 1) * actualPageSize);
    }

    private static string? NormalizeStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return string.Empty;
        }

        var normalized = status.Trim().ToUpperInvariant();
        return TenantStatuses.All.Contains(normalized) ? normalized : null;
    }

    private static NpgsqlCommand CreateCommand(AtheraDbContext db, string sql)
    {
        var cmd = (NpgsqlCommand)db.Database.GetDbConnection().CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = (NpgsqlTransaction?)db.Database.CurrentTransaction?.GetDbTransaction();
        return cmd;
    }

    private static void AddDirectoryParameters(NpgsqlCommand cmd, string? status, string? search)
    {
        if (cmd.CommandText.Contains("@status", StringComparison.Ordinal))
        {
            cmd.Parameters.AddWithValue("status", status ?? string.Empty);
        }
        if (cmd.CommandText.Contains("@search", StringComparison.Ordinal))
        {
            cmd.Parameters.AddWithValue("search", search?.Trim() ?? string.Empty);
        }
    }

    private static async Task<int> ScalarIntAsync(AtheraDbContext db, string sql, string? status, string? search, CancellationToken ct)
    {
        await using var cmd = CreateCommand(db, sql);
        AddDirectoryParameters(cmd, status, search);
        var value = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(value);
    }

    internal const string LatestTermsSql = """
        SELECT DISTINCT ON (tenant_id) tenant_id, version, plan_name, status, billing_cycle,
               price_amount, currency_code, seat_limit, starts_on, paid_through
        FROM operator.subscription_terms
        ORDER BY tenant_id, version DESC
        """;

    internal static DateOnly JakartaToday(TimeProvider clock)
    {
        var jakarta = TimeZoneInfo.FindSystemTimeZoneById("Asia/Jakarta");
        var local = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), jakarta);
        return DateOnly.FromDateTime(local.DateTime);
    }

    private static string? NormalizeSubscriptionFilter(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return string.Empty;
        }

        var normalized = filter.Trim().ToLowerInvariant();
        return normalized is "none" or "trial" or "active" or "overdue" or "cancelled" ? normalized : null;
    }

    private static void AddSubscriptionParameters(NpgsqlCommand cmd, string? filter, DateOnly jakartaToday)
    {
        if (cmd.CommandText.Contains("@sub", StringComparison.Ordinal))
        {
            cmd.Parameters.AddWithValue("sub", filter ?? string.Empty);
        }
        if (cmd.CommandText.Contains("@today", StringComparison.Ordinal))
        {
            cmd.Parameters.AddWithValue("today", jakartaToday);
        }
    }

    internal static OperatorSubscriptionItem? ReadSubscriptionItem(NpgsqlDataReader reader, int ordinal, DateOnly jakartaToday)
    {
        if (reader.IsDBNull(ordinal))
        {
            return null;
        }

        var paidThrough = reader.IsDBNull(ordinal + 8) ? (DateOnly?)null : reader.GetFieldValue<DateOnly>(ordinal + 8);
        var status = reader.GetString(ordinal + 2);
        return new OperatorSubscriptionItem(
            reader.GetInt32(ordinal),
            reader.GetString(ordinal + 1),
            status,
            reader.GetString(ordinal + 3),
            reader.GetDecimal(ordinal + 4),
            reader.GetString(ordinal + 5),
            reader.IsDBNull(ordinal + 6) ? null : reader.GetInt32(ordinal + 6),
            reader.GetFieldValue<DateOnly>(ordinal + 7),
            paidThrough,
            status == "ACTIVE" && paidThrough is { } paid && paid < jakartaToday);
    }

    private static DateTimeOffset GetTimestamp(NpgsqlDataReader reader, int ordinal)
    {
        var value = reader.GetDateTime(ordinal);
        return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc), TimeSpan.Zero);
    }

    private static DateTimeOffset? GetNullableTimestamp(NpgsqlDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : GetTimestamp(reader, ordinal);
}
