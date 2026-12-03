using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M51_BankEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bank_entry_proposals",
                schema: "cash",
                columns: table => new
                {
                    proposal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bank_statement_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rule_set_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    bank_gl_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    offset_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    project_id = table.Column<Guid>(type: "uuid", nullable: true),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decision_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    journal_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_entry_proposals", x => x.proposal_id);
                    table.CheckConstraint("ck_bank_entry_decision", "action IN ('BANK_CHARGE', 'BANK_INTEREST') AND\n((status = 'PENDING' AND decided_by_user_id IS NULL AND decided_at_utc IS NULL AND decision_reason IS NULL AND journal_id IS NULL)\nOR (status IN ('APPROVED', 'REJECTED') AND decided_by_user_id IS NOT NULL AND decided_by_user_id <> requested_by_user_id\n    AND decided_at_utc IS NOT NULL AND decision_reason IS NOT NULL AND length(trim(decision_reason)) > 0\n    AND (status = 'APPROVED') = (journal_id IS NOT NULL)))");
                    table.ForeignKey(
                        name: "FK_bank_entry_proposals_bank_statement_lines_tenant_id_legal_e~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.bank_statement_line_id },
                        principalSchema: "cash",
                        principalTable: "bank_statement_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "bank_statement_line_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bank_entry_proposals_journal_entries_tenant_id_legal_entity~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bank_entry_proposals_tenant_id_legal_entity_id_bank_stateme~",
                schema: "cash",
                table: "bank_entry_proposals",
                columns: new[] { "tenant_id", "legal_entity_id", "bank_statement_line_id" },
                unique: true,
                filter: "status <> 'REJECTED'");

            migrationBuilder.CreateIndex(
                name: "IX_bank_entry_proposals_tenant_id_legal_entity_id_journal_id",
                schema: "cash",
                table: "bank_entry_proposals",
                columns: new[] { "tenant_id", "legal_entity_id", "journal_id" });

            migrationBuilder.Sql("""
                ALTER TABLE cash.bank_entry_proposals ENABLE ROW LEVEL SECURITY;
                ALTER TABLE cash.bank_entry_proposals FORCE ROW LEVEL SECURITY;
                CREATE POLICY bank_entry_app ON cash.bank_entry_proposals TO athera_app
                    USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY bank_entry_migrator ON cash.bank_entry_proposals TO athera_migrator USING (true) WITH CHECK (true);
                GRANT SELECT, INSERT ON cash.bank_entry_proposals TO athera_app;
                GRANT UPDATE (status, decided_by_user_id, decided_at_utc, decision_reason, journal_id) ON cash.bank_entry_proposals TO athera_app;

                CREATE FUNCTION cash.guard_bank_entry_proposal() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'INSERT' AND NEW.status = 'PENDING' AND EXISTS (
                        SELECT 1 FROM cash.bank_statement_lines l JOIN cash.bank_matching_rule_sets r
                            ON r.tenant_id = l.tenant_id AND r.legal_entity_id = l.legal_entity_id AND r.bank_account_id = l.bank_account_id
                        WHERE l.tenant_id = NEW.tenant_id AND l.legal_entity_id = NEW.legal_entity_id
                            AND l.bank_statement_line_id = NEW.bank_statement_line_id AND r.rule_set_id = NEW.rule_set_id AND r.status = 'APPROVED'
                    ) THEN RETURN NEW; END IF;
                    IF TG_OP = 'UPDATE' AND OLD.status = 'PENDING' AND NEW.status IN ('APPROVED', 'REJECTED')
                        AND (to_jsonb(OLD) - ARRAY['status','decided_by_user_id','decided_at_utc','decision_reason','journal_id'])
                            = (to_jsonb(NEW) - ARRAY['status','decided_by_user_id','decided_at_utc','decision_reason','journal_id'])
                        AND (NEW.status = 'REJECTED' OR EXISTS (
                            SELECT 1 FROM gl.journal_entries j
                            WHERE j.tenant_id = NEW.tenant_id AND j.legal_entity_id = NEW.legal_entity_id AND j.journal_id = NEW.journal_id
                                AND j.source_module = 'CASH' AND j.source_document_type = 'BANK_STATEMENT_ENTRY'
                                AND j.source_document_id = NEW.bank_statement_line_id::text
                        ))
                    THEN RETURN NEW; END IF;
                    RAISE EXCEPTION 'A bank entry proposal can only be inserted and independently decided once.'
                        USING ERRCODE = '55000';
                END;
                $$;
                CREATE TRIGGER trg_bank_entry_proposal BEFORE INSERT OR UPDATE OR DELETE ON cash.bank_entry_proposals
                FOR EACH ROW EXECUTE FUNCTION cash.guard_bank_entry_proposal();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bank_entry_proposals",
                schema: "cash");
            migrationBuilder.Sql("DROP FUNCTION cash.guard_bank_entry_proposal();");
        }
    }
}
