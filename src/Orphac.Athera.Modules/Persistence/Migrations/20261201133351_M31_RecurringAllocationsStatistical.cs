using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M31_RecurringAllocationsStatistical : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "allocation_runs",
                schema: "gl",
                columns: table => new
                {
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    allocated_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    journal_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    triggered_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allocation_runs", x => x.run_id);
                });

            migrationBuilder.CreateTable(
                name: "allocation_schedules",
                schema: "gl",
                columns: table => new
                {
                    schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    source_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    weight_mode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    statistical_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allocation_schedules", x => x.schedule_id);
                    table.UniqueConstraint("AK_allocation_schedules_tenant_id_legal_entity_id_schedule_id", x => new { x.tenant_id, x.legal_entity_id, x.schedule_id });
                    table.CheckConstraint("ck_alloc_sched_mode", "weight_mode IN ('FIXED_PERCENT', 'STATISTICAL')");
                    table.CheckConstraint("ck_alloc_sched_status", "status IN ('ACTIVE', 'INACTIVE')");
                });

            migrationBuilder.CreateTable(
                name: "recurring_journal_runs",
                schema: "gl",
                columns: table => new
                {
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    journal_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    triggered_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recurring_journal_runs", x => x.run_id);
                });

            migrationBuilder.CreateTable(
                name: "recurring_journal_templates",
                schema: "gl",
                columns: table => new
                {
                    template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    cadence = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    next_run_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recurring_journal_templates", x => x.template_id);
                    table.UniqueConstraint("AK_recurring_journal_templates_tenant_id_legal_entity_id_templ~", x => new { x.tenant_id, x.legal_entity_id, x.template_id });
                    table.CheckConstraint("ck_rec_tpl_cadence", "cadence IN ('MONTHLY', 'QUARTERLY')");
                    table.CheckConstraint("ck_rec_tpl_status", "status IN ('ACTIVE', 'INACTIVE')");
                });

            migrationBuilder.CreateTable(
                name: "statistical_accounts",
                schema: "gl",
                columns: table => new
                {
                    statistical_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    unit_label = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statistical_accounts", x => x.statistical_account_id);
                    table.UniqueConstraint("AK_statistical_accounts_tenant_id_legal_entity_id_statistical_~", x => new { x.tenant_id, x.legal_entity_id, x.statistical_account_id });
                    table.CheckConstraint("ck_stat_accounts_status", "status IN ('ACTIVE', 'INACTIVE')");
                });

            migrationBuilder.CreateTable(
                name: "allocation_schedule_targets",
                schema: "gl",
                columns: table => new
                {
                    target_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    line_number = table.Column<int>(type: "integer", nullable: false),
                    target_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    fixed_weight_percent = table.Column<decimal>(type: "numeric(9,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allocation_schedule_targets", x => x.target_id);
                    table.ForeignKey(
                        name: "FK_allocation_schedule_targets_allocation_schedules_tenant_id_~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.schedule_id },
                        principalSchema: "gl",
                        principalTable: "allocation_schedules",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "schedule_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recurring_journal_template_lines",
                schema: "gl",
                columns: table => new
                {
                    template_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    line_number = table.Column<int>(type: "integer", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    debit_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    credit_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    project_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recurring_journal_template_lines", x => x.template_line_id);
                    table.ForeignKey(
                        name: "FK_recurring_journal_template_lines_recurring_journal_template~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.template_id },
                        principalSchema: "gl",
                        principalTable: "recurring_journal_templates",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "template_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "statistical_entries",
                schema: "gl",
                columns: table => new
                {
                    statistical_entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    statistical_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entry_date = table.Column<DateOnly>(type: "date", nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    project_id = table.Column<Guid>(type: "uuid", nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    description = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statistical_entries", x => x.statistical_entry_id);
                    table.CheckConstraint("ck_stat_entries_qty", "quantity <> 0");
                    table.ForeignKey(
                        name: "FK_statistical_entries_statistical_accounts_tenant_id_legal_en~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.statistical_account_id },
                        principalSchema: "gl",
                        principalTable: "statistical_accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "statistical_account_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_allocation_runs_tenant_id_legal_entity_id_schedule_id_perio~",
                schema: "gl",
                table: "allocation_runs",
                columns: new[] { "tenant_id", "legal_entity_id", "schedule_id", "period_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_allocation_schedule_targets_tenant_id_legal_entity_id_sched~",
                schema: "gl",
                table: "allocation_schedule_targets",
                columns: new[] { "tenant_id", "legal_entity_id", "schedule_id", "line_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_allocation_schedules_tenant_id_legal_entity_id_code",
                schema: "gl",
                table: "allocation_schedules",
                columns: new[] { "tenant_id", "legal_entity_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_recurring_journal_runs_tenant_id_legal_entity_id_template_i~",
                schema: "gl",
                table: "recurring_journal_runs",
                columns: new[] { "tenant_id", "legal_entity_id", "template_id", "period_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_recurring_journal_template_lines_tenant_id_legal_entity_id_~",
                schema: "gl",
                table: "recurring_journal_template_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "template_id", "line_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_recurring_journal_templates_tenant_id_legal_entity_id_code",
                schema: "gl",
                table: "recurring_journal_templates",
                columns: new[] { "tenant_id", "legal_entity_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_statistical_accounts_tenant_id_legal_entity_id_code",
                schema: "gl",
                table: "statistical_accounts",
                columns: new[] { "tenant_id", "legal_entity_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_statistical_entries_tenant_id_legal_entity_id_statistical_a~",
                schema: "gl",
                table: "statistical_entries",
                columns: new[] { "tenant_id", "legal_entity_id", "statistical_account_id" });

            migrationBuilder.Sql("""
                DO $$
                DECLARE
                  t text;
                BEGIN
                  FOREACH t IN ARRAY ARRAY[
                    'statistical_accounts', 'statistical_entries',
                    'recurring_journal_templates', 'recurring_journal_template_lines', 'recurring_journal_runs',
                    'allocation_schedules', 'allocation_schedule_targets', 'allocation_runs'
                  ]
                  LOOP
                    EXECUTE format('ALTER TABLE gl.%I ENABLE ROW LEVEL SECURITY;', t);
                    EXECUTE format('ALTER TABLE gl.%I FORCE ROW LEVEL SECURITY;', t);
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                      IF t IN ('statistical_entries', 'recurring_journal_runs', 'allocation_runs') THEN
                        EXECUTE format('GRANT SELECT, INSERT ON TABLE gl.%I TO athera_app;', t);
                      ELSE
                        EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE gl.%I TO athera_app;', t);
                      END IF;
                      EXECUTE format('CREATE POLICY p_%s_sel ON gl.%I FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());', t, t);
                      EXECUTE format('CREATE POLICY p_%s_ins ON gl.%I FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());', t, t);
                      IF t NOT IN ('statistical_entries', 'recurring_journal_runs', 'allocation_runs') THEN
                        EXECUTE format('CREATE POLICY p_%s_upd ON gl.%I FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());', t, t);
                        EXECUTE format('CREATE POLICY p_%s_del ON gl.%I FOR DELETE TO athera_app USING (tenant_id = platform.current_tenant_id());', t, t);
                      END IF;
                    END IF;
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                      EXECUTE format('CREATE POLICY p_%s_mig ON gl.%I FOR ALL TO athera_migrator USING (true) WITH CHECK (true);', t, t);
                    END IF;
                  END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "allocation_runs",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "allocation_schedule_targets",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "recurring_journal_runs",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "recurring_journal_template_lines",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "statistical_entries",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "allocation_schedules",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "recurring_journal_templates",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "statistical_accounts",
                schema: "gl");
        }
    }
}
