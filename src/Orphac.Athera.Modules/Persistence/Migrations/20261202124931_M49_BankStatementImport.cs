using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M49_BankStatementImport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "csv_profile",
                schema: "cash",
                table: "bank_accounts",
                type: "jsonb",
                nullable: true);

            migrationBuilder.Sql("""
                CREATE FUNCTION cash.check_bank_statement_import() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE
                    previous_date date;
                    previous_close numeric;
                BEGIN
                    PERFORM pg_advisory_xact_lock(hashtext('bank-statement-import'), hashtext(NEW.bank_account_id::text));
                    IF NEW.opening_balance + NEW.total_credit_amount - NEW.total_debit_amount <> NEW.closing_balance THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', CONSTRAINT = 'ck_bank_statement_closing_balance',
                            MESSAGE = 'Statement opening balance plus credits less debits must equal closing balance';
                    END IF;
                    IF EXISTS (
                        SELECT 1 FROM cash.bank_statements
                        WHERE tenant_id = NEW.tenant_id AND legal_entity_id = NEW.legal_entity_id
                            AND bank_account_id = NEW.bank_account_id AND payload_sha256 = NEW.payload_sha256
                    ) THEN
                        RAISE EXCEPTION USING ERRCODE = '23505', CONSTRAINT = 'uq_bank_statement_payload',
                            MESSAGE = 'Statement payload has already been imported';
                    END IF;
                    SELECT statement_date, closing_balance INTO previous_date, previous_close
                    FROM cash.bank_statements
                    WHERE tenant_id = NEW.tenant_id AND legal_entity_id = NEW.legal_entity_id AND bank_account_id = NEW.bank_account_id
                    ORDER BY statement_date DESC, length(statement_number) DESC, statement_number DESC
                    LIMIT 1;
                    IF FOUND AND (NEW.statement_date < previous_date OR NEW.opening_balance <> previous_close) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', CONSTRAINT = 'ck_bank_statement_continuity',
                            MESSAGE = 'Statement does not continue previous closing balance in date order';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER trg_bank_statement_import BEFORE INSERT ON cash.bank_statements
                FOR EACH ROW EXECUTE FUNCTION cash.check_bank_statement_import();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER trg_bank_statement_import ON cash.bank_statements;
                DROP FUNCTION cash.check_bank_statement_import();
                """);
            migrationBuilder.DropColumn(
                name: "csv_profile",
                schema: "cash",
                table: "bank_accounts");
        }
    }
}
