using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M28_Dimensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "require_department_on_pnl",
                schema: "platform",
                table: "legal_entities",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                schema: "gl",
                table: "journal_request_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "department_id",
                schema: "gl",
                table: "journal_request_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "project_id",
                schema: "gl",
                table: "journal_request_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                schema: "gl",
                table: "journal_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "department_id",
                schema: "gl",
                table: "journal_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "project_id",
                schema: "gl",
                table: "journal_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "dimension_values",
                schema: "gl",
                columns: table => new
                {
                    dimension_value_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dimension_type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    entity_scope = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false, defaultValue: "ALL_ENTITIES"),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dimension_values", x => x.dimension_value_id);
                    table.UniqueConstraint("AK_dimension_values_tenant_id_dimension_value_id", x => new { x.tenant_id, x.dimension_value_id });
                    table.CheckConstraint("ck_gl_dimension_values_scope", "entity_scope IN ('ALL_ENTITIES', 'SELECTED_ENTITIES')");
                    table.CheckConstraint("ck_gl_dimension_values_status", "status IN ('ACTIVE', 'INACTIVE')");
                    table.CheckConstraint("ck_gl_dimension_values_type", "dimension_type IN ('DEPARTMENT', 'BRANCH', 'PROJECT')");
                    table.ForeignKey(
                        name: "FK_dimension_values_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "tenant_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dimension_entity_eligibilities",
                schema: "gl",
                columns: table => new
                {
                    eligibility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dimension_value_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_eligible = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dimension_entity_eligibilities", x => x.eligibility_id);
                    table.ForeignKey(
                        name: "FK_dimension_entity_eligibilities_dimension_values_tenant_id_d~",
                        columns: x => new { x.tenant_id, x.dimension_value_id },
                        principalSchema: "gl",
                        principalTable: "dimension_values",
                        principalColumns: new[] { "tenant_id", "dimension_value_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_dimension_entity_eligibilities_legal_entities_tenant_id_leg~",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_tenant_id_legal_entity_id_branch_id",
                schema: "gl",
                table: "journal_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "branch_id" },
                filter: "branch_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_tenant_id_legal_entity_id_department_id",
                schema: "gl",
                table: "journal_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "department_id" },
                filter: "department_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_tenant_id_legal_entity_id_project_id",
                schema: "gl",
                table: "journal_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "project_id" },
                filter: "project_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_dimension_entity_eligibilities_tenant_id_dimension_value_id",
                schema: "gl",
                table: "dimension_entity_eligibilities",
                columns: new[] { "tenant_id", "dimension_value_id" });

            migrationBuilder.CreateIndex(
                name: "IX_dimension_entity_eligibilities_tenant_id_legal_entity_id_di~",
                schema: "gl",
                table: "dimension_entity_eligibilities",
                columns: new[] { "tenant_id", "legal_entity_id", "dimension_value_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dimension_values_tenant_id_dimension_type_code",
                schema: "gl",
                table: "dimension_values",
                columns: new[] { "tenant_id", "dimension_type", "code" },
                unique: true);

            migrationBuilder.Sql("""
                ALTER TABLE gl.dimension_values ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.dimension_values FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.dimension_entity_eligibilities ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.dimension_entity_eligibilities FORCE ROW LEVEL SECURITY;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE gl.dimension_values TO athera_app;
                    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE gl.dimension_entity_eligibilities TO athera_app;
                    CREATE POLICY p_dimension_values_select ON gl.dimension_values FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_dimension_values_insert ON gl.dimension_values FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_dimension_values_update ON gl.dimension_values FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_dimension_values_delete ON gl.dimension_values FOR DELETE TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_dimension_elig_select ON gl.dimension_entity_eligibilities FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_dimension_elig_insert ON gl.dimension_entity_eligibilities FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_dimension_elig_update ON gl.dimension_entity_eligibilities FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_dimension_elig_delete ON gl.dimension_entity_eligibilities FOR DELETE TO athera_app USING (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_dimension_values_migrator_all ON gl.dimension_values FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_dimension_elig_migrator_all ON gl.dimension_entity_eligibilities FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dimension_entity_eligibilities",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "dimension_values",
                schema: "gl");

            migrationBuilder.DropIndex(
                name: "IX_journal_lines_tenant_id_legal_entity_id_branch_id",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropIndex(
                name: "IX_journal_lines_tenant_id_legal_entity_id_department_id",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropIndex(
                name: "IX_journal_lines_tenant_id_legal_entity_id_project_id",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropColumn(
                name: "require_department_on_pnl",
                schema: "platform",
                table: "legal_entities");

            migrationBuilder.DropColumn(
                name: "branch_id",
                schema: "gl",
                table: "journal_request_lines");

            migrationBuilder.DropColumn(
                name: "department_id",
                schema: "gl",
                table: "journal_request_lines");

            migrationBuilder.DropColumn(
                name: "project_id",
                schema: "gl",
                table: "journal_request_lines");

            migrationBuilder.DropColumn(
                name: "branch_id",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropColumn(
                name: "department_id",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropColumn(
                name: "project_id",
                schema: "gl",
                table: "journal_lines");
        }
    }
}
