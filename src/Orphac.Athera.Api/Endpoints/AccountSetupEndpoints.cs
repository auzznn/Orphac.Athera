using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Endpoints;

/// <summary>
/// S47 anonymous account-setup redemption. A single-use hashed token (issued by
/// the operator plane for provisioning, and later resets) lets a brand-new
/// password-less account choose its password through the normal Identity
/// validators. Every failure shape for the token itself is uniform so the
/// endpoint is no oracle; the raw token never appears in logs or responses.
/// </summary>
public static class AccountSetupEndpoints
{
    public static IEndpointRouteBuilder MapAccountSetupEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/account-setup", async (
            AccountSetupRequest request,
            UserManager<ApplicationUser> userManager,
            LoginAttemptLimiter loginAttemptLimiter,
            AtheraDbContext db,
            TimeProvider clock,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (httpContext.User.Identity?.IsAuthenticated == true)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status409Conflict,
                    "session_conflict", "Already signed in",
                    "Sign out before redeeming a setup link.");
            }

            if (string.IsNullOrWhiteSpace(request?.Token) || string.IsNullOrWhiteSpace(request.NewPassword)
                || request.NewPassword.Length > 256)
            {
                return InvalidSetupLink(httpContext);
            }

            using var lease = await loginAttemptLimiter.AcquireAsync(
                $"account-setup:{httpContext.Connection.RemoteIpAddress}", httpContext.Connection.RemoteIpAddress, ct);
            if (!lease.IsAcquired)
            {
                return ProblemResults.Create(httpContext, StatusCodes.Status429TooManyRequests,
                    "setup_rate_limited", "Account setup temporarily limited",
                    "Too many attempts. Wait before trying again.");
            }

            var tokenHash = UserInvitation.ComputeTokenHash(request.Token);
            var now = clock.GetUtcNow();

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT set_config('app.actor_user_id', '', true), set_config('app.tenant_id', '', true), set_config('app.setup_token_hash', {tokenHash}, true)",
                ct);

            // Resolve the subject read-only first: the plane rule (S51) must reject a
            // wrong-plane redemption WITHOUT consuming the token.
            Guid? resolvedUserId = null;
            await using (var probe = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                SELECT user_id FROM identity.account_setup_tokens
                WHERE token_hash = @hash AND used_at_utc IS NULL AND revoked_at_utc IS NULL AND expires_at_utc > @now
                """))
            {
                probe.Parameters.AddWithValue("hash", tokenHash);
                probe.Parameters.AddWithValue("now", now);
                var result = await probe.ExecuteScalarAsync(ct);
                if (result is Guid g)
                {
                    resolvedUserId = g;
                }
            }

            if (resolvedUserId is null)
            {
                await tx.RollbackAsync(ct);
                return InvalidSetupLink(httpContext);
            }

            // Token resolved: switch the transaction-local actor to the token subject.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT set_config('app.actor_user_id', {resolvedUserId.Value.ToString("D")}, true)",
                ct);

            // S51: an operator's token redeems only on the operator plane, any other
            // token only on the customer plane; the token is not consumed either way.
            var plane = httpContext.RequestServices.GetRequiredService<AtheraPlaneKind>();
            var operatorSubject = await PlaneSignInRules.IsOperatorSubjectAsync(db, resolvedUserId.Value, ct);
            if (operatorSubject != plane.IsOperator())
            {
                await tx.RollbackAsync(ct);
                return InvalidSetupLink(httpContext);
            }

            // Claim the token: exactly one concurrent redemption can win this
            // atomic update; the transaction rolls back if anything later fails, so a
            // rejected password leaves the token unused.
            Guid? tokenUserId = null;
            string? purpose = null;
            await using (var cmd = OperatorConsoleMutationEndpoints.CreateCommand(db, """
                UPDATE identity.account_setup_tokens
                SET used_at_utc = @now
                WHERE token_hash = @hash AND used_at_utc IS NULL AND revoked_at_utc IS NULL AND expires_at_utc > @now
                RETURNING user_id, purpose
                """))
            {
                cmd.Parameters.AddWithValue("hash", tokenHash);
                cmd.Parameters.AddWithValue("now", now);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                {
                    tokenUserId = reader.GetGuid(0);
                    purpose = reader.GetString(1);
                }
            }

            if (tokenUserId is null)
            {
                await tx.RollbackAsync(ct);
                return InvalidSetupLink(httpContext);
            }

            var accountActive = await db.UserAccounts.AsNoTracking()
                .AnyAsync(u => u.UserId == tokenUserId.Value && u.IsActive, ct);
            var user = await userManager.FindByIdAsync(tokenUserId.Value.ToString("D"));
            if (user is null || !accountActive)
            {
                await tx.RollbackAsync(ct);
                return InvalidSetupLink(httpContext);
            }

            var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var reset = await userManager.ResetPasswordAsync(user, resetToken, request.NewPassword);
            if (!reset.Succeeded)
            {
                await tx.RollbackAsync(ct);
                var descriptions = string.Join(" ", reset.Errors.Select(e => e.Description));
                return ProblemResults.Create(httpContext, StatusCodes.Status400BadRequest,
                    "invalid_password", "Password does not meet the requirements", descriptions);
            }

            user.EmailConfirmed = true;
            await userManager.UpdateSecurityStampAsync(user);
            await db.SaveChangesAsync(ct);

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE identity.user_sessions
                SET revoked_at = {now}
                WHERE user_id = {tokenUserId.Value} AND revoked_at IS NULL AND retired_at IS NULL
                """, ct);

            AccountSecurityEvents.Append(
                db, tokenUserId.Value, null,
                purpose == "RESET" ? AccountSecurityEvents.PasswordResetCompleted : AccountSecurityEvents.AccountSetupCompleted,
                httpContext.Connection.RemoteIpAddress,
                httpContext.Request.Headers.UserAgent.ToString(), now);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.NoContent();
        })
        .AllowAnonymous()
        .WithName("RedeemAccountSetup")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
        .Produces<ProblemDetails>(StatusCodes.Status429TooManyRequests);

        return app;
    }

    private static IResult InvalidSetupLink(HttpContext httpContext)
        => ProblemResults.Create(httpContext, StatusCodes.Status400BadRequest,
            "setup_link_invalid", "Setup link invalid",
            "This setup link is invalid, already used or expired. Ask for a new one.");
}
