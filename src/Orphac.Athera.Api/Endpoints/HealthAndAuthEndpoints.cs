using System.Diagnostics.Metrics;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static class HealthAndAuthEndpoints
{
    private static readonly Meter AuthenticationMeter = new("Orphac.Athera.Api.Authentication");
    private static readonly Counter<long> UnknownAccountLoginAttempts = AuthenticationMeter.CreateCounter<long>(
        "athera.authentication.unknown_account_login_attempts",
        unit: "{attempt}",
        description: "Login attempts for identifiers that do not resolve to an account.");

    public static IEndpointRouteBuilder MapHealthAndAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", async (AtheraDbContext db, HttpContext httpContext, CancellationToken ct) =>
        {
            SetNoStoreHeaders(httpContext);
            try
            {
                await db.Database.ExecuteSqlRawAsync("SELECT 1", ct);
                return Results.Ok(new HealthResponse("ok", "Orphac.Athera.Api", DateTimeOffset.UtcNow));
            }
            catch (Exception)
            {
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status503ServiceUnavailable,
                    "database_unavailable",
                    "Database unavailable",
                    "PostgreSQL health check failed.");
            }
        })
        .AllowAnonymous()
        .WithName("GetHealth")
        .Produces<HealthResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status503ServiceUnavailable);

        app.MapGet("/api/auth/csrf", (IAntiforgery antiforgery, HttpContext httpContext) =>
        {
            SetNoStoreHeaders(httpContext);
            var tokens = antiforgery.GetAndStoreTokens(httpContext);
            return Results.Ok(new CsrfTokenResponse(
                tokens.HeaderName ?? "X-CSRF-Token",
                tokens.RequestToken ?? string.Empty));
        })
        .AllowAnonymous()
        .WithName("GetCsrfToken")
        .Produces<CsrfTokenResponse>(StatusCodes.Status200OK);

        app.MapPost("/api/auth/login", async (
            LoginRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TenantScopeExecutor scopeExecutor,
            IAntiforgery antiforgery,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            SetNoStoreHeaders(httpContext);

            var normalizedEmail = request.Email?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrEmpty(request.Password))
            {
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status400BadRequest,
                    "validation_error",
                    "Missing credentials",
                    "Email and password are required.");
            }

            if (httpContext.User.Identity?.IsAuthenticated == true)
            {
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status409Conflict,
                    "session_conflict",
                    "Active session",
                    "An authenticated session already exists. Sign out before signing in again.");
            }

            var user = await userManager.FindByEmailAsync(normalizedEmail);
            if (user is null)
            {
                // Anonymous identifiers are attacker-controlled. Keep them out of
                // append-only account audit storage and record fixed-cardinality
                // aggregate telemetry instead.
                UnknownAccountLoginAttempts.Add(1);
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status401Unauthorized,
                    "invalid_credentials",
                    "Invalid credentials",
                    "The email or password is incorrect.");
            }

            var outcome = await ActorScope.InActorScopeAsync(
                db, user.Id, async innerCt =>
                {
                    var account = await db.UserAccounts.SingleOrDefaultAsync(x => x.UserId == user.Id, innerCt);
                    if (account is not { IsActive: true })
                    {
                        var validPassword = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
                        AuditKnownAccountLoginFailure(db, user.Id, httpContext, clock);
                        await db.SaveChangesAsync(innerCt);
                        return (State: validPassword.Succeeded ? "inactive" : "failed", Nonce: Guid.Empty);
                    }

                    VerifiedAuthGrantContext.Set(httpContext, VerifiedAuthGrant.PasswordOnly);
                    SignInResult result;
                    try
                    {
                        result = await signInManager.PasswordSignInAsync(
                            user, request.Password, request.RememberMe, lockoutOnFailure: true);
                    }
                    finally
                    {
                        VerifiedAuthGrantContext.Clear(httpContext);
                    }

                    if (result.Succeeded)
                    {
                        account.RecordSignIn(clock.GetUtcNow());
                        await db.SaveChangesAsync(innerCt);
                        return (State: "signed_in", Nonce: Guid.Empty);
                    }

                    if (result.RequiresTwoFactor)
                    {
                        var nonce = Guid.NewGuid();
                        await db.Database.ExecuteSqlInterpolatedAsync(
                            $"DELETE FROM identity.login_challenges WHERE user_id = {user.Id} AND expires_at_utc <= {clock.GetUtcNow()}", innerCt);
                        db.LoginChallenges.Add(LoginChallenge.Create(
                            nonce,
                            user.Id,
                            await userManager.GetSecurityStampAsync(user) ?? string.Empty,
                            request.RememberMe,
                            clock.GetUtcNow().AddMinutes(5)));
                        await db.SaveChangesAsync(innerCt);
                        return (State: "mfa_required", Nonce: nonce);
                    }

                    AuditKnownAccountLoginFailure(db, user.Id, httpContext, clock);
                    await db.SaveChangesAsync(innerCt);
                    return (State: result.IsLockedOut ? "locked" : "failed", Nonce: Guid.Empty);
                },
                ct, httpContext);

            var account = await db.UserAccounts.AsNoTracking()
                .SingleOrDefaultAsync(x => x.UserId == user.Id, ct);

            switch (outcome.State)
            {
                case "inactive":
                    return ProblemResults.Create(
                        httpContext,
                        StatusCodes.Status403Forbidden,
                        "account_inactive",
                        "Account inactive",
                        "Your account is inactive. Contact an organization administrator.");
                case "locked":
                    return ProblemResults.Create(
                        httpContext,
                        StatusCodes.Status423Locked,
                        "account_locked",
                        "Account locked",
                        "Too many failed sign-in attempts. Wait before trying again.");
                case "failed":
                    return ProblemResults.Create(
                        httpContext,
                        StatusCodes.Status401Unauthorized,
                        "invalid_credentials",
                        "Invalid credentials",
                        "The email or password is incorrect.");
                case "mfa_required":
                    var pendingIdentity = new ClaimsIdentity(IdentityConstants.TwoFactorUserIdScheme);
                    pendingIdentity.AddClaim(new Claim(ClaimTypes.Name, user.Id.ToString("D")));
                    pendingIdentity.AddClaim(new Claim(SecurityAuthEndpoints.MfaNonceClaim, outcome.Nonce.ToString("N")));
                    await httpContext.SignInAsync(
                        IdentityConstants.TwoFactorUserIdScheme,
                        new ClaimsPrincipal(pendingIdentity),
                        new AuthenticationProperties
                        {
                            IsPersistent = false,
                            ExpiresUtc = clock.GetUtcNow().AddMinutes(5)
                        });
                    return ProblemResults.Create(
                        httpContext,
                        StatusCodes.Status401Unauthorized,
                        "mfa_challenge_required",
                        "MFA required",
                        "Multi-factor authentication is required to complete sign-in.");
                default:
                    return await FinishLoginAsync(user!, antiforgery, scopeExecutor, httpContext, ct, account);
            }
        })
        .AllowAnonymous()
        .WithName("Login")
        .Produces<AuthSessionResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status423Locked);

        app.MapPost("/api/auth/logout", async (
            SignInManager<ApplicationUser> signInManager,
            IAntiforgery antiforgery,
            HttpContext httpContext) =>
        {
            SetNoStoreHeaders(httpContext);
            await signInManager.SignOutAsync();
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity());

            var tokens = antiforgery.GetAndStoreTokens(httpContext);
            return Results.Ok(new LogoutResponse(true, tokens.RequestToken ?? string.Empty));
        })
        .AllowAnonymous()
        .WithName("Logout")
        .Produces<LogoutResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapGet("/api/auth/me", async (
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TenantScopeExecutor scopeExecutor,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            SetNoStoreHeaders(httpContext);

            var userIdRaw = userManager.GetUserId(httpContext.User);
            if (!Guid.TryParse(userIdRaw, out var userId))
            {
                await signInManager.SignOutAsync();
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status401Unauthorized,
                    "unauthenticated",
                    "Authentication required",
                    "Sign in to access Orphac Athera.");
            }

            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null || await userManager.IsLockedOutAsync(user))
            {
                await signInManager.SignOutAsync();
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status401Unauthorized,
                    "unauthenticated",
                    "Authentication required",
                    "Your session is no longer valid.");
            }

            var account = await db.UserAccounts
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.UserId == userId, ct);

            if (account is not { IsActive: true })
            {
                await signInManager.SignOutAsync();
                return ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status401Unauthorized,
                    "unauthenticated",
                    "Account inactive",
                    "Your account is inactive or missing.");
            }

            var (workspaceStatus, workspaceCount) = await ResolveWorkspaceAccessSummaryAsync(scopeExecutor, user.Id, ct);
            return Results.Ok(new CurrentUserResponse(
                user.Id,
                user.Email ?? user.UserName ?? string.Empty,
                account.DisplayName,
                account.PreferredLocale,
                account.LastSignedInAtUtc,
                workspaceStatus,
                workspaceCount,
                user.TwoFactorEnabled,
                DevConsole.CanUse(
                    httpContext.RequestServices.GetRequiredService<IHostEnvironment>(),
                    httpContext.RequestServices.GetRequiredService<IConfiguration>(),
                    user.Id)));
        })
        .RequireAuthorization()
        .WithName("GetCurrentUser")
        .Produces<CurrentUserResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);

        app.MapPost("/api/auth/mfa/setup", async (
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            SetNoStoreHeaders(httpContext);
            var user = await userManager.GetUserAsync(httpContext.User);
            if (user is null)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "unauthenticated", "Authentication required", "Sign in to manage MFA.");
            }

            if (user.TwoFactorEnabled)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict, "mfa_already_enabled", "MFA already enabled", "An authenticator is already enrolled.");
            }

            IResult setup;
            try
            {
                setup = await ActorScope.InActorScopeAsync(db, user.Id, async innerCt =>
                {
                    var (lockedUser, session) = await SessionRotation.LockCurrentAsync(
                        httpContext, db, userManager, clock, requireRecent: true, innerCt);
                    if (lockedUser.TwoFactorEnabled)
                    {
                        return (IResult)ProblemResults.Create(httpContext, StatusCodes.Status409Conflict, "mfa_already_enabled", "MFA already enabled", "An authenticator is already enrolled.");
                    }
                    var key = await userManager.GetAuthenticatorKeyAsync(lockedUser);
                    var keyIssued = false;
                    if (string.IsNullOrWhiteSpace(key))
                    {
                        var reset = await userManager.ResetAuthenticatorKeyAsync(lockedUser);
                        if (reset.Succeeded)
                        {
                            key = await userManager.GetAuthenticatorKeyAsync(lockedUser);
                            keyIssued = !string.IsNullOrWhiteSpace(key);
                        }
                    }

                    if (string.IsNullOrWhiteSpace(key))
                    {
                        return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict, "mfa_key_unavailable", "MFA setup unavailable", "Could not prepare authenticator enrollment.");
                    }

                    if (keyIssued)
                    {
                        // Only an actual key issuance is a credential change:
                        // repeat setup reads return the same enrollment and
                        // keep the current handle.
                        await SessionRotation.SignInAsync(httpContext, signInManager, lockedUser, session);
                    }

                    var email = Uri.EscapeDataString(lockedUser.Email ?? lockedUser.UserName ?? lockedUser.Id.ToString("D"));
                    var uri = $"otpauth://totp/Orphac%20Athera:{email}?secret={key}&issuer=Orphac%20Athera&digits=6";
                    return Results.Ok(new MfaSetupResponse(key, uri));
                }, ct, httpContext);
            }
            catch (SessionRotationException ex)
            {
                return ex.ToResult(httpContext);
            }
            return setup;
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("SetupMfa")
        .Produces<MfaSetupResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapPost("/api/auth/mfa/verify", async (
            MfaVerifyRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            SetNoStoreHeaders(httpContext);
            var user = await userManager.GetUserAsync(httpContext.User);
            if (user is null)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized, "unauthenticated", "Authentication required", "Sign in to verify MFA.");
            }

            var cleanCode = (request.Code ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty);
            if (string.IsNullOrWhiteSpace(cleanCode))
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status400BadRequest, "mfa_code_required", "Verification code required", "Enter the 6-digit authenticator code.");
            }

            StepUpRequirement.TryGetValidatedSession(httpContext, out _, out var currentSid);
            var nowUtc = clock.GetUtcNow();
            IResult verified;
            try
            {
                verified = await ActorScope.InActorScopeAsync(db, user.Id, async innerCt =>
            {
                var (lockedUser, session) = await SessionRotation.LockCurrentAsync(
                    httpContext, db, userManager, clock, requireRecent: true, innerCt);
                if (lockedUser.TwoFactorEnabled)
                {
                    return (IResult)ProblemResults.Create(httpContext, StatusCodes.Status409Conflict, "mfa_already_enabled", "MFA already enabled", "Use step-up to verify an enrolled authenticator.");
                }
                var isValid = await userManager.VerifyTwoFactorTokenAsync(
                    lockedUser,
                    userManager.Options.Tokens.AuthenticatorTokenProvider,
                    cleanCode);
                if (!isValid)
                {
                    await userManager.AccessFailedAsync(lockedUser);
                    AccountSecurityEvents.Append(db, lockedUser.Id, currentSid, AccountSecurityEvents.MfaFailed,
                        httpContext.Connection.RemoteIpAddress, httpContext.Request.Headers.UserAgent.ToString(), nowUtc);
                    await db.SaveChangesAsync(innerCt);
                    return (IResult)ProblemResults.Create(httpContext, StatusCodes.Status400BadRequest, "mfa_code_invalid", "Invalid verification code", "The 6-digit authenticator code could not be verified.");
                }

                var enabled = await userManager.SetTwoFactorEnabledAsync(lockedUser, true);
                if (!enabled.Succeeded)
                {
                    return (IResult)ProblemResults.Create(httpContext, StatusCodes.Status409Conflict, "mfa_enable_failed", "MFA verification failed", "Could not enable multi-factor authentication.");
                }

                // A verified enrollment code is a real factor proof: upgrade
                // this session's amr and revoke all other sessions.
                var (ip, ua) = (httpContext.Connection.RemoteIpAddress, httpContext.Request.Headers.UserAgent.ToString());
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE identity.user_sessions s
                    SET amr = CASE WHEN 'mfa' = ANY(s.amr) THEN s.amr ELSE array_append(s.amr, 'mfa') END
                    WHERE s.session_id = {currentSid}
                      AND s.user_id = {lockedUser.Id}
                      AND s.revoked_at IS NULL
                      AND s.retired_at IS NULL
                    """, innerCt);
                await SecurityAuthEndpoints.RevokeOtherSessionsAsync(db, lockedUser.Id, currentSid, httpContext, nowUtc, innerCt);
                AccountSecurityEvents.Append(db, lockedUser.Id, currentSid, AccountSecurityEvents.MfaEnrolled, ip, ua, nowUtc);
                await db.SaveChangesAsync(innerCt);
                // Rotate the session handle inside the same transaction: the
                // replacement row keeps the just-written 'mfa' amr evidence.
                await SessionRotation.SignInAsync(httpContext, signInManager, lockedUser, session);
                return Results.Ok(new MfaVerifyResponse(true));
            }, ct, httpContext);
            }
            catch (SessionRotationException ex)
            {
                return ex.ToResult(httpContext);
            }

            return verified;
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("VerifyMfa")
        .Produces<MfaVerifyResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<(string Status, int Count)> ResolveWorkspaceAccessSummaryAsync(
        TenantScopeExecutor scopeExecutor,
        Guid userId,
        CancellationToken ct)
    {
        var workspaces = await scopeExecutor.DiscoverWorkspacesForUserAsync(userId, ct);
        var count = workspaces.Sum(t => t.Entities.Count);
        return (count > 0 ? "ACTIVE_WORKSPACES" : "NO_ACTIVE_WORKSPACE", count);
    }

    private static void AuditKnownAccountLoginFailure(
        AtheraDbContext db,
        Guid userId,
        HttpContext httpContext,
        TimeProvider clock)
    {
        AccountSecurityEvents.Append(
            db, userId, sessionId: null, AccountSecurityEvents.LoginFailed,
            httpContext.Connection.RemoteIpAddress,
            httpContext.Request.Headers.UserAgent.ToString(),
            clock.GetUtcNow());
    }

    /// <summary>
    /// Completes an authenticated sign-in after the authentication actor
    /// transaction has committed: rotates the CSRF token against the final
    /// principal and resolves the workspace summary outside the auth scope.
    /// </summary>
    internal static async Task<IResult> FinishLoginAsync(
        ApplicationUser user,
        IAntiforgery antiforgery,
        TenantScopeExecutor scopeExecutor,
        HttpContext httpContext,
        CancellationToken ct,
        UserAccount? account = null)
    {
        httpContext.User = new ClaimsPrincipal(
            await httpContext.RequestServices
                .GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>()
                .CreateAsync(user));
        var rotatedTokens = antiforgery.GetAndStoreTokens(httpContext);
        account ??= await httpContext.RequestServices
            .GetRequiredService<AtheraDbContext>()
            .UserAccounts.AsNoTracking()
            .SingleAsync(x => x.UserId == user.Id, ct);
        var (workspaceStatus, workspaceCount) = await ResolveWorkspaceAccessSummaryAsync(scopeExecutor, user.Id, ct);
        var currentUser = new CurrentUserResponse(
            user.Id,
            user.Email ?? string.Empty,
            account.DisplayName,
            account.PreferredLocale,
            account.LastSignedInAtUtc,
            workspaceStatus,
            workspaceCount,
            user.TwoFactorEnabled,
            DevConsole.CanUse(
                httpContext.RequestServices.GetRequiredService<IHostEnvironment>(),
                httpContext.RequestServices.GetRequiredService<IConfiguration>(),
                user.Id));
        return Results.Ok(new AuthSessionResponse(currentUser, rotatedTokens.RequestToken ?? string.Empty));
    }

    internal static void SetNoStoreHeaders(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store, no-cache, private";
        context.Response.Headers.Pragma = "no-cache";
    }
}
