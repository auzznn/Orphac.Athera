using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace Orphac.Athera.IntegrationTests.Infrastructure;

/// <summary>
/// Process-scoped Data Protection test material: one RSA self-signed
/// certificate and one durable ring shared across all test factories so key
/// ring persistence can be exercised without per-request key generation.
/// Test-only material under the temp directory; never overwritten once
/// created.
/// </summary>
public sealed class TestDataProtection
{
    public const string CertificatePassword = "athera_test_dp_local_pw";

    public static readonly Lazy<TestDataProtection> Shared = new(Create);

    public string CertificatePath { get; }
    public string KeyRingPath { get; }
    public string RootPath { get; }

    private TestDataProtection(string rootPath, string certificatePath, string keyRingPath)
    {
        RootPath = rootPath;
        CertificatePath = certificatePath;
        KeyRingPath = keyRingPath;
    }

    private static TestDataProtection Create()
    {
        var root = Directory.CreateTempSubdirectory("athera-test-dp-").FullName;
        var ring = Path.Combine(root, "keyring");
        var certificatePath = Path.Combine(root, "athera-test-dp.pfx");

        Directory.CreateDirectory(root);
        Directory.CreateDirectory(ring);

        if (!File.Exists(certificatePath))
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest(
                "CN=athera-test-dataprotection",
                rsa,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(
                DateTimeOffset.UtcNow.AddDays(-1),
                DateTimeOffset.UtcNow.AddDays(30));
            File.WriteAllBytes(
                certificatePath,
                certificate.Export(X509ContentType.Pkcs12, CertificatePassword));
        }

        return new TestDataProtection(root, certificatePath, ring);
    }

    public void AddTo(IDictionary<string, string?> config)
    {
        config["Security:DataProtection:CertificatePath"] = CertificatePath;
        config["Security:DataProtection:CertificatePassword"] = CertificatePassword;
        config["Security:DataProtection:KeyRingPath"] = KeyRingPath;
    }

    /// <summary>
    /// Sets the Security__DataProtection__* environment variables for the
    /// test process. Environment variables are part of builder.Configuration
    /// at host-build time; ConfigureAppConfiguration sources are not visible
    /// to top-level Program statements that run before builder.Build().
    /// Idempotent — always writes the same shared material.
    /// </summary>
    public void ApplyEnvironment()
    {
        Environment.SetEnvironmentVariable("Security__DataProtection__CertificatePath", CertificatePath);
        Environment.SetEnvironmentVariable("Security__DataProtection__CertificatePassword", CertificatePassword);
        Environment.SetEnvironmentVariable("Security__DataProtection__KeyRingPath", KeyRingPath);
    }

    public IDataProtectionProvider CreateProvider()
    {
        var certificate = X509CertificateLoader.LoadPkcs12FromFile(CertificatePath, CertificatePassword);
        var services = new ServiceCollection()
            .AddDataProtection()
            .SetApplicationName("Orphac.Athera")
            .PersistKeysToFileSystem(new DirectoryInfo(KeyRingPath))
            .ProtectKeysWithCertificate(certificate)
            .Services
            .BuildServiceProvider();
        return services.GetRequiredService<IDataProtectionProvider>();
    }
}
