using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M48_TaxPeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tax_periods",
                schema: "tax",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tax_period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    requested_status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    requested_by = table.Column<Guid>(type: "uuid", nullable: false),
                    request_note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                    decision_note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_periods", x => new { x.tenant_id, x.legal_entity_id, x.tax_period_id });
                    table.CheckConstraint("ck_tax_period_dates", "end_date >= start_date");
                    table.CheckConstraint("ck_tax_period_requested_status", "requested_status IN ('OPEN', 'LOCKED')");
                    table.CheckConstraint("ck_tax_period_status", "status IN ('DRAFT', 'OPEN', 'LOCKED', 'REJECTED')");
                    table.ForeignKey(
                        name: "FK_tax_periods_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                REVOKE ALL ON tax.tax_periods FROM PUBLIC;
                GRANT SELECT, INSERT ON tax.tax_periods TO athera_app;
                GRANT UPDATE (status, requested_status, requested_by, request_note, decided_by, decision_note, version)
                    ON tax.tax_periods TO athera_app;
                ALTER TABLE tax.tax_periods ENABLE ROW LEVEL SECURITY;
                ALTER TABLE tax.tax_periods FORCE ROW LEVEL SECURITY;
                CREATE POLICY tax_period_runtime ON tax.tax_periods TO athera_app
                    USING (tenant_id = platform.current_tenant_id())
                    WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY tax_period_migrator ON tax.tax_periods TO athera_migrator
                    USING (true) WITH CHECK (true);
                ALTER TABLE tax.tax_periods ADD CONSTRAINT ex_tax_period_dates
                    EXCLUDE USING gist (tenant_id WITH =, legal_entity_id WITH =, daterange(start_date, end_date, '[]') WITH &&)
                    WHERE (status IN ('OPEN', 'LOCKED'));
                CREATE UNIQUE INDEX ux_tax_period_published_code ON tax.tax_periods (tenant_id, legal_entity_id, code)
                    WHERE status IN ('OPEN', 'LOCKED');

                CREATE FUNCTION tax.guard_period_workflow()
                RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                DECLARE
                    actor uuid := platform.current_actor_user_id();
                    valid boolean := false;
                BEGIN
                    PERFORM pg_advisory_xact_lock(hashtext('tax-period-calendar'), hashtext(NEW.legal_entity_id::text));
                    IF actor IS NULL THEN
                        RAISE EXCEPTION 'tax_period_workflow_invalid: Actor required.';
                    END IF;
                    IF TG_OP = 'INSERT' THEN
                        valid := NEW.status = 'DRAFT' AND NEW.requested_status = 'OPEN' AND NEW.version = 1
                            AND NEW.requested_by = actor AND btrim(NEW.request_note) <> ''
                            AND NEW.decided_by IS NULL AND NEW.decision_note IS NULL;
                    ELSIF NEW.version = OLD.version + 1 THEN
                        IF OLD.requested_status IS NULL THEN
                            valid := NEW.status = OLD.status AND NEW.requested_by = actor AND btrim(NEW.request_note) <> ''
                                AND NEW.decided_by IS NULL AND NEW.decision_note IS NULL
                                AND ((OLD.status = 'OPEN' AND NEW.requested_status = 'LOCKED')
                                  OR (OLD.status = 'LOCKED' AND NEW.requested_status = 'OPEN'));
                        ELSE
                            valid := NEW.requested_status IS NULL AND NEW.requested_by = OLD.requested_by
                                AND NEW.request_note = OLD.request_note AND NEW.decided_by = actor
                                AND actor <> OLD.requested_by AND btrim(NEW.decision_note) <> ''
                                AND (NEW.status = OLD.requested_status OR NEW.status =
                                    CASE WHEN OLD.status = 'DRAFT' THEN 'REJECTED' ELSE OLD.status END);
                        END IF;
                    END IF;
                    IF valid IS DISTINCT FROM true THEN
                        RAISE EXCEPTION 'tax_period_workflow_invalid: Use an independent decision of the pending request.';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER trg_tax_period_workflow
                    BEFORE INSERT OR UPDATE ON tax.tax_periods
                    FOR EACH ROW WHEN (current_user = 'athera_app') EXECUTE FUNCTION tax.guard_period_workflow();

                CREATE FUNCTION tax.require_unlocked_period(p_tenant uuid, p_entity uuid, p_date date)
                RETURNS void LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    PERFORM pg_advisory_xact_lock(hashtext('tax-period-calendar'), hashtext(p_entity::text));
                    IF EXISTS (SELECT 1 FROM tax.tax_periods WHERE tenant_id = p_tenant AND legal_entity_id = p_entity
                        AND status = 'LOCKED' AND p_date BETWEEN start_date AND end_date) THEN
                        RAISE EXCEPTION 'tax_period_locked: The transaction date is in a locked tax period.';
                    END IF;
                END;
                $$;

                CREATE FUNCTION tax.guard_determination_period()
                RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    PERFORM tax.require_unlocked_period(NEW.tenant_id, NEW.legal_entity_id, NEW.transaction_date);
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER trg_tax_determination_period
                    BEFORE INSERT ON tax.tax_determinations FOR EACH ROW EXECUTE FUNCTION tax.guard_determination_period();

                CREATE FUNCTION tax.guard_billing_period()
                RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NEW.status = 'POSTED' AND NEW.document_type IN ('INVOICE', 'CREDIT_NOTE')
                        AND (TG_OP = 'INSERT' OR OLD.status <> 'POSTED') THEN
                        PERFORM tax.require_unlocked_period(NEW.tenant_id, NEW.legal_entity_id, NEW.invoice_date);
                    END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER trg_tax_billing_period
                    BEFORE INSERT OR UPDATE OF status ON billing.customer_invoices
                    FOR EACH ROW EXECUTE FUNCTION tax.guard_billing_period();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER trg_tax_billing_period ON billing.customer_invoices;
                DROP TRIGGER trg_tax_determination_period ON tax.tax_determinations;
                DROP TRIGGER trg_tax_period_workflow ON tax.tax_periods;
                DROP FUNCTION tax.guard_billing_period();
                DROP FUNCTION tax.guard_determination_period();
                DROP FUNCTION tax.require_unlocked_period(uuid, uuid, date);
                DROP FUNCTION tax.guard_period_workflow();
                """);
            migrationBuilder.DropTable(
                name: "tax_periods",
                schema: "tax");
        }
    }
}
