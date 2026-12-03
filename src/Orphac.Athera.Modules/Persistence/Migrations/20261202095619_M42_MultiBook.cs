using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M42_MultiBook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "accounting_book_id",
                schema: "gl",
                table: "journal_requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "accounting_book_id",
                schema: "gl",
                table: "journal_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "accounting_books",
                schema: "gl",
                columns: table => new
                {
                    book_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounting_books", x => x.book_id);
                    table.UniqueConstraint("AK_accounting_books_tenant_id_legal_entity_id_book_id", x => new { x.tenant_id, x.legal_entity_id, x.book_id });
                    table.CheckConstraint("ck_gl_accounting_books_kind", "kind = 'ADJUSTMENT'");
                    table.CheckConstraint("ck_gl_accounting_books_status", "status = 'ACTIVE'");
                    table.ForeignKey(
                        name: "FK_accounting_books_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "accounting_book_periods",
                schema: "gl",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    book_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    closed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    closed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    close_note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounting_book_periods", x => new { x.tenant_id, x.legal_entity_id, x.book_id, x.period_id });
                    table.CheckConstraint("ck_gl_accounting_book_periods_status", "status IN ('OPEN', 'CLOSED')");
                    table.ForeignKey(
                        name: "FK_accounting_book_periods_accounting_books_tenant_id_legal_en~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.book_id },
                        principalSchema: "gl",
                        principalTable: "accounting_books",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "book_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_accounting_book_periods_financial_periods_tenant_id_legal_e~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.period_id },
                        principalSchema: "gl",
                        principalTable: "financial_periods",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "period_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journal_requests_tenant_id_legal_entity_id_accounting_book_~",
                schema: "gl",
                table: "journal_requests",
                columns: new[] { "tenant_id", "legal_entity_id", "accounting_book_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_tenant_id_legal_entity_id_accounting_book_id",
                schema: "gl",
                table: "journal_entries",
                columns: new[] { "tenant_id", "legal_entity_id", "accounting_book_id" });

            migrationBuilder.CreateIndex(
                name: "IX_accounting_book_periods_tenant_id_legal_entity_id_period_id",
                schema: "gl",
                table: "accounting_book_periods",
                columns: new[] { "tenant_id", "legal_entity_id", "period_id" });

            migrationBuilder.CreateIndex(
                name: "IX_accounting_books_tenant_id_legal_entity_id_code",
                schema: "gl",
                table: "accounting_books",
                columns: new[] { "tenant_id", "legal_entity_id", "code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_journal_entries_accounting_books_tenant_id_legal_entity_id_~",
                schema: "gl",
                table: "journal_entries",
                columns: new[] { "tenant_id", "legal_entity_id", "accounting_book_id" },
                principalSchema: "gl",
                principalTable: "accounting_books",
                principalColumns: new[] { "tenant_id", "legal_entity_id", "book_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_journal_requests_accounting_books_tenant_id_legal_entity_id~",
                schema: "gl",
                table: "journal_requests",
                columns: new[] { "tenant_id", "legal_entity_id", "accounting_book_id" },
                principalSchema: "gl",
                principalTable: "accounting_books",
                principalColumns: new[] { "tenant_id", "legal_entity_id", "book_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                REVOKE ALL ON TABLE gl.accounting_books, gl.accounting_book_periods FROM PUBLIC;
                GRANT SELECT, INSERT ON gl.accounting_books TO athera_app;
                GRANT SELECT ON gl.accounting_book_periods TO athera_app;
                GRANT UPDATE (status, closed_by_user_id, closed_at_utc, close_note, version) ON gl.accounting_book_periods TO athera_app;
                ALTER TABLE gl.accounting_books ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.accounting_books FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.accounting_book_periods ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.accounting_book_periods FORCE ROW LEVEL SECURITY;
                CREATE POLICY p_gl_accounting_books_runtime ON gl.accounting_books TO athera_app
                    USING (tenant_id = platform.current_tenant_id())
                    WITH CHECK (tenant_id = platform.current_tenant_id()
                        AND created_by_user_id = platform.current_actor_user_id());
                CREATE POLICY p_gl_accounting_books_migrator ON gl.accounting_books TO athera_migrator
                    USING (true) WITH CHECK (true);
                CREATE POLICY p_gl_accounting_book_periods_runtime ON gl.accounting_book_periods TO athera_app
                    USING (tenant_id = platform.current_tenant_id())
                    WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_gl_accounting_book_periods_migrator ON gl.accounting_book_periods TO athera_migrator
                    USING (true) WITH CHECK (true);

                CREATE FUNCTION gl.project_commercial_journal_line_balance()
                RETURNS trigger
                LANGUAGE plpgsql
                SECURITY DEFINER
                SET search_path = pg_catalog, pg_temp
                AS $$
                BEGIN
                  INSERT INTO gl.period_account_balances AS b
                    (tenant_id, legal_entity_id, period_id, account_id, is_year_end, debit_total, credit_total)
                  SELECT NEW.tenant_id, NEW.legal_entity_id, j.period_id, NEW.account_id, j.source_module = 'GL_YEAR_END',
                    NEW.debit_amount, NEW.credit_amount
                  FROM gl.journal_entries j
                  WHERE j.tenant_id = NEW.tenant_id AND j.legal_entity_id = NEW.legal_entity_id AND j.journal_id = NEW.journal_id
                    AND j.accounting_book_id IS NULL
                  ON CONFLICT (tenant_id, legal_entity_id, period_id, account_id, is_year_end)
                  DO UPDATE SET debit_total = b.debit_total + EXCLUDED.debit_total,
                    credit_total = b.credit_total + EXCLUDED.credit_total;
                  RETURN NULL;
                END;
                $$;
                DROP TRIGGER trg_project_journal_line_balance ON gl.journal_lines;
                CREATE TRIGGER trg_project_journal_line_balance AFTER INSERT ON gl.journal_lines
                  FOR EACH ROW EXECUTE FUNCTION gl.project_commercial_journal_line_balance();

                CREATE FUNCTION gl.seed_accounting_book_periods() RETURNS trigger
                LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
                BEGIN
                  PERFORM pg_advisory_xact_lock(hashtextextended(
                    'gl:book-calendar:' || NEW.tenant_id::text || ':' || NEW.legal_entity_id::text, 0));
                  IF TG_TABLE_NAME = 'accounting_books' THEN
                    INSERT INTO gl.accounting_book_periods (tenant_id, legal_entity_id, book_id, period_id, status, version)
                    SELECT NEW.tenant_id, NEW.legal_entity_id, NEW.book_id, p.period_id, 'OPEN', 1
                    FROM gl.financial_periods p
                    WHERE p.tenant_id = NEW.tenant_id AND p.legal_entity_id = NEW.legal_entity_id;
                  ELSE
                    INSERT INTO gl.accounting_book_periods (tenant_id, legal_entity_id, book_id, period_id, status, version)
                    SELECT NEW.tenant_id, NEW.legal_entity_id, b.book_id, NEW.period_id, 'OPEN', 1
                    FROM gl.accounting_books b
                    WHERE b.tenant_id = NEW.tenant_id AND b.legal_entity_id = NEW.legal_entity_id;
                  END IF;
                  RETURN NULL;
                END;
                $$;
                CREATE TRIGGER trg_seed_periods_for_book AFTER INSERT ON gl.accounting_books
                  FOR EACH ROW EXECUTE FUNCTION gl.seed_accounting_book_periods();
                CREATE TRIGGER trg_seed_books_for_period AFTER INSERT ON gl.financial_periods
                  FOR EACH ROW EXECUTE FUNCTION gl.seed_accounting_book_periods();
                """);
            migrationBuilder.Sql(JournalIntegrity(withBooks: true));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM gl.journal_entries WHERE accounting_book_id IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM gl.journal_requests WHERE accounting_book_id IS NOT NULL) THEN
                    RAISE EXCEPTION 'accounting_book_downgrade_blocked: Preserve adjustment-book journal history before downgrading.';
                  END IF;
                END;
                $$;
                DROP TRIGGER trg_seed_books_for_period ON gl.financial_periods;
                DROP TRIGGER trg_seed_periods_for_book ON gl.accounting_books;
                DROP FUNCTION gl.seed_accounting_book_periods();
                """);
            migrationBuilder.Sql(JournalIntegrity(withBooks: false));
            migrationBuilder.Sql("""
                DROP TRIGGER trg_project_journal_line_balance ON gl.journal_lines;
                DROP FUNCTION gl.project_commercial_journal_line_balance();
                CREATE TRIGGER trg_project_journal_line_balance AFTER INSERT ON gl.journal_lines
                  FOR EACH ROW EXECUTE FUNCTION gl.project_journal_line_balance();
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_journal_entries_accounting_books_tenant_id_legal_entity_id_~",
                schema: "gl",
                table: "journal_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_journal_requests_accounting_books_tenant_id_legal_entity_id~",
                schema: "gl",
                table: "journal_requests");

            migrationBuilder.DropTable(
                name: "accounting_book_periods",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "accounting_books",
                schema: "gl");

            migrationBuilder.DropIndex(
                name: "IX_journal_requests_tenant_id_legal_entity_id_accounting_book_~",
                schema: "gl",
                table: "journal_requests");

            migrationBuilder.DropIndex(
                name: "IX_journal_entries_tenant_id_legal_entity_id_accounting_book_id",
                schema: "gl",
                table: "journal_entries");

            migrationBuilder.DropColumn(
                name: "accounting_book_id",
                schema: "gl",
                table: "journal_requests");

            migrationBuilder.DropColumn(
                name: "accounting_book_id",
                schema: "gl",
                table: "journal_entries");
        }

        private static string JournalIntegrity(bool withBooks)
        {
            var commercialPeriodCondition = withBooks ? "NEW.accounting_book_id IS NULL AND v_period_status <> 'OPEN'" : "v_period_status <> 'OPEN'";
            var requestBookCondition = withBooks ? "AND r.accounting_book_id IS NOT DISTINCT FROM NEW.accounting_book_id" : "";
            var bookGuard = withBooks ? """
                IF NEW.accounting_book_id IS NOT NULL THEN
                  IF NEW.source_module NOT IN ('GL_MANUAL', 'GL_REVERSAL') OR NOT EXISTS (
                    SELECT 1 FROM gl.accounting_book_periods bp
                    WHERE bp.tenant_id = NEW.tenant_id AND bp.legal_entity_id = NEW.legal_entity_id
                      AND bp.book_id = NEW.accounting_book_id AND bp.period_id = NEW.period_id AND bp.status = 'OPEN'
                    FOR SHARE
                  ) THEN
                    RAISE EXCEPTION 'accounting_book_posting_blocked: Adjustment posting requires a manual source and an open book period.';
                  END IF;
                END IF;
                IF NEW.reversal_of_journal_id IS NOT NULL AND NOT EXISTS (
                  SELECT 1 FROM gl.journal_entries original
                  WHERE original.tenant_id = NEW.tenant_id AND original.legal_entity_id = NEW.legal_entity_id
                    AND original.journal_id = NEW.reversal_of_journal_id
                    AND original.accounting_book_id IS NOT DISTINCT FROM NEW.accounting_book_id
                    AND (NEW.accounting_book_id IS NULL OR original.source_module = 'GL_MANUAL')
                ) OR NEW.accounting_book_id IS NOT NULL AND NEW.source_module = 'GL_REVERSAL'
                  AND NEW.reversal_of_journal_id IS NULL THEN
                  RAISE EXCEPTION 'accounting_book_reversal_mismatch: A reversal must stay in the original journal book.';
                END IF;
                """ : "";
            return $$"""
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

                  IF {{commercialPeriodCondition}} THEN
                    RAISE EXCEPTION 'gl_period_not_open: Cannot post journal % into % period %.', NEW.journal_id, v_period_status, NEW.period_id;
                  END IF;

                  {{bookGuard}}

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
                        {{requestBookCondition}}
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
                """;
        }
    }
}
