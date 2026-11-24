using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Orphac.Athera.Modules.Identity;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// SignInManager hardened for the M19 session model: a stored TwoFactorEnabled
/// flag always demands a completed factor proof (provider availability is
/// checked at proof time, never a silent bypass), and remembered-client MFA
/// suppression is never honored.
/// </summary>
public sealed class AtheraSignInManager(
    UserManager<ApplicationUser> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<SignInManager<ApplicationUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<ApplicationUser> confirmation)
    : SignInManager<ApplicationUser>(
        userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
{
    public override Task<bool> IsTwoFactorClientRememberedAsync(ApplicationUser user)
        => Task.FromResult(false);

    public override async Task<bool> IsTwoFactorEnabledAsync(ApplicationUser user)
        => UserManager.SupportsUserTwoFactor
            && await UserManager.GetTwoFactorEnabledAsync(user);
}
