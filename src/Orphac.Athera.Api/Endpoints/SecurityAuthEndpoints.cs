using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

/// <summary>
/// Account security endpoints: password/TOTP login challenge, step-up,
/// own-session management, self security-event listing and passkey ceremonies.
/// Session rows remain the source of truth for elevated powers; every
/// elevated check binds to the validated (user,sid) from the ticket store.
/// </summary>
public static class SecurityAuthEndpoints
{
    internal const string MfaNonceClaim = "athera:mfa-nonce";
    private const string PasskeyOperationAttest = "attest";
    private const string PasskeyOperationAssert = "assert";
    private static readonly TimeSpan PasskeyStateLifetime = TimeSpan.FromMinutes(5);

    public static IEndpointRouteBuilder MapSecurityAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/mfa/challenge", async (
            MfaChallengeRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TenantScopeExecutor scopeExecutor,
            IAntiforgery antiforgery,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (httpContext.User.Identity?.IsAuthenticated == true)
            {
                return SessionConflict(httpContext);
            }

            var hasCode = !string.IsNullOrWhiteSpace(request.Code);
            var hasRecovery = !string.IsNullOrWhiteSpace(request.RecoveryCode);
            var cleanCode = (request.Code ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty);
            var cleanRecovery = (request.RecoveryCode ?? string.Empty).Replace(" ", string.Empty);
            if (hasCode == hasRecovery
                || (hasCode && cleanCode.Length is 0 or > 10)
                || (hasRecovery && cleanRecovery.Length is 0 or > 64))
            {
                return ChallengeInvalid(httpContext);
            }

            var pending = await httpContext.AuthenticateAsync(IdentityConstants.TwoFactorUserIdScheme);
            var userIdRaw = pending.Principal?.FindFirstValue(ClaimTypes.Name);
            var nonceRaw = pending.Principal?.FindFirstValue(MfaNonceClaim);
            if (!pending.Succeeded
                || !Guid.TryParse(userIdRaw, out var userId)
                || !Guid.TryParse(nonceRaw, out var nonce))
            {
                return ChallengeInvalid(httpContext);
            }

            ApplicationUser? user = null;
            var outcome = await ActorScope.InActorScopeAsync(
                db, userId, async innerCt =>
                {
                    var now = clock.GetUtcNow();
                    await db.Database.ExecuteSqlInterpolatedAsync(
                        $"SELECT pg_advisory_xact_lock(hashtextextended({nonce.ToString("N")}, 0))", innerCt);
                    await db.Database.ExecuteSqlInterpolatedAsync(
                        $"SELECT 1 FROM identity.asp_net_users WHERE \"Id\" = {userId} FOR UPDATE", innerCt);
                    user = await userManager.FindByIdAsync(userId.ToString("D"));

                    var challenge = await db.LoginChallenges.SingleOrDefaultAsync(
                        c => c.ChallengeId == nonce && c.UserId == userId, innerCt);
                    var account = await db.UserAccounts.SingleOrDefaultAsync(x => x.UserId == userId, innerCt);

                    var plane = httpContext.RequestServices.GetRequiredService<AtheraPlaneKind>();
                    var stale = user is null
                        || !user.TwoFactorEnabled
                        || challenge is null
                        || challenge.ExpiresAtUtc <= now
                        || !string.Equals(
                            challenge.SecurityStamp,
                            await userManager.GetSecurityStampAsync(user!),
                            StringComparison.Ordinal)
                        || await userManager.IsLockedOutAsync(user)
                        || account is not { IsActive: true }
                        || await PlaneSignInRules.IsWrongPlaneAsync(db, userId, plane, innerCt);
                    if (stale)
                    {
                        if (challenge is not null)
                        {
                            db.LoginChallenges.Remove(challenge);
                            await db.SaveChangesAsync(innerCt);
                        }

                        return "invalid";
                    }

                    VerifiedAuthGrantContext.Set(
                        httpContext,
                        hasRecovery ? VerifiedAuthGrant.PasswordAndRecovery : VerifiedAuthGrant.PasswordAndMfa);
                    SignInResult result;
                    try
                    {
                        result = hasRecovery
                            ? await signInManager.TwoFactorRecoveryCodeSignInAsync(cleanRecovery)
                            : await signInManager.TwoFactorAuthenticatorSignInAsync(
                                cleanCode, isPersistent: challenge!.RememberMe, rememberClient: false);
                    }
                    finally
                    {
                        VerifiedAuthGrantContext.Clear(httpContext);
                    }

                    if (result.Succeeded)
                    {
                        db.LoginChallenges.Remove(challenge!);
                        account!.RecordSignIn(now);
                        await db.SaveChangesAsync(innerCt);
                        return "signed_in";
                    }

                    // TwoFactorRecoveryCodeSignInAsync does not count bad
                    // codes; the authenticator path already counts internally.
                    var locked = result.IsLockedOut;
                    if (hasRecovery)
                    {
                        var failed = await userManager.AccessFailedAsync(user!);
                        locked = failed.Succeeded && await userManager.IsLockedOutAsync(user!);
                    }

                    AccountSecurityEvents.Append(
                        db, userId, null, AccountSecurityEvents.MfaFailed,
                        httpContext.Connection.RemoteIpAddress,
                        httpContext.Request.Headers.UserAgent.ToString(), now);
                    await db.SaveChangesAsync(innerCt);
                    return locked ? "locked" : "failed";
                },
                ct, httpContext);

            switch (outcome)
            {
                case "invalid":
                    await httpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
                    return ChallengeInvalid(httpContext);
                case "locked":
                    await httpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
                    return ProblemResults.Create(httpContext, StatusCodes.Status423Locked, "account_locked", "Account locked", "Too many failed sign-in attempts. Wait before trying again.");
                case "failed":
                    return ChallengeInvalid(httpContext);
                default:
                    return await HealthAndAuthEndpoints.FinishLoginAsync(
                        user!, antiforgery, scopeExecutor, httpContext, ct);
            }
        })
        .AllowAnonymous()
        .WithName("CompleteMfaLogin")
        .Produces<AuthSessionResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
        .Produces<ProblemDetails>(StatusCodes.Status423Locked);

        app.MapPost("/api/auth/step-up", async (
            StepUpRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IPasskeyHandler<ApplicationUser> passkeyHandler,
            PasskeyRelyingParty relyingParty,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var sessionId))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "unauthenticated", "Authentication required", "Sign in to complete step-up authentication.");
            }

            var method = request.Method?.Trim().ToLowerInvariant() ?? string.Empty;
            var credentialJson = request.Credential is { ValueKind: JsonValueKind.Object or JsonValueKind.Array } c
                ? c.GetRawText()
                : null;
            var hasPassword = !string.IsNullOrEmpty(request.Password);
            var hasCode = !string.IsNullOrWhiteSpace(request.Code);
            var proofCount = (hasPassword ? 1 : 0) + (hasCode ? 1 : 0) + (credentialJson is not null ? 1 : 0);
            var methodMatches = method switch
            {
                "password" => hasPassword && (request.Password!.Length <= 256),
                "totp" => hasCode && request.Code!.Replace(" ", string.Empty).Replace("-", string.Empty).Length is >= 6 and <= 10,
                "passkey" => credentialJson is not null && credentialJson.Length <= 1_048_576,
                _ => false
            };
            if (!methodMatches || proofCount != 1)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status400BadRequest, "invalid_step_up_request", "Invalid step-up request", "Provide exactly one step-up proof matching the declared method.");
            }

            DateTimeOffset? sudoUntil;
            try
            {
                sudoUntil = await ActorScope.InActorScopeAsync(
                db, userId, async innerCt =>
                {
                    var (user, session) = await SessionRotation.LockCurrentAsync(
                        httpContext, db, userManager, clock, requireRecent: false, innerCt);
                    var now = clock.GetUtcNow();
                    var proofOk = false;
                    var elevateToMfa = false;
                    switch (method)
                    {
                        case "password":
                            var check = await signInManager.CheckPasswordSignInAsync(
                                user, request.Password!, lockoutOnFailure: true);
                            proofOk = check.Succeeded;
                            break;
                        case "totp":
                            if (user.TwoFactorEnabled)
                            {
                                var clean = request.Code!.Replace(" ", string.Empty).Replace("-", string.Empty);
                                proofOk = await userManager.VerifyTwoFactorTokenAsync(
                                    user, userManager.Options.Tokens.AuthenticatorTokenProvider, clean);
                                if (proofOk)
                                {
                                    await userManager.ResetAccessFailedCountAsync(user);
                                    elevateToMfa = true;
                                }
                                else
                                {
                                    await userManager.AccessFailedAsync(user);
                                }
                            }
                            break;
                        case "passkey":
                            var state = await ConsumePasskeyStateAsync(db, sessionId, userId, PasskeyOperationAssert, now, innerCt);
                            if (state is not null && relyingParty.IsConfigured)
                            {
                                var assertion = await passkeyHandler.PerformAssertionAsync(
                                    new PasskeyAssertionContext
                                    {
                                        HttpContext = httpContext,
                                        CredentialJson = credentialJson!,
                                        AssertionState = state
                                    });
                                proofOk = assertion.Succeeded && assertion.User?.Id == user.Id;
                                if (proofOk)
                                {
                                    proofOk = (await userManager.AddOrUpdatePasskeyAsync(assertion.User!, assertion.Passkey!)).Succeeded;
                                    elevateToMfa = proofOk;
                                }
                            }
                            break;
                    }

                    var (ip, ua) = (httpContext.Connection.RemoteIpAddress, httpContext.Request.Headers.UserAgent.ToString());
                    if (!proofOk)
                    {
                        AccountSecurityEvents.Append(db, userId, sessionId, AccountSecurityEvents.StepUpFailed, ip, ua, now);
                        await db.SaveChangesAsync(innerCt);
                        return (DateTimeOffset?)null;
                    }

                    now = clock.GetUtcNow();
                    var elevatedUntil = now.AddMinutes(5) < session.AbsoluteExpiry
                        ? now.AddMinutes(5)
                        : session.AbsoluteExpiry;
                    var affected = await db.Database.ExecuteSqlInterpolatedAsync($"""
                        UPDATE identity.user_sessions s
                        SET sudo_until = {elevatedUntil},
                            auth_time = {now},
                            amr = CASE WHEN {elevateToMfa} AND NOT ('mfa' = ANY(s.amr))
                                       THEN array_append(s.amr, 'mfa')
                                       ELSE s.amr END
                        WHERE s.session_id = {sessionId}
                          AND s.user_id = {userId}
                          AND s.revoked_at IS NULL
                          AND s.retired_at IS NULL
                        """, innerCt);

                    if (affected != 1)
                    {
                        throw new SessionRotationException("The live session row could not be elevated.");
                    }
                    AccountSecurityEvents.Append(db, userId, sessionId, AccountSecurityEvents.StepUpSucceeded, ip, ua, now);
                    await db.SaveChangesAsync(innerCt);
                    // Rotate the session handle as the last successful
                    // operation: the replacement row atomically clones the
                    // just-elevated sudo/amr state, and the new cookie is
                    // published only when this transaction commits.
                    await SessionRotation.SignInAsync(httpContext, signInManager, user, session);
                    return elevatedUntil;
                },
                ct, httpContext);
            }
            catch (SessionRotationException ex)
            {
                return ex.ToResult(httpContext);
            }

            if (sudoUntil is null)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status403Forbidden, "step_up_failed", "Step-up authentication failed", "The provided proof could not be verified. No elevation was granted.");
            }

            return Results.Ok(new StepUpResponse(true, sudoUntil.Value));
        })
        .RequireAuthorization()
        .WithName("StepUp")
        .Produces<StepUpResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapGet("/api/auth/sessions", async (
            UserManager<ApplicationUser> userManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var currentSid))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "unauthenticated", "Authentication required", "Sign in to view sessions.");
            }

            var now = clock.GetUtcNow();
            var sessions = await ActorScope.InActorScopeAsync(
                db, userId, async innerCt =>
                    await db.UserSessions.AsNoTracking()
                        .Where(s => s.UserId == userId && s.RevokedAt == null
                            && s.RetiredAt == null
                            && s.IdleExpiry > now && s.AbsoluteExpiry > now)
                        .OrderByDescending(s => s.SessionId == currentSid)
                        .ThenByDescending(s => s.LastSeenAt)
                        .Take(50)
                        .Select(s => new AuthSessionItemResponse(
                            s.SessionId, s.CreatedAt, s.LastSeenAt, s.AbsoluteExpiry,
                            s.Ip != null ? s.Ip.ToString() : null, s.UserAgent,
                            s.SessionId == currentSid))
                        .ToListAsync(innerCt),
                ct);
            return Results.Ok(new AuthSessionListResponse(sessions));
        })
        .RequireAuthorization()
        .WithName("ListAuthSessions")
        .Produces<AuthSessionListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);

        app.MapDelete("/api/auth/sessions/{sessionId:guid}", async (
            Guid sessionId,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var currentSid);
            var now = clock.GetUtcNow();
            var revoked = await ActorScope.InActorScopeAsync(
                db, userId, async innerCt =>
                {
                    var affected = await db.Database.ExecuteSqlInterpolatedAsync($"""
                        UPDATE identity.user_sessions s
                        SET revoked_at = {now}
                        WHERE s.session_id = {sessionId}
                          AND s.user_id = {userId}
                          AND s.revoked_at IS NULL
                          AND s.retired_at IS NULL
                        """, innerCt);
                    if (affected == 1)
                    {
                        AccountSecurityEvents.Append(
                            db, userId, sessionId, AccountSecurityEvents.SessionRevoked,
                            httpContext.Connection.RemoteIpAddress,
                            httpContext.Request.Headers.UserAgent.ToString(), now);
                        await db.SaveChangesAsync(innerCt);
                    }

                    return affected == 1;
                },
                ct, httpContext);

            if (sessionId == currentSid)
            {
                await signInManager.SignOutAsync();
            }

            return Results.Ok(new RevokeSessionResponse(revoked));
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("RevokeAuthSession")
        .Produces<RevokeSessionResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapPost("/api/auth/sessions/revoke-others", async (
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var currentSid);
            var now = clock.GetUtcNow();
            var count = await ActorScope.InActorScopeAsync(
                db, userId, innerCt => RevokeOtherSessionsAsync(db, userId, currentSid, httpContext, now, innerCt),
                ct, httpContext);

            return Results.Ok(new RevokeOtherSessionsResponse(count));
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("RevokeOtherAuthSessions")
        .Produces<RevokeOtherSessionsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapGet("/api/auth/security-events", async (
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out _))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "unauthenticated", "Authentication required", "Sign in to view security events.");
            }

            var events = await ActorScope.InActorScopeAsync(
                db, userId, async innerCt =>
                    await db.AccountSecurityEvents.AsNoTracking()
                        .Where(e => e.UserId == userId)
                        .OrderByDescending(e => e.OccurredAtUtc)
                        .ThenByDescending(e => e.EventId)
                        .Take(50)
                        .Select(e => new SecurityEventItemResponse(
                            e.EventType, e.OccurredAtUtc, e.Ip != null ? e.Ip.ToString() : null))
                        .ToListAsync(innerCt),
                ct);
            return Results.Ok(new SecurityEventListResponse(events));
        })
        .RequireAuthorization()
        .WithName("ListSecurityEvents")
        .Produces<SecurityEventListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);

        MapPasskeyEndpoints(app);

        return app;
    }

    private static void MapPasskeyEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/passkeys/register/options", async (
            UserManager<ApplicationUser> userManager,
            IPasskeyHandler<ApplicationUser> passkeyHandler,
            PasskeyRelyingParty relyingParty,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!relyingParty.IsConfigured)
            {
                return PasskeysUnavailable(httpContext);
            }

            StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var sessionId);
            var user = await userManager.FindByIdAsync(userId.ToString("D"));
            if (user is null)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "unauthenticated", "Authentication required", "Sign in to enroll a passkey.");
            }

            var account = await db.UserAccounts.AsNoTracking()
                .SingleOrDefaultAsync(x => x.UserId == userId, ct);
            var options = await ActorScope.InActorScopeAsync(db, userId, _ => passkeyHandler.MakeCreationOptionsAsync(
                new PasskeyUserEntity
                {
                    Id = user.Id.ToString("D"),
                    Name = user.UserName ?? user.Email ?? user.Id.ToString("D"),
                    DisplayName = account?.DisplayName ?? user.UserName ?? user.Id.ToString("D")
                },
                httpContext), ct);

            var now = clock.GetUtcNow();
            var stored = await ActorScope.InActorScopeAsync(
                db, userId, async innerCt =>
                    await db.Database.ExecuteSqlInterpolatedAsync($"""
                        UPDATE identity.user_sessions s
                        SET passkey_state = {options.AttestationState},
                            passkey_operation = {PasskeyOperationAttest},
                            passkey_expires_at = {now.Add(PasskeyStateLifetime)}
                        WHERE s.session_id = {sessionId}
                          AND s.user_id = {userId}
                          AND s.revoked_at IS NULL
                          AND s.retired_at IS NULL
                          AND s.idle_expiry > {now}
                          AND s.absolute_expiry > {now}
                        """, innerCt),
                ct, httpContext);
            if (stored != 1)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "session_expired", "Session expired", "Your session is no longer active.");
            }

            return Results.Ok(new PasskeyOptionsResponse(options.CreationOptionsJson));
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("PasskeyRegisterOptions")
        .Produces<PasskeyOptionsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status503ServiceUnavailable);

        app.MapPost("/api/auth/passkeys/register", async (
            PasskeyRegistrationRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IPasskeyHandler<ApplicationUser> passkeyHandler,
            PasskeyRelyingParty relyingParty,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!relyingParty.IsConfigured)
            {
                return PasskeysUnavailable(httpContext);
            }

            StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var sessionId);
            var credentialJson = request.Credential.ValueKind is JsonValueKind.Object or JsonValueKind.Array
                ? request.Credential.GetRawText()
                : null;
            if (credentialJson is null || credentialJson.Length > 1_048_576)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status400BadRequest, "invalid_passkey_credential", "Invalid passkey credential", "Provide the serialized WebAuthn credential response.");
            }

            var outcome = false;
            try
            {
                outcome = await ActorScope.InActorScopeAsync(
                db, userId, async innerCt =>
                {
                    var (user, session) = await SessionRotation.LockCurrentAsync(
                        httpContext, db, userManager, clock, requireRecent: true, innerCt);
                    var now = clock.GetUtcNow();
                    var state = await ConsumePasskeyStateAsync(db, sessionId, userId, PasskeyOperationAttest, now, innerCt);
                    if (state is null)
                    {
                        return false;
                    }

                    var attestation = await passkeyHandler.PerformAttestationAsync(
                        new PasskeyAttestationContext
                        {
                            HttpContext = httpContext,
                            CredentialJson = credentialJson,
                            AttestationState = state
                        });
                    if (!attestation.Succeeded
                        || attestation.Passkey is null
                        || !string.Equals(attestation.UserEntity?.Id, user.Id.ToString("D"), StringComparison.Ordinal))
                    {
                        await db.SaveChangesAsync(innerCt);
                        return false;
                    }

                    if (!(await userManager.AddOrUpdatePasskeyAsync(user, attestation.Passkey)).Succeeded)
                    {
                        return false;
                    }
                    AccountSecurityEvents.Append(
                        db, userId, sessionId, AccountSecurityEvents.PasskeyRegistered,
                        httpContext.Connection.RemoteIpAddress,
                        httpContext.Request.Headers.UserAgent.ToString(), now);
                    await db.SaveChangesAsync(innerCt);
                    // Completed passkey registration is a credential change:
                    // rotate the handle inside the same transaction.
                    await SessionRotation.SignInAsync(httpContext, signInManager, user, session);
                    return true;
                },
                ct, httpContext);
            }
            catch (SessionRotationException ex)
            {
                return ex.ToResult(httpContext);
            }

            if (!outcome)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status400BadRequest, "passkey_attestation_failed", "Passkey registration failed", "The passkey ceremony could not be verified.");
            }

            return Results.Ok(new PasskeyRegistrationResponse(true));
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("PasskeyRegister")
        .Produces<PasskeyRegistrationResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status503ServiceUnavailable);

        app.MapPost("/api/auth/step-up/passkey/options", async (
            UserManager<ApplicationUser> userManager,
            IPasskeyHandler<ApplicationUser> passkeyHandler,
            PasskeyRelyingParty relyingParty,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!relyingParty.IsConfigured)
            {
                return PasskeysUnavailable(httpContext);
            }

            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var sessionId))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "unauthenticated", "Authentication required", "Sign in for passkey step-up.");
            }

            var user = await userManager.FindByIdAsync(userId.ToString("D"));
            if (user is null)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "unauthenticated", "Authentication required", "Sign in for passkey step-up.");
            }

            var options = await ActorScope.InActorScopeAsync(db, userId,
                _ => passkeyHandler.MakeRequestOptionsAsync(user, httpContext), ct);
            var now = clock.GetUtcNow();
            var stored = await ActorScope.InActorScopeAsync(
                db, userId, async innerCt =>
                    await db.Database.ExecuteSqlInterpolatedAsync($"""
                        UPDATE identity.user_sessions s
                        SET passkey_state = {options.AssertionState},
                            passkey_operation = {PasskeyOperationAssert},
                            passkey_expires_at = {now.Add(PasskeyStateLifetime)}
                        WHERE s.session_id = {sessionId}
                          AND s.user_id = {userId}
                          AND s.revoked_at IS NULL
                          AND s.retired_at IS NULL
                          AND s.idle_expiry > {now}
                          AND s.absolute_expiry > {now}
                        """, innerCt),
                ct, httpContext);
            if (stored != 1)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "session_expired", "Session expired", "Your session is no longer active.");
            }

            return Results.Ok(new PasskeyOptionsResponse(options.RequestOptionsJson));
        })
        .RequireAuthorization()
        .WithName("PasskeyStepUpOptions")
        .Produces<PasskeyOptionsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status503ServiceUnavailable);
    }

    /// <summary>
    /// Atomically consumes the one-use passkey ceremony state bound to the live
    /// session row: the row is locked and cleared before the verifier runs, so
    /// replay is impossible and consumption commits even on invalid input.
    /// </summary>
    private static async Task<string?> ConsumePasskeyStateAsync(
        AtheraDbContext db, Guid sessionId, Guid userId, string operation, DateTimeOffset now, CancellationToken ct)
    {
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        await using var cmd = (NpgsqlCommand)conn.CreateCommand();
        cmd.Transaction = (NpgsqlTransaction)db.Database.CurrentTransaction!.GetDbTransaction();
        cmd.CommandText = """
            WITH locked AS (
                SELECT passkey_state
                FROM identity.user_sessions
                WHERE session_id = @sid
                  AND user_id = @uid
                  AND revoked_at IS NULL
                  AND retired_at IS NULL
                  AND absolute_expiry > @now AND idle_expiry > @now
                  AND passkey_operation = @op
                  AND passkey_state IS NOT NULL
                  AND passkey_expires_at > @now
                FOR UPDATE
            )
            UPDATE identity.user_sessions s
            SET passkey_state = NULL, passkey_operation = NULL, passkey_expires_at = NULL
            FROM locked l
            WHERE s.session_id = @sid
            RETURNING l.passkey_state
            """;
        cmd.Parameters.AddWithValue("sid", sessionId);
        cmd.Parameters.AddWithValue("uid", userId);
        cmd.Parameters.AddWithValue("op", operation);
        cmd.Parameters.AddWithValue("now", now);
        return await cmd.ExecuteScalarAsync(ct) as string;
    }

    internal static async Task<int> RevokeOtherSessionsAsync(AtheraDbContext db, Guid userId, Guid currentSid,
        HttpContext httpContext, DateTimeOffset now, CancellationToken ct)
    {
        var revoked = await db.Database.SqlQuery<Guid>($"""
            UPDATE identity.user_sessions SET revoked_at = {now}
            WHERE user_id = {userId} AND session_id <> {currentSid} AND revoked_at IS NULL AND retired_at IS NULL
            RETURNING session_id AS "Value"
            """).ToListAsync(ct);
        foreach (var sid in revoked)
        {
            AccountSecurityEvents.Append(db, userId, sid, AccountSecurityEvents.SessionRevoked,
                httpContext.Connection.RemoteIpAddress, httpContext.Request.Headers.UserAgent.ToString(), now);
        }
        await db.SaveChangesAsync(ct);
        return revoked.Count;
    }

    private static IResult SessionConflict(HttpContext httpContext)
        => ProblemResults.Create(httpContext, StatusCodes.Status409Conflict, "session_conflict", "Active session", "An authenticated session already exists. Sign out before starting another sign-in.");

    private static IResult ChallengeInvalid(HttpContext httpContext)
        => ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "mfa_challenge_invalid", "Invalid MFA challenge", "The verification code or pending challenge is invalid. Sign in again.");

    private static IResult PasskeysUnavailable(HttpContext httpContext)
        => ProblemResults.Create(httpContext, StatusCodes.Status503ServiceUnavailable, "passkeys_not_configured", "Passkeys unavailable", "Passkey relying-party configuration is missing.");
}
