using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Endpoints;

/// <summary>
/// M20 account credential settings: password, email dual-channel change,
/// authenticator reset/disable, recovery codes and passkey inventory. Every
/// mutation requires a validated session plus a recent step-up proof; every
/// write runs inside the actor-scoped transaction with the user row locked
/// FOR UPDATE so concurrent credential mutations serialize.
/// </summary>
public static class AccountCredentialEndpoints
{
    private const string AccountSettingsProvider = "Athera.AccountSettings";
    private const string PendingEmailTokenName = "pending-email-change";
    private const string PendingMfaResetTokenName = "pending-mfa-reset";
    private static readonly TimeSpan PendingEmailLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan PostConfirmVetoWindow = TimeSpan.FromHours(24);
    private static readonly TimeSpan PendingMfaResetLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan MailSendTimeout = TimeSpan.FromSeconds(10);

    public static IEndpointRouteBuilder MapAccountCredentialEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/password/change", async (
            PasswordChangeRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            var current = request.CurrentPassword ?? string.Empty;
            var replacement = request.NewPassword ?? string.Empty;
            if (current.Length is 0 or > 256 || replacement.Length is 0 or > 256
                || current == replacement)
            {
                return BadRequest(httpContext, "password_change_rejected", "Password change rejected", "Provide the current password and a different valid new password.");
            }

            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                var check = await signInManager.CheckPasswordSignInAsync(
                    m.User, current, lockoutOnFailure: true);
                if (!check.Succeeded)
                {
                    // Expected failure: persist only the failed-attempt counter
                    // and the audit row, never a credential mutation.
                    AppendEvent(db, m, AccountSecurityEvents.LoginFailed, httpContext);
                    await db.SaveChangesAsync(innerCt);
                    return ProblemResults.Create(httpContext,
                        check.IsLockedOut ? StatusCodes.Status423Locked : StatusCodes.Status400BadRequest,
                        "password_change_failed", "Password change failed",
                        "The current password could not be verified.");
                }

                var changed = await userManager.ChangePasswordAsync(m.User, current, replacement);
                if (!changed.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status400BadRequest,
                        "password_change_failed", "Password change failed",
                        "The new password does not meet the requirements.");
                }

                await FinishCredentialMutationAsync(db, m, httpContext, innerCt,
                    AccountSecurityEvents.PasswordChanged);
                return Results.NoContent();
            }, signInManager);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("ChangePassword")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status423Locked);

        app.MapPost("/api/auth/email/change", async (
            EmailChangeRequest request,
            UserManager<ApplicationUser> userManager,
            IAccountSecurityMail mail,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            var newEmail = NormalizeMailAddress(request.NewEmail);
            if (newEmail is null)
            {
                return BadRequest(httpContext, "email_change_rejected", "Email change rejected", "Provide a valid email address.");
            }

            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                var oldEmail = m.User.Email ?? string.Empty;
                if (string.IsNullOrWhiteSpace(oldEmail)
                    || string.Equals(oldEmail, newEmail, StringComparison.OrdinalIgnoreCase))
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status400BadRequest,
                        "email_change_rejected", "Email change rejected",
                        "The new address must differ from the current one.");
                }

                var pending = await ReadPendingEmailAsync(userManager, m.User);
                if (pending is not null && pending.ExpiresAtUtc > m.Now)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "email_change_pending", "Email change pending",
                        "An earlier change is still awaiting confirmation or veto.");
                }

                var existing = await userManager.FindByEmailAsync(newEmail);
                if (existing is not null)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "email_unavailable", "Email unavailable",
                        "The requested address cannot be used.");
                }

                var confirmCode = await userManager.GenerateChangeEmailTokenAsync(m.User, newEmail);
                var revokeCode = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
                var record = new PendingEmailChange(
                    1, oldEmail, newEmail,
                    HashCode(revokeCode), HashCode(confirmCode),
                    m.Now.Add(PendingEmailLifetime),
                    await userManager.GetSecurityStampAsync(m.User) ?? string.Empty,
                    "issued");
                var stored = await userManager.SetAuthenticationTokenAsync(
                    m.User, AccountSettingsProvider, PendingEmailTokenName,
                    JsonSerializer.Serialize(record));
                if (!stored.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "email_change_rejected", "Email change rejected",
                        "The change could not be prepared.");
                }

                // OLD first (alert + manual revoke), then NEW proof; the
                // pending record only persists when both sends succeed.
                if (!await SendBoundedAsync(
                        mail, oldEmail,
                        "Athera account email change requested",
                        $"A change of the sign-in email for your account to {newEmail} was requested. " +
                        $"If you did not request this, enter this revocation code in your account settings to stop it: {revokeCode}",
                        innerCt)
                    || !await SendBoundedAsync(
                        mail, newEmail,
                        "Confirm your new Athera sign-in email",
                        $"Confirm the email change to {newEmail} for your account by entering this code in your account settings: {confirmCode}",
                        innerCt))
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status503ServiceUnavailable,
                        "mail_unavailable", "Mail unavailable",
                        "Confirmation mail could not be delivered. Nothing was changed.");
                }

                AppendEvent(db, m, AccountSecurityEvents.EmailChangeRequested, httpContext);
                await db.SaveChangesAsync(innerCt);
                return Results.Accepted();
            });
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("RequestEmailChange")
        .Produces(StatusCodes.Status202Accepted)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
        .Produces<ProblemDetails>(StatusCodes.Status503ServiceUnavailable);

        app.MapPost("/api/auth/email/confirm", async (
            EmailCodeRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            var code = request.Code ?? string.Empty;
            if (code.Length is 0 or > 1024)
            {
                return BadRequest(httpContext, "email_confirm_failed", "Confirmation failed", "The confirmation code is invalid or expired.");
            }

            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                var pending = await ReadPendingEmailAsync(userManager, m.User);
                var stamp = await userManager.GetSecurityStampAsync(m.User) ?? string.Empty;
                if (pending is null
                    || pending.Stage != "issued"
                    || pending.ExpiresAtUtc <= m.Now
                    || !string.Equals(pending.SecurityStamp, stamp, StringComparison.Ordinal)
                    || !string.Equals(pending.OldEmail, m.User.Email, StringComparison.OrdinalIgnoreCase)
                    || !FixedEquals(pending.ConfirmCodeHash, HashCode(code)))
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status400BadRequest,
                        "email_confirm_failed", "Confirmation failed",
                        "The confirmation code is invalid or expired.");
                }

                var confirmed = await userManager.ChangeEmailAsync(m.User, pending.NewEmail, code);
                if (!confirmed.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status400BadRequest,
                        "email_confirm_failed", "Confirmation failed",
                        "The confirmation code is invalid or expired.");
                }

                var renamed = await userManager.SetUserNameAsync(m.User, pending.NewEmail);
                if (!renamed.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "email_confirm_failed", "Confirmation failed",
                        "The new address is no longer available.");
                }

                // One authoritative deadline for both the re-request guard and
                // the veto: confirmation extends the record's expiry to the
                // post-confirm window. The veto is deliberately bound to the
                // live new address and the old-inbox proof, not the stamp.
                var sealedPending = pending with
                {
                    Stage = "confirmed",
                    ExpiresAtUtc = m.Now.Add(PostConfirmVetoWindow)
                };
                var persisted = await userManager.SetAuthenticationTokenAsync(
                    m.User, AccountSettingsProvider, PendingEmailTokenName,
                    JsonSerializer.Serialize(sealedPending));
                if (!persisted.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "email_confirm_failed", "Confirmation failed",
                        "The change could not be finalised.");
                }

                await FinishCredentialMutationAsync(db, m, httpContext, innerCt,
                    AccountSecurityEvents.EmailChanged);
                return Results.NoContent();
            }, signInManager);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("ConfirmEmailChange")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapPost("/api/auth/email/revoke", async (
            EmailCodeRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUserStore<ApplicationUser> store,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            var code = request.Code ?? string.Empty;
            if (code.Length is 0 or > 1024)
            {
                return BadRequest(httpContext, "email_revoke_failed", "Revocation failed", "The revocation code is invalid or expired.");
            }

            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                var pending = await ReadPendingEmailAsync(userManager, m.User);
                var withinWindow = pending is not null && pending.ExpiresAtUtc > m.Now;
                if (pending is null
                    || !withinWindow
                    || !FixedEquals(pending.OldCodeHash, HashCode(code)))
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status400BadRequest,
                        "email_revoke_failed", "Revocation failed",
                        "The revocation code is invalid or expired.");
                }

                if (pending.Stage == "confirmed")
                {
                    // Post-confirmation veto: bound to the live new address,
                    // the owner and the old-inbox proof plus its deadline;
                    // deliberately independent of the security stamp.
                    if (!string.Equals(pending.NewEmail, m.User.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new CredentialChangeRejected(
                            StatusCodes.Status400BadRequest,
                            "email_revoke_failed", "Revocation failed",
                            "The revocation code is invalid or expired.");
                        }

                    var taken = await userManager.FindByEmailAsync(pending.OldEmail);
                    if (taken is not null && taken.Id != m.User.Id)
                    {
                        throw new CredentialChangeRejected(
                            StatusCodes.Status409Conflict,
                            "email_revoke_failed", "Revocation failed",
                            "The previous address can no longer be restored.");
                        }

                    // Revert through a fresh server-issued token so the
                    // restored address keeps EmailConfirmed.
                    var restoreToken = await userManager.GenerateChangeEmailTokenAsync(m.User, pending.OldEmail);
                    var restored = await userManager.ChangeEmailAsync(m.User, pending.OldEmail, restoreToken);
                    if (!restored.Succeeded)
                    {
                        throw new CredentialChangeRejected(
                            StatusCodes.Status409Conflict,
                            "email_revoke_failed", "Revocation failed",
                            "The previous address can no longer be restored.");
                        }

                    if (store is IUserEmailStore<ApplicationUser> emailStore)
                    {
                        await emailStore.SetEmailConfirmedAsync(m.User, true, innerCt);
                    }

                    var renamed = await userManager.SetUserNameAsync(m.User, pending.OldEmail);
                    if (!renamed.Succeeded)
                    {
                        throw new CredentialChangeRejected(
                            StatusCodes.Status409Conflict,
                            "email_revoke_failed", "Revocation failed",
                            "The previous address can no longer be restored.");
                        }
                }

                var removed = await userManager.RemoveAuthenticationTokenAsync(
                    m.User, AccountSettingsProvider, PendingEmailTokenName);
                if (!removed.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "email_revoke_failed", "Revocation failed",
                        "The revocation could not be completed.");
                }

                await FinishCredentialMutationAsync(db, m, httpContext, innerCt,
                    AccountSecurityEvents.EmailChangeRevoked);
                return Results.NoContent();
            }, signInManager);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("RevokeEmailChange")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapPost("/api/auth/mfa/reset", async (
            UserManager<ApplicationUser> userManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                if (!m.User.TwoFactorEnabled)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "mfa_not_enabled", "MFA not enabled",
                        "No authenticator is enrolled to reset.");
                }

                var key = userManager.GenerateNewAuthenticatorKey();
                var pending = new PendingMfaReset(
                    1, key, m.Now.Add(PendingMfaResetLifetime),
                    await userManager.GetSecurityStampAsync(m.User) ?? string.Empty,
                    m.SessionId);
                var stored = await userManager.SetAuthenticationTokenAsync(
                    m.User, AccountSettingsProvider, PendingMfaResetTokenName,
                    JsonSerializer.Serialize(pending));
                if (!stored.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "mfa_reset_failed", "MFA reset failed",
                        "The reset could not be prepared.");
                }

                await db.SaveChangesAsync(innerCt);
                var email = Uri.EscapeDataString(m.User.Email ?? m.User.UserName ?? m.UserId.ToString("D"));
                return Results.Ok(new MfaSetupResponse(
                    key,
                    $"otpauth://totp/Orphac%20Athera:{email}?secret={key}&issuer=Orphac%20Athera&digits=6"));
            });
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("ResetMfa")
        .Produces<MfaSetupResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapPost("/api/auth/mfa/reset/confirm", async (
            MfaResetConfirmRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUserStore<ApplicationUser> store,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            var code = (request.Code ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty);
            if (code.Length is 0 or > 10 || store is not IUserAuthenticatorKeyStore<ApplicationUser> keyStore)
            {
                return BadRequest(httpContext, "mfa_reset_failed", "MFA reset failed", "The reset confirmation code is invalid.");
            }

            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                var pendingJson = await userManager.GetAuthenticationTokenAsync(
                    m.User, AccountSettingsProvider, PendingMfaResetTokenName);
                var pending = TryDeserialize<PendingMfaReset>(pendingJson);
                var stamp = await userManager.GetSecurityStampAsync(m.User) ?? string.Empty;
                // Cheap checks first so the recursive lineage walk runs only
                // for a plausible, still-valid pending reset.
                if (!m.User.TwoFactorEnabled
                    || pending is null
                    || pending.ExpiresAtUtc <= m.Now
                    || !string.Equals(pending.SecurityStamp, stamp, StringComparison.Ordinal)
                    || !await SessionLineageMatchesAsync(
                        db, pending.SessionId, m.SessionId, m.UserId, innerCt))
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status400BadRequest,
                        "mfa_reset_failed", "MFA reset failed",
                        "The reset confirmation code is invalid or expired.");
                }

                // Tentatively install the staged key so the framework verifier
                // sees it; a wrong code restores the original tracked key and
                // commits only the failed-attempt counter plus audit.
                await keyStore.SetAuthenticatorKeyAsync(m.User, pending.Key, innerCt);
                var valid = await userManager.VerifyTwoFactorTokenAsync(
                    m.User, userManager.Options.Tokens.AuthenticatorTokenProvider, code);
                if (!valid)
                {
                    await RestoreAuthenticatorKeyAsync(db, innerCt);
                    var failed = await userManager.AccessFailedAsync(m.User);
                    if (!failed.Succeeded)
                    {
                        throw new CredentialChangeRejected(
                            StatusCodes.Status409Conflict,
                            "mfa_reset_failed", "MFA reset failed",
                            "The reset could not be completed.");
                    }

                    AppendEvent(db, m, AccountSecurityEvents.MfaFailed, httpContext);
                    await db.SaveChangesAsync(innerCt);
                    return BadRequest(httpContext, "mfa_reset_failed", "MFA reset failed", "The reset confirmation code is invalid or expired.");
                }

                var resetFails = await userManager.ResetAccessFailedCountAsync(m.User);
                if (!resetFails.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "mfa_reset_failed", "MFA reset failed",
                        "The reset could not be completed.");
                }

                var stampResult = await userManager.UpdateSecurityStampAsync(m.User);
                var cleared = await userManager.RemoveAuthenticationTokenAsync(
                    m.User, AccountSettingsProvider, PendingMfaResetTokenName);
                if (!stampResult.Succeeded || !cleared.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "mfa_reset_failed", "MFA reset failed",
                        "The reset could not be completed.");
                }

                if (store is IUserTwoFactorRecoveryCodeStore<ApplicationUser> codeStore)
                {
                    await codeStore.ReplaceCodesAsync(m.User, [], innerCt);
                }

                // A real replacement factor was proven on this session.
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE identity.user_sessions s
                    SET amr = ARRAY['pwd','mfa']::text[], sudo_until = NULL
                    WHERE s.session_id = {m.SessionId}
                      AND s.user_id = {m.UserId}
                      AND s.revoked_at IS NULL
                      AND s.retired_at IS NULL
                    """, innerCt);
                await SecurityAuthEndpoints.RevokeOtherSessionsAsync(
                    db, m.UserId, m.SessionId, httpContext, m.Now, innerCt);
                AppendEvent(db, m, AccountSecurityEvents.MfaReset, httpContext);
                await db.SaveChangesAsync(innerCt);
                return Results.NoContent();
            }, signInManager);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("ConfirmMfaReset")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        app.MapPost("/api/auth/mfa/disable", async (
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUserStore<ApplicationUser> store,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                if (!m.User.TwoFactorEnabled)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "mfa_not_enabled", "MFA not enabled",
                        "No authenticator is enrolled to disable.");
                }

                var disabled = await userManager.SetTwoFactorEnabledAsync(m.User, false);
                var rekeyed = await userManager.ResetAuthenticatorKeyAsync(m.User);
                var stamped = await userManager.UpdateSecurityStampAsync(m.User);
                if (!disabled.Succeeded || !rekeyed.Succeeded || !stamped.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "mfa_disable_failed", "MFA disable failed",
                        "Multi-factor authentication could not be disabled.");
                }

                if (store is IUserTwoFactorRecoveryCodeStore<ApplicationUser> codeStore)
                {
                    await codeStore.ReplaceCodesAsync(m.User, [], innerCt);
                }

                var cleared = await userManager.RemoveAuthenticationTokenAsync(
                    m.User, AccountSettingsProvider, PendingMfaResetTokenName);
                if (!cleared.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "mfa_disable_failed", "MFA disable failed",
                        "Multi-factor authentication could not be disabled.");
                }

                // This session provably drops factor evidence and elevation.
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE identity.user_sessions s
                    SET amr = ARRAY['pwd']::text[], sudo_until = NULL
                    WHERE s.session_id = {m.SessionId}
                      AND s.user_id = {m.UserId}
                      AND s.revoked_at IS NULL
                      AND s.retired_at IS NULL
                    """, innerCt);
                await SecurityAuthEndpoints.RevokeOtherSessionsAsync(
                    db, m.UserId, m.SessionId, httpContext, m.Now, innerCt);
                AppendEvent(db, m, AccountSecurityEvents.MfaDisabled, httpContext);
                await db.SaveChangesAsync(innerCt);
                return Results.NoContent();
            }, signInManager);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("DisableMfa")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapPost("/api/auth/mfa/recovery-codes", async (
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                if (!m.User.TwoFactorEnabled)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "mfa_not_enabled", "MFA not enabled",
                        "Multi-factor authentication must be enabled first.");
                }

                var generated = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(m.User, 10);
                var list = generated?.ToArray() ?? [];
                if (list.Length != 10)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "recovery_codes_failed", "Recovery codes failed",
                        "New recovery codes could not be issued.");
                }

                var stamped = await userManager.UpdateSecurityStampAsync(m.User);
                if (!stamped.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "recovery_codes_failed", "Recovery codes failed",
                        "New recovery codes could not be issued.");
                }

                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE identity.user_sessions s
                    SET sudo_until = NULL
                    WHERE s.session_id = {m.SessionId}
                      AND s.user_id = {m.UserId}
                      AND s.revoked_at IS NULL
                      AND s.retired_at IS NULL
                    """, innerCt);
                await SecurityAuthEndpoints.RevokeOtherSessionsAsync(
                    db, m.UserId, m.SessionId, httpContext, m.Now, innerCt);
                AppendEvent(db, m, AccountSecurityEvents.RecoveryCodesGenerated, httpContext);
                await db.SaveChangesAsync(innerCt);
                return Results.Ok(new RecoveryCodesResponse(list));
            }, signInManager);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("GenerateRecoveryCodes")
        .Produces<RecoveryCodesResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapGet("/api/auth/passkeys", async (
            UserManager<ApplicationUser> userManager,
            PasskeyRelyingParty relyingParty,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out _))
            {
                return Unauthenticated(httpContext);
            }

            var passkeys = await ActorScope.InActorScopeAsync(
                db, userId, async _ =>
                {
                    var user = await userManager.FindByIdAsync(userId.ToString("D"));
                    if (user is null)
                    {
                        return [];
                    }

                    var list = await userManager.GetPasskeysAsync(user);
                    return list.Select(p => new PasskeyItemResponse(
                        WebEncoders.Base64UrlEncode(p.CredentialId),
                        p.Name,
                        p.CreatedAt)).ToList();
                }, ct, httpContext);

            return Results.Ok(new PasskeyListResponse(relyingParty.IsConfigured, passkeys));
        })
        .RequireAuthorization()
        .WithName("ListPasskeys")
        .Produces<PasskeyListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized);

        app.MapDelete("/api/auth/passkeys/{id}", async (
            string id,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            byte[] credentialId;
            try
            {
                credentialId = WebEncoders.Base64UrlDecode(id ?? string.Empty);
            }
            catch (FormatException)
            {
                return BadRequest(httpContext, "invalid_passkey_id", "Invalid passkey id", "The passkey id is not valid base64url.");
            }

            if (credentialId.Length is 0 or > 1024)
            {
                return BadRequest(httpContext, "invalid_passkey_id", "Invalid passkey id", "The passkey id is not valid base64url.");
            }

            return await InCredentialScopeAsync(httpContext, db, userManager, clock, ct, async (m, innerCt) =>
            {
                var existing = await userManager.GetPasskeyAsync(m.User, credentialId);
                if (existing is null)
                {
                    return ProblemResults.Create(httpContext, StatusCodes.Status404NotFound,
                        "passkey_not_found", "Passkey not found", "No matching passkey exists for this account.");
                }

                var removed = await userManager.RemovePasskeyAsync(m.User, credentialId);
                var stamped = await userManager.UpdateSecurityStampAsync(m.User);
                if (!removed.Succeeded || !stamped.Succeeded)
                {
                    throw new CredentialChangeRejected(
                        StatusCodes.Status409Conflict,
                        "passkey_revoke_failed", "Passkey removal failed",
                        "The passkey could not be removed.");
                }

                await FinishCredentialMutationAsync(db, m, httpContext, innerCt,
                    AccountSecurityEvents.PasskeyRevoked);
                return Results.NoContent();
            }, signInManager);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("RevokePasskey")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    /// <summary>
    /// Runs a credential mutation inside the actor-scoped transaction: locks
    /// the user row FOR UPDATE, loads the user under that lock, re-validates
    /// the live elevated session inside the transaction, then delegates.
    /// Thrown <see cref="CredentialChangeRejected"/> rolls the whole mutation
    /// back and is mapped to a problem outside the transaction; duplicate-key
    /// violations map to a generic 409. Expected-failure paths instead return
    /// their problem from inside the scope so the committed audit/counter
    /// survives.
    /// </summary>
    private static async Task<IResult> InCredentialScopeAsync(
        HttpContext httpContext,
        AtheraDbContext db,
        UserManager<ApplicationUser> userManager,
        TimeProvider clock,
        CancellationToken ct,
        Func<CredentialMutationContext, CancellationToken, Task<IResult>> action,
        SignInManager<ApplicationUser>? signInManager = null)
    {
        if (!StepUpRequirement.TryGetValidatedSession(httpContext, out var userId, out var sessionId))
        {
            return Unauthenticated(httpContext);
        }

        CredentialMutationContext? mutation = null;
        IResult result;
        try
        {
            result = await ActorScope.InActorScopeAsync(db, userId, async innerCt =>
            {
                var (user, live) = await SessionRotation.LockCurrentAsync(
                    httpContext, db, userManager, clock, requireRecent: true, innerCt);
                var now = clock.GetUtcNow();
                mutation = new CredentialMutationContext(user, userId, sessionId, now);
                var actionResult = await action(mutation, innerCt);
                if (signInManager is not null && IsSuccessResult(actionResult))
                {
                    // Rotate the session handle as the last successful
                    // operation inside this transaction: the replacement
                    // cookie is published only after commit, so any later
                    // failure rolls back without emitting it.
                    await SessionRotation.SignInAsync(httpContext, signInManager, user, live);
                }
                return actionResult;
            }, ct, httpContext);
        }
        catch (SessionRotationException ex)
        {
            return ex.ToResult(httpContext);
        }
        catch (CredentialChangeRejected rejected)
        {
            return rejected.ToResult(httpContext);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict,
                "credential_conflict", "Credential change conflict",
                "The requested change conflicts with existing account data.");
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict,
                "credential_conflict", "Credential change conflict",
                "The requested change conflicts with existing account data.");
        }

        return result;
    }

    private static bool IsSuccessResult(IResult result)
        => result is not IStatusCodeHttpResult status
            || (status.StatusCode is >= 200 and < 300);

    private sealed record CredentialMutationContext(
        ApplicationUser User,
        Guid UserId,
        Guid SessionId,
        DateTimeOffset Now);

    /// <summary>
    /// Shared tail of a credential mutation: clears this session's elevation,
    /// revokes every other session and appends the audit event before the
    /// caller saves.
    /// </summary>
    private static async Task FinishCredentialMutationAsync(
        AtheraDbContext db, CredentialMutationContext m, HttpContext httpContext,
        CancellationToken innerCt, string eventType)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE identity.user_sessions s
            SET sudo_until = NULL
            WHERE s.session_id = {m.SessionId}
              AND s.user_id = {m.UserId}
              AND s.revoked_at IS NULL
                      AND s.retired_at IS NULL
            """, innerCt);
        await SecurityAuthEndpoints.RevokeOtherSessionsAsync(
            db, m.UserId, m.SessionId, httpContext, m.Now, innerCt);
        AppendEvent(db, m, eventType, httpContext);
        await db.SaveChangesAsync(innerCt);
    }

    private sealed record PendingEmailChange(
        int Version,
        string OldEmail,
        string NewEmail,
        string OldCodeHash,
        string ConfirmCodeHash,
        DateTimeOffset ExpiresAtUtc,
        string SecurityStamp,
        string Stage);

    private sealed record PendingMfaReset(
        int Version,
        string Key,
        DateTimeOffset ExpiresAtUtc,
        string SecurityStamp,
        Guid SessionId);

    /// <summary>
    /// Domain rejection inside the actor transaction: throwing guarantees the
    /// partial mutation rolls back; the exception is mapped to a problem only
    /// after the transaction has unwound.
    /// </summary>
    private sealed class CredentialChangeRejected : Exception
    {
        private readonly int _status;
        private readonly string _errorCode;
        private readonly string _title;
        private readonly string _detail;

        public CredentialChangeRejected(int status, string errorCode, string title, string detail)
            : base(title)
        {
            _status = status;
            _errorCode = errorCode;
            _title = title;
            _detail = detail;
        }

        public IResult ToResult(HttpContext httpContext)
            => ProblemResults.Create(httpContext, _status, _errorCode, _title, _detail);
    }

    /// <summary>
    /// A pending mutation records the session handle that staged it; handle
    /// rotation must not strand it. Walks the replaced_by chain forward from
    /// the recorded handle to the current live session id.
    /// </summary>
    private static async Task<bool> SessionLineageMatchesAsync(
        AtheraDbContext db, Guid pendingSid, Guid currentSid, Guid userId, CancellationToken ct)
    {
        if (pendingSid == currentSid)
        {
            return true;
        }

        return await db.Database.SqlQuery<int>($"""
            WITH RECURSIVE chain AS (
                SELECT session_id, replaced_by_session_id
                FROM identity.user_sessions
                WHERE session_id = {pendingSid} AND user_id = {userId}
                UNION
                SELECT s.session_id, s.replaced_by_session_id
                FROM identity.user_sessions s
                JOIN chain c ON s.session_id = c.replaced_by_session_id
                WHERE s.user_id = {userId}
            )
            SELECT 1 AS "Value" FROM chain WHERE session_id = {currentSid} LIMIT 1
            """).AnyAsync(ct);
    }

    private static async Task RestoreAuthenticatorKeyAsync(AtheraDbContext db, CancellationToken ct)
    {
        var entry = db.ChangeTracker
            .Entries<IdentityUserToken<Guid>>()
            .FirstOrDefault(e => e.Entity.Name == "AuthenticatorKey");
        if (entry is null)
        {
            return;
        }

        if (entry.State == EntityState.Added)
        {
            entry.State = EntityState.Detached;
            return;
        }

        entry.State = EntityState.Unchanged;
        entry.CurrentValues.SetValues(entry.OriginalValues);
        await Task.CompletedTask;
    }

    private static async Task<bool> SendBoundedAsync(
        IAccountSecurityMail mail, string toEmail, string subject, string body, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(MailSendTimeout);
        try
        {
            return await mail.SendAsync(toEmail, subject, body, timeout.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // Local send timeout only; real caller cancellation propagates.
            return false;
        }
    }

    private static string HashCode(string code)
        => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(code)));

    private static bool FixedEquals(string storedHash, string candidateHash)
        => CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(storedHash),
            System.Text.Encoding.UTF8.GetBytes(candidateHash));

    private static async Task<PendingEmailChange?> ReadPendingEmailAsync(
        UserManager<ApplicationUser> userManager, ApplicationUser user)
    {
        var json = await userManager.GetAuthenticationTokenAsync(
            user, AccountSettingsProvider, PendingEmailTokenName);
        return TryDeserialize<PendingEmailChange>(json);
    }

    private static T? TryDeserialize<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static string? NormalizeMailAddress(string? raw)
    {
        var trimmed = (raw ?? string.Empty).Trim();
        if (trimmed.Length is 0 or > 254)
        {
            return null;
        }

        try
        {
            var parsed = new MailAddress(trimmed);
            // Reject display names and address-literal rewrites: only the bare
            // canonical address is accepted.
            if (parsed.DisplayName.Length > 0
                || !string.Equals(parsed.Address, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return parsed.Address;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static void AppendEvent(
        AtheraDbContext db, CredentialMutationContext m, string eventType, HttpContext httpContext)
        => AccountSecurityEvents.Append(
            db,
            m.UserId,
            m.SessionId, eventType,
            httpContext.Connection.RemoteIpAddress,
            httpContext.Request.Headers.UserAgent.ToString(), m.Now);

    private static IResult Unauthenticated(HttpContext httpContext)
        => ProblemResults.Create(httpContext, StatusCodes.Status401Unauthorized,
            "unauthenticated", "Authentication required", "Sign in to manage account credentials.");

    private static IResult BadRequest(HttpContext httpContext, string errorCode, string title, string detail)
        => ProblemResults.Create(httpContext, StatusCodes.Status400BadRequest, errorCode, title, detail);
}
