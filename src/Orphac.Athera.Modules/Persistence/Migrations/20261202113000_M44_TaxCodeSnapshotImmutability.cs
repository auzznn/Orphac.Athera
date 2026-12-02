using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Orphac.Athera.Modules.Persistence.Migrations;

[DbContext(typeof(AtheraDbContext))]
[Migration("20261202113000_M44_TaxCodeSnapshotImmutability")]
public sealed class M44_TaxCodeSnapshotImmutability : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            CREATE FUNCTION tax.protect_tax_code_snapshot()
            RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
            BEGIN
                IF TG_OP = 'DELETE' THEN
                    RAISE EXCEPTION 'tax_code_snapshot_immutable: Active tax code versions cannot be deleted.';
                END IF;
                IF (to_jsonb(OLD) - 'review_status' - 'updated_at_utc' - 'version')
                    IS DISTINCT FROM (to_jsonb(NEW) - 'review_status' - 'updated_at_utc' - 'version') THEN
                    RAISE EXCEPTION 'tax_code_snapshot_immutable: Create a new approved tax code version instead of editing an active version.';
                END IF;
                RETURN NEW;
            END;
            $$;

            CREATE TRIGGER trg_protect_tax_code_snapshot
            BEFORE UPDATE OR DELETE ON tax.tax_codes
            FOR EACH ROW WHEN (OLD.status = 'ACTIVE')
            EXECUTE FUNCTION tax.protect_tax_code_snapshot();
            """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            DROP TRIGGER trg_protect_tax_code_snapshot ON tax.tax_codes;
            DROP FUNCTION tax.protect_tax_code_snapshot();
            """);
}
