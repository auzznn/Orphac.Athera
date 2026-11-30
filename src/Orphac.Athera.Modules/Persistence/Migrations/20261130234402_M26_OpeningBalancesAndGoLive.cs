using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M26_OpeningBalancesAndGoLive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "opening");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "go_live_at_utc",
                schema: "platform",
                table: "legal_entities",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "go_live_by_user_id",
                schema: "platform",
                table: "legal_entities",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "operational_status",
                schema: "platform",
                table: "legal_entities",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "CUTOVER");

            migrationBuilder.CreateTable(
                name: "opening_runs",
                schema: "opening",
                columns: table => new
                {
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    area = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    decision_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    submitted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    submitted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_runs", x => x.run_id);
                    table.UniqueConstraint("AK_opening_runs_tenant_id_legal_entity_id_run_id", x => new { x.tenant_id, x.legal_entity_id, x.run_id });
                    table.CheckConstraint("ck_opening_runs_area", "area IN ('AR', 'AP', 'INVENTORY', 'GRNI', 'GL')");
                    table.CheckConstraint("ck_opening_runs_status", "status IN ('DRAFT', 'SUBMITTED', 'POSTED', 'REJECTED')");
                });

            migrationBuilder.CreateTable(
                name: "tax_code_attestations",
                schema: "tax",
                columns: table => new
                {
                    attestation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tax_code_id = table.Column<Guid>(type: "uuid", nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    attested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_code_attestations", x => x.attestation_id);
                    table.UniqueConstraint("AK_tax_code_attestations_tenant_id_legal_entity_id_attestation~", x => new { x.tenant_id, x.legal_entity_id, x.attestation_id });
                });

            migrationBuilder.CreateTable(
                name: "opening_run_lines",
                schema: "opening",
                columns: table => new
                {
                    line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    line_number = table.Column<int>(type: "integer", nullable: false),
                    partner_id = table.Column<Guid>(type: "uuid", nullable: true),
                    item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: true),
                    account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    external_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    document_date = table.Column<DateOnly>(type: "date", nullable: true),
                    due_date = table.Column<DateOnly>(type: "date", nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    debit_amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    credit_amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    document_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_run_lines", x => x.line_id);
                    table.UniqueConstraint("AK_opening_run_lines_tenant_id_legal_entity_id_line_id", x => new { x.tenant_id, x.legal_entity_id, x.line_id });
                    table.CheckConstraint("ck_opening_run_lines_amounts", "amount >= 0 AND quantity >= 0");
                    table.ForeignKey(
                        name: "FK_opening_run_lines_opening_runs_run_id",
                        column: x => x.run_id,
                        principalSchema: "opening",
                        principalTable: "opening_runs",
                        principalColumn: "run_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_legal_entities_operational_status",
                schema: "platform",
                table: "legal_entities",
                sql: "operational_status IN ('CUTOVER', 'LIVE')");

            migrationBuilder.CreateIndex(
                name: "ix_opening_run_lines_run",
                schema: "opening",
                table: "opening_run_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "run_id" });

            migrationBuilder.CreateIndex(
                name: "IX_opening_run_lines_run_id",
                schema: "opening",
                table: "opening_run_lines",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "ix_opening_runs_area_status",
                schema: "opening",
                table: "opening_runs",
                columns: new[] { "tenant_id", "legal_entity_id", "area", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_tax_code_attestations_code",
                schema: "tax",
                table: "tax_code_attestations",
                columns: new[] { "tenant_id", "legal_entity_id", "tax_code_id" });
            migrationBuilder.Sql("""
                ALTER TABLE opening.opening_runs ENABLE ROW LEVEL SECURITY;
                ALTER TABLE opening.opening_runs FORCE ROW LEVEL SECURITY;
                ALTER TABLE opening.opening_run_lines ENABLE ROW LEVEL SECURITY;
                ALTER TABLE opening.opening_run_lines FORCE ROW LEVEL SECURITY;
                ALTER TABLE tax.tax_code_attestations ENABLE ROW LEVEL SECURITY;
                ALTER TABLE tax.tax_code_attestations FORCE ROW LEVEL SECURITY;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE opening.opening_runs TO athera_app;
                    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE opening.opening_run_lines TO athera_app;
                    -- Insert-only evidence: the runtime role cannot rewrite or delete attestations.
                    GRANT SELECT, INSERT ON TABLE tax.tax_code_attestations TO athera_app;
                    CREATE POLICY p_opening_runs_select ON opening.opening_runs FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_opening_runs_insert ON opening.opening_runs FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_opening_runs_update ON opening.opening_runs FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_opening_runs_delete ON opening.opening_runs FOR DELETE TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_opening_run_lines_select ON opening.opening_run_lines FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_opening_run_lines_insert ON opening.opening_run_lines FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_opening_run_lines_update ON opening.opening_run_lines FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_opening_run_lines_delete ON opening.opening_run_lines FOR DELETE TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_tax_code_attestations_select ON tax.tax_code_attestations FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_tax_code_attestations_insert ON tax.tax_code_attestations FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_opening_runs_migrator_all ON opening.opening_runs FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_opening_run_lines_migrator_all ON opening.opening_run_lines FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_tax_attestations_migrator_all ON tax.tax_code_attestations FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;

                -- Entities that already carry journals are live operations, not cutover candidates (demo/dev databases keep working).
                UPDATE platform.legal_entities e
                SET operational_status = 'LIVE', go_live_at_utc = now()
                WHERE EXISTS (
                  SELECT 1 FROM gl.journal_entries j
                  WHERE j.tenant_id = e.tenant_id AND j.legal_entity_id = e.legal_entity_id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "opening_run_lines",
                schema: "opening");

            migrationBuilder.DropTable(
                name: "tax_code_attestations",
                schema: "tax");

            migrationBuilder.DropTable(
                name: "opening_runs",
                schema: "opening");

            migrationBuilder.DropCheckConstraint(
                name: "ck_legal_entities_operational_status",
                schema: "platform",
                table: "legal_entities");

            migrationBuilder.DropColumn(
                name: "go_live_at_utc",
                schema: "platform",
                table: "legal_entities");

            migrationBuilder.DropColumn(
                name: "go_live_by_user_id",
                schema: "platform",
                table: "legal_entities");

            migrationBuilder.DropColumn(
                name: "operational_status",
                schema: "platform",
                table: "legal_entities");
        }
    }
}
