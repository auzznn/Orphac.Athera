using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M41_Consolidation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "consolidation");

            migrationBuilder.CreateTable(
                name: "runs",
                schema: "consolidation",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    root_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    replaces_run_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prepared_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    input = table.Column<string>(type: "jsonb", nullable: false),
                    report = table.Column<string>(type: "jsonb", nullable: false),
                    published_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    published_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_runs", x => new { x.tenant_id, x.root_entity_id, x.run_id });
                    table.CheckConstraint("ck_consolidation_month", "extract(day from month) = 1");
                    table.CheckConstraint("ck_consolidation_publication", "(published_by_user_id IS NULL AND published_at_utc IS NULL) OR (published_at_utc IS NOT NULL AND published_by_user_id <> prepared_by_user_id AND published_by_user_id IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_runs_legal_entities_tenant_id_root_entity_id",
                        columns: x => new { x.tenant_id, x.root_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_runs_runs_tenant_id_root_entity_id_replaces_run_id",
                        columns: x => new { x.tenant_id, x.root_entity_id, x.replaces_run_id },
                        principalSchema: "consolidation",
                        principalTable: "runs",
                        principalColumns: new[] { "tenant_id", "root_entity_id", "run_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_runs_tenant_id_root_entity_id_month_published_at_utc_prepar~",
                schema: "consolidation",
                table: "runs",
                columns: new[] { "tenant_id", "root_entity_id", "month", "published_at_utc", "prepared_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_runs_tenant_id_root_entity_id_replaces_run_id",
                schema: "consolidation",
                table: "runs",
                columns: new[] { "tenant_id", "root_entity_id", "replaces_run_id" });

            migrationBuilder.Sql("""
                REVOKE ALL ON SCHEMA consolidation FROM PUBLIC;
                GRANT USAGE ON SCHEMA consolidation TO athera_app;
                ALTER TABLE consolidation.runs ENABLE ROW LEVEL SECURITY;
                ALTER TABLE consolidation.runs FORCE ROW LEVEL SECURITY;
                REVOKE ALL ON consolidation.runs FROM PUBLIC, athera_app;
                GRANT SELECT, INSERT ON consolidation.runs TO athera_app;
                GRANT UPDATE (published_by_user_id, published_at_utc) ON consolidation.runs TO athera_app;
                CREATE POLICY p_consolidation_read ON consolidation.runs FOR SELECT TO athera_app
                    USING (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_consolidation_prepare ON consolidation.runs FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id()
                        AND prepared_by_user_id = platform.current_actor_user_id()
                        AND published_at_utc IS NULL AND published_by_user_id IS NULL);
                CREATE POLICY p_consolidation_publish ON consolidation.runs FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id() AND published_at_utc IS NULL)
                    WITH CHECK (tenant_id = platform.current_tenant_id()
                        AND published_by_user_id = platform.current_actor_user_id()
                        AND published_by_user_id <> prepared_by_user_id AND published_at_utc IS NOT NULL);
                CREATE POLICY p_consolidation_owner ON consolidation.runs TO athera_migrator
                    USING (true) WITH CHECK (true);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "runs",
                schema: "consolidation");
            migrationBuilder.Sql("DROP SCHEMA consolidation;");
        }
    }
}
