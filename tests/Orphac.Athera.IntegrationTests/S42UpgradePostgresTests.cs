using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Xunit.Abstractions;

namespace Orphac.Athera.IntegrationTests;

public sealed class S42UpgradePostgresTests(ITestOutputHelper output)
{
    private const string S18Migration = "20261119015232_M17_DocumentsAndEvidenceTrails";

    [Fact]
    public async Task S42_UPGRADE_01_HistoricalTrialBalanceAndRuntimeIsolationSurviveUpgrade()
    {
        await using var fixture = new PostgresTestDatabaseFixture();
        await fixture.InitializeAsync(S18Migration);
        await using var db = fixture.CreateMigratorDbContext();
        Assert.Equal(S18Migration, (await db.Database.GetAppliedMigrationsAsync()).Last());
        await using var migrator = new NpgsqlConnection(fixture.MigratorConnectionString);
        await migrator.OpenAsync();
        Assert.Equal("athera_migrator", await Scalar(migrator, "SELECT current_user;"));

        await using (var tx = await migrator.BeginTransactionAsync())
        {
            await using var seed = new NpgsqlCommand("""
                INSERT INTO platform.tenants (tenant_id, code, name, status, created_at_utc, updated_at_utc)
                SELECT md5(code)::uuid, code, code, 'ACTIVE', now(), now()
                FROM (VALUES ('S42-A'), ('S42-B')) t(code);

                INSERT INTO platform.legal_entities
                    (legal_entity_id, tenant_id, code, name, functional_currency_code, status, created_at_utc, updated_at_utc)
                SELECT md5(code)::uuid, md5(tenant)::uuid, code, code, ccy, 'ACTIVE', now(), now()
                FROM (VALUES ('S42-A', 'S42-A1', 'IDR'), ('S42-A', 'S42-A2', 'USD'), ('S42-B', 'S42-B1', 'IDR')) e(tenant, code, ccy);

                INSERT INTO gl.accounts (account_id, tenant_id, legal_entity_id, account_code, name, account_type,
                    account_category, normal_balance, allow_posting, is_control_account, status, created_at_utc, updated_at_utc)
                SELECT md5(e.code || a.code)::uuid, e.tenant_id, e.legal_entity_id, a.code, a.name, a.kind, a.category,
                    a.side, true, false, 'ACTIVE', now(), now()
                FROM platform.legal_entities e
                CROSS JOIN (VALUES ('1510', 'Historical asset', 'ASSET', 'OTHER_ASSET', 'DEBIT'),
                    ('4100', 'Historical revenue', 'REVENUE', 'SALES_REVENUE', 'CREDIT')) a(code, name, kind, category, side);

                INSERT INTO gl.financial_periods (period_id, tenant_id, legal_entity_id, period_code, fiscal_year, period_number,
                    start_date, end_date, status, created_at_utc, updated_at_utc)
                SELECT md5(code || '-2026-11')::uuid, tenant_id, legal_entity_id, '2026-11', 2026, 11,
                    DATE '2026-11-01', DATE '2026-11-30', 'OPEN', now(), now()
                FROM platform.legal_entities;

                INSERT INTO gl.journal_entries (journal_id, tenant_id, legal_entity_id, period_id, journal_number, entry_kind,
                    posting_date, currency_code, description, source_module, source_document_type, source_document_id,
                    source_event_key, payload_hash, total_debit, total_credit, line_count, posted_by_user_id, posted_at_utc)
                SELECT md5(e.code || '-journal-' || i)::uuid, e.tenant_id, e.legal_entity_id, p.period_id, 'S18-' || i,
                    'STANDARD', DATE '2026-11-10' + i, e.functional_currency_code, 'Historical S18 posting', 'FINANCE',
                    'MANUAL_JOURNAL', e.code || '-' || i, 's18:' || e.code || ':' || i, md5(e.code || i),
                    i * 123.4567, i * 123.4567, 2, md5('s42-maker')::uuid, now()
                FROM platform.legal_entities e JOIN gl.financial_periods p USING (tenant_id, legal_entity_id)
                CROSS JOIN generate_series(1, 2) i;

                INSERT INTO gl.journal_lines (line_id, tenant_id, legal_entity_id, journal_id, line_number, account_id, debit_amount, credit_amount)
                SELECT md5(j.journal_id::text || a.account_code)::uuid, j.tenant_id, j.legal_entity_id, j.journal_id,
                    CASE WHEN a.account_code = '1510' THEN 1 ELSE 2 END, a.account_id,
                    CASE WHEN a.account_code = '1510' THEN j.total_debit ELSE 0 END,
                    CASE WHEN a.account_code = '4100' THEN j.total_credit ELSE 0 END
                FROM gl.journal_entries j JOIN gl.accounts a USING (tenant_id, legal_entity_id);
                """, migrator, tx);
            await seed.ExecuteNonQueryAsync();
            await tx.CommitAsync();
        }

        var before = await TrialBalance(migrator);
        Assert.Equal(6, before.Count);
        Assert.All(before.GroupBy(row => (row.Tenant, row.Entity, row.Period, row.Currency)),
            rows => Assert.Equal(370.3701m, rows.Sum(row => row.Debit)));
        await AssertBalanced(migrator);
        var lineage = await JournalLineage(migrator);

        await db.Database.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var head = (await db.Database.GetAppliedMigrationsAsync()).Last();
        Assert.NotEqual(S18Migration, head);
        Assert.Equal(before, await TrialBalance(migrator));
        await AssertBalanced(migrator);
        Assert.Equal(lineage, await JournalLineage(migrator));
        var forced = (long)(await Scalar(migrator, """
            SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            JOIN pg_attribute a ON a.attrelid = c.oid AND a.attname = 'tenant_id' AND NOT a.attisdropped
            WHERE c.relkind IN ('r', 'p') AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'public')
            AND c.relrowsecurity AND c.relforcerowsecurity;
            """))!;
        Assert.True(forced >= 55);
        Assert.Equal(0L, await Scalar(migrator, """
            SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            JOIN pg_attribute a ON a.attrelid = c.oid AND a.attname = 'tenant_id' AND NOT a.attisdropped
            WHERE c.relkind IN ('r', 'p') AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'public')
            AND NOT (c.relrowsecurity AND c.relforcerowsecurity);
            """));
        Assert.Equal(false, await Scalar(migrator,
            "SELECT rolsuper OR rolbypassrls FROM pg_roles WHERE rolname = 'athera_app';"));
        Assert.Equal(0L, await Scalar(migrator, "SELECT count(*) FROM pg_tables WHERE tableowner = 'athera_app';"));

        await using var runtime = new NpgsqlConnection(fixture.RuntimeConnectionString);
        await runtime.OpenAsync();
        Assert.Equal("athera_app", await Scalar(runtime, "SELECT current_user;"));
        Assert.Empty(await TrialBalance(runtime));
        await using (var tx = await runtime.BeginTransactionAsync())
        {
            await Scalar(runtime, "SELECT set_config('app.tenant_id', md5('S42-B')::uuid::text, true);", tx);
            Assert.Equal(before.Where(row => row.Entity == "S42-B1"), await TrialBalance(runtime, tx));
            await tx.RollbackAsync();
        }
        Assert.Empty(await TrialBalance(runtime));
        await using (var tx = await runtime.BeginTransactionAsync())
        {
            await Scalar(runtime, "SELECT set_config('app.tenant_id', md5('S42-A')::uuid::text, true);", tx);
            Assert.Equal(before.Where(row => row.Entity is "S42-A1" or "S42-A2"), await TrialBalance(runtime, tx));
            await tx.CommitAsync();
        }
        Assert.Empty(await TrialBalance(runtime));
        output.WriteLine($"{S18Migration} -> {head}: 6 journals / 12 lines intact; {before.Count} exact trial-balance rows; {forced} forced-RLS tables; athera_app non-owner, NOSUPERUSER, NOBYPASSRLS; tenant-local visibility resets.");
        foreach (var row in before) output.WriteLine(row.ToString());
    }

    private static async Task AssertBalanced(NpgsqlConnection connection)
    {
        Assert.Equal(6L, await Scalar(connection, """
            SELECT count(*) FROM (
                SELECT j.journal_id FROM gl.journal_entries j JOIN gl.journal_lines l USING (tenant_id, legal_entity_id, journal_id)
                GROUP BY j.journal_id, j.line_count, j.total_debit, j.total_credit
                HAVING count(*) = j.line_count AND sum(l.debit_amount) = j.total_debit AND sum(l.credit_amount) = j.total_credit
                    AND j.total_debit = j.total_credit AND j.total_debit > 0
            ) balanced;
            """));
        Assert.Equal(6L, await Scalar(connection, "SELECT count(*) FROM gl.journal_entries;"));
        Assert.Equal(12L, await Scalar(connection, "SELECT count(*) FROM gl.journal_lines;"));
    }

    private static Task<object?> JournalLineage(NpgsqlConnection connection) => Scalar(connection, """
        SELECT jsonb_agg(jsonb_build_array(j.journal_id, j.period_id, j.journal_number, j.source_document_id, j.source_event_key,
            j.payload_hash, j.posted_at_utc, l.line_id, l.line_number, l.account_id, l.debit_amount, l.credit_amount)
            ORDER BY j.journal_id, l.line_number)::text
        FROM gl.journal_entries j JOIN gl.journal_lines l USING (tenant_id, legal_entity_id, journal_id);
        """);

    private static async Task<List<Balance>> TrialBalance(NpgsqlConnection connection, NpgsqlTransaction? tx = null)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT l.tenant_id, e.code, p.period_code, j.currency_code, a.account_code, sum(l.debit_amount), sum(l.credit_amount)
            FROM gl.journal_lines l JOIN gl.journal_entries j USING (tenant_id, legal_entity_id, journal_id)
            JOIN platform.legal_entities e USING (tenant_id, legal_entity_id)
            JOIN gl.financial_periods p ON (p.tenant_id, p.legal_entity_id, p.period_id) = (j.tenant_id, j.legal_entity_id, j.period_id)
            JOIN gl.accounts a ON (a.tenant_id, a.legal_entity_id, a.account_id) = (l.tenant_id, l.legal_entity_id, l.account_id)
            GROUP BY 1, 2, 3, 4, 5 ORDER BY 1, 2, 3, 4, 5;
            """, connection, tx);
        await using var reader = await cmd.ExecuteReaderAsync();
        var rows = new List<Balance>();
        while (await reader.ReadAsync())
            rows.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3).Trim(),
                reader.GetString(4), reader.GetDecimal(5), reader.GetDecimal(6)));
        return rows;
    }

    private static async Task<object?> Scalar(NpgsqlConnection connection, string sql, NpgsqlTransaction? tx = null)
    {
        await using var cmd = new NpgsqlCommand(sql, connection, tx);
        return await cmd.ExecuteScalarAsync();
    }

    private sealed record Balance(Guid Tenant, string Entity, string Period, string Currency, string Account, decimal Debit, decimal Credit);
}
