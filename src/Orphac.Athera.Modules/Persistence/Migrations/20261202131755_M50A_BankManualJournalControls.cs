using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Orphac.Athera.Modules.Persistence.Migrations;

[DbContext(typeof(AtheraDbContext))]
[Migration("20261202131755_M50A_BankManualJournalControls")]
public sealed class M50A_BankManualJournalControls : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            CREATE FUNCTION gl.enforce_manual_bank_account_restriction()
            RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
            BEGIN
                IF EXISTS (
                    SELECT 1 FROM gl.journal_lines AS l
                    WHERE l.tenant_id = NEW.tenant_id AND l.legal_entity_id = NEW.legal_entity_id AND l.journal_id = NEW.journal_id
                      AND (
                          EXISTS (
                              SELECT 1 FROM gl.account_mappings AS m
                              WHERE m.tenant_id = l.tenant_id AND m.legal_entity_id = l.legal_entity_id AND m.account_id = l.account_id
                                AND m.purpose_code IN ('BANK_MAIN_OPERATING', 'BANK_OUTBOUND_CLEARING')
                          )
                          OR EXISTS (
                              SELECT 1 FROM cash.bank_accounts AS b
                              WHERE b.tenant_id = l.tenant_id AND b.legal_entity_id = l.legal_entity_id
                                AND l.account_id IN (b.gl_account_id, b.clearing_gl_account_id)
                          )
                      )
                ) THEN
                    RAISE EXCEPTION 'control_account_manual_posting_blocked: Manual journal % touches a bank control account.', NEW.journal_id;
                END IF;
                RETURN NULL;
            END;
            $$;

            CREATE CONSTRAINT TRIGGER trg_enforce_manual_bank_account_restriction
            AFTER INSERT ON gl.journal_entries
            DEFERRABLE INITIALLY DEFERRED FOR EACH ROW
            WHEN (NEW.source_module = 'GL_MANUAL')
            EXECUTE FUNCTION gl.enforce_manual_bank_account_restriction();
            """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            DROP TRIGGER trg_enforce_manual_bank_account_restriction ON gl.journal_entries;
            DROP FUNCTION gl.enforce_manual_bank_account_restriction();
            """);
}
