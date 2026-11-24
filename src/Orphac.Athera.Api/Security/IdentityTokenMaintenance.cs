using Microsoft.AspNetCore.DataProtection;
using Npgsql;
using Orphac.Athera.Modules.Identity;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Maintenance conversion behind --protect-identity-tokens. Runs with
/// migrator credentials and the real durable ring: takes one transaction and
/// a table lock, validates every existing dp1: envelope with its bound
/// protector (aborting on failure), seals any remaining legacy plaintext
/// values and commits. Idempotent: a second run converts zero rows.
/// </summary>
public static class IdentityTokenMaintenance
{
    public static async Task<int> ProtectLegacyTokensAsync(
        string migratorConnectionString,
        IDataProtectionProvider dataProtection,
        CancellationToken ct)
    {
        await using var conn = new NpgsqlConnection(migratorConnectionString);
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        await using (var lockCmd = conn.CreateCommand())
        {
            lockCmd.Transaction = tx;
            lockCmd.CommandText = "LOCK TABLE identity.asp_net_user_tokens IN EXCLUSIVE MODE";
            await lockCmd.ExecuteNonQueryAsync(ct);
        }

        var rows = new List<(Guid UserId, string Provider, string Name, string? Value)>();
        await using (var readCmd = conn.CreateCommand())
        {
            readCmd.Transaction = tx;
            readCmd.CommandText = """
                SELECT "UserId", "LoginProvider", "Name", "Value"
                FROM identity.asp_net_user_tokens
                FOR UPDATE
                """;
            await using var reader = await readCmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                rows.Add((
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3)));
            }
        }

        var sealedCount = 0;
        foreach (var (userId, provider, name, value) in rows)
        {
            if (value is null)
            {
                continue;
            }

            if (value.StartsWith(IdentityTokenProtection.EnvelopePrefix, StringComparison.Ordinal))
            {
                IdentityTokenProtection.Unseal(dataProtection, userId, provider, name, value);
                continue;
            }

            var sealedValue = IdentityTokenProtection.Seal(dataProtection, userId, provider, name, value);
            await using var updateCmd = conn.CreateCommand();
            updateCmd.Transaction = tx;
            updateCmd.CommandText = """
                UPDATE identity.asp_net_user_tokens
                SET "Value" = @sealed
                WHERE "UserId" = @uid AND "LoginProvider" = @provider AND "Name" = @name
                """;
            updateCmd.Parameters.AddWithValue("sealed", sealedValue);
            updateCmd.Parameters.AddWithValue("uid", userId);
            updateCmd.Parameters.AddWithValue("provider", provider);
            updateCmd.Parameters.AddWithValue("name", name);
            await updateCmd.ExecuteNonQueryAsync(ct);
            sealedCount++;
        }

        await tx.CommitAsync(ct);
        return sealedCount;
    }
}
