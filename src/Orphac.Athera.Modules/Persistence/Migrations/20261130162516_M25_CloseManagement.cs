using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M25_CloseManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "all_locked",
                schema: "gl",
                table: "financial_periods",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ap_locked",
                schema: "gl",
                table: "financial_periods",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ar_locked",
                schema: "gl",
                table: "financial_periods",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "reopen_count",
                schema: "gl",
                table: "financial_periods",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "journal_audit_numbers",
                schema: "gl",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    journal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_year = table.Column<int>(type: "integer", nullable: false),
                    audit_number = table.Column<int>(type: "integer", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assigned_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_audit_numbers", x => new { x.tenant_id, x.legal_entity_id, x.journal_id });
                    table.CheckConstraint("ck_gl_journal_audit_numbers_positive", "audit_number > 0");
                    table.ForeignKey(
                        name: "FK_journal_audit_numbers_financial_periods_tenant_id_legal_ent~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.period_id },
                        principalSchema: "gl",
                        principalTable: "financial_periods",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "period_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_audit_numbers_journal_entries_tenant_id_legal_entit~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "period_close_tasks",
                schema: "gl",
                columns: table => new
                {
                    task_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    close_cycle = table.Column<int>(type: "integer", nullable: false),
                    task_code = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    evidence_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    evidence_json = table.Column<string>(type: "jsonb", nullable: false),
                    note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    completed_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_period_close_tasks", x => x.task_id);
                    table.CheckConstraint("ck_gl_period_close_tasks_code", "task_code IN ('DISPATCHED_UNINVOICED_REVIEWED')");
                    table.ForeignKey(
                        name: "FK_period_close_tasks_financial_periods_tenant_id_legal_entity~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.period_id },
                        principalSchema: "gl",
                        principalTable: "financial_periods",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "period_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journal_audit_numbers_tenant_id_legal_entity_id_fiscal_year~",
                schema: "gl",
                table: "journal_audit_numbers",
                columns: new[] { "tenant_id", "legal_entity_id", "fiscal_year", "audit_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_audit_numbers_tenant_id_legal_entity_id_period_id",
                schema: "gl",
                table: "journal_audit_numbers",
                columns: new[] { "tenant_id", "legal_entity_id", "period_id" });

            migrationBuilder.CreateIndex(
                name: "IX_period_close_tasks_tenant_id_legal_entity_id_period_id_clos~",
                schema: "gl",
                table: "period_close_tasks",
                columns: new[] { "tenant_id", "legal_entity_id", "period_id", "close_cycle", "task_code" });

            migrationBuilder.Sql("""
                ALTER TABLE gl.period_close_tasks ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.period_close_tasks FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.journal_audit_numbers ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.journal_audit_numbers FORCE ROW LEVEL SECURITY;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    -- Insert-only evidence: the runtime role cannot rewrite or delete close tasks or audit numbers.
                    GRANT SELECT, INSERT ON TABLE gl.period_close_tasks TO athera_app;
                    GRANT SELECT, INSERT ON TABLE gl.journal_audit_numbers TO athera_app;
                    CREATE POLICY p_gl_period_close_tasks_select ON gl.period_close_tasks FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_period_close_tasks_insert ON gl.period_close_tasks FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_journal_audit_numbers_select ON gl.journal_audit_numbers FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_journal_audit_numbers_insert ON gl.journal_audit_numbers FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_gl_period_close_tasks_migrator_all ON gl.period_close_tasks FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_gl_journal_audit_numbers_migrator_all ON gl.journal_audit_numbers FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;

                -- Periods closed before S21 get their audit numbers now, in close order, so later closes continue a gapless sequence.
                INSERT INTO gl.journal_audit_numbers (tenant_id, legal_entity_id, journal_id, fiscal_year, audit_number, period_id, assigned_at_utc)
                SELECT j.tenant_id, j.legal_entity_id, j.journal_id, p.fiscal_year,
                       row_number() OVER (PARTITION BY j.tenant_id, j.legal_entity_id, p.fiscal_year
                                          ORDER BY p.period_number, j.posted_at_utc, j.journal_number)::integer,
                       p.period_id, now()
                FROM gl.journal_entries j
                JOIN gl.financial_periods p
                  ON p.tenant_id = j.tenant_id AND p.legal_entity_id = j.legal_entity_id AND p.period_id = j.period_id
                WHERE p.status IN ('CLOSED', 'LOCKED');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "journal_audit_numbers",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "period_close_tasks",
                schema: "gl");

            migrationBuilder.DropColumn(
                name: "all_locked",
                schema: "gl",
                table: "financial_periods");

            migrationBuilder.DropColumn(
                name: "ap_locked",
                schema: "gl",
                table: "financial_periods");

            migrationBuilder.DropColumn(
                name: "ar_locked",
                schema: "gl",
                table: "financial_periods");

            migrationBuilder.DropColumn(
                name: "reopen_count",
                schema: "gl",
                table: "financial_periods");
        }
    }
}
