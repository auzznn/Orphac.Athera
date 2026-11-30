using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M24_FiscalYearsAndPeriodBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "use_adjustment_period",
                schema: "gl",
                table: "journal_requests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "fiscal_years",
                schema: "gl",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_year = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    close_sequence = table.Column<int>(type: "integer", nullable: false),
                    closing_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    closed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    closed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reopened_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reopened_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reopen_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_years", x => new { x.tenant_id, x.legal_entity_id, x.fiscal_year });
                    table.CheckConstraint("ck_gl_fiscal_years_close_actor", "status <> 'CLOSED' OR closed_by_user_id IS NOT NULL");
                    table.CheckConstraint("ck_gl_fiscal_years_status", "status IN ('OPEN', 'CLOSED')");
                    table.ForeignKey(
                        name: "FK_fiscal_years_journal_entries_tenant_id_legal_entity_id_clos~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.closing_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fiscal_years_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "period_account_balances",
                schema: "gl",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_year_end = table.Column<bool>(type: "boolean", nullable: false),
                    debit_total = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    credit_total = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_period_account_balances", x => new { x.tenant_id, x.legal_entity_id, x.period_id, x.account_id, x.is_year_end });
                    table.ForeignKey(
                        name: "FK_period_account_balances_accounts_tenant_id_legal_entity_id_~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_period_account_balances_financial_periods_tenant_id_legal_e~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.period_id },
                        principalSchema: "gl",
                        principalTable: "financial_periods",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "period_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_years_tenant_id_legal_entity_id_closing_journal_id",
                schema: "gl",
                table: "fiscal_years",
                columns: new[] { "tenant_id", "legal_entity_id", "closing_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_period_account_balances_tenant_id_legal_entity_id_account_id",
                schema: "gl",
                table: "period_account_balances",
                columns: new[] { "tenant_id", "legal_entity_id", "account_id" });
 

            migrationBuilder.Sql("""
                ALTER TABLE gl.fiscal_years ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.fiscal_years FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.period_account_balances ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.period_account_balances FORCE ROW LEVEL SECURITY;


                CREATE OR REPLACE FUNCTION gl.project_journal_line_balance()
                RETURNS TRIGGER
                LANGUAGE plpgsql
                SECURITY DEFINER
                SET search_path = pg_catalog, pg_temp
                AS $$
                DECLARE
                  v_period_id uuid;
                  v_is_year_end boolean;
                BEGIN
                  SELECT je.period_id, je.source_module = 'GL_YEAR_END'
                  INTO v_period_id, v_is_year_end
                  FROM gl.journal_entries je
                  WHERE je.tenant_id = NEW.tenant_id
                    AND je.legal_entity_id = NEW.legal_entity_id
                    AND je.journal_id = NEW.journal_id;

                  INSERT INTO gl.period_account_balances AS b
                    (tenant_id, legal_entity_id, period_id, account_id, is_year_end, debit_total, credit_total)
                  VALUES (NEW.tenant_id, NEW.legal_entity_id, v_period_id, NEW.account_id, v_is_year_end, NEW.debit_amount, NEW.credit_amount)
                  ON CONFLICT (tenant_id, legal_entity_id, period_id, account_id, is_year_end)
                  DO UPDATE SET
                    debit_total = b.debit_total + EXCLUDED.debit_total,
                    credit_total = b.credit_total + EXCLUDED.credit_total;
                  RETURN NULL;
                END;
                $$;

                CREATE TRIGGER trg_project_journal_line_balance
                AFTER INSERT ON gl.journal_lines
                FOR EACH ROW EXECUTE FUNCTION gl.project_journal_line_balance();

                CREATE OR REPLACE FUNCTION gl.enforce_journal_entry_integrity()
                RETURNS TRIGGER
                LANGUAGE plpgsql
                AS $$
                DECLARE
                  v_period_status text;
                  v_period_number integer;
                  v_start_date date;
                  v_end_date date;
                  v_line_count integer;
                  v_sum_debit numeric(18,4);
                  v_sum_credit numeric(18,4);
                BEGIN
                  SELECT p.status, p.period_number, p.start_date, p.end_date
                  INTO v_period_status, v_period_number, v_start_date, v_end_date
                  FROM gl.financial_periods p
                  WHERE p.tenant_id = NEW.tenant_id
                    AND p.legal_entity_id = NEW.legal_entity_id
                    AND p.period_id = NEW.period_id;

                  IF NOT FOUND THEN
                    RAISE EXCEPTION 'gl_period_not_found: Financial period % missing for journal %.', NEW.period_id, NEW.journal_id;
                  END IF;

                  IF v_period_status <> 'OPEN' THEN
                    RAISE EXCEPTION 'gl_period_not_open: Cannot post journal % into % period %.', NEW.journal_id, v_period_status, NEW.period_id;
                  END IF;

                  IF NEW.posting_date < v_start_date OR NEW.posting_date > v_end_date THEN
                    RAISE EXCEPTION 'gl_posting_date_outside_period: Posting date % falls outside period %.', NEW.posting_date, NEW.period_id;
                  END IF;

                  IF NEW.source_module = 'GL_YEAR_END' AND v_period_number <> 13 THEN
                    RAISE EXCEPTION 'gl_year_end_requires_adjustment_period: Year-end closing journal % must post in adjustment period 13.', NEW.journal_id;
                  END IF;

                  IF v_period_number = 13 AND NEW.source_module NOT IN ('GL_MANUAL', 'GL_REVERSAL', 'GL_YEAR_END') THEN
                    RAISE EXCEPTION 'gl_adjustment_period_module_blocked: Adjustment period 13 refuses subledger journal % (module %).', NEW.journal_id, NEW.source_module;
                  END IF;

                  SELECT COUNT(*)::integer,
                         COALESCE(SUM(l.debit_amount), 0::numeric(18,4)),
                         COALESCE(SUM(l.credit_amount), 0::numeric(18,4))
                  INTO v_line_count, v_sum_debit, v_sum_credit
                  FROM gl.journal_lines l
                  WHERE l.tenant_id = NEW.tenant_id
                    AND l.legal_entity_id = NEW.legal_entity_id
                    AND l.journal_id = NEW.journal_id;

                  IF v_line_count < 2 OR v_line_count <> NEW.line_count THEN
                    RAISE EXCEPTION 'gl_journal_line_count_mismatch: Journal % expected % lines, found %.', NEW.journal_id, NEW.line_count, v_line_count;
                  END IF;

                  IF v_sum_debit <= 0 OR v_sum_debit <> v_sum_credit OR v_sum_debit <> NEW.total_debit OR v_sum_credit <> NEW.total_credit THEN
                    RAISE EXCEPTION 'gl_journal_unbalanced: Journal % debit (%) credit (%) mismatch against header (% / %)', NEW.journal_id, v_sum_debit, v_sum_credit, NEW.total_debit, NEW.total_credit;
                  END IF;

                  IF NEW.source_module = 'GL_MANUAL' THEN
                    IF EXISTS (
                      SELECT 1
                      FROM gl.journal_lines l
                      JOIN gl.accounts a
                        ON a.tenant_id = l.tenant_id
                       AND a.legal_entity_id = l.legal_entity_id
                       AND a.account_id = l.account_id
                      WHERE l.tenant_id = NEW.tenant_id
                        AND l.legal_entity_id = NEW.legal_entity_id
                        AND l.journal_id = NEW.journal_id
                        AND (
                          a.is_control_account
                          OR EXISTS (
                            SELECT 1
                            FROM gl.account_mappings m
                            WHERE m.tenant_id = l.tenant_id
                              AND m.legal_entity_id = l.legal_entity_id
                              AND m.account_id = l.account_id
                              AND m.purpose_code IN ('INVENTORY_ASSET', 'GRNI_CLEARING', 'AP_TRADE_CONTROL', 'AR_TRADE_CONTROL', 'BANK_OUTBOUND_CLEARING', 'RETAINED_EARNINGS')
                          )
                        )
                    ) THEN
                      RAISE EXCEPTION 'control_account_manual_posting_blocked: Manual journal % touches a subledger control account.', NEW.journal_id;
                    END IF;

                    IF NOT EXISTS (
                      SELECT 1
                      FROM gl.journal_requests r
                      WHERE r.tenant_id = NEW.tenant_id
                        AND r.legal_entity_id = NEW.legal_entity_id
                        AND r.posted_journal_id = NEW.journal_id
                        AND r.status = 'APPROVED'
                        AND r.decided_by_user_id IS NOT NULL
                        AND r.decided_by_user_id <> r.requested_by_user_id
                    ) THEN
                      RAISE EXCEPTION 'gl_manual_journal_request_required: Manual journal % requires an approved four-eyes journal request.', NEW.journal_id;
                    END IF;
                  END IF;

                  RETURN NULL;
                END;
                $$;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE ON TABLE gl.fiscal_years TO athera_app;
                    GRANT SELECT ON TABLE gl.period_account_balances TO athera_app;
                    CREATE POLICY p_gl_fiscal_years_select ON gl.fiscal_years FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_fiscal_years_insert ON gl.fiscal_years FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_fiscal_years_update ON gl.fiscal_years FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_period_account_balances_select ON gl.period_account_balances FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_gl_fiscal_years_migrator_all ON gl.fiscal_years FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_gl_period_account_balances_migrator_all ON gl.period_account_balances FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;

                -- Backfill after the migrator policy exists: RLS is forced on the table.
                INSERT INTO gl.period_account_balances (tenant_id, legal_entity_id, period_id, account_id, is_year_end, debit_total, credit_total)
                SELECT jl.tenant_id, jl.legal_entity_id, je.period_id, jl.account_id, false,
                       SUM(jl.debit_amount)::numeric(18,4), SUM(jl.credit_amount)::numeric(18,4)
                FROM gl.journal_lines jl
                JOIN gl.journal_entries je
                  ON je.tenant_id = jl.tenant_id
                 AND je.legal_entity_id = jl.legal_entity_id
                 AND je.journal_id = jl.journal_id
                GROUP BY jl.tenant_id, jl.legal_entity_id, je.period_id, jl.account_id;
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_project_journal_line_balance ON gl.journal_lines;
                DROP FUNCTION IF EXISTS gl.project_journal_line_balance();

                CREATE OR REPLACE FUNCTION gl.enforce_journal_entry_integrity()
                RETURNS TRIGGER
                LANGUAGE plpgsql
                AS $$
                DECLARE
                  v_period_status text;
                  v_start_date date;
                  v_end_date date;
                  v_line_count integer;
                  v_sum_debit numeric(18,4);
                  v_sum_credit numeric(18,4);
                BEGIN
                  SELECT p.status, p.start_date, p.end_date
                  INTO v_period_status, v_start_date, v_end_date
                  FROM gl.financial_periods p
                  WHERE p.tenant_id = NEW.tenant_id
                    AND p.legal_entity_id = NEW.legal_entity_id
                    AND p.period_id = NEW.period_id;
                  IF NOT FOUND THEN RAISE EXCEPTION 'gl_period_not_found: Financial period % missing for journal %.', NEW.period_id, NEW.journal_id; END IF;
                  IF v_period_status <> 'OPEN' THEN RAISE EXCEPTION 'gl_period_not_open: Cannot post journal % into % period %.', NEW.journal_id, v_period_status, NEW.period_id; END IF;
                  IF NEW.posting_date < v_start_date OR NEW.posting_date > v_end_date THEN RAISE EXCEPTION 'gl_posting_date_outside_period: Posting date % falls outside period %.', NEW.posting_date, NEW.period_id; END IF;
                  SELECT COUNT(*)::integer, COALESCE(SUM(l.debit_amount), 0::numeric(18,4)), COALESCE(SUM(l.credit_amount), 0::numeric(18,4))
                  INTO v_line_count, v_sum_debit, v_sum_credit
                  FROM gl.journal_lines l
                  WHERE l.tenant_id = NEW.tenant_id AND l.legal_entity_id = NEW.legal_entity_id AND l.journal_id = NEW.journal_id;
                  IF v_line_count < 2 OR v_line_count <> NEW.line_count THEN RAISE EXCEPTION 'gl_journal_line_count_mismatch: Journal % expected % lines, found %.', NEW.journal_id, NEW.line_count, v_line_count; END IF;
                  IF v_sum_debit <= 0 OR v_sum_debit <> v_sum_credit OR v_sum_debit <> NEW.total_debit OR v_sum_credit <> NEW.total_credit THEN RAISE EXCEPTION 'gl_journal_unbalanced: Journal % debit (%) credit (%) mismatch against header (% / %)', NEW.journal_id, v_sum_debit, v_sum_credit, NEW.total_debit, NEW.total_credit; END IF;
                  IF NEW.source_module = 'GL_MANUAL' THEN
                    IF EXISTS (
                      SELECT 1 FROM gl.journal_lines l JOIN gl.accounts a ON a.tenant_id = l.tenant_id AND a.legal_entity_id = l.legal_entity_id AND a.account_id = l.account_id
                      WHERE l.tenant_id = NEW.tenant_id AND l.legal_entity_id = NEW.legal_entity_id AND l.journal_id = NEW.journal_id
                        AND (a.is_control_account OR EXISTS (SELECT 1 FROM gl.account_mappings m WHERE m.tenant_id = l.tenant_id AND m.legal_entity_id = l.legal_entity_id AND m.account_id = l.account_id AND m.purpose_code IN ('INVENTORY_ASSET', 'GRNI_CLEARING', 'AP_TRADE_CONTROL', 'AR_TRADE_CONTROL', 'BANK_OUTBOUND_CLEARING')))
                    ) THEN RAISE EXCEPTION 'control_account_manual_posting_blocked: Manual journal % touches a subledger control account.', NEW.journal_id; END IF;
                    IF NOT EXISTS (SELECT 1 FROM gl.journal_requests r WHERE r.tenant_id = NEW.tenant_id AND r.legal_entity_id = NEW.legal_entity_id AND r.posted_journal_id = NEW.journal_id AND r.status = 'APPROVED' AND r.decided_by_user_id IS NOT NULL AND r.decided_by_user_id <> r.requested_by_user_id) THEN
                      RAISE EXCEPTION 'gl_manual_journal_request_required: Manual journal % requires an approved four-eyes journal request.', NEW.journal_id;
                    END IF;
                  END IF;
                  RETURN NULL;
                END;
                $$;
                """);
            migrationBuilder.DropTable(
                name: "fiscal_years",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "period_account_balances",
                schema: "gl");

            migrationBuilder.DropColumn(
                name: "use_adjustment_period",
                schema: "gl",
                table: "journal_requests");
        }
    }
}
