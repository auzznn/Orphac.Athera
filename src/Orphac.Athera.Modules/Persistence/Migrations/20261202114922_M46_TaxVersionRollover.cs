using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M46_TaxVersionRollover : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "superseded_on",
                schema: "tax",
                table: "tax_codes",
                type: "date",
                nullable: true);

            migrationBuilder.Sql("""
                ALTER TABLE tax.tax_codes ADD CONSTRAINT ck_tax_codes_superseded_on
                    CHECK (superseded_on IS NULL OR
                        (status = 'ACTIVE' AND effective_to IS NULL AND superseded_on > effective_from));
                ALTER TABLE tax.tax_codes DROP CONSTRAINT ex_tax_code_active_dates;
                ALTER TABLE tax.tax_codes ADD CONSTRAINT ex_tax_code_active_dates
                    EXCLUDE USING gist (
                        tenant_id WITH =, legal_entity_id WITH =, code WITH =,
                        (daterange(effective_from, effective_to, '[]') * daterange(NULL, superseded_on, '[)')) WITH &&
                    ) WHERE (status = 'ACTIVE');

                CREATE OR REPLACE FUNCTION tax.protect_tax_code_snapshot()
                RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        RAISE EXCEPTION 'tax_code_snapshot_immutable: Active tax code versions cannot be deleted.';
                    END IF;
                    IF pg_trigger_depth() = 2 AND OLD.effective_to IS NULL AND OLD.superseded_on IS NULL
                        AND NEW.superseded_on > OLD.effective_from
                        AND (to_jsonb(OLD) - 'superseded_on') = (to_jsonb(NEW) - 'superseded_on') THEN
                        RETURN NEW;
                    END IF;
                    IF (to_jsonb(OLD) - 'review_status' - 'updated_at_utc' - 'version')
                        IS DISTINCT FROM (to_jsonb(NEW) - 'review_status' - 'updated_at_utc' - 'version') THEN
                        RAISE EXCEPTION 'tax_code_snapshot_immutable: Create a new approved tax code version instead of editing an active version.';
                    END IF;
                    RETURN NEW;
                END;
                $$;

                CREATE FUNCTION tax.close_replaced_open_version()
                RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                DECLARE predecessor uuid;
                BEGIN
                    PERFORM pg_advisory_xact_lock(hashtext('tax-version-entity'), hashtext(NEW.legal_entity_id::text));
                    SELECT tax_code_id INTO predecessor FROM tax.tax_codes
                    WHERE tenant_id = NEW.tenant_id AND legal_entity_id = NEW.legal_entity_id
                      AND code = NEW.code AND status = 'ACTIVE' AND effective_to IS NULL
                      AND superseded_on IS NULL AND effective_from < NEW.effective_from;

                    IF predecessor IS NULL THEN
                        RETURN NEW;
                    END IF;

                    IF EXISTS (
                        SELECT 1 FROM tax.tax_determinations
                        WHERE tenant_id = NEW.tenant_id AND legal_entity_id = NEW.legal_entity_id
                          AND tax_code_id = predecessor AND tax_role IN ('PPN_INPUT', 'PPH_WITHHOLDING')
                          AND transaction_date >= NEW.effective_from
                    ) OR EXISTS (
                        SELECT 1 FROM billing.customer_invoices
                        WHERE tenant_id = NEW.tenant_id AND legal_entity_id = NEW.legal_entity_id
                          AND tax_code_id = predecessor AND status = 'POSTED' AND document_type = 'INVOICE'
                          AND invoice_date >= NEW.effective_from
                    ) THEN
                        RAISE EXCEPTION 'tax_code_rollover_posted_conflict: A posted transaction already uses the open version on or after the proposed start.';
                    END IF;

                    UPDATE tax.tax_codes SET superseded_on = NEW.effective_from
                    WHERE tax_code_id = predecessor AND tenant_id = NEW.tenant_id AND legal_entity_id = NEW.legal_entity_id;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_rollover_approved_tax_version
                BEFORE UPDATE ON tax.tax_codes
                FOR EACH ROW WHEN (OLD.status = 'PENDING_APPROVAL' AND NEW.status = 'ACTIVE')
                EXECUTE FUNCTION tax.close_replaced_open_version();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER trg_rollover_approved_tax_version ON tax.tax_codes;
                DROP FUNCTION tax.close_replaced_open_version();
                ALTER TABLE tax.tax_codes DROP CONSTRAINT ck_tax_codes_superseded_on;
                ALTER TABLE tax.tax_codes DROP CONSTRAINT ex_tax_code_active_dates;
                ALTER TABLE tax.tax_codes ADD CONSTRAINT ex_tax_code_active_dates
                    EXCLUDE USING gist (
                        tenant_id WITH =, legal_entity_id WITH =, code WITH =,
                        daterange(effective_from, effective_to, '[]') WITH &&
                    ) WHERE (status = 'ACTIVE');

                CREATE OR REPLACE FUNCTION tax.protect_tax_code_snapshot()
                RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        RAISE EXCEPTION 'tax_code_snapshot_immutable: Active tax code versions cannot be deleted.';
                    END IF;
                    IF (to_jsonb(OLD) - 'review_status' - 'updated_at_utc' - 'version')
                        IS DISTINCT FROM (to_jsonb(NEW) - 'review_status' - 'updated_at_utc' - 'version') THEN
                        RAISE EXCEPTION 'tax_code_snapshot_immutable: Create a new approved tax code version instead of editing an active version.';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                """);
            migrationBuilder.DropColumn(
                name: "superseded_on",
                schema: "tax",
                table: "tax_codes");
        }
    }
}
