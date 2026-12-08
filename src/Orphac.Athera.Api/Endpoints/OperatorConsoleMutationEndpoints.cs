using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Platform.Provisioning;

namespace Orphac.Athera.Api.Endpoints;

/// <summary>
/// S47 operator-plane mutations: partner provisioning, lifecycle, commercial
/// profile and bootstrap admin recovery. Every write is one transaction on the
/// operator connection behind the operator gate, step-up proof, CSRF middleware
/// and a mandatory written reason, and appends operator plus tenant audit rows.
/// </summary>
public static class OperatorConsoleMutationEndpoints
{
    private static readonly TimeSpan SetupTokenLifetime = TimeSpan.FromHours(72);

    public static IEndpointRouteBuilder MapOperatorConsoleMutationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/operator/partners", async (
            CreateOperatorPartnerRequest request,
            OperatorDb operatorDb,
            IConfiguration configuration,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out var sessionId))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            var validationError = ValidatePartnerRequest(request, out var reasonError);
            if (reasonError is not null)
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", reasonError);
            }

            if (validationError is not null)
            {
                return EndpointSupport.BadRequest(httpContext, "validation_failed", validationError);
            }

            var now = clock.GetUtcNow();
            ProvisionOutcome outcome;
            try
            {
                outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                var codeTaken = await ScalarIntAsync(db,
                    "SELECT count(*)::int FROM platform.tenants WHERE code = @code",
                    ("code", (object)request.TenantCode.Trim().ToUpperInvariant()), innerCt) > 0;
                if (codeTaken)
                {
                    return ProvisionOutcome.Fail("partner_code_taken", StatusCodes.Status409Conflict,
                        "A workspace with that code already exists.");
                }

                var normalizedEmail = NormalizeEmail(request.Admin.Email);
                var emailTaken = await ScalarIntAsync(db,
                    "SELECT count(*)::int FROM identity.asp_net_users WHERE \"NormalizedEmail\" = @email",
                    ("email", (object)normalizedEmail), innerCt) > 0;
                if (emailTaken)
                {
                    return ProvisionOutcome.Fail("admin_account_exists", StatusCodes.Status409Conflict,
                        "That email already has an account. Use another email for the first administrator.");
                }

                if (request.Profile.AccountOwnerUserId is { } ownerId)
                {
                    var ownerActive = await ScalarIntAsync(db,
                        "SELECT count(*)::int FROM operator.operators WHERE user_id = @owner AND status = 'ACTIVE'",
                        ("owner", (object)ownerId), innerCt) > 0;
                    if (!ownerActive)
                    {
                        return ProvisionOutcome.Fail("validation_failed", StatusCodes.Status400BadRequest,
                            "The account owner must be an active operator.");
                    }
                }

                var tenantId = Guid.NewGuid();
                var entityId = Guid.NewGuid();
                var adminUserId = Guid.NewGuid();
                var tenant = Tenant.Create(tenantId, request.TenantCode, request.TenantName, now);
                db.Tenants.Add(tenant);
                db.LegalEntities.Add(LegalEntity.Create(
                    entityId, tenantId, request.EntityCode, request.EntityName, request.Npwp,
                    "IDR", "ID", "Asia/Jakarta", now, EntityOperationalStatuses.Cutover));

                EntityBaseline.AddRows(db, tenantId, entityId, now);

                await InsertPasswordlessUserAsync(db, adminUserId, normalizedEmail, request.Admin.Email, now, innerCt);
                db.UserAccounts.Add(UserAccount.Create(adminUserId, request.Admin.DisplayName, SupportedLocales.Indonesian, now));
                db.TenantMemberships.Add(TenantMembership.Create(Guid.NewGuid(), tenantId, adminUserId, now));
                foreach (var permission in RoleTemplates.GetPermissions(RoleTemplates.EntityAdmin))
                {
                    db.EntityAccessGrants.Add(EntityAccessGrant.Create(
                        Guid.NewGuid(), tenantId, entityId, adminUserId, permission, now.AddMinutes(-1), null, now));
                }

                await db.SaveChangesAsync(innerCt);

                await InsertWorkspaceProfileAsync(db, tenantId, request.Profile, actorId, now, innerCt);
                var (tokenId, rawToken) = await IssueSetupTokenAsync(db, adminUserId, actorId, "SETUP", now, innerCt);

                var payload = JsonSerializer.Serialize(new
                {
                    tenantCode = tenant.Code,
                    entityCode = request.EntityCode.Trim().ToUpperInvariant(),
                    adminEmail = normalizedEmail
                });
                await InsertOperatorAuditAsync(db, actorId, sessionId, "PARTNER_CREATED", tenantId,
                    "Tenant", tenantId.ToString("D"), request.Reason.Trim(), payload, httpContext, now, innerCt);
                db.AuditEvents.Add(AuditEvent.Append(
                    Guid.NewGuid(), tenantId, entityId, actorId, "OPERATOR_PARTNER_CREATED",
                    "Tenant", tenantId.ToString("D"),
                    "Orphac operator created this workspace and issued the first administrator setup link.",
                    payload, now));
                await db.SaveChangesAsync(innerCt);

                return ProvisionOutcome.Success((object)new CreateOperatorPartnerResponse(
                    tenantId, entityId, adminUserId, BuildSetupLink(configuration, rawToken)));
            }, ct);
            }
            catch (Exception ex) when (TryMapUniqueViolation(ex, out var conflictCode, out var conflictMessage))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict,
                    conflictCode!, "Partner creation failed", conflictMessage!);
            }

            return outcome.ErrorCode is not null
                ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Partner creation failed", outcome.Message!)
                : Results.Created($"/api/operator/partners/{((CreateOperatorPartnerResponse)outcome.Response!).TenantId}", outcome.Response);
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireRecentAuth()
        .WithName("CreateOperatorPartner")
        .Produces<CreateOperatorPartnerResponse>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/partners/{tenantId:guid}/suspend", async (
            Guid tenantId,
            OperatorLifecycleRequest request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
            await TransitionPartnerAsync(tenantId, request, TenantStatuses.Suspended, operatorDb, clock, httpContext, ct))
        .RequireAuthorization()
        .RequireOperator()
        .RequireRecentAuth()
        .WithName("SuspendOperatorPartner")
        .Produces<OperatorLifecycleResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/partners/{tenantId:guid}/resume", async (
            Guid tenantId,
            OperatorLifecycleRequest request,
            OperatorDb operatorDb,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
            await TransitionPartnerAsync(tenantId, request, TenantStatuses.Active, operatorDb, clock, httpContext, ct))
        .RequireAuthorization()
        .RequireOperator()
        .RequireRecentAuth()
        .WithName("ResumeOperatorPartner")
        .Produces<OperatorLifecycleResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPut("/api/operator/partners/{tenantId:guid}/profile", async (
            Guid tenantId,
            UpdateOperatorProfileRequest request,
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

            if (!IsValidReason(request.Reason))
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
            }

            if (string.IsNullOrWhiteSpace(request.LegalName) || string.IsNullOrWhiteSpace(request.ContactName)
                || string.IsNullOrWhiteSpace(request.ContactEmail) || !request.ContactEmail.Contains('@')
                || (request.Notes is { Length: > 4000 }))
            {
                return EndpointSupport.BadRequest(httpContext, "validation_failed", "Legal name, contact name, a valid contact email and notes under 4000 characters are required.");
            }

            var now = clock.GetUtcNow();
            var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                var tenantExists = await ScalarIntAsync(db,
                    "SELECT count(*)::int FROM platform.tenants WHERE tenant_id = @t",
                    ("t", (object)tenantId), innerCt) > 0;
                if (!tenantExists)
                {
                    return ProvisionOutcome.Fail("partner_not_found", StatusCodes.Status404NotFound, "The requested partner workspace does not exist.");
                }

                if (request.AccountOwnerUserId is { } ownerId)
                {
                    var ownerActive = await ScalarIntAsync(db,
                        "SELECT count(*)::int FROM operator.operators WHERE user_id = @owner AND status = 'ACTIVE'",
                        ("owner", (object)ownerId), innerCt) > 0;
                    if (!ownerActive)
                    {
                        return ProvisionOutcome.Fail("validation_failed", StatusCodes.Status400BadRequest,
                            "The account owner must be an active operator.");
                    }
                }

                long? currentVersion = null;
                await using (var cmd = CreateCommand(db, "SELECT version FROM operator.workspace_profiles WHERE tenant_id = @t FOR UPDATE"))
                {
                    cmd.Parameters.AddWithValue("t", tenantId);
                    var value = await cmd.ExecuteScalarAsync(innerCt);
                    if (value is not null)
                    {
                        currentVersion = Convert.ToInt64(value);
                    }
                }

                if (currentVersion is not null && currentVersion.Value != request.ExpectedVersion)
                {
                    return ProvisionOutcome.Fail("concurrency_conflict", StatusCodes.Status409Conflict,
                        "The profile changed since it was read. Reload and retry.");
                }

                if (currentVersion is null && request.ExpectedVersion != 0)
                {
                    return ProvisionOutcome.Fail("concurrency_conflict", StatusCodes.Status409Conflict,
                        "The profile changed since it was read. Reload and retry.");
                }

                var payload = new OperatorProfilePayload(
                    request.LegalName, request.ContactName, request.ContactEmail,
                    request.ContactPhone, request.AccountOwnerUserId, request.Notes);
                if (currentVersion is null)
                {
                    await InsertWorkspaceProfileAsync(db, tenantId, payload, actorId, now, innerCt);
                }
                else
                {
                    await using var cmd = CreateCommand(db, """
                        UPDATE operator.workspace_profiles
                        SET legal_name = @legal, contact_name = @cname, contact_email = @cemail,
                            contact_phone = @cphone, account_owner_user_id = @owner, notes = @notes,
                            updated_at_utc = @now, updated_by_user_id = @actor, version = version + 1
                        WHERE tenant_id = @t AND version = @expected
                        """);
                    cmd.Parameters.AddWithValue("legal", request.LegalName.Trim());
                    cmd.Parameters.AddWithValue("cname", request.ContactName.Trim());
                    cmd.Parameters.AddWithValue("cemail", request.ContactEmail.Trim());
                    cmd.Parameters.AddWithValue("cphone", (object?)request.ContactPhone?.Trim() ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("owner", (object?)request.AccountOwnerUserId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("notes", (object?)request.Notes?.Trim() ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("now", now);
                    cmd.Parameters.AddWithValue("actor", actorId);
                    cmd.Parameters.AddWithValue("t", tenantId);
                    cmd.Parameters.AddWithValue("expected", request.ExpectedVersion);
                    var changed = await cmd.ExecuteNonQueryAsync(innerCt);
                    if (changed == 0)
                    {
                        return ProvisionOutcome.Fail("concurrency_conflict", StatusCodes.Status409Conflict,
                            "The profile changed since it was read. Reload and retry.");
                    }
                }

                var auditPayload = JsonSerializer.Serialize(new { tenantId });
                await InsertOperatorAuditAsync(db, actorId, sessionId, "PARTNER_PROFILE_UPDATED", tenantId,
                    "Tenant", tenantId.ToString("D"), request.Reason.Trim(), auditPayload, httpContext, now, innerCt);
                return ProvisionOutcome.Success(true);
            }, ct);

            return outcome.ErrorCode is not null
                ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Profile update failed", outcome.Message!)
                : Results.NoContent();
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireRecentAuth()
        .WithName("UpdateOperatorPartnerProfile")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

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
                var items = new List<OperatorDirectoryItem>();
                await using var cmd = CreateCommand(db, """
                    SELECT o.user_id, o.display_name, COALESCE(u."Email", '')
                    FROM operator.operators o
                    JOIN identity.asp_net_users u ON u."Id" = o.user_id
                    WHERE o.status = 'ACTIVE'
                    ORDER BY o.display_name
                    """);
                await using var reader = await cmd.ExecuteReaderAsync(innerCt);
                while (await reader.ReadAsync(innerCt))
                {
                    items.Add(new OperatorDirectoryItem(reader.GetGuid(0), reader.GetString(1), reader.GetString(2)));
                }

                return new OperatorDirectoryResponse(items);
            }, ct);

            return Results.Ok(result);
        })
        .RequireAuthorization()
        .RequireOperator()
        .WithName("ListOperatorOperators")
        .Produces<OperatorDirectoryResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapPost("/api/operator/partners/{tenantId:guid}/entities/{entityId:guid}/admins", async (
            Guid tenantId,
            Guid entityId,
            AddOperatorEntityAdminRequest request,
            OperatorDb operatorDb,
            IConfiguration configuration,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var actorId, out var sessionId))
            {
                return EndpointSupport.Forbidden(httpContext, "operator_forbidden", "The signed-in account is not an active Orphac operator.");
            }

            if (!IsValidReason(request.Reason))
            {
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1–500 characters is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@')
                || string.IsNullOrWhiteSpace(request.DisplayName) || request.DisplayName.Trim().Length > 160)
            {
                return EndpointSupport.BadRequest(httpContext, "validation_failed", "A valid email and a display name of 1–160 characters are required.");
            }

            var now = clock.GetUtcNow();
            ProvisionOutcome outcome;
            try
            {
                outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
            {
                var entityExists = await ScalarIntAsync(db,
                    "SELECT count(*)::int FROM platform.legal_entities WHERE legal_entity_id = @e AND tenant_id = @t",
                    ("e", (object)entityId), ("t", (object)tenantId), innerCt) > 0;
                if (!entityExists)
                {
                    return ProvisionOutcome.Fail("partner_not_found", StatusCodes.Status404NotFound,
                        "The requested partner workspace or entity does not exist.");
                }

                // OD-31: bootstrap/recovery path — serialize concurrent attempts on the entity.
                await using (var lockCmd = CreateCommand(db, "SELECT pg_advisory_xact_lock(hashtextextended(@e::text, 0))"))
                {
                    lockCmd.Parameters.AddWithValue("e", entityId.ToString("D"));
                    await lockCmd.ExecuteNonQueryAsync(innerCt);
                }

                var hasAdmin = await ScalarIntAsync(db, """
                    SELECT count(*)::int FROM identity.entity_access_grants
                    WHERE tenant_id = @t AND legal_entity_id = @e AND permission_code = 'admin.manage' AND status = 'ACTIVE'
                    """,
                    ("t", (object)tenantId), ("e", (object)entityId), innerCt) > 0;
                if (hasAdmin)
                {
                    return ProvisionOutcome.Fail("entity_has_admin", StatusCodes.Status409Conflict,
                        "This entity already has an administrator. Ask that administrator to invite further users.");
                }

                var normalizedEmail = NormalizeEmail(request.Email);
                var emailTaken = await ScalarIntAsync(db,
                    "SELECT count(*)::int FROM identity.asp_net_users WHERE \"NormalizedEmail\" = @email",
                    ("email", (object)normalizedEmail), innerCt) > 0;
                if (emailTaken)
                {
                    return ProvisionOutcome.Fail("admin_account_exists", StatusCodes.Status409Conflict,
                        "That email already has an account. Use another email for the administrator.");
                }

                var adminUserId = Guid.NewGuid();
                await InsertPasswordlessUserAsync(db, adminUserId, normalizedEmail, request.Email, now, innerCt);
                db.UserAccounts.Add(UserAccount.Create(adminUserId, request.DisplayName, SupportedLocales.Indonesian, now));
                db.TenantMemberships.Add(TenantMembership.Create(Guid.NewGuid(), tenantId, adminUserId, now));
                foreach (var permission in RoleTemplates.GetPermissions(RoleTemplates.EntityAdmin))
                {
                    db.EntityAccessGrants.Add(EntityAccessGrant.Create(
                        Guid.NewGuid(), tenantId, entityId, adminUserId, permission, now.AddMinutes(-1), null, now));
                }

                await db.SaveChangesAsync(innerCt);
                var (_, rawToken) = await IssueSetupTokenAsync(db, adminUserId, actorId, "SETUP", now, innerCt);

                var payload = JsonSerializer.Serialize(new { entityId, adminEmail = normalizedEmail });
                await InsertOperatorAuditAsync(db, actorId, sessionId, "PARTNER_ADMIN_ADDED", tenantId,
                    "LegalEntity", entityId.ToString("D"), request.Reason.Trim(), payload, httpContext, now, innerCt);
                db.AuditEvents.Add(AuditEvent.Append(
                    Guid.NewGuid(), tenantId, entityId, actorId, "OPERATOR_ADMIN_ADDED",
                    "LegalEntity", entityId.ToString("D"),
                    "Orphac operator added a recovery administrator to this entity and issued a setup link.",
                    payload, now));
                await db.SaveChangesAsync(innerCt);

                return ProvisionOutcome.Success(new AddOperatorEntityAdminResponse(adminUserId, BuildSetupLink(configuration, rawToken)));
            }, ct);
            }
            catch (Exception ex) when (TryMapUniqueViolation(ex, out var conflictCode, out var conflictMessage))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict,
                    conflictCode!, "Add administrator failed", conflictMessage!);
            }

            return outcome.ErrorCode is not null
                ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Add administrator failed", outcome.Message!)
                : Results.Created($"/api/operator/partners/{tenantId}", outcome.Response);
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireRecentAuth()
        .WithName("AddOperatorEntityAdmin")
        .Produces<AddOperatorEntityAdminResponse>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/operator/partners/{tenantId:guid}/subscription", async (
            Guid tenantId,
            RecordOperatorSubscriptionRequest request,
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
                return EndpointSupport.BadRequest(httpContext, "reason_required", "A written reason of 1-500 characters is required.");
            }

            var planName = request.PlanName?.Trim() ?? string.Empty;
            var status = request.Status?.Trim().ToUpperInvariant() ?? string.Empty;
            var billingCycle = request.BillingCycle?.Trim().ToUpperInvariant() ?? string.Empty;
            var currency = (request.CurrencyCode?.Trim() ?? string.Empty).ToUpperInvariant();
            if (currency.Length == 0) currency = "IDR";
            if (planName.Length is < 1 or > 80
                || status is not ("TRIAL" or "ACTIVE" or "CANCELLED")
                || billingCycle is not ("MONTHLY" or "ANNUAL")
                || currency.Length != 3 || !currency.All(char.IsAsciiLetterUpper)
                || request.PriceAmount < 0
                || decimal.Round(request.PriceAmount, 2) != request.PriceAmount
                || request.SeatLimit is < 1
                || request.Notes is { Length: > 2000 }
                || (request.PaidThrough is { } paid && paid < request.StartsOn))
            {
                return EndpointSupport.BadRequest(httpContext, "validation_failed",
                    "Plan name (1-80), status TRIAL/ACTIVE/CANCELLED, billing cycle MONTHLY/ANNUAL, a non-negative price with at most 2 decimal places, a three-letter currency, valid dates and notes under 2000 characters are required.");
            }

            var now = clock.GetUtcNow();
            ProvisionOutcome outcome;
            try
            {
                outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
                {
                    var tenantExists = await ScalarIntAsync(db,
                        "SELECT count(*)::int FROM platform.tenants WHERE tenant_id = @t",
                        ("t", (object)tenantId), innerCt) > 0;
                    if (!tenantExists)
                    {
                        return ProvisionOutcome.Fail("partner_not_found", StatusCodes.Status404NotFound,
                            "The requested partner workspace does not exist.");
                    }

                    var currentVersion = 0;
                    await using (var cmd = CreateCommand(db,
                        "SELECT COALESCE(max(version), 0)::int FROM operator.subscription_terms WHERE tenant_id = @t"))
                    {
                        cmd.Parameters.AddWithValue("t", tenantId);
                        currentVersion = Convert.ToInt32(await cmd.ExecuteScalarAsync(innerCt));
                    }

                    if (currentVersion != request.ExpectedCurrentVersion)
                    {
                        return ProvisionOutcome.Fail("concurrency_conflict", StatusCodes.Status409Conflict,
                            "The subscription terms changed since you loaded them. Reload and try again.");
                    }

                    var newVersion = currentVersion + 1;
                    var termId = Guid.NewGuid();
                    await using (var insert = CreateCommand(db, """
                        INSERT INTO operator.subscription_terms
                          (term_id, tenant_id, version, plan_name, status, billing_cycle, price_amount, currency_code,
                           seat_limit, starts_on, paid_through, notes, reason, recorded_by_user_id, recorded_at_utc)
                        VALUES
                          (@id, @t, @v, @plan, @status, @cycle, @price, @ccy::char(3),
                           @seats, @starts, @paid, @notes, @reason, @actor, @now)
                        """))
                    {
                        insert.Parameters.AddWithValue("id", termId);
                        insert.Parameters.AddWithValue("t", tenantId);
                        insert.Parameters.AddWithValue("v", newVersion);
                        insert.Parameters.AddWithValue("plan", planName);
                        insert.Parameters.AddWithValue("status", status);
                        insert.Parameters.AddWithValue("cycle", billingCycle);
                        insert.Parameters.AddWithValue("price", request.PriceAmount);
                        insert.Parameters.AddWithValue("ccy", currency);
                        insert.Parameters.AddWithValue("seats", (object?)request.SeatLimit ?? DBNull.Value);
                        insert.Parameters.AddWithValue("starts", request.StartsOn);
                        insert.Parameters.AddWithValue("paid", (object?)request.PaidThrough ?? DBNull.Value);
                        insert.Parameters.AddWithValue("notes", (object?)request.Notes?.Trim() ?? DBNull.Value);
                        insert.Parameters.AddWithValue("reason", request.Reason.Trim());
                        insert.Parameters.AddWithValue("actor", actorId);
                        insert.Parameters.AddWithValue("now", now);
                        await insert.ExecuteNonQueryAsync(innerCt);
                    }

                    // The latest term decides the enforced tenant seat limit (NULL = unlimited).
                    await using (var upd = CreateCommand(db, """
                        UPDATE platform.tenants
                        SET seat_limit = @seats
                        WHERE tenant_id = @t
                        """))
                    {
                        upd.Parameters.AddWithValue("seats", (object?)request.SeatLimit ?? DBNull.Value);
                        upd.Parameters.AddWithValue("t", tenantId);
                        await upd.ExecuteNonQueryAsync(innerCt);
                    }

                    var payload = JsonSerializer.Serialize(new
                    {
                        tenantId,
                        version = newVersion,
                        planName,
                        status,
                        billingCycle,
                        priceAmount = request.PriceAmount,
                        currencyCode = currency,
                        seatLimit = request.SeatLimit,
                        startsOn = request.StartsOn,
                        paidThrough = request.PaidThrough
                    });
                    await InsertOperatorAuditAsync(db, actorId, sessionId, "SUBSCRIPTION_RECORDED", tenantId,
                        "Tenant", tenantId.ToString("D"), request.Reason.Trim(), payload, httpContext, now, innerCt);

                    Guid? lowestEntityId = null;
                    await using (var cmd = CreateCommand(db,
                        "SELECT legal_entity_id FROM platform.legal_entities WHERE tenant_id = @t ORDER BY code LIMIT 1"))
                    {
                        cmd.Parameters.AddWithValue("t", tenantId);
                        if (await cmd.ExecuteScalarAsync(innerCt) is Guid g)
                        {
                            lowestEntityId = g;
                        }
                    }

                    if (lowestEntityId is { } auditEntity)
                    {
                        var seatsText = request.SeatLimit is { } seats ? $"{seats} seats" : "unlimited seats";
                        db.AuditEvents.Add(AuditEvent.Append(
                            Guid.NewGuid(), tenantId, auditEntity, actorId, "OPERATOR_SUBSCRIPTION_RECORDED",
                            "Tenant", tenantId.ToString("D"),
                            $"Orphac recorded subscription terms: plan {planName} ({status}), {seatsText}.",
                            payload, now));
                        await db.SaveChangesAsync(innerCt);
                    }

                    return ProvisionOutcome.Success(new RecordOperatorSubscriptionResponse(termId, newVersion));
                }, ct);
            }
            catch (Exception ex) when (TryMapSubscriptionConflict(ex))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict,
                    "concurrency_conflict", "Subscription recording failed",
                    "The subscription terms changed since you loaded them. Reload and try again.");
            }

            return outcome.ErrorCode is not null
                ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Subscription recording failed", outcome.Message!)
                : Results.Created($"/api/operator/partners/{tenantId}", outcome.Response);
        })
        .RequireAuthorization()
        .RequireOperator()
        .RequireRecentAuth()
        .WithName("RecordOperatorSubscription")
        .Produces<RecordOperatorSubscriptionResponse>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> TransitionPartnerAsync(
        Guid tenantId,
        OperatorLifecycleRequest request,
        string targetStatus,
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

        var reasonText = request!.Reason.Trim();
        var expectedCurrent = targetStatus == TenantStatuses.Suspended ? TenantStatuses.Active : TenantStatuses.Suspended;
        var eventType = targetStatus == TenantStatuses.Suspended ? "PARTNER_SUSPENDED" : "PARTNER_RESUMED";
        var now = clock.GetUtcNow();
        var outcome = await operatorDb.RunAsync(actorId, async (db, innerCt) =>
        {
            string? currentStatus = null;
            await using (var cmd = CreateCommand(db, "SELECT status FROM platform.tenants WHERE tenant_id = @t"))
            {
                cmd.Parameters.AddWithValue("t", tenantId);
                var value = await cmd.ExecuteScalarAsync(innerCt);
                currentStatus = value as string;
            }

            if (currentStatus is null)
            {
                return ProvisionOutcome.Fail("partner_not_found", StatusCodes.Status404NotFound, "The requested partner workspace does not exist.");
            }

            if (currentStatus == TenantStatuses.Archived)
            {
                return ProvisionOutcome.Fail("partner_archived", StatusCodes.Status409Conflict, "Archived workspaces cannot change lifecycle state.");
            }

            if (currentStatus == targetStatus)
            {
                return ProvisionOutcome.Success(new OperatorLifecycleResponse(tenantId, targetStatus, false));
            }

            await using (var cmd = CreateCommand(db, """
                UPDATE platform.tenants
                SET status = @status, updated_at_utc = @now, version = version + 1
                WHERE tenant_id = @t AND status = @expected
                """))
            {
                cmd.Parameters.AddWithValue("status", targetStatus);
                cmd.Parameters.AddWithValue("now", now);
                cmd.Parameters.AddWithValue("t", tenantId);
                cmd.Parameters.AddWithValue("expected", expectedCurrent);
                await cmd.ExecuteNonQueryAsync(innerCt);
            }

            var payload = JsonSerializer.Serialize(new { tenantId, from = currentStatus, to = targetStatus });
            await InsertOperatorAuditAsync(db, actorId, sessionId, eventType, tenantId,
                "Tenant", tenantId.ToString("D"), reasonText, payload, httpContext, now, innerCt);

            Guid? lowestEntityId = null;
            await using (var cmd = CreateCommand(db,
                "SELECT legal_entity_id FROM platform.legal_entities WHERE tenant_id = @t ORDER BY code LIMIT 1"))
            {
                cmd.Parameters.AddWithValue("t", tenantId);
                var value = await cmd.ExecuteScalarAsync(innerCt);
                if (value is Guid g)
                {
                    lowestEntityId = g;
                }
            }

            if (lowestEntityId is { } auditEntity)
            {
                db.AuditEvents.Add(AuditEvent.Append(
                    Guid.NewGuid(), tenantId, auditEntity, actorId, $"OPERATOR_{eventType}",
                    "Tenant", tenantId.ToString("D"),
                    targetStatus == TenantStatuses.Suspended
                        ? "Orphac operator suspended this workspace; members cannot use it until it is resumed."
                        : "Orphac operator resumed this workspace.",
                    payload, now));
                await db.SaveChangesAsync(innerCt);
            }

            return ProvisionOutcome.Success(new OperatorLifecycleResponse(tenantId, targetStatus, true));
        }, ct);

        return outcome.ErrorCode is not null
            ? ProblemResults.Create(httpContext, outcome.Status, outcome.ErrorCode, "Lifecycle change failed", outcome.Message!)
            : Results.Ok(outcome.Response);
    }

    internal static string BuildSetupLink(IConfiguration configuration, string rawToken)
    {
        var baseUrl = configuration["OperatorConsole:CustomerAppBaseUrl"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("OperatorConsole:CustomerAppBaseUrl is required.");
        return $"{baseUrl}/setup-account#token={rawToken}";
    }

    public static async Task<(Guid TokenId, string RawToken)> IssueSetupTokenAsync(
        AtheraDbContext db, Guid userId, Guid? operatorUserId, string purpose, DateTimeOffset now, CancellationToken ct)
    {
        await using (var revoke = CreateCommand(db, """
            UPDATE identity.account_setup_tokens
            SET revoked_at_utc = @now
            WHERE user_id = @user AND used_at_utc IS NULL AND revoked_at_utc IS NULL
            """))
        {
            revoke.Parameters.AddWithValue("now", now);
            revoke.Parameters.AddWithValue("user", userId);
            await revoke.ExecuteNonQueryAsync(ct);
        }

        var tokenBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        var rawToken = Convert.ToBase64String(tokenBytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var hash = UserInvitation.ComputeTokenHash(rawToken);
        var tokenId = Guid.NewGuid();
        var lifetime = purpose == "RESET" ? TimeSpan.FromHours(24) : SetupTokenLifetime;
        await using var insert = CreateCommand(db, """
            INSERT INTO identity.account_setup_tokens
              (token_id, user_id, purpose, token_hash, expires_at_utc, used_at_utc, revoked_at_utc, issued_by_operator_user_id, created_at_utc)
            VALUES
              (@id, @user, @purpose, @hash, @expires, NULL, NULL, @operator, @now)
            """);
        insert.Parameters.AddWithValue("id", tokenId);
        insert.Parameters.AddWithValue("user", userId);
        insert.Parameters.AddWithValue("purpose", purpose);
        insert.Parameters.AddWithValue("hash", hash);
        insert.Parameters.AddWithValue("expires", now.Add(lifetime));
        insert.Parameters.AddWithValue("operator", (object?)operatorUserId ?? DBNull.Value);
        insert.Parameters.AddWithValue("now", now);
        await insert.ExecuteNonQueryAsync(ct);
        return (tokenId, rawToken);
    }

    public static async Task InsertPasswordlessUserAsync(
        AtheraDbContext db, Guid userId, string normalizedEmail, string email, DateTimeOffset now, CancellationToken ct)
    {
        var trimmed = email.Trim();
        await using var cmd = CreateCommand(db, """
            INSERT INTO identity.asp_net_users
              ("Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "EmailConfirmed",
               "SecurityStamp", "ConcurrencyStamp", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
            VALUES
              (@id, @un, @nun, @em, @nem, FALSE, @ss, @cs, FALSE, FALSE, TRUE, 0)
            """);
        cmd.Parameters.AddWithValue("id", userId);
        cmd.Parameters.AddWithValue("un", trimmed);
        cmd.Parameters.AddWithValue("nun", normalizedEmail);
        cmd.Parameters.AddWithValue("em", trimmed);
        cmd.Parameters.AddWithValue("nem", normalizedEmail);
        cmd.Parameters.AddWithValue("ss", Guid.NewGuid().ToString("N"));
        cmd.Parameters.AddWithValue("cs", Guid.NewGuid().ToString("N"));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertWorkspaceProfileAsync(
        AtheraDbContext db, Guid tenantId, OperatorProfilePayload profile, Guid actorId, DateTimeOffset now, CancellationToken ct)
    {
        await using var cmd = CreateCommand(db, """
            INSERT INTO operator.workspace_profiles
              (tenant_id, legal_name, contact_name, contact_email, contact_phone, account_owner_user_id, notes, updated_at_utc, updated_by_user_id, version)
            VALUES
              (@t, @legal, @cname, @cemail, @cphone, @owner, @notes, @now, @actor, 1)
            """);
        cmd.Parameters.AddWithValue("t", tenantId);
        cmd.Parameters.AddWithValue("legal", profile.LegalName.Trim());
        cmd.Parameters.AddWithValue("cname", profile.ContactName.Trim());
        cmd.Parameters.AddWithValue("cemail", profile.ContactEmail.Trim());
        cmd.Parameters.AddWithValue("cphone", (object?)profile.ContactPhone?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("owner", (object?)profile.AccountOwnerUserId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("notes", (object?)profile.Notes?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("now", now);
        cmd.Parameters.AddWithValue("actor", actorId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    internal static async Task InsertOperatorAuditAsync(
        AtheraDbContext db, Guid operatorUserId, Guid sessionId, string eventType, Guid? tenantId,
        string subjectType, string subjectId, string? reason, string payloadJson,
        HttpContext httpContext, DateTimeOffset now, CancellationToken ct)
    {
        await using var cmd = CreateCommand(db, """
            INSERT INTO operator.audit_events
              (event_id, operator_user_id, session_id, event_type, tenant_id, subject_type, subject_id, reason, payload_json, ip, user_agent, occurred_at_utc)
            VALUES
              (@id, @operator, @session, @type, @tenant, @stype, @sid, @reason, @payload::jsonb, @ip, @ua, @now)
            """);
        cmd.Parameters.AddWithValue("id", Guid.NewGuid());
        cmd.Parameters.AddWithValue("operator", operatorUserId);
        cmd.Parameters.AddWithValue("session", sessionId);
        cmd.Parameters.AddWithValue("type", eventType);
        cmd.Parameters.AddWithValue("tenant", (object?)tenantId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("stype", subjectType);
        cmd.Parameters.AddWithValue("sid", subjectId);
        cmd.Parameters.AddWithValue("reason", (object?)reason ?? DBNull.Value);
        cmd.Parameters.AddWithValue("payload", payloadJson);
        var ip = httpContext.Connection.RemoteIpAddress;
        cmd.Parameters.Add(new NpgsqlParameter("ip", NpgsqlTypes.NpgsqlDbType.Inet) { Value = (object?)ip ?? DBNull.Value });
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();
        cmd.Parameters.AddWithValue("ua", userAgent.Length > 0 ? userAgent : (object)DBNull.Value);
        cmd.Parameters.AddWithValue("now", now);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static bool IsValidReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        return trimmed.Length is >= 1 and <= 500;
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static string? ValidatePartnerRequest(CreateOperatorPartnerRequest request, out string? reasonError)
    {
        reasonError = null;
        if (!IsValidReason(request?.Reason))
        {
            reasonError = "A written reason of 1–500 characters is required.";
            return null;
        }

        if (request is null)
        {
            return "A request body is required.";
        }

        if (!IsMasterCode(request.TenantCode) || !IsMasterCode(request.EntityCode))
        {
            return "Workspace and entity codes must be 2–32 uppercase letters, digits, '.', '_' or '-'.";
        }

        if (string.IsNullOrWhiteSpace(request.TenantName) || request.TenantName.Trim().Length > 200
            || string.IsNullOrWhiteSpace(request.EntityName) || request.EntityName.Trim().Length > 200)
        {
            return "Workspace and entity names are required (up to 200 characters).";
        }

        if (string.IsNullOrWhiteSpace(request.Admin?.Email) || !request.Admin.Email.Contains('@')
            || string.IsNullOrWhiteSpace(request.Admin.DisplayName) || request.Admin.DisplayName.Trim().Length > 160)
        {
            return "The first administrator needs a valid email and a display name of 1–160 characters.";
        }

        if (request.Profile is null
            || string.IsNullOrWhiteSpace(request.Profile.LegalName)
            || string.IsNullOrWhiteSpace(request.Profile.ContactName)
            || string.IsNullOrWhiteSpace(request.Profile.ContactEmail)
            || !request.Profile.ContactEmail.Contains('@')
            || request.Profile.Notes is { Length: > 4000 })
        {
            return "The commercial profile needs a legal name, contact name, valid contact email and notes under 4000 characters.";
        }

        return null;
    }

    private static bool IsMasterCode(string? raw)
    {
        var trimmed = raw?.Trim() ?? string.Empty;
        return trimmed.Length is >= 2 and <= 32
            && trimmed.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');
    }

    public static NpgsqlCommand CreateCommand(AtheraDbContext db, string sql)
    {
        var cmd = (NpgsqlCommand)db.Database.GetDbConnection().CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = (NpgsqlTransaction?)db.Database.CurrentTransaction?.GetDbTransaction();
        return cmd;
    }

    private static async Task<int> ScalarIntAsync(AtheraDbContext db, string sql, params object[] parametersAndCt)
    {
        var ct = (CancellationToken)parametersAndCt[^1];
        await using var cmd = CreateCommand(db, sql);
        foreach (var (name, value) in parametersAndCt[..^1].Cast<(string, object)>())
        {
            cmd.Parameters.AddWithValue(name, value);
        }

        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result);
    }

    /// <summary>
    /// Maps a committed-or-uncommitted unique violation to the operator-facing 409
    /// shape. Concurrent provisioning can pass the pre-check SELECTs and collide on
    /// the real unique indexes; the rolling-back transaction leaves nothing behind.
    /// </summary>
    internal static bool TryMapSubscriptionConflict(Exception exception)
    {
        var postgres = exception as PostgresException
            ?? (exception as DbUpdateException)?.InnerException as PostgresException;
        return postgres?.SqlState == PostgresErrorCodes.UniqueViolation
            && postgres.ConstraintName == "uq_subscription_terms_tenant_version";
    }

    internal static bool TryMapUniqueViolation(Exception exception, out string? errorCode, out string? message)
    {
        errorCode = null;
        message = null;
        var postgres = exception as PostgresException
            ?? (exception as DbUpdateException)?.InnerException as PostgresException;
        if (postgres?.SqlState != PostgresErrorCodes.UniqueViolation)
        {
            return false;
        }

        switch (postgres.ConstraintName)
        {
            case "IX_tenants_code":
            case "IX_legal_entities_tenant_id_code":
                errorCode = "partner_code_taken";
                message = "A workspace with that code already exists.";
                return true;
            case "UserNameIndex":
                errorCode = "admin_account_exists";
                message = "That email already has an account. Use another email for the first administrator.";
                return true;
            default:
                return false;
        }
    }

    private sealed record ProvisionOutcome(string? ErrorCode, int Status, string? Message, object? Response)
    {
        public static ProvisionOutcome Fail(string code, int status, string message) => new(code, status, message, null);
        public static ProvisionOutcome Success(object response) => new(null, 0, null, response);
    }
}
