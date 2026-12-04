using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M54_AssistantFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "assistant");

            migrationBuilder.CreateTable(
                name: "runs",
                schema: "assistant",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    thread_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    locale = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    question = table.Column<string>(type: "text", nullable: false),
                    context_record_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    context_record_id = table.Column<Guid>(type: "uuid", nullable: true),
                    answer = table.Column<string>(type: "text", nullable: true),
                    citations = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb"),
                    transcript = table.Column<string>(type: "jsonb", nullable: true),
                    model_id = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    prompt_version = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    input_tokens = table.Column<int>(type: "integer", nullable: true),
                    output_tokens = table.Column<int>(type: "integer", nullable: true),
                    model_requests = table.Column<int>(type: "integer", nullable: true),
                    error_code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_assistant_runs", x => new { x.tenant_id, x.legal_entity_id, x.run_id });
                    table.CheckConstraint("ck_assistant_runs_context", "(context_record_type IS NULL) = (context_record_id IS NULL)");
                    table.CheckConstraint("ck_assistant_runs_finish_state", "(status = 'RUNNING' AND answer IS NULL AND error_code IS NULL AND completed_at_utc IS NULL)\nOR (status = 'COMPLETED' AND answer IS NOT NULL AND error_code IS NULL AND completed_at_utc IS NOT NULL)\nOR (status = 'FAILED' AND answer IS NULL AND error_code IS NOT NULL AND completed_at_utc IS NOT NULL)");
                    table.CheckConstraint("ck_assistant_runs_locale", "locale IN ('id-ID', 'en-US')");
                    table.CheckConstraint("ck_assistant_runs_question", "length(question) BETWEEN 1 AND 4000");
                    table.CheckConstraint("ck_assistant_runs_status", "status IN ('RUNNING', 'COMPLETED', 'FAILED')");
                    table.ForeignKey(
                        name: "FK_runs_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_runs_tenant_memberships_tenant_id_actor_user_id",
                        columns: x => new { x.tenant_id, x.actor_user_id },
                        principalSchema: "identity",
                        principalTable: "tenant_memberships",
                        principalColumns: new[] { "tenant_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "run_reads",
                schema: "assistant",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    read_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    method = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    endpoint_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    path_and_query = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    outcome = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_assistant_run_reads", x => new { x.tenant_id, x.legal_entity_id, x.read_id });
                    table.CheckConstraint("ck_assistant_run_reads_outcome", "outcome IN ('ALLOWED', 'DENIED_METHOD', 'DENIED_SCOPE', 'DENIED_ENDPOINT', 'DENIED_RUN_STATE')");
                    table.ForeignKey(
                        name: "FK_run_reads_runs_tenant_id_legal_entity_id_run_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.run_id },
                        principalSchema: "assistant",
                        principalTable: "runs",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "run_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_run_reads_tenant_memberships_tenant_id_actor_user_id",
                        columns: x => new { x.tenant_id, x.actor_user_id },
                        principalSchema: "identity",
                        principalTable: "tenant_memberships",
                        principalColumns: new[] { "tenant_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_run_reads_tenant_id_actor_user_id",
                schema: "assistant",
                table: "run_reads",
                columns: new[] { "tenant_id", "actor_user_id" });

            migrationBuilder.CreateIndex(
                name: "IX_run_reads_tenant_id_legal_entity_id_run_id_occurred_at_utc",
                schema: "assistant",
                table: "run_reads",
                columns: new[] { "tenant_id", "legal_entity_id", "run_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_runs_tenant_id_actor_user_id",
                schema: "assistant",
                table: "runs",
                columns: new[] { "tenant_id", "actor_user_id" });

            migrationBuilder.CreateIndex(
                name: "IX_runs_tenant_id_legal_entity_id_actor_user_id",
                schema: "assistant",
                table: "runs",
                columns: new[] { "tenant_id", "legal_entity_id", "actor_user_id" },
                unique: true,
                filter: "status = 'RUNNING'");

            migrationBuilder.CreateIndex(
                name: "IX_runs_tenant_id_legal_entity_id_actor_user_id_thread_id_star~",
                schema: "assistant",
                table: "runs",
                columns: new[] { "tenant_id", "legal_entity_id", "actor_user_id", "thread_id", "started_at_utc" });

            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION assistant.guard_assistant_run_update()
                RETURNS trigger
                LANGUAGE plpgsql
                SET search_path = pg_catalog
                AS $$
                BEGIN
                  IF OLD.status <> 'RUNNING' THEN
                    RAISE EXCEPTION 'assistant.runs is immutable after completion';
                  END IF;

                  IF NEW.tenant_id IS DISTINCT FROM OLD.tenant_id
                     OR NEW.legal_entity_id IS DISTINCT FROM OLD.legal_entity_id
                     OR NEW.run_id IS DISTINCT FROM OLD.run_id
                     OR NEW.thread_id IS DISTINCT FROM OLD.thread_id
                     OR NEW.actor_user_id IS DISTINCT FROM OLD.actor_user_id
                     OR NEW.question IS DISTINCT FROM OLD.question
                     OR NEW.locale IS DISTINCT FROM OLD.locale
                     OR NEW.context_record_type IS DISTINCT FROM OLD.context_record_type
                     OR NEW.context_record_id IS DISTINCT FROM OLD.context_record_id
                     OR NEW.started_at_utc IS DISTINCT FROM OLD.started_at_utc THEN
                    RAISE EXCEPTION 'assistant.runs identity and question fields are immutable';
                  END IF;

                  RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_assistant_runs_guard_update
                  BEFORE UPDATE ON assistant.runs
                  FOR EACH ROW EXECUTE FUNCTION assistant.guard_assistant_run_update();

                ALTER TABLE assistant.runs ENABLE ROW LEVEL SECURITY;
                ALTER TABLE assistant.runs FORCE ROW LEVEL SECURITY;
                ALTER TABLE assistant.run_reads ENABLE ROW LEVEL SECURITY;
                ALTER TABLE assistant.run_reads FORCE ROW LEVEL SECURITY;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT USAGE ON SCHEMA assistant TO athera_app;
                    GRANT SELECT, INSERT, UPDATE ON TABLE assistant.runs TO athera_app;
                    GRANT SELECT, INSERT ON TABLE assistant.run_reads TO athera_app;

                    CREATE POLICY p_assistant_runs_actor
                      ON assistant.runs FOR ALL TO athera_app
                      USING (tenant_id = platform.current_tenant_id() AND actor_user_id = platform.current_actor_user_id())
                      WITH CHECK (tenant_id = platform.current_tenant_id() AND actor_user_id = platform.current_actor_user_id());

                    CREATE POLICY p_assistant_run_reads_actor
                      ON assistant.run_reads FOR ALL TO athera_app
                      USING (tenant_id = platform.current_tenant_id() AND actor_user_id = platform.current_actor_user_id())
                      WITH CHECK (tenant_id = platform.current_tenant_id() AND actor_user_id = platform.current_actor_user_id());
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_assistant_runs_migrator_all
                      ON assistant.runs FOR ALL TO athera_migrator
                      USING (true)
                      WITH CHECK (true);

                    CREATE POLICY p_assistant_run_reads_migrator_all
                      ON assistant.run_reads FOR ALL TO athera_migrator
                      USING (true)
                      WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "run_reads",
                schema: "assistant");

            migrationBuilder.DropTable(
                name: "runs",
                schema: "assistant");


            migrationBuilder.Sql("""
                DROP FUNCTION IF EXISTS assistant.guard_assistant_run_update();
                """);
        }
    }
}
