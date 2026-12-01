using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M32_Budgets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "budget_versions",
                schema: "gl",
                columns: table => new
                {
                    budget_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_year = table.Column<int>(type: "integer", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    category = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_budget_versions", x => x.budget_version_id);
                    table.UniqueConstraint("AK_budget_versions_tenant_id_legal_entity_id_budget_version_id", x => new { x.tenant_id, x.legal_entity_id, x.budget_version_id });
                    table.CheckConstraint("ck_budget_versions_category", "category IN ('ORIGINAL', 'REVISED', 'FORECAST')");
                    table.CheckConstraint("ck_budget_versions_status", "status IN ('DRAFT', 'LOCKED')");
                    table.CheckConstraint("ck_budget_versions_year", "fiscal_year BETWEEN 2000 AND 2100");
                });

            migrationBuilder.CreateTable(
                name: "budget_lines",
                schema: "gl",
                columns: table => new
                {
                    budget_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    budget_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_number = table.Column<int>(type: "integer", nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    project_id = table.Column<Guid>(type: "uuid", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    notes = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_budget_lines", x => x.budget_line_id);
                    table.CheckConstraint("ck_budget_lines_amount", "amount >= 0");
                    table.CheckConstraint("ck_budget_lines_period", "period_number BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "FK_budget_lines_budget_versions_tenant_id_legal_entity_id_budg~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.budget_version_id },
                        principalSchema: "gl",
                        principalTable: "budget_versions",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "budget_version_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_budget_lines_tenant_id_legal_entity_id_budget_version_id_ac~",
                schema: "gl",
                table: "budget_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "budget_version_id", "account_id", "period_number" });

            migrationBuilder.CreateIndex(
                name: "IX_budget_versions_tenant_id_legal_entity_id_fiscal_year_code",
                schema: "gl",
                table: "budget_versions",
                columns: new[] { "tenant_id", "legal_entity_id", "fiscal_year", "code" },
                unique: true);

            migrationBuilder.Sql("""
                ALTER TABLE gl.budget_versions ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.budget_versions FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.budget_lines ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.budget_lines FORCE ROW LEVEL SECURITY;
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE gl.budget_versions TO athera_app;
                    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE gl.budget_lines TO athera_app;
                    CREATE POLICY p_budget_ver_sel ON gl.budget_versions FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_budget_ver_ins ON gl.budget_versions FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_budget_ver_upd ON gl.budget_versions FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_budget_ver_del ON gl.budget_versions FOR DELETE TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_budget_lin_sel ON gl.budget_lines FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_budget_lin_ins ON gl.budget_lines FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_budget_lin_upd ON gl.budget_lines FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_budget_lin_del ON gl.budget_lines FOR DELETE TO athera_app USING (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_budget_ver_mig ON gl.budget_versions FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_budget_lin_mig ON gl.budget_lines FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "budget_lines",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "budget_versions",
                schema: "gl");
        }
    }
}
