using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M52_BankStatementFreeze : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bank_statement_closes",
                schema: "cash",
                columns: table => new
                {
                    bank_statement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gl_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ledger_balance = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    reconciled_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reconciled_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_statement_closes", x => x.bank_statement_id);
                    table.ForeignKey(
                        name: "FK_bank_statement_closes_bank_statements_tenant_id_legal_entit~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.bank_statement_id },
                        principalSchema: "cash",
                        principalTable: "bank_statements",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "bank_statement_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bank_statement_closes_tenant_id_legal_entity_id_bank_statem~",
                schema: "cash",
                table: "bank_statement_closes",
                columns: new[] { "tenant_id", "legal_entity_id", "bank_statement_id" });

            migrationBuilder.Sql("""
                ALTER TABLE cash.bank_statement_closes ENABLE ROW LEVEL SECURITY;
                ALTER TABLE cash.bank_statement_closes FORCE ROW LEVEL SECURITY;
                CREATE POLICY bank_statement_close_app ON cash.bank_statement_closes TO athera_app
                    USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY bank_statement_close_migrator ON cash.bank_statement_closes TO athera_migrator USING (true) WITH CHECK (true);
                GRANT SELECT, INSERT ON cash.bank_statement_closes TO athera_app;

                CREATE FUNCTION cash.guard_bank_statement_close() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                DECLARE closing numeric; ledger numeric; expected_lines integer; cutoff date; currency text; functional text;
                BEGIN
                    IF TG_OP <> 'INSERT' THEN
                        RAISE EXCEPTION 'bank_statement_frozen: Reconciliation evidence is immutable.' USING ERRCODE = '55000';
                    END IF;
                    PERFORM pg_advisory_xact_lock(hashtext('bank-statement-close'), hashtext(NEW.bank_statement_id::text));
                    SELECT s.closing_balance, s.line_count, s.statement_date, s.currency_code, e.functional_currency_code
                    INTO closing, expected_lines, cutoff, currency, functional
                    FROM cash.bank_statements s
                    JOIN cash.bank_accounts b USING (tenant_id, legal_entity_id, bank_account_id)
                    JOIN platform.legal_entities e USING (tenant_id, legal_entity_id)
                    WHERE s.tenant_id = NEW.tenant_id AND s.legal_entity_id = NEW.legal_entity_id AND s.bank_statement_id = NEW.bank_statement_id
                        AND b.gl_account_id = NEW.gl_account_id AND NOT EXISTS (
                            SELECT 1 FROM cash.bank_accounts other WHERE other.tenant_id = b.tenant_id AND other.legal_entity_id = b.legal_entity_id
                                AND other.gl_account_id = b.gl_account_id AND other.bank_account_id <> b.bank_account_id);

                    IF NOT FOUND OR NEW.ledger_balance <> closing OR length(trim(NEW.reason)) = 0
                        OR (SELECT count(*) FROM cash.bank_statement_lines l
                            WHERE l.tenant_id = NEW.tenant_id AND l.legal_entity_id = NEW.legal_entity_id
                                AND l.bank_statement_id = NEW.bank_statement_id) <> expected_lines
                        OR EXISTS (SELECT 1 FROM cash.bank_statement_lines l
                            WHERE l.tenant_id = NEW.tenant_id AND l.legal_entity_id = NEW.legal_entity_id
                                AND l.bank_statement_id = NEW.bank_statement_id AND
                                (l.value_date > cutoff OR l.status <> 'MATCHED' OR l.unmatched_amount <> 0 OR l.matched_amount <> l.amount))
                    THEN RAISE EXCEPTION 'bank_statement_close_invalid: Statement is not fully reconciled.' USING ERRCODE = '55000'; END IF;

                    SELECT coalesce(sum(CASE WHEN currency = functional THEN l.debit_amount - l.credit_amount
                        WHEN l.transaction_currency_code = currency THEN l.transaction_debit_amount - l.transaction_credit_amount
                        ELSE 0 END), 0)
                    INTO ledger
                    FROM gl.journal_lines l JOIN gl.journal_entries j USING (tenant_id, legal_entity_id, journal_id)
                    WHERE l.tenant_id = NEW.tenant_id AND l.legal_entity_id = NEW.legal_entity_id AND l.account_id = NEW.gl_account_id
                        AND j.accounting_book_id IS NULL AND j.posting_date <= cutoff;
                    IF ledger <> closing THEN
                        RAISE EXCEPTION 'bank_statement_closing_balance_mismatch: Posted ledger differs from statement closing balance.' USING ERRCODE = '55000';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER trg_bank_statement_close BEFORE INSERT OR UPDATE OR DELETE ON cash.bank_statement_closes
                FOR EACH ROW EXECUTE FUNCTION cash.guard_bank_statement_close();

                CREATE FUNCTION cash.guard_closed_bank_statement_lines() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                DECLARE stmt uuid; tenant uuid; entity uuid;
                BEGIN
                    IF TG_OP = 'UPDATE' AND (OLD.tenant_id, OLD.legal_entity_id, OLD.bank_statement_id)
                        IS DISTINCT FROM (NEW.tenant_id, NEW.legal_entity_id, NEW.bank_statement_id)
                    THEN RAISE EXCEPTION 'Bank statement lines cannot be moved to another statement.' USING ERRCODE = '55000'; END IF;
                    IF TG_OP = 'INSERT' THEN
                        stmt := NEW.bank_statement_id; tenant := NEW.tenant_id; entity := NEW.legal_entity_id;
                    ELSE
                        stmt := OLD.bank_statement_id; tenant := OLD.tenant_id; entity := OLD.legal_entity_id;
                    END IF;
                    PERFORM pg_advisory_xact_lock(hashtext('bank-statement-close'), hashtext(stmt::text));
                    IF EXISTS (SELECT 1 FROM cash.bank_statement_closes c WHERE c.tenant_id = tenant
                        AND c.legal_entity_id = entity AND c.bank_statement_id = stmt) THEN
                        RAISE EXCEPTION 'bank_statement_frozen: A reconciled statement cannot be changed.' USING ERRCODE = '55000';
                    END IF;
                    IF TG_OP = 'DELETE' THEN RETURN OLD; END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER trg_closed_bank_statement_lines BEFORE INSERT OR UPDATE OR DELETE ON cash.bank_statement_lines
                FOR EACH ROW EXECUTE FUNCTION cash.guard_closed_bank_statement_lines();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER trg_closed_bank_statement_lines ON cash.bank_statement_lines;
                DROP FUNCTION cash.guard_closed_bank_statement_lines();
                """);
            migrationBuilder.DropTable(
                name: "bank_statement_closes",
                schema: "cash");
            migrationBuilder.Sql("DROP FUNCTION cash.guard_bank_statement_close();");
        }
    }
}
