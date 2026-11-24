using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Orphac.Athera.Modules.Identity;

/// <summary>
/// Data Protection envelope for ASP.NET Core Identity token values
/// (authenticator keys, recovery codes, reset tokens). Values are stored as
/// "dp1:" + protected payload; the protector purpose binds version, user,
/// login provider and token name so ciphertext cannot be replayed across
/// contexts. Unsealing a non-envelope or corrupt value throws.
/// </summary>
public static class IdentityTokenProtection
{
    public const string EnvelopePrefix = "dp1:";
    private const string Purpose = "athera.identity-tokens";
    private const string PurposeVersion = "v1";

    public static IDataProtector For(
        IDataProtectionProvider provider,
        Guid userId,
        string loginProvider,
        string name)
    {
        return provider.CreateProtector(
            Purpose,
            PurposeVersion,
            userId.ToString("D"),
            loginProvider,
            name);
    }

    public static string Seal(
        IDataProtectionProvider provider,
        Guid userId,
        string loginProvider,
        string name,
        string value)
    {
        return EnvelopePrefix + For(provider, userId, loginProvider, name).Protect(value);
    }

    public static string Unseal(
        IDataProtectionProvider provider,
        Guid userId,
        string loginProvider,
        string name,
        string storedValue)
    {
        if (!storedValue.StartsWith(EnvelopePrefix, StringComparison.Ordinal))
        {
            throw new CryptographicException(
                "Identity token value is not in the protected dp1: envelope format.");
        }

        return For(provider, userId, loginProvider, name)
            .Unprotect(storedValue[EnvelopePrefix.Length..]);
    }
}
