using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M27_OpeningSubledgers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                        GRANT USAGE ON SCHEMA opening TO athera_app;
                    END IF;
                END $$;
                """);
            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_type",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_bills_match_status",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_bills_type",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_invoices_doc_type",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.AlterColumn<Guid>(
                name: "purchase_order_revision_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "purchase_order_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "opening_run_line_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "goods_receipt_line_id",
                schema: "opening",
                table: "opening_run_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lot_number",
                schema: "opening",
                table: "opening_run_lines",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "tax_code_id",
                schema: "billing",
                table: "customer_invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "sales_order_id",
                schema: "billing",
                table: "customer_invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "opening_run_line_id",
                schema: "billing",
                table: "customer_invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_type",
                schema: "inventory",
                table: "valuation_entries",
                sql: "entry_type IN ('OPENING_BALANCE', 'RECEIPT_ACCEPTANCE', 'OPERATIONAL_ISSUE', 'INVOICE_PRICE_ADJUSTMENT', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries",
                sql: "previous_pool_base_quantity >= 0 AND previous_pool_carrying_value >= 0 AND previous_moving_average_cost >= 0 AND new_pool_base_quantity >= 0 AND new_pool_carrying_value >= 0 AND new_moving_average_cost >= 0 AND ((entry_type IN ('OPENING_BALANCE', 'RECEIPT_ACCEPTANCE') AND quantity_delta > 0 AND value_delta > 0 AND unit_cost_applied > 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type IN ('OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND') AND quantity_delta < 0 AND value_delta < 0 AND unit_cost_applied > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type = 'INVOICE_PRICE_ADJUSTMENT' AND quantity_delta = 0 AND value_delta <> 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND gl_journal_id IS NOT NULL))");

            migrationBuilder.CreateIndex(
                name: "IX_supplier_bills_opening_run_line_id",
                schema: "ap",
                table: "supplier_bills",
                column: "opening_run_line_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_supplier_bills_tenant_id_legal_entity_id_opening_run_line_id",
                schema: "ap",
                table: "supplier_bills",
                columns: new[] { "tenant_id", "legal_entity_id", "opening_run_line_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_bills_match_status",
                schema: "ap",
                table: "supplier_bills",
                sql: "(match_status = 'OPENING' AND bill_type = 'OPENING') OR match_status IN ('MATCHED', 'WITHIN_TOLERANCE', 'APPROVAL_REQUIRED', 'POSTING_BLOCKED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_bills_type",
                schema: "ap",
                table: "supplier_bills",
                sql: "(bill_type IN ('PO_THREE_WAY_MATCH') AND opening_run_line_id IS NULL AND purchase_order_id IS NOT NULL AND purchase_order_revision_id IS NOT NULL) OR (bill_type = 'OPENING' AND status = 'POSTED' AND opening_run_line_id IS NOT NULL AND purchase_order_id IS NULL AND purchase_order_revision_id IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements",
                sql: "movement_type IN ('OPENING_BALANCE', 'PURCHASE_RECEIPT_ACCEPTANCE', 'LOCATION_TRANSFER', 'QUALITY_STATUS_CHANGE', 'OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND')");

            migrationBuilder.CreateIndex(
                name: "IX_customer_invoices_opening_run_line_id",
                schema: "billing",
                table: "customer_invoices",
                column: "opening_run_line_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_invoices_tenant_id_legal_entity_id_opening_run_lin~",
                schema: "billing",
                table: "customer_invoices",
                columns: new[] { "tenant_id", "legal_entity_id", "opening_run_line_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_invoices_doc_type",
                schema: "billing",
                table: "customer_invoices",
                sql: "(document_type IN ('INVOICE', 'CREDIT_NOTE') AND opening_run_line_id IS NULL AND sales_order_id IS NOT NULL AND tax_code_id IS NOT NULL) OR (document_type = 'OPENING' AND status = 'POSTED' AND opening_run_line_id IS NOT NULL AND sales_order_id IS NULL AND tax_code_id IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_customer_invoices_opening_run_lines_tenant_id_legal_entity_~",
                schema: "billing",
                table: "customer_invoices",
                columns: new[] { "tenant_id", "legal_entity_id", "opening_run_line_id" },
                principalSchema: "opening",
                principalTable: "opening_run_lines",
                principalColumns: new[] { "tenant_id", "legal_entity_id", "line_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_supplier_bills_opening_run_lines_tenant_id_legal_entity_id_~",
                schema: "ap",
                table: "supplier_bills",
                columns: new[] { "tenant_id", "legal_entity_id", "opening_run_line_id" },
                principalSchema: "opening",
                principalTable: "opening_run_lines",
                principalColumns: new[] { "tenant_id", "legal_entity_id", "line_id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_customer_invoices_opening_run_lines_tenant_id_legal_entity_~",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_supplier_bills_opening_run_lines_tenant_id_legal_entity_id_~",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_type",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropIndex(
                name: "IX_supplier_bills_opening_run_line_id",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropIndex(
                name: "IX_supplier_bills_tenant_id_legal_entity_id_opening_run_line_id",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_bills_match_status",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_bills_type",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_customer_invoices_opening_run_line_id",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.DropIndex(
                name: "IX_customer_invoices_tenant_id_legal_entity_id_opening_run_lin~",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_invoices_doc_type",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.DropColumn(
                name: "opening_run_line_id",
                schema: "ap",
                table: "supplier_bills");

            migrationBuilder.DropColumn(
                name: "goods_receipt_line_id",
                schema: "opening",
                table: "opening_run_lines");

            migrationBuilder.DropColumn(
                name: "lot_number",
                schema: "opening",
                table: "opening_run_lines");

            migrationBuilder.DropColumn(
                name: "opening_run_line_id",
                schema: "billing",
                table: "customer_invoices");

            migrationBuilder.AlterColumn<Guid>(
                name: "purchase_order_revision_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "purchase_order_id",
                schema: "ap",
                table: "supplier_bills",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "tax_code_id",
                schema: "billing",
                table: "customer_invoices",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "sales_order_id",
                schema: "billing",
                table: "customer_invoices",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_type",
                schema: "inventory",
                table: "valuation_entries",
                sql: "entry_type IN ('RECEIPT_ACCEPTANCE', 'OPERATIONAL_ISSUE', 'INVOICE_PRICE_ADJUSTMENT', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries",
                sql: "previous_pool_base_quantity >= 0 AND previous_pool_carrying_value >= 0 AND previous_moving_average_cost >= 0 AND new_pool_base_quantity >= 0 AND new_pool_carrying_value >= 0 AND new_moving_average_cost >= 0 AND ((entry_type = 'RECEIPT_ACCEPTANCE' AND quantity_delta > 0 AND value_delta > 0 AND unit_cost_applied > 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type IN ('OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND') AND quantity_delta < 0 AND value_delta < 0 AND unit_cost_applied > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type = 'INVOICE_PRICE_ADJUSTMENT' AND quantity_delta = 0 AND value_delta <> 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND gl_journal_id IS NOT NULL))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_bills_match_status",
                schema: "ap",
                table: "supplier_bills",
                sql: "match_status IN ('MATCHED', 'WITHIN_TOLERANCE', 'APPROVAL_REQUIRED', 'POSTING_BLOCKED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_bills_type",
                schema: "ap",
                table: "supplier_bills",
                sql: "bill_type IN ('PO_THREE_WAY_MATCH')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements",
                sql: "movement_type IN ('PURCHASE_RECEIPT_ACCEPTANCE', 'LOCATION_TRANSFER', 'QUALITY_STATUS_CHANGE', 'OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_invoices_doc_type",
                schema: "billing",
                table: "customer_invoices",
                sql: "document_type IN ('INVOICE', 'CREDIT_NOTE')");
        }
    }
}
