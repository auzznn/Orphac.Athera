using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M45_TaxCodeApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tax_codes_tenant_id_legal_entity_id_code_effective_from",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tax_codes_status",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "decided_at_utc",
                schema: "tax",
                table: "tax_codes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "decided_by_user_id",
                schema: "tax",
                table: "tax_codes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "decision_note",
                schema: "tax",
                table: "tax_codes",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evidence_document_type",
                schema: "tax",
                table: "tax_codes",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "proposed_by_user_id",
                schema: "tax",
                table: "tax_codes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_tax_codes_tenant_id_legal_entity_id_code_effective_from",
                schema: "tax",
                table: "tax_codes",
                columns: new[] { "tenant_id", "legal_entity_id", "code", "effective_from" },
                unique: true,
                filter: "status = 'ACTIVE'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_tax_codes_status",
                schema: "tax",
                table: "tax_codes",
                sql: "status IN ('ACTIVE', 'INACTIVE', 'PENDING_APPROVAL', 'REJECTED')");

            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS btree_gist;
                ALTER TABLE tax.tax_codes ADD CONSTRAINT ex_tax_code_active_dates
                    EXCLUDE USING gist (
                        tenant_id WITH =, legal_entity_id WITH =, code WITH =,
                        daterange(effective_from, effective_to, '[]') WITH &&
                    ) WHERE (status = 'ACTIVE');

                CREATE FUNCTION tax.guard_tax_code_approval()
                RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                DECLARE
                    actor uuid := NULLIF(current_setting('app.actor_user_id', true), '')::uuid;
                BEGIN
                    IF TG_OP = 'INSERT' THEN
                        IF NEW.status <> 'PENDING_APPROVAL'
                            OR actor IS NULL OR NEW.proposed_by_user_id IS DISTINCT FROM actor
                            OR NEW.decided_by_user_id IS NOT NULL OR NEW.decided_at_utc IS NOT NULL
                            OR NEW.decision_note IS NOT NULL
                            OR NEW.review_status <> 'UNREVIEWED_CONFIGURABLE'
                            OR NEW.requires_documentary_evidence IS DISTINCT FROM
                                (NULLIF(btrim(NEW.evidence_document_type), '') IS NOT NULL) THEN
                            RAISE EXCEPTION 'tax_code_proposal_required: Tax code versions must be submitted for approval.';
                        END IF;
                    ELSIF OLD.status = 'PENDING_APPROVAL' THEN
                        IF NEW.status NOT IN ('ACTIVE', 'REJECTED')
                            OR actor IS NULL OR NEW.decided_by_user_id IS DISTINCT FROM actor
                            OR actor = OLD.proposed_by_user_id
                            OR NEW.decided_at_utc IS NULL OR NULLIF(btrim(NEW.decision_note), '') IS NULL
                            OR (to_jsonb(NEW) - ARRAY['status', 'decided_by_user_id', 'decided_at_utc', 'decision_note', 'updated_at_utc', 'version'])
                                IS DISTINCT FROM
                               (to_jsonb(OLD) - ARRAY['status', 'decided_by_user_id', 'decided_at_utc', 'decision_note', 'updated_at_utc', 'version']) THEN
                            RAISE EXCEPTION 'tax_code_decision_invalid: Only an independent checker can decide the unchanged proposal.';
                        END IF;
                    ELSIF OLD.status <> 'ACTIVE' THEN
                        RAISE EXCEPTION 'tax_code_snapshot_immutable: Closed proposals cannot be rewritten.';
                    END IF;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_guard_tax_code_approval
                BEFORE INSERT OR UPDATE ON tax.tax_codes
                FOR EACH ROW WHEN (current_user = 'athera_app')
                EXECUTE FUNCTION tax.guard_tax_code_approval();
                """);
            ConfigureManualTaxAccountGuard(migrationBuilder, publishedOnly: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ConfigureManualTaxAccountGuard(migrationBuilder, publishedOnly: false);
            migrationBuilder.Sql("""
                DROP TRIGGER trg_guard_tax_code_approval ON tax.tax_codes;
                DROP FUNCTION tax.guard_tax_code_approval();
                ALTER TABLE tax.tax_codes DROP CONSTRAINT ex_tax_code_active_dates;
                """);

            migrationBuilder.DropIndex(
                name: "IX_tax_codes_tenant_id_legal_entity_id_code_effective_from",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tax_codes_status",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.DropColumn(
                name: "decided_at_utc",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.DropColumn(
                name: "decided_by_user_id",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.DropColumn(
                name: "decision_note",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.DropColumn(
                name: "evidence_document_type",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.DropColumn(
                name: "proposed_by_user_id",
                schema: "tax",
                table: "tax_codes");

            migrationBuilder.CreateIndex(
                name: "IX_tax_codes_tenant_id_legal_entity_id_code_effective_from",
                schema: "tax",
                table: "tax_codes",
                columns: new[] { "tenant_id", "legal_entity_id", "code", "effective_from" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_tax_codes_status",
                schema: "tax",
                table: "tax_codes",
                sql: "status IN ('ACTIVE', 'INACTIVE')");
        }

        private static void ConfigureManualTaxAccountGuard(MigrationBuilder migrationBuilder, bool publishedOnly)
        {
            var filter = publishedOnly ? "AND t.status IN ('ACTIVE', 'INACTIVE')" : "";
            migrationBuilder.Sql($"""
                CREATE OR REPLACE FUNCTION gl.enforce_manual_tax_account_restriction()
                RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM gl.journal_lines AS l
                        WHERE l.tenant_id = NEW.tenant_id AND l.legal_entity_id = NEW.legal_entity_id
                          AND l.journal_id = NEW.journal_id
                          AND (
                              EXISTS (
                                  SELECT 1 FROM gl.account_mappings AS m
                                  WHERE m.tenant_id = l.tenant_id AND m.legal_entity_id = l.legal_entity_id
                                    AND m.account_id = l.account_id
                                    AND m.purpose_code IN ('PPN_INPUT_TAX', 'PPN_OUTPUT_TAX', 'PPH_WITHHOLDING_PAYABLE')
                              )
                              OR EXISTS (
                                  SELECT 1 FROM tax.tax_codes AS t
                                  WHERE t.tenant_id = l.tenant_id AND t.legal_entity_id = l.legal_entity_id
                                    AND t.tax_account_id = l.account_id {filter}
                              )
                          )
                    ) THEN
                        RAISE EXCEPTION 'control_account_manual_posting_blocked: Manual journal % touches a tax control account.', NEW.journal_id;
                    END IF;
                    RETURN NULL;
                END;
                $$;
                """);
        }
    }
}
