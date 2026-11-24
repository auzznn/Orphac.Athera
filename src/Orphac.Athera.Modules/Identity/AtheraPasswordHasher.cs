using System.Buffers.Binary;
using System.Security.Cryptography;
using Konscious.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace Orphac.Athera.Modules.Identity;

/// <summary>
/// Argon2id password hasher. Hashes are stored in PHC form
/// $argon2id$v=19$m=65536,t=3,p=1$&lt;salt&gt;$&lt;hash&gt;. Pre-M19 Identity
/// hashes still verify through the framework hasher and are rehashed on the
/// next successful sign-in. Malformed values always fail closed.
/// </summary>
public sealed class AtheraPasswordHasher : IPasswordHasher<ApplicationUser>
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int MemoryKiB = 65536;
    private const int Iterations = 3;
    private const int Parallelism = 1;
    private const int MaxStoredLength = 256;
    private const string PhcParameters = "m=65536,t=3,p=1";
    private const string PhcVersion = "v=19";

    private readonly PasswordHasher<ApplicationUser> _legacy = new();

    public string HashPassword(ApplicationUser user, string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(password, salt);
        return $"$argon2id${PhcVersion}${PhcParameters}${EncodeUnpadded(salt)}${EncodeUnpadded(hash)}";
    }

    public PasswordVerificationResult VerifyHashedPassword(
        ApplicationUser user,
        string hashedPassword,
        string providedPassword)
    {
        if (string.IsNullOrEmpty(hashedPassword) || hashedPassword.Length > MaxStoredLength || string.IsNullOrEmpty(providedPassword))
        {
            return PasswordVerificationResult.Failed;
        }

        if (hashedPassword.StartsWith('$'))
        {
            if (!TryParsePhc(hashedPassword, out var salt, out var expected))
            {
                return PasswordVerificationResult.Failed;
            }

            var actual = Derive(providedPassword, salt);
            return CryptographicOperations.FixedTimeEquals(actual, expected)
                ? PasswordVerificationResult.Success
                : PasswordVerificationResult.Failed;
        }

        // Identity v3 embeds its iteration count. Reject corrupt/out-of-policy work factors
        // before handing the legacy record to the framework's PBKDF2 verifier.
        Span<byte> legacy = stackalloc byte[MaxStoredLength];
        if (!Convert.TryFromBase64String(hashedPassword, legacy, out var size) || size < 1
            || !(legacy[0] == 0 && size == 49 || legacy[0] == 1 && size >= 45
                && BinaryPrimitives.ReadUInt32BigEndian(legacy[1..]) <= 2
                && BinaryPrimitives.ReadUInt32BigEndian(legacy[5..]) is > 0 and <= 2_000_000
                && BinaryPrimitives.ReadUInt32BigEndian(legacy[9..]) is var saltLength
                && saltLength >= 16 && saltLength <= size - 13 - 16))
        {
            return PasswordVerificationResult.Failed;
        }
        try
        {
            var legacyResult = _legacy.VerifyHashedPassword(user, hashedPassword, providedPassword);
            return legacyResult == PasswordVerificationResult.Failed
                ? PasswordVerificationResult.Failed
                : PasswordVerificationResult.SuccessRehashNeeded;
        }
        catch (FormatException)
        {
            return PasswordVerificationResult.Failed;
        }
    }

    private static bool TryParsePhc(string stored, out byte[] salt, out byte[] expected)
    {
        salt = [];
        expected = [];
        if (stored.Length > MaxStoredLength)
        {
            return false;
        }

        var parts = stored.Split('$');
        if (parts.Length != 6
            || parts[0].Length != 0
            || parts[1] != "argon2id"
            || parts[2] != PhcVersion
            || parts[3] != PhcParameters)
        {
            return false;
        }

        try
        {
            salt = DecodePhc(parts[4]);
            expected = DecodePhc(parts[5]);
        }
        catch (FormatException)
        {
            salt = [];
            expected = [];
            return false;
        }

        if (salt.Length != SaltSize || expected.Length != HashSize)
        {
            salt = [];
            expected = [];
            return false;
        }

        return true;
    }

    private static string EncodeUnpadded(byte[] value)
        => Convert.ToBase64String(value).TrimEnd('=');

    private static byte[] DecodePhc(string value)
    {
        // Canonical PHC is unpadded base64; accept optional proper padding.
        var trimmed = value.TrimEnd('=');
        if (trimmed.Length == 0 || trimmed.Contains('=') || trimmed.Length % 4 == 1)
        {
            throw new FormatException("Invalid PHC base64 encoding.");
        }

        var remainder = trimmed.Length % 4;
        var padded = remainder == 0 ? trimmed : trimmed + new string('=', 4 - remainder);
        return Convert.FromBase64String(padded);
    }

    private static byte[] Derive(string password, byte[] salt)
    {
        using var argon = new Argon2id(System.Text.Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = MemoryKiB,
            Iterations = Iterations,
            DegreeOfParallelism = Parallelism
        };
        return argon.GetBytes(HashSize);
    }
}
