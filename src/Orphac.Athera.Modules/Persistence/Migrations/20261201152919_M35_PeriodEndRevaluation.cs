using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M35_PeriodEndRevaluation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "fx_revaluation_runs",
                schema: "gl",
                columns: table => new
                {
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    close_cycle = table.Column<int>(type: "integer", nullable: false),
                    revaluation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reversal_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    snapshot_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    revaluation_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reversal_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    undo_revaluation_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    undo_reversal_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    total_unrealized_gain = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    total_unrealized_loss = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    net_unrealized_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    idempotency_key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    superseded_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    superseded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    superseded_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fx_revaluation_runs", x => x.run_id);
                    table.UniqueConstraint("AK_fx_revaluation_runs_tenant_id_legal_entity_id_run_id", x => new { x.tenant_id, x.legal_entity_id, x.run_id });
                    table.CheckConstraint("ck_gl_fx_reval_runs_amounts", "total_unrealized_gain >= 0 AND total_unrealized_loss >= 0");
                    table.CheckConstraint("ck_gl_fx_reval_runs_dates", "reversal_date > revaluation_date");
                    table.CheckConstraint("ck_gl_fx_reval_runs_status", "status IN ('POSTED', 'SUPERSEDED')");
                    table.ForeignKey(
                        name: "FK_fx_revaluation_runs_financial_periods_tenant_id_legal_entit~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.period_id },
                        principalSchema: "gl",
                        principalTable: "financial_periods",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "period_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fx_revaluation_lines",
                schema: "gl",
                columns: table => new
                {
                    line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_category = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_document_id = table.Column<Guid>(type: "uuid", nullable: true),
                    partner_id = table.Column<Guid>(type: "uuid", nullable: true),
                    currency_code = table.Column<string>(type: "char(3)", nullable: false),
                    foreign_open_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    historical_functional_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    closing_rate = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    revalued_functional_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    unrealized_delta_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fx_revaluation_lines", x => x.line_id);
                    table.CheckConstraint("ck_gl_fx_reval_lines_category", "item_category IN ('AR_RECEIVABLE', 'AP_PAYABLE', 'MONETARY_ACCOUNT')");
                    table.CheckConstraint("ck_gl_fx_reval_lines_rate", "closing_rate > 0");
                    table.ForeignKey(
                        name: "FK_fx_revaluation_lines_fx_revaluation_runs_tenant_id_legal_en~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.run_id },
                        principalSchema: "gl",
                        principalTable: "fx_revaluation_runs",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "run_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_fx_revaluation_lines_tenant_id_legal_entity_id_run_id",
                schema: "gl",
                table: "fx_revaluation_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "run_id" });

            migrationBuilder.CreateIndex(
                name: "ux_gl_fx_reval_runs_period_cycle",
                schema: "gl",
                table: "fx_revaluation_runs",
                columns: new[] { "tenant_id", "legal_entity_id", "period_id", "close_cycle" },
                unique: true,
                filter: "status = 'POSTED'");

            migrationBuilder.Sql("""
                ALTER TABLE gl.fx_revaluation_runs ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.fx_revaluation_runs FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.fx_revaluation_lines ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.fx_revaluation_lines FORCE ROW LEVEL SECURITY;
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE ON TABLE gl.fx_revaluation_runs TO athera_app;
                    GRANT SELECT, INSERT ON TABLE gl.fx_revaluation_lines TO athera_app;
                    CREATE POLICY p_fx_reval_runs_sel ON gl.fx_revaluation_runs FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_fx_reval_runs_ins ON gl.fx_revaluation_runs FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_fx_reval_runs_upd ON gl.fx_revaluation_runs FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_fx_reval_lines_sel ON gl.fx_revaluation_lines FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_fx_reval_lines_ins ON gl.fx_revaluation_lines FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_fx_reval_runs_mig ON gl.fx_revaluation_runs FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_fx_reval_lines_mig ON gl.fx_revaluation_lines FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fx_revaluation_lines",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "fx_revaluation_runs",
                schema: "gl");
        }
    }
}
