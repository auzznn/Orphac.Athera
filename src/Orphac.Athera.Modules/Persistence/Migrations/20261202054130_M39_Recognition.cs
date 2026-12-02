using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M39_Recognition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "recognition");

            migrationBuilder.CreateTable(
                name: "requests",
                schema: "recognition",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    source_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_line_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_bill_id = table.Column<Guid>(type: "uuid", nullable: true),
                    control_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reverses_request_id = table.Column<Guid>(type: "uuid", nullable: true),
                    begins_on = table.Column<DateOnly>(type: "date", nullable: true),
                    ends_on = table.Column<DateOnly>(type: "date", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    plan_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    evidence = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prepared_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reversal_journal_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_requests", x => new { x.tenant_id, x.legal_entity_id, x.request_id });
                    table.CheckConstraint("ck_rec_request_decision", "(status = 'DRAFT' AND decided_by_user_id IS NULL AND decided_at_utc IS NULL AND journal_id IS NULL AND reversal_journal_id IS NULL)\nOR (status = 'CANCELLED' AND decided_by_user_id IS NOT NULL AND decided_at_utc IS NOT NULL AND journal_id IS NULL AND reversal_journal_id IS NULL)\nOR (status IN ('POSTED','REVERSED') AND decided_by_user_id <> prepared_by_user_id AND decided_at_utc IS NOT NULL\n    AND journal_id IS NOT NULL AND ((status = 'REVERSED') = (reversal_journal_id IS NOT NULL)))");
                    table.CheckConstraint("ck_rec_request_hash", "length(plan_hash) = 64");
                    table.CheckConstraint("ck_rec_request_kind", "(kind IN ('DEFERRED_REVENUE','PREPAID_EXPENSE') AND source_journal_id IS NOT NULL AND source_line_id IS NOT NULL\n    AND control_account_id IS NOT NULL AND begins_on IS NOT NULL AND ends_on >= begins_on AND amount > 0 AND reverses_request_id IS NULL)\nOR (kind = 'PERIOD_RUN' AND source_journal_id IS NULL AND source_line_id IS NULL AND control_account_id IS NULL\n    AND begins_on IS NULL AND ends_on IS NULL AND amount > 0 AND reverses_request_id IS NULL)\nOR (kind = 'REVERSAL' AND source_journal_id IS NULL AND source_line_id IS NULL AND control_account_id IS NULL\n    AND begins_on IS NULL AND ends_on IS NULL AND amount > 0 AND reverses_request_id IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_requests_accounts_tenant_id_legal_entity_id_control_account~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.control_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requests_financial_periods_tenant_id_legal_entity_id_period~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.period_id },
                        principalSchema: "gl",
                        principalTable: "financial_periods",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "period_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requests_journal_entries_tenant_id_legal_entity_id_journal_~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requests_journal_entries_tenant_id_legal_entity_id_reversal~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.reversal_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requests_journal_entries_tenant_id_legal_entity_id_source_j~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.source_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requests_journal_lines_tenant_id_legal_entity_id_source_jou~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.source_journal_id, x.source_line_id },
                        principalSchema: "gl",
                        principalTable: "journal_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id", "line_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requests_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requests_requests_tenant_id_legal_entity_id_reverses_reques~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.reverses_request_id },
                        principalSchema: "recognition",
                        principalTable: "requests",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "request_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requests_supplier_bills_tenant_id_legal_entity_id_source_bi~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.source_bill_id },
                        principalSchema: "ap",
                        principalTable: "supplier_bills",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "supplier_bill_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dispatch_accruals",
                schema: "recognition",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    accrual_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shipment_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unbilled_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    revenue_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    rate = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    transaction_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    functional_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dispatch_accruals", x => new { x.tenant_id, x.legal_entity_id, x.accrual_id });
                    table.CheckConstraint("ck_rec_accrual_amounts", "quantity > 0 AND transaction_amount > 0 AND functional_amount > 0 AND rate > 0");
                    table.ForeignKey(
                        name: "FK_dispatch_accruals_accounts_tenant_id_legal_entity_id_revenu~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.revenue_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dispatch_accruals_accounts_tenant_id_legal_entity_id_unbill~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.unbilled_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dispatch_accruals_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dispatch_accruals_requests_tenant_id_legal_entity_id_reques~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.request_id },
                        principalSchema: "recognition",
                        principalTable: "requests",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "request_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dispatch_accruals_shipment_lines_tenant_id_legal_entity_id_~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.shipment_line_id },
                        principalSchema: "fulfillment",
                        principalTable: "shipment_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "shipment_line_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "schedule_releases",
                schema: "recognition",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_releases", x => new { x.tenant_id, x.legal_entity_id, x.request_id, x.schedule_id });
                    table.CheckConstraint("ck_rec_release_amount", "amount > 0");
                    table.ForeignKey(
                        name: "FK_schedule_releases_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_releases_requests_tenant_id_legal_entity_id_reques~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.request_id },
                        principalSchema: "recognition",
                        principalTable: "requests",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "request_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_releases_requests_tenant_id_legal_entity_id_schedu~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.schedule_id },
                        principalSchema: "recognition",
                        principalTable: "requests",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "request_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_clearances",
                schema: "recognition",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    accrual_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invoice_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    journal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    transaction_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    functional_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_clearances", x => new { x.tenant_id, x.legal_entity_id, x.accrual_id, x.invoice_line_id });
                    table.CheckConstraint("ck_rec_clearance_amounts", "quantity > 0 AND transaction_amount >= 0 AND functional_amount >= 0");
                    table.ForeignKey(
                        name: "FK_invoice_clearances_customer_invoice_lines_tenant_id_legal_e~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.invoice_line_id },
                        principalSchema: "billing",
                        principalTable: "customer_invoice_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "invoice_line_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_clearances_dispatch_accruals_tenant_id_legal_entity~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.accrual_id },
                        principalSchema: "recognition",
                        principalTable: "dispatch_accruals",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "accrual_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_clearances_journal_entries_tenant_id_legal_entity_i~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_clearances_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_gl_recognition_account_type",
                schema: "gl",
                table: "accounts",
                sql: "account_category NOT IN ('UNBILLED_RECEIVABLE','DEFERRED_REVENUE','PREPAID_EXPENSE') OR\n(is_control_account AND ((account_category = 'DEFERRED_REVENUE' AND account_type = 'LIABILITY' AND normal_balance = 'CREDIT' AND NOT revalue_at_period_end)\nOR (account_category = 'PREPAID_EXPENSE' AND account_type = 'ASSET' AND normal_balance = 'DEBIT' AND NOT revalue_at_period_end)\nOR (account_category = 'UNBILLED_RECEIVABLE' AND account_type = 'ASSET' AND normal_balance = 'DEBIT')))");

            migrationBuilder.CreateIndex(
                name: "IX_dispatch_accruals_tenant_id_legal_entity_id_request_id_ship~",
                schema: "recognition",
                table: "dispatch_accruals",
                columns: new[] { "tenant_id", "legal_entity_id", "request_id", "shipment_line_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dispatch_accruals_tenant_id_legal_entity_id_revenue_account~",
                schema: "recognition",
                table: "dispatch_accruals",
                columns: new[] { "tenant_id", "legal_entity_id", "revenue_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_dispatch_accruals_tenant_id_legal_entity_id_shipment_line_id",
                schema: "recognition",
                table: "dispatch_accruals",
                columns: new[] { "tenant_id", "legal_entity_id", "shipment_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_dispatch_accruals_tenant_id_legal_entity_id_unbilled_accoun~",
                schema: "recognition",
                table: "dispatch_accruals",
                columns: new[] { "tenant_id", "legal_entity_id", "unbilled_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_clearances_tenant_id_legal_entity_id_invoice_line_id",
                schema: "recognition",
                table: "invoice_clearances",
                columns: new[] { "tenant_id", "legal_entity_id", "invoice_line_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_clearances_tenant_id_legal_entity_id_journal_id",
                schema: "recognition",
                table: "invoice_clearances",
                columns: new[] { "tenant_id", "legal_entity_id", "journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_requests_tenant_id_legal_entity_id_control_account_id",
                schema: "recognition",
                table: "requests",
                columns: new[] { "tenant_id", "legal_entity_id", "control_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_requests_tenant_id_legal_entity_id_journal_id",
                schema: "recognition",
                table: "requests",
                columns: new[] { "tenant_id", "legal_entity_id", "journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_requests_tenant_id_legal_entity_id_period_id_status",
                schema: "recognition",
                table: "requests",
                columns: new[] { "tenant_id", "legal_entity_id", "period_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_requests_tenant_id_legal_entity_id_reversal_journal_id",
                schema: "recognition",
                table: "requests",
                columns: new[] { "tenant_id", "legal_entity_id", "reversal_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_requests_tenant_id_legal_entity_id_reverses_request_id",
                schema: "recognition",
                table: "requests",
                columns: new[] { "tenant_id", "legal_entity_id", "reverses_request_id" },
                unique: true,
                filter: "reverses_request_id IS NOT NULL AND status IN ('DRAFT','POSTED')");

            migrationBuilder.CreateIndex(
                name: "IX_requests_tenant_id_legal_entity_id_source_bill_id",
                schema: "recognition",
                table: "requests",
                columns: new[] { "tenant_id", "legal_entity_id", "source_bill_id" });

            migrationBuilder.CreateIndex(
                name: "IX_requests_tenant_id_legal_entity_id_source_journal_id_source~",
                schema: "recognition",
                table: "requests",
                columns: new[] { "tenant_id", "legal_entity_id", "source_journal_id", "source_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_requests_tenant_id_legal_entity_id_source_line_id",
                schema: "recognition",
                table: "requests",
                columns: new[] { "tenant_id", "legal_entity_id", "source_line_id" },
                unique: true,
                filter: "source_line_id IS NOT NULL AND status IN ('DRAFT','POSTED')");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_releases_tenant_id_legal_entity_id_schedule_id",
                schema: "recognition",
                table: "schedule_releases",
                columns: new[] { "tenant_id", "legal_entity_id", "schedule_id" });

            migrationBuilder.Sql("""
                REVOKE ALL ON SCHEMA recognition FROM PUBLIC;
                GRANT USAGE ON SCHEMA recognition TO athera_app;
                DO $$
                DECLARE relation_name text;
                BEGIN
                    FOREACH relation_name IN ARRAY ARRAY['requests','dispatch_accruals','invoice_clearances','schedule_releases']
                    LOOP
                        EXECUTE format('ALTER TABLE recognition.%I ENABLE ROW LEVEL SECURITY', relation_name);
                        EXECUTE format('ALTER TABLE recognition.%I FORCE ROW LEVEL SECURITY', relation_name);
                        EXECUTE format('REVOKE ALL ON recognition.%I FROM PUBLIC, athera_app', relation_name);
                        EXECUTE format('GRANT SELECT, INSERT ON recognition.%I TO athera_app', relation_name);
                        EXECUTE format('CREATE POLICY p_rec_read ON recognition.%I FOR SELECT TO athera_app
                            USING (tenant_id = platform.current_tenant_id())', relation_name);
                        EXECUTE format('CREATE POLICY p_rec_owner ON recognition.%I TO athera_migrator
                            USING (true) WITH CHECK (true)', relation_name);
                    END LOOP;
                    FOREACH relation_name IN ARRAY ARRAY['dispatch_accruals','invoice_clearances','schedule_releases']
                    LOOP
                        EXECUTE format('CREATE POLICY p_rec_insert ON recognition.%I FOR INSERT TO athera_app
                            WITH CHECK (tenant_id = platform.current_tenant_id())', relation_name);
                    END LOOP;
                END $$;
                CREATE POLICY p_rec_draft ON recognition.requests FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status = 'DRAFT');
                CREATE POLICY p_rec_decision ON recognition.requests FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id() AND status IN ('DRAFT','POSTED'))
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status IN ('POSTED','CANCELLED','REVERSED'));
                GRANT UPDATE (status, decided_by_user_id, decided_at_utc, journal_id, reversal_journal_id) ON recognition.requests TO athera_app;

                CREATE FUNCTION recognition.protect_request() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'DELETE' OR
                        (to_jsonb(OLD) - ARRAY['status','decided_by_user_id','decided_at_utc','journal_id','reversal_journal_id'])
                        IS DISTINCT FROM (to_jsonb(NEW) - ARRAY['status','decided_by_user_id','decided_at_utc','journal_id','reversal_journal_id']) THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Recognition requests retain their original evidence.';
                    END IF;
                    IF OLD.status = 'DRAFT' AND ((NEW.status = 'POSTED' AND NEW.decided_by_user_id <> NEW.prepared_by_user_id)
                        OR (NEW.status = 'CANCELLED' AND NEW.decided_by_user_id = NEW.prepared_by_user_id)) THEN RETURN NEW; END IF;
                    IF OLD.status = 'POSTED' AND NEW.status = 'REVERSED'
                        AND NEW.journal_id = OLD.journal_id AND NEW.decided_by_user_id = OLD.decided_by_user_id
                        AND NEW.decided_at_utc = OLD.decided_at_utc THEN RETURN NEW; END IF;
                    RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Invalid recognition request transition.';
                END $$;
                CREATE TRIGGER tr_rec_protect_request BEFORE UPDATE OR DELETE ON recognition.requests
                    FOR EACH ROW EXECUTE FUNCTION recognition.protect_request();

                CREATE FUNCTION recognition.verify_request() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NEW.status NOT IN ('POSTED','REVERSED') THEN RETURN NULL; END IF;
                    IF NOT EXISTS (SELECT 1 FROM gl.journal_entries journal WHERE journal.tenant_id = NEW.tenant_id
                        AND journal.legal_entity_id = NEW.legal_entity_id AND journal.journal_id = NEW.journal_id
                        AND journal.period_id = NEW.period_id AND journal.posting_date = NEW.posting_date
                        AND journal.source_module = 'RECOGNITION'
                        AND (NEW.kind = 'REVERSAL' OR
                            (journal.source_document_type = NEW.kind AND journal.source_document_id = NEW.request_id::text))) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Recognition approval requires its scoped journal.';
                    END IF;
                    IF NEW.kind = 'PERIOD_RUN' AND NEW.amount IS DISTINCT FROM (
                        COALESCE((SELECT sum(a.functional_amount) FROM recognition.dispatch_accruals a WHERE a.tenant_id = NEW.tenant_id
                            AND a.legal_entity_id = NEW.legal_entity_id AND a.request_id = NEW.request_id), 0) +
                        COALESCE((SELECT sum(r.amount) FROM recognition.schedule_releases r WHERE r.tenant_id = NEW.tenant_id
                            AND r.legal_entity_id = NEW.legal_entity_id AND r.request_id = NEW.request_id), 0)) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Recognition run differs from its accrual and release evidence.';
                    END IF;
                    IF NEW.source_line_id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM gl.journal_lines line
                        WHERE line.tenant_id = NEW.tenant_id AND line.legal_entity_id = NEW.legal_entity_id
                            AND line.line_id = NEW.source_line_id AND line.journal_id = NEW.source_journal_id
                            AND CASE WHEN NEW.kind = 'PREPAID_EXPENSE' THEN line.debit_amount ELSE line.credit_amount END = NEW.amount) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Recognition schedule differs from its source journal amount.';
                    END IF;
                    IF NEW.status = 'REVERSED' AND NOT EXISTS (
                        SELECT 1 FROM recognition.requests reversal JOIN gl.journal_entries journal
                        ON journal.tenant_id = reversal.tenant_id AND journal.legal_entity_id = reversal.legal_entity_id
                            AND journal.journal_id = reversal.journal_id
                        WHERE reversal.tenant_id = NEW.tenant_id AND reversal.legal_entity_id = NEW.legal_entity_id
                            AND reversal.reverses_request_id = NEW.request_id AND reversal.status = 'POSTED'
                            AND journal.journal_id = NEW.reversal_journal_id AND journal.reversal_of_journal_id = NEW.journal_id) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Recognition correction requires its linked compensation.';
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE CONSTRAINT TRIGGER tr_rec_verify_request AFTER UPDATE ON recognition.requests
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION recognition.verify_request();

                CREATE FUNCTION recognition.verify_movement() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM recognition.requests request WHERE request.tenant_id = NEW.tenant_id
                        AND request.legal_entity_id = NEW.legal_entity_id AND request.request_id = NEW.request_id
                        AND request.kind = 'PERIOD_RUN' AND request.status = 'POSTED' AND request.amount = (
                            COALESCE((SELECT sum(a.functional_amount) FROM recognition.dispatch_accruals a WHERE a.tenant_id = NEW.tenant_id
                                AND a.legal_entity_id = NEW.legal_entity_id AND a.request_id = NEW.request_id), 0) +
                            COALESCE((SELECT sum(r.amount) FROM recognition.schedule_releases r WHERE r.tenant_id = NEW.tenant_id
                                AND r.legal_entity_id = NEW.legal_entity_id AND r.request_id = NEW.request_id), 0))) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Recognition movements require the matching posted run.';
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE CONSTRAINT TRIGGER tr_rec_verify_accrual AFTER INSERT ON recognition.dispatch_accruals
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION recognition.verify_movement();
                CREATE CONSTRAINT TRIGGER tr_rec_verify_release AFTER INSERT ON recognition.schedule_releases
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION recognition.verify_movement();

                CREATE FUNCTION recognition.verify_clearance() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM recognition.dispatch_accruals accrual
                        JOIN recognition.requests request ON request.tenant_id = accrual.tenant_id AND request.legal_entity_id = accrual.legal_entity_id
                            AND request.request_id = accrual.request_id
                        JOIN billing.customer_invoice_lines line ON line.tenant_id = accrual.tenant_id AND line.legal_entity_id = accrual.legal_entity_id
                            AND line.shipment_line_id = accrual.shipment_line_id AND line.invoice_line_id = NEW.invoice_line_id
                        JOIN billing.customer_invoices invoice ON invoice.tenant_id = line.tenant_id AND invoice.legal_entity_id = line.legal_entity_id
                            AND invoice.invoice_id = line.invoice_id
                        JOIN gl.journal_entries journal ON journal.tenant_id = accrual.tenant_id AND journal.legal_entity_id = accrual.legal_entity_id
                            AND journal.journal_id = NEW.journal_id
                        WHERE accrual.tenant_id = NEW.tenant_id AND accrual.legal_entity_id = NEW.legal_entity_id AND accrual.accrual_id = NEW.accrual_id
                            AND request.status = 'POSTED' AND invoice.status = 'POSTED' AND invoice.document_type = 'INVOICE'
                            AND NEW.quantity <= line.billed_base_quantity AND journal.posting_date >= invoice.invoice_date
                            AND ((NEW.functional_amount = 0 AND NEW.transaction_amount = 0 AND invoice.gl_journal_id = journal.journal_id)
                                 OR (journal.source_module = 'RECOGNITION' AND journal.source_document_type = 'INVOICE_CLEARING'))
                            AND NOT EXISTS (SELECT 1 FROM recognition.invoice_clearances c WHERE c.tenant_id = NEW.tenant_id
                                AND c.legal_entity_id = NEW.legal_entity_id AND c.accrual_id = NEW.accrual_id HAVING
                                sum(c.quantity) > accrual.quantity OR sum(c.functional_amount) > accrual.functional_amount
                                OR sum(c.transaction_amount) > accrual.transaction_amount)) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Invoice clearance exceeds or lacks posted accrual evidence.';
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE CONSTRAINT TRIGGER tr_rec_verify_clearance AFTER INSERT ON recognition.invoice_clearances
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION recognition.verify_clearance();

                CREATE FUNCTION recognition.protect_source_reversal() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    PERFORM pg_advisory_xact_lock(hashtext('fixed-assets-source'), hashtext(NEW.reversal_of_journal_id::text));
                    IF EXISTS (SELECT 1 FROM recognition.requests request WHERE request.tenant_id = NEW.tenant_id
                        AND request.legal_entity_id = NEW.legal_entity_id AND request.status = 'POSTED'
                        AND request.source_journal_id = NEW.reversal_of_journal_id) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Reverse the linked recognition arrangement before its source journal.';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER tr_rec_source_reversal BEFORE INSERT ON gl.journal_entries
                    FOR EACH ROW WHEN (NEW.reversal_of_journal_id IS NOT NULL) EXECUTE FUNCTION recognition.protect_source_reversal();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM recognition.requests) OR EXISTS (SELECT 1 FROM gl.accounts
                        WHERE account_category IN ('UNBILLED_RECEIVABLE','DEFERRED_REVENUE','PREPAID_EXPENSE')) THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Recognition history and controls block this downgrade.';
                    END IF;
                END $$;
                DROP TRIGGER tr_rec_source_reversal ON gl.journal_entries;
                """);
            migrationBuilder.DropTable(
                name: "invoice_clearances",
                schema: "recognition");

            migrationBuilder.DropTable(
                name: "schedule_releases",
                schema: "recognition");

            migrationBuilder.DropTable(
                name: "dispatch_accruals",
                schema: "recognition");

            migrationBuilder.DropTable(
                name: "requests",
                schema: "recognition");

            migrationBuilder.DropCheckConstraint(
                name: "ck_gl_recognition_account_type",
                schema: "gl",
                table: "accounts");
            migrationBuilder.Sql("""
                DROP FUNCTION recognition.protect_source_reversal();
                DROP FUNCTION recognition.verify_clearance();
                DROP FUNCTION recognition.verify_movement();
                DROP FUNCTION recognition.verify_request();
                DROP FUNCTION recognition.protect_request();
                DROP SCHEMA recognition;
                """);
        }
    }
}
