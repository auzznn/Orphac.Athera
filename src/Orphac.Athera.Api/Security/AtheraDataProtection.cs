using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Data Protection bootstrap: a durable key ring on disk wrapped by a
/// certificate-held RSA private key. Fails closed: no unencrypted ring
/// fallback, no plaintext key XML reuse, expired or keyless certificates are
/// rejected before the host serves traffic.
/// </summary>
public static class AtheraDataProtection
{
    public const string ApplicationName = "Orphac.Athera";

    public static IDataProtectionBuilder ConfigureDurable(
        IDataProtectionBuilder builder,
        IConfiguration configuration)
    {
        var certificatePath = configuration["Security:DataProtection:CertificatePath"];
        var keyRingPath = configuration["Security:DataProtection:KeyRingPath"];
        if (string.IsNullOrWhiteSpace(certificatePath) || string.IsNullOrWhiteSpace(keyRingPath))
        {
            throw new InvalidOperationException(
                "Security:DataProtection:CertificatePath and Security:DataProtection:KeyRingPath are required. " +
                "Provision them via scripts/dev/dp-setup.sh (development) or the secrets runbook (staging/production).");
        }

        var certificatePassword = configuration["Security:DataProtection:CertificatePassword"];
        var certificate = LoadCertificate(certificatePath, certificatePassword);
        var ring = EnsureRingIntegrity(new DirectoryInfo(keyRingPath));

        var previous = configuration.GetSection("Security:DataProtection:DecryptionCertificates").GetChildren()
            .Select(c => LoadCertificate(c["Path"] ?? throw new InvalidOperationException("Missing decryption certificate path."),
                c["Password"], decryptOnly: true)).Prepend(certificate).ToArray();
        return builder
            .PersistKeysToFileSystem(ring)
            .ProtectKeysWithCertificate(certificate)
            .UnprotectKeysWithAnyCertificate(previous);
    }

    public static X509Certificate2 LoadCertificate(string certificatePath, string? password, bool decryptOnly = false)
    {
        X509Certificate2 certificate;
        try
        {
            certificate = X509CertificateLoader.LoadPkcs12FromFile(certificatePath, password);
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException(
                $"Data Protection certificate at '{certificatePath}' could not be loaded.", ex);
        }

        using var key = certificate.GetRSAPrivateKey();
        if (!certificate.HasPrivateKey || key is null)
        {
            throw new InvalidOperationException(
                "Data Protection certificate must be RSA with an accessible private key.");
        }

        if (!decryptOnly && (certificate.NotAfter.ToUniversalTime() <= DateTime.UtcNow
            || certificate.NotBefore.ToUniversalTime() > DateTime.UtcNow))
        {
            throw new InvalidOperationException("Data Protection wrapping certificate is not currently valid.");
        }

        return certificate;
    }

    /// <summary>
    /// Creates the ring directory when absent. Refuses to adopt a ring that
    /// already contains unencrypted (plaintext master key) Data Protection
    /// key XML, so a legacy unprotected ring cannot silently become the new
    /// durable one.
    /// </summary>
    public static DirectoryInfo EnsureRingIntegrity(DirectoryInfo ring)
    {
        if (!ring.Exists)
        {
            ring.Create();
            return ring;
        }

        foreach (var file in ring.EnumerateFiles("*.xml"))
        {
            var root = XElement.Load(file.FullName);
            if (root.Name.LocalName == "key"
                && (!root.Descendants().Any(e => e.Name.LocalName == "encryptedSecret")
                    || root.Descendants().Any(e => e.Name.LocalName == "masterKey")))
            {
                throw new InvalidOperationException(
                    $"Data Protection key ring file '{file.Name}' is unencrypted; refusing to reuse a plaintext ring. Provision a fresh ring directory.");
            }
        }

        return ring;
    }
}
