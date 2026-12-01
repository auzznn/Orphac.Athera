using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M29_ApArCompleteness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_bills_type",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.AddColumn<Guid>(
                name: "bank_confirmation_document_id",
                schema: "ap",
                table: "supplier_payments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "department_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "evidence_document_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "expense_account_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "header_rounding_amount",
                schema: "ap",
                table: "supplier_bills",
                type: "numeric(18,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "project_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "credit_limit_idr",
                schema: "partners",
                table: "partner_entity_profiles",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "customer_advances",
                schema: "ar",
                columns: table => new
                {
                    advance_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    advance_number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    customer_partner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    advance_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    original_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    applied_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    refunded_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    remaining_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    posting_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_advances", x => x.advance_id);
                    table.UniqueConstraint("AK_customer_advances_tenant_id_legal_entity_id_advance_id", x => new { x.tenant_id, x.legal_entity_id, x.advance_id });
                    table.CheckConstraint("ck_customer_advances_amounts", "original_amount > 0 AND applied_amount >= 0 AND refunded_amount >= 0 AND remaining_amount >= 0 AND original_amount = applied_amount + refunded_amount + remaining_amount");
                    table.CheckConstraint("ck_customer_advances_status", "status IN ('SUBMITTED', 'OPEN', 'PARTIALLY_APPLIED', 'APPLIED', 'REFUNDED')");
                });

            migrationBuilder.CreateTable(
                name: "receivable_write_offs",
                schema: "ar",
                columns: table => new
                {
                    write_off_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    write_off_number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    receivable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_partner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    expense_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    posting_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_receivable_write_offs", x => x.write_off_id);
                    table.CheckConstraint("ck_receivable_write_offs_amount", "amount > 0");
                    table.CheckConstraint("ck_receivable_write_offs_status", "status IN ('SUBMITTED', 'POSTED')");
                });

            migrationBuilder.CreateTable(
                name: "supplier_advances",
                schema: "ap",
                columns: table => new
                {
                    advance_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    advance_number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    supplier_partner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    advance_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    original_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    applied_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    refunded_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    remaining_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    posting_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_advances", x => x.advance_id);
                    table.UniqueConstraint("AK_supplier_advances_tenant_id_legal_entity_id_advance_id", x => new { x.tenant_id, x.legal_entity_id, x.advance_id });
                    table.CheckConstraint("ck_supplier_advances_amounts", "original_amount > 0 AND applied_amount >= 0 AND refunded_amount >= 0 AND remaining_amount >= 0 AND original_amount = applied_amount + refunded_amount + remaining_amount");
                    table.CheckConstraint("ck_supplier_advances_status", "status IN ('SUBMITTED', 'OPEN', 'PARTIALLY_APPLIED', 'APPLIED', 'REFUNDED')");
                });

            migrationBuilder.CreateTable(
                name: "supplier_refund_receivables",
                schema: "ap",
                columns: table => new
                {
                    refund_receivable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reference_number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    payable_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_partner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    credit_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    request_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    approval_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    settlement_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    settlement_bank_reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_refund_receivables", x => x.refund_receivable_id);
                    table.CheckConstraint("ck_supplier_refund_rec_amount", "amount > 0");
                    table.CheckConstraint("ck_supplier_refund_rec_status", "status IN ('SUBMITTED', 'OPEN', 'SETTLED')");
                });

            migrationBuilder.CreateTable(
                name: "customer_advance_applications",
                schema: "ar",
                columns: table => new
                {
                    application_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    advance_id = table.Column<Guid>(type: "uuid", nullable: false),
                    application_kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    receivable_id = table.Column<Guid>(type: "uuid", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    gl_journal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_advance_applications", x => x.application_id);
                    table.CheckConstraint("ck_customer_adv_apps_amount", "amount > 0");
                    table.CheckConstraint("ck_customer_adv_apps_kind", "application_kind IN ('APPLY', 'REFUND')");
                    table.ForeignKey(
                        name: "FK_customer_advance_applications_customer_advances_tenant_id_l~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.advance_id },
                        principalSchema: "ar",
                        principalTable: "customer_advances",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "advance_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "supplier_advance_applications",
                schema: "ap",
                columns: table => new
                {
                    application_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    advance_id = table.Column<Guid>(type: "uuid", nullable: false),
                    application_kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    payable_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    gl_journal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_advance_applications", x => x.application_id);
                    table.CheckConstraint("ck_supplier_adv_apps_amount", "amount > 0");
                    table.CheckConstraint("ck_supplier_adv_apps_kind", "application_kind IN ('APPLY', 'REFUND')");
                    table.ForeignKey(
                        name: "FK_supplier_advance_applications_supplier_advances_tenant_id_l~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.advance_id },
                        principalSchema: "ap",
                        principalTable: "supplier_advances",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "advance_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_bills_type",
                schema: "ap",
                table: "supplier_bills",
                sql: "(bill_type IN ('PO_THREE_WAY_MATCH') AND opening_run_line_id IS NULL AND purchase_order_id IS NOT NULL AND purchase_order_revision_id IS NOT NULL) OR (bill_type = 'OPENING' AND status = 'POSTED' AND opening_run_line_id IS NOT NULL AND purchase_order_id IS NULL AND purchase_order_revision_id IS NULL) OR (bill_type = 'NON_PO_EXPENSE' AND opening_run_line_id IS NULL AND purchase_order_id IS NULL AND expense_account_id IS NOT NULL AND evidence_document_id IS NOT NULL AND ABS(header_rounding_amount) <= 1000)");

            migrationBuilder.CreateIndex(
                name: "IX_customer_advance_applications_tenant_id_legal_entity_id_adv~",
                schema: "ar",
                table: "customer_advance_applications",
                columns: new[] { "tenant_id", "legal_entity_id", "advance_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_advances_tenant_id_legal_entity_id_advance_number",
                schema: "ar",
                table: "customer_advances",
                columns: new[] { "tenant_id", "legal_entity_id", "advance_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_receivable_write_offs_tenant_id_legal_entity_id_write_off_n~",
                schema: "ar",
                table: "receivable_write_offs",
                columns: new[] { "tenant_id", "legal_entity_id", "write_off_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_supplier_advance_applications_tenant_id_legal_entity_id_adv~",
                schema: "ap",
                table: "supplier_advance_applications",
                columns: new[] { "tenant_id", "legal_entity_id", "advance_id" });

            migrationBuilder.CreateIndex(
                name: "IX_supplier_advances_tenant_id_legal_entity_id_advance_number",
                schema: "ap",
                table: "supplier_advances",
                columns: new[] { "tenant_id", "legal_entity_id", "advance_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_supplier_refund_receivables_tenant_id_legal_entity_id_refer~",
                schema: "ap",
                table: "supplier_refund_receivables",
                columns: new[] { "tenant_id", "legal_entity_id", "reference_number" },
                unique: true);

            migrationBuilder.Sql("""
                ALTER TABLE ap.supplier_advances ENABLE ROW LEVEL SECURITY;
                ALTER TABLE ap.supplier_advances FORCE ROW LEVEL SECURITY;
                ALTER TABLE ap.supplier_advance_applications ENABLE ROW LEVEL SECURITY;
                ALTER TABLE ap.supplier_advance_applications FORCE ROW LEVEL SECURITY;
                ALTER TABLE ap.supplier_refund_receivables ENABLE ROW LEVEL SECURITY;
                ALTER TABLE ap.supplier_refund_receivables FORCE ROW LEVEL SECURITY;
                ALTER TABLE ar.customer_advances ENABLE ROW LEVEL SECURITY;
                ALTER TABLE ar.customer_advances FORCE ROW LEVEL SECURITY;
                ALTER TABLE ar.customer_advance_applications ENABLE ROW LEVEL SECURITY;
                ALTER TABLE ar.customer_advance_applications FORCE ROW LEVEL SECURITY;
                ALTER TABLE ar.receivable_write_offs ENABLE ROW LEVEL SECURITY;
                ALTER TABLE ar.receivable_write_offs FORCE ROW LEVEL SECURITY;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE ON TABLE ap.supplier_advances TO athera_app;
                    GRANT SELECT, INSERT ON TABLE ap.supplier_advance_applications TO athera_app;
                    GRANT SELECT, INSERT, UPDATE ON TABLE ap.supplier_refund_receivables TO athera_app;
                    GRANT SELECT, INSERT, UPDATE ON TABLE ar.customer_advances TO athera_app;
                    GRANT SELECT, INSERT ON TABLE ar.customer_advance_applications TO athera_app;
                    GRANT SELECT, INSERT, UPDATE ON TABLE ar.receivable_write_offs TO athera_app;

                    CREATE POLICY p_sup_adv_sel ON ap.supplier_advances FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_sup_adv_ins ON ap.supplier_advances FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_sup_adv_upd ON ap.supplier_advances FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_sup_adv_app_sel ON ap.supplier_advance_applications FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_sup_adv_app_ins ON ap.supplier_advance_applications FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_sup_ref_sel ON ap.supplier_refund_receivables FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_sup_ref_ins ON ap.supplier_refund_receivables FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_sup_ref_upd ON ap.supplier_refund_receivables FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_cust_adv_sel ON ar.customer_advances FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_cust_adv_ins ON ar.customer_advances FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_cust_adv_upd ON ar.customer_advances FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_cust_adv_app_sel ON ar.customer_advance_applications FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_cust_adv_app_ins ON ar.customer_advance_applications FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_ar_wo_sel ON ar.receivable_write_offs FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_ar_wo_ins ON ar.receivable_write_offs FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_ar_wo_upd ON ar.receivable_write_offs FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_sup_adv_mig ON ap.supplier_advances FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_sup_adv_app_mig ON ap.supplier_advance_applications FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_sup_ref_mig ON ap.supplier_refund_receivables FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_cust_adv_mig ON ar.customer_advances FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_cust_adv_app_mig ON ar.customer_advance_applications FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_ar_wo_mig ON ar.receivable_write_offs FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customer_advance_applications",
                schema: "ar");

            migrationBuilder.DropTable(
                name: "receivable_write_offs",
                schema: "ar");

            migrationBuilder.DropTable(
                name: "supplier_advance_applications",
                schema: "ap");

            migrationBuilder.DropTable(
                name: "supplier_refund_receivables",
                schema: "ap");

            migrationBuilder.DropTable(
                name: "customer_advances",
                schema: "ar");

            migrationBuilder.DropTable(
                name: "supplier_advances",
                schema: "ap");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_bills_type",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "bank_confirmation_document_id",
                schema: "ap",
                table: "supplier_payments");

            migrationBuilder.DropColumn(
                name: "branch_id",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "department_id",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "evidence_document_id",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "expense_account_id",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "header_rounding_amount",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "project_id",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "credit_limit_idr",
                schema: "partners",
                table: "partner_entity_profiles");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_bills_type",
                schema: "ap",
                table: "supplier_bills",
                sql: "(bill_type IN ('PO_THREE_WAY_MATCH') AND opening_run_line_id IS NULL AND purchase_order_id IS NOT NULL AND purchase_order_revision_id IS NOT NULL) OR (bill_type = 'OPENING' AND status = 'POSTED' AND opening_run_line_id IS NOT NULL AND purchase_order_id IS NULL AND purchase_order_revision_id IS NULL)");
        }
    }
}
