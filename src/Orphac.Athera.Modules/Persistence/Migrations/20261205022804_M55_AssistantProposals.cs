using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M55_AssistantProposals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "attachment_id",
                schema: "assistant",
                table: "runs",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "attachments",
                schema: "assistant",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attachment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_name = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    byte_size = table.Column<long>(type: "bigint", nullable: false),
                    sha256_hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    content_bytes = table.Column<byte[]>(type: "bytea", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_assistant_attachments", x => new { x.tenant_id, x.legal_entity_id, x.attachment_id });
                    table.CheckConstraint("ck_assistant_attachments_content_type", "content_type = 'application/pdf'");
                    table.CheckConstraint("ck_assistant_attachments_sha256", "sha256_hash ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("ck_assistant_attachments_size", "byte_size > 0");
                    table.ForeignKey(
                        name: "FK_attachments_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attachments_tenant_memberships_tenant_id_actor_user_id",
                        columns: x => new { x.tenant_id, x.actor_user_id },
                        principalSchema: "identity",
                        principalTable: "tenant_memberships",
                        principalColumns: new[] { "tenant_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "proposals",
                schema: "assistant",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    proposal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attachment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    proposed_payload = table.Column<string>(type: "jsonb", nullable: false),
                    final_payload = table.Column<string>(type: "jsonb", nullable: true),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    result_record_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    result_record_id = table.Column<Guid>(type: "uuid", nullable: true),
                    result_record_number = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    dismissal_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_assistant_proposals", x => new { x.tenant_id, x.legal_entity_id, x.proposal_id });
                    table.CheckConstraint("ck_assistant_proposals_decision_state", "(status = 'PENDING' AND final_payload IS NULL AND decided_by_user_id IS NULL AND decided_at_utc IS NULL AND result_record_type IS NULL AND result_record_id IS NULL AND result_record_number IS NULL AND dismissal_reason IS NULL)\nOR (status = 'CONFIRMED' AND final_payload IS NOT NULL AND decided_by_user_id = actor_user_id AND decided_at_utc IS NOT NULL AND result_record_type = 'SALES_ORDER' AND result_record_id IS NOT NULL AND result_record_number IS NOT NULL AND dismissal_reason IS NULL)\nOR (status = 'DISMISSED' AND final_payload IS NULL AND decided_by_user_id = actor_user_id AND decided_at_utc IS NOT NULL AND result_record_type IS NULL AND result_record_id IS NULL AND result_record_number IS NULL)");
                    table.CheckConstraint("ck_assistant_proposals_kind", "kind = 'SALES_ORDER_DRAFT'");
                    table.CheckConstraint("ck_assistant_proposals_payload_size", "octet_length(proposed_payload::text) <= 262144");
                    table.CheckConstraint("ck_assistant_proposals_status", "status IN ('PENDING', 'CONFIRMED', 'DISMISSED')");
                    table.ForeignKey(
                        name: "FK_proposals_attachments_tenant_id_legal_entity_id_attachment_~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.attachment_id },
                        principalSchema: "assistant",
                        principalTable: "attachments",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "attachment_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_proposals_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_proposals_runs_tenant_id_legal_entity_id_run_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.run_id },
                        principalSchema: "assistant",
                        principalTable: "runs",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "run_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_proposals_tenant_memberships_tenant_id_actor_user_id",
                        columns: x => new { x.tenant_id, x.actor_user_id },
                        principalSchema: "identity",
                        principalTable: "tenant_memberships",
                        principalColumns: new[] { "tenant_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_runs_tenant_id_legal_entity_id_attachment_id",
                schema: "assistant",
                table: "runs",
                columns: new[] { "tenant_id", "legal_entity_id", "attachment_id" });

            migrationBuilder.CreateIndex(
                name: "IX_attachments_tenant_id_actor_user_id",
                schema: "assistant",
                table: "attachments",
                columns: new[] { "tenant_id", "actor_user_id" });

            migrationBuilder.CreateIndex(
                name: "IX_proposals_tenant_id_actor_user_id",
                schema: "assistant",
                table: "proposals",
                columns: new[] { "tenant_id", "actor_user_id" });

            migrationBuilder.CreateIndex(
                name: "IX_proposals_tenant_id_legal_entity_id_attachment_id",
                schema: "assistant",
                table: "proposals",
                columns: new[] { "tenant_id", "legal_entity_id", "attachment_id" });

            migrationBuilder.CreateIndex(
                name: "IX_proposals_tenant_id_legal_entity_id_run_id",
                schema: "assistant",
                table: "proposals",
                columns: new[] { "tenant_id", "legal_entity_id", "run_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_runs_attachments_tenant_id_legal_entity_id_attachment_id",
                schema: "assistant",
                table: "runs",
                columns: new[] { "tenant_id", "legal_entity_id", "attachment_id" },
                principalSchema: "assistant",
                principalTable: "attachments",
                principalColumns: new[] { "tenant_id", "legal_entity_id", "attachment_id" },
                onDelete: ReferentialAction.Restrict);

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
                     OR NEW.attachment_id IS DISTINCT FROM OLD.attachment_id
                     OR NEW.started_at_utc IS DISTINCT FROM OLD.started_at_utc THEN
                    RAISE EXCEPTION 'assistant.runs identity and question fields are immutable';
                  END IF;

                  RETURN NEW;
                END;
                $$;

                CREATE OR REPLACE FUNCTION assistant.guard_assistant_proposal_update()
                RETURNS trigger
                LANGUAGE plpgsql
                SET search_path = pg_catalog
                AS $$
                BEGIN
                  IF OLD.status <> 'PENDING' THEN
                    RAISE EXCEPTION 'assistant.proposals is immutable after decision';
                  END IF;

                  IF NEW.tenant_id IS DISTINCT FROM OLD.tenant_id
                     OR NEW.legal_entity_id IS DISTINCT FROM OLD.legal_entity_id
                     OR NEW.proposal_id IS DISTINCT FROM OLD.proposal_id
                     OR NEW.run_id IS DISTINCT FROM OLD.run_id
                     OR NEW.attachment_id IS DISTINCT FROM OLD.attachment_id
                     OR NEW.actor_user_id IS DISTINCT FROM OLD.actor_user_id
                     OR NEW.kind IS DISTINCT FROM OLD.kind
                     OR NEW.proposed_payload IS DISTINCT FROM OLD.proposed_payload
                     OR NEW.created_at_utc IS DISTINCT FROM OLD.created_at_utc THEN
                    RAISE EXCEPTION 'assistant.proposals identity and proposed payload fields are immutable';
                  END IF;

                  RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_assistant_proposals_guard_update
                  BEFORE UPDATE ON assistant.proposals
                  FOR EACH ROW EXECUTE FUNCTION assistant.guard_assistant_proposal_update();

                ALTER TABLE assistant.attachments ENABLE ROW LEVEL SECURITY;
                ALTER TABLE assistant.attachments FORCE ROW LEVEL SECURITY;
                ALTER TABLE assistant.proposals ENABLE ROW LEVEL SECURITY;
                ALTER TABLE assistant.proposals FORCE ROW LEVEL SECURITY;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT ON TABLE assistant.attachments TO athera_app;
                    GRANT SELECT, INSERT, UPDATE ON TABLE assistant.proposals TO athera_app;

                    CREATE POLICY p_assistant_attachments_actor
                      ON assistant.attachments FOR ALL TO athera_app
                      USING (tenant_id = platform.current_tenant_id() AND actor_user_id = platform.current_actor_user_id())
                      WITH CHECK (tenant_id = platform.current_tenant_id() AND actor_user_id = platform.current_actor_user_id());

                    CREATE POLICY p_assistant_proposals_actor
                      ON assistant.proposals FOR ALL TO athera_app
                      USING (tenant_id = platform.current_tenant_id() AND actor_user_id = platform.current_actor_user_id())
                      WITH CHECK (tenant_id = platform.current_tenant_id() AND actor_user_id = platform.current_actor_user_id());
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_assistant_attachments_migrator_all
                      ON assistant.attachments FOR ALL TO athera_migrator
                      USING (true)
                      WITH CHECK (true);

                    CREATE POLICY p_assistant_proposals_migrator_all
                      ON assistant.proposals FOR ALL TO athera_migrator
                      USING (true)
                      WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_assistant_proposals_guard_update ON assistant.proposals;
                DROP FUNCTION IF EXISTS assistant.guard_assistant_proposal_update();
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_runs_attachments_tenant_id_legal_entity_id_attachment_id",
                schema: "assistant",
                table: "runs");

            migrationBuilder.DropTable(
                name: "proposals",
                schema: "assistant");

            migrationBuilder.DropTable(
                name: "attachments",
                schema: "assistant");

            migrationBuilder.DropIndex(
                name: "IX_runs_tenant_id_legal_entity_id_attachment_id",
                schema: "assistant",
                table: "runs");

            migrationBuilder.DropColumn(
                name: "attachment_id",
                schema: "assistant",
                table: "runs");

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
                """);
        }
    }
}
