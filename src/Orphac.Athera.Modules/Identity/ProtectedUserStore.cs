using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Identity;

/// <summary>
/// EF Core Identity user store that seals every persisted token value
/// (authenticator key, recovery codes, reset tokens) with the Data Protection
/// ring before it reaches identity.asp_net_user_tokens, and unseals on read.
/// Sealed values carry a dp1: envelope; mismatch or corruption throws instead
/// of returning plaintext.
/// </summary>
public sealed class ProtectedUserStore(
    AtheraDbContext context,
    IdentityErrorDescriber? describer,
    IDataProtectionProvider dataProtection)
    : UserStore<ApplicationUser, ApplicationRole, AtheraDbContext, Guid>(context, describer)
{
    private readonly IDataProtectionProvider _dataProtection = dataProtection;

    public override Task SetTokenAsync(
        ApplicationUser user,
        string loginProvider,
        string name,
        string? value,
        CancellationToken cancellationToken)
    {
        var stored = value is null
            ? null
            : IdentityTokenProtection.Seal(_dataProtection, user.Id, loginProvider, name, value);
        return base.SetTokenAsync(user, loginProvider, name, stored, cancellationToken);
    }

    public override async Task<string?> GetTokenAsync(
        ApplicationUser user,
        string loginProvider,
        string name,
        CancellationToken cancellationToken)
    {
        var stored = await base.GetTokenAsync(user, loginProvider, name, cancellationToken);
        return stored is null
            ? null
            : IdentityTokenProtection.Unseal(_dataProtection, user.Id, loginProvider, name, stored);
    }
}
