using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M23_ControlledManualJournals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "journal_requests",
                schema: "gl",
                columns: table => new
                {
                    journal_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    currency_code = table.Column<string>(type: "char(3)", nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    total_debit = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    auto_reverse_on = table.Column<DateOnly>(type: "date", nullable: true),
                    reversal_of_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payload_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decision_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    posted_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    auto_reversal_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_requests", x => x.journal_request_id);
                    table.UniqueConstraint("AK_journal_requests_tenant_id_legal_entity_id_journal_request_~", x => new { x.tenant_id, x.legal_entity_id, x.journal_request_id });
                    table.CheckConstraint("ck_gl_journal_requests_approved_posted", "status <> 'APPROVED' OR posted_journal_id IS NOT NULL");
                    table.CheckConstraint("ck_gl_journal_requests_auto_reversal", "auto_reverse_on IS NULL OR auto_reverse_on > posting_date");
                    table.CheckConstraint("ck_gl_journal_requests_four_eyes", "status NOT IN ('APPROVED', 'REJECTED') OR (decided_by_user_id IS NOT NULL AND decided_by_user_id <> requested_by_user_id)");
                    table.CheckConstraint("ck_gl_journal_requests_kind", "kind IN ('STANDARD', 'REVERSAL')");
                    table.CheckConstraint("ck_gl_journal_requests_kind_shape", "(kind = 'REVERSAL' AND reversal_of_journal_id IS NOT NULL AND auto_reverse_on IS NULL) OR (kind = 'STANDARD' AND reversal_of_journal_id IS NULL)");
                    table.CheckConstraint("ck_gl_journal_requests_status", "status IN ('PENDING', 'APPROVED', 'REJECTED', 'CANCELLED')");
                    table.CheckConstraint("ck_gl_journal_requests_total_debit", "total_debit > 0");
                    table.ForeignKey(
                        name: "FK_journal_requests_journal_entries_tenant_id_legal_entity_id_~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.auto_reversal_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_requests_journal_entries_tenant_id_legal_entity_id~1",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.posted_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_requests_journal_entries_tenant_id_legal_entity_id~2",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.reversal_of_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_requests_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_request_lines",
                schema: "gl",
                columns: table => new
                {
                    line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    journal_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    line_number = table.Column<int>(type: "integer", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    debit_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    credit_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    partner_id = table.Column<Guid>(type: "uuid", nullable: true),
                    item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tax_code_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_request_lines", x => x.line_id);
                    table.CheckConstraint("ck_gl_journal_request_lines_nonnegative", "debit_amount >= 0 AND credit_amount >= 0");
                    table.CheckConstraint("ck_gl_journal_request_lines_number", "line_number >= 1");
                    table.CheckConstraint("ck_gl_journal_request_lines_single_sided", "(debit_amount > 0 AND credit_amount = 0) OR (credit_amount > 0 AND debit_amount = 0)");
                    table.ForeignKey(
                        name: "FK_journal_request_lines_accounts_tenant_id_legal_entity_id_ac~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_request_lines_items_tenant_id_item_id",
                        columns: x => new { x.tenant_id, x.item_id },
                        principalSchema: "catalog",
                        principalTable: "items",
                        principalColumns: new[] { "tenant_id", "item_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_request_lines_journal_requests_tenant_id_legal_enti~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.journal_request_id },
                        principalSchema: "gl",
                        principalTable: "journal_requests",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_request_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_request_lines_partners_tenant_id_partner_id",
                        columns: x => new { x.tenant_id, x.partner_id },
                        principalSchema: "partners",
                        principalTable: "partners",
                        principalColumns: new[] { "tenant_id", "partner_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_request_lines_tax_codes_tenant_id_legal_entity_id_t~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.tax_code_id },
                        principalSchema: "tax",
                        principalTable: "tax_codes",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "tax_code_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journal_request_lines_tenant_id_item_id",
                schema: "gl",
                table: "journal_request_lines",
                columns: new[] { "tenant_id", "item_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_request_lines_tenant_id_legal_entity_id_account_id",
                schema: "gl",
                table: "journal_request_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_request_lines_tenant_id_legal_entity_id_journal_req~",
                schema: "gl",
                table: "journal_request_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "journal_request_id", "line_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_request_lines_tenant_id_legal_entity_id_tax_code_id",
                schema: "gl",
                table: "journal_request_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "tax_code_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_request_lines_tenant_id_partner_id",
                schema: "gl",
                table: "journal_request_lines",
                columns: new[] { "tenant_id", "partner_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_requests_tenant_id_legal_entity_id_auto_reversal_jo~",
                schema: "gl",
                table: "journal_requests",
                columns: new[] { "tenant_id", "legal_entity_id", "auto_reversal_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_requests_tenant_id_legal_entity_id_posted_journal_id",
                schema: "gl",
                table: "journal_requests",
                columns: new[] { "tenant_id", "legal_entity_id", "posted_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_requests_tenant_id_legal_entity_id_reversal_of_jour~",
                schema: "gl",
                table: "journal_requests",
                columns: new[] { "tenant_id", "legal_entity_id", "reversal_of_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_requests_tenant_id_legal_entity_id_status_requested~",
                schema: "gl",
                table: "journal_requests",
                columns: new[] { "tenant_id", "legal_entity_id", "status", "requested_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ux_journal_requests_live_reference",
                schema: "gl",
                table: "journal_requests",
                columns: new[] { "tenant_id", "legal_entity_id", "reference" },
                unique: true,
                filter: "status IN ('PENDING', 'APPROVED')");

            migrationBuilder.CreateIndex(
                name: "ux_journal_requests_posted_journal",
                schema: "gl",
                table: "journal_requests",
                column: "posted_journal_id",
                unique: true,
                filter: "posted_journal_id IS NOT NULL");

            migrationBuilder.Sql("""
                ALTER TABLE gl.journal_requests ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.journal_requests FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.journal_request_lines ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.journal_request_lines FORCE ROW LEVEL SECURITY;

                CREATE OR REPLACE FUNCTION gl.guard_journal_request_mutability()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        RAISE EXCEPTION 'gl_journal_request_immutable: Journal requests cannot be deleted; cancel a pending request instead.'
                            USING ERRCODE = '55000';
                    END IF;

                    IF OLD.status <> 'PENDING' THEN
                        RAISE EXCEPTION 'gl_journal_request_decided_immutable: Decided or cancelled journal requests cannot be updated.'
                            USING ERRCODE = '55000';
                    END IF;

                    IF NEW.journal_request_id IS DISTINCT FROM OLD.journal_request_id
                       OR NEW.tenant_id IS DISTINCT FROM OLD.tenant_id
                       OR NEW.legal_entity_id IS DISTINCT FROM OLD.legal_entity_id
                       OR NEW.reference IS DISTINCT FROM OLD.reference
                       OR NEW.kind IS DISTINCT FROM OLD.kind
                       OR NEW.posting_date IS DISTINCT FROM OLD.posting_date
                       OR NEW.currency_code IS DISTINCT FROM OLD.currency_code
                       OR NEW.description IS DISTINCT FROM OLD.description
                       OR NEW.total_debit IS DISTINCT FROM OLD.total_debit
                       OR NEW.auto_reverse_on IS DISTINCT FROM OLD.auto_reverse_on
                       OR NEW.reversal_of_journal_id IS DISTINCT FROM OLD.reversal_of_journal_id
                       OR NEW.payload_hash IS DISTINCT FROM OLD.payload_hash
                       OR NEW.requested_by_user_id IS DISTINCT FROM OLD.requested_by_user_id
                       OR NEW.requested_at_utc IS DISTINCT FROM OLD.requested_at_utc THEN
                        RAISE EXCEPTION 'gl_journal_request_content_immutable: Journal request content cannot be edited; cancel and re-enter it instead.'
                            USING ERRCODE = '55000';
                    END IF;

                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_guard_journal_request_mutability
                BEFORE UPDATE OR DELETE ON gl.journal_requests
                FOR EACH ROW
                EXECUTE FUNCTION gl.guard_journal_request_mutability();

                CREATE OR REPLACE FUNCTION gl.guard_journal_request_lines_immutability()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                BEGIN
                    RAISE EXCEPTION 'gl_journal_request_line_immutable: Journal request lines are insert-only and cannot be modified or deleted.'
                        USING ERRCODE = '55000';
                END;
                $$;

                CREATE TRIGGER trg_guard_journal_request_lines_immutability
                BEFORE UPDATE OR DELETE ON gl.journal_request_lines
                FOR EACH ROW
                EXECUTE FUNCTION gl.guard_journal_request_lines_immutability();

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

                  IF NOT FOUND THEN
                    RAISE EXCEPTION 'gl_period_not_found: Financial period % missing for journal %.', NEW.period_id, NEW.journal_id;
                  END IF;

                  IF v_period_status <> 'OPEN' THEN
                    RAISE EXCEPTION 'gl_period_not_open: Cannot post journal % into % period %.', NEW.journal_id, v_period_status, NEW.period_id;
                  END IF;

                  IF NEW.posting_date < v_start_date OR NEW.posting_date > v_end_date THEN
                    RAISE EXCEPTION 'gl_posting_date_outside_period: Posting date % falls outside period %.', NEW.posting_date, NEW.period_id;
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
                              AND m.purpose_code IN ('INVENTORY_ASSET', 'GRNI_CLEARING', 'AP_TRADE_CONTROL', 'AR_TRADE_CONTROL', 'BANK_OUTBOUND_CLEARING')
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
                    GRANT SELECT, INSERT, UPDATE ON TABLE gl.journal_requests TO athera_app;
                    GRANT SELECT, INSERT ON TABLE gl.journal_request_lines TO athera_app;

                    CREATE POLICY p_gl_journal_requests_select ON gl.journal_requests FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_journal_requests_insert ON gl.journal_requests FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_journal_requests_update ON gl.journal_requests FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());

                    CREATE POLICY p_gl_journal_request_lines_select ON gl.journal_request_lines FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_journal_request_lines_insert ON gl.journal_request_lines FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_gl_journal_requests_migrator_all ON gl.journal_requests FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_gl_journal_request_lines_migrator_all ON gl.journal_request_lines FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_guard_journal_request_mutability ON gl.journal_requests;
                DROP FUNCTION IF EXISTS gl.guard_journal_request_mutability();
                DROP TRIGGER IF EXISTS trg_guard_journal_request_lines_immutability ON gl.journal_request_lines;
                DROP FUNCTION IF EXISTS gl.guard_journal_request_lines_immutability();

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

                  IF NOT FOUND THEN
                    RAISE EXCEPTION 'gl_period_not_found: Financial period % missing for journal %.', NEW.period_id, NEW.journal_id;
                  END IF;

                  IF v_period_status <> 'OPEN' THEN
                    RAISE EXCEPTION 'gl_period_not_open: Cannot post journal % into % period %.', NEW.journal_id, v_period_status, NEW.period_id;
                  END IF;

                  IF NEW.posting_date < v_start_date OR NEW.posting_date > v_end_date THEN
                    RAISE EXCEPTION 'gl_posting_date_outside_period: Posting date % falls outside period %.', NEW.posting_date, NEW.period_id;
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

                  RETURN NULL;
                END;
                $$;
                """);

            migrationBuilder.DropTable(
                name: "journal_request_lines",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "journal_requests",
                schema: "gl");
        }
    }
}
