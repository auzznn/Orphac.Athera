using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M56_AssistantConversationControls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_assistant_runs_finish_state",
                schema: "assistant",
                table: "runs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_assistant_runs_status",
                schema: "assistant",
                table: "runs");

            migrationBuilder.AddColumn<Guid>(
                name: "replaces_run_id",
                schema: "assistant",
                table: "runs",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_runs_tenant_id_legal_entity_id_actor_user_id_replaces_run_id",
                schema: "assistant",
                table: "runs",
                columns: new[] { "tenant_id", "legal_entity_id", "actor_user_id", "replaces_run_id" },
                filter: "replaces_run_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_runs_tenant_id_legal_entity_id_replaces_run_id",
                schema: "assistant",
                table: "runs",
                columns: new[] { "tenant_id", "legal_entity_id", "replaces_run_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_assistant_runs_finish_state",
                schema: "assistant",
                table: "runs",
                sql: "(status = 'RUNNING' AND answer IS NULL AND error_code IS NULL AND completed_at_utc IS NULL)\nOR (status = 'COMPLETED' AND answer IS NOT NULL AND error_code IS NULL AND completed_at_utc IS NOT NULL)\nOR (status IN ('FAILED', 'CANCELLED') AND answer IS NULL AND error_code IS NOT NULL AND completed_at_utc IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_assistant_runs_status",
                schema: "assistant",
                table: "runs",
                sql: "status IN ('RUNNING', 'COMPLETED', 'FAILED', 'CANCELLED')");

            migrationBuilder.Sql("""
                CREATE FUNCTION assistant.guard_run_branch_link()
                RETURNS trigger
                LANGUAGE plpgsql
                SET search_path = pg_catalog
                AS $$
                BEGIN
                  RAISE EXCEPTION 'assistant.runs branch link is immutable';
                END;
                $$;

                CREATE TRIGGER trg_assistant_runs_guard_branch_link
                  BEFORE UPDATE OF replaces_run_id ON assistant.runs
                  FOR EACH ROW WHEN (OLD.replaces_run_id IS DISTINCT FROM NEW.replaces_run_id)
                  EXECUTE FUNCTION assistant.guard_run_branch_link();
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_runs_runs_tenant_id_legal_entity_id_replaces_run_id",
                schema: "assistant",
                table: "runs",
                columns: new[] { "tenant_id", "legal_entity_id", "replaces_run_id" },
                principalSchema: "assistant",
                principalTable: "runs",
                principalColumns: new[] { "tenant_id", "legal_entity_id", "run_id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER trg_assistant_runs_guard_branch_link ON assistant.runs;
                DROP FUNCTION assistant.guard_run_branch_link();
                ALTER TABLE assistant.runs DISABLE TRIGGER trg_assistant_runs_guard_update;
                ALTER TABLE assistant.runs NO FORCE ROW LEVEL SECURITY;
                UPDATE assistant.runs SET status = 'FAILED' WHERE status = 'CANCELLED';
                ALTER TABLE assistant.runs FORCE ROW LEVEL SECURITY;
                ALTER TABLE assistant.runs ENABLE TRIGGER trg_assistant_runs_guard_update;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_runs_runs_tenant_id_legal_entity_id_replaces_run_id",
                schema: "assistant",
                table: "runs");

            migrationBuilder.DropIndex(
                name: "IX_runs_tenant_id_legal_entity_id_actor_user_id_replaces_run_id",
                schema: "assistant",
                table: "runs");

            migrationBuilder.DropIndex(
                name: "IX_runs_tenant_id_legal_entity_id_replaces_run_id",
                schema: "assistant",
                table: "runs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_assistant_runs_finish_state",
                schema: "assistant",
                table: "runs");

            migrationBuilder.DropCheckConstraint(
                name: "ck_assistant_runs_status",
                schema: "assistant",
                table: "runs");

            migrationBuilder.DropColumn(
                name: "replaces_run_id",
                schema: "assistant",
                table: "runs");

            migrationBuilder.AddCheckConstraint(
                name: "ck_assistant_runs_finish_state",
                schema: "assistant",
                table: "runs",
                sql: "(status = 'RUNNING' AND answer IS NULL AND error_code IS NULL AND completed_at_utc IS NULL)\nOR (status = 'COMPLETED' AND answer IS NOT NULL AND error_code IS NULL AND completed_at_utc IS NOT NULL)\nOR (status = 'FAILED' AND answer IS NULL AND error_code IS NOT NULL AND completed_at_utc IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_assistant_runs_status",
                schema: "assistant",
                table: "runs",
                sql: "status IN ('RUNNING', 'COMPLETED', 'FAILED')");
        }
    }
}
