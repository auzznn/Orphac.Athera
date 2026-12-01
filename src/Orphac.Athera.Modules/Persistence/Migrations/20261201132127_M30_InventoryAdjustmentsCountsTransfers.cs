using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M30_InventoryAdjustmentsCountsTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_type",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.CreateTable(
                name: "inventory_adjustments",
                schema: "inventory",
                columns: table => new
                {
                    adjustment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    adjustment_number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    adjustment_kind = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    location_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity_delta = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    unit_cost_override = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    value_delta = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    offset_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    posted_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    posted_valuation_entry_id = table.Column<Guid>(type: "uuid", nullable: true),
                    posted_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_adjustments", x => x.adjustment_id);
                    table.CheckConstraint("ck_inv_adj_kind", "adjustment_kind IN ('QTY_INCREASE', 'QTY_DECREASE', 'VALUE_ADJUSTMENT', 'BONUS_GOODS')");
                    table.CheckConstraint("ck_inv_adj_status", "status IN ('SUBMITTED', 'POSTED')");
                });

            migrationBuilder.CreateTable(
                name: "inventory_transfer_orders",
                schema: "inventory",
                columns: table => new
                {
                    transfer_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transfer_number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_warehouse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_location_id = table.Column<Guid>(type: "uuid", nullable: false),
                    to_warehouse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    to_location_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    dispatched_carrying_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    transfer_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    dispatch_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    dispatch_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    receipt_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    receipt_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dispatched_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    received_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    dispatched_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    received_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_transfer_orders", x => x.transfer_order_id);
                    table.CheckConstraint("ck_inv_transfers_qty", "quantity > 0 AND dispatched_carrying_amount >= 0 AND from_warehouse_id <> to_warehouse_id");
                    table.CheckConstraint("ck_inv_transfers_status", "status IN ('SUBMITTED', 'DISPATCHED', 'RECEIVED')");
                });

            migrationBuilder.CreateTable(
                name: "stock_counts",
                schema: "inventory",
                columns: table => new
                {
                    stock_count_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    count_number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    location_id = table.Column<Guid>(type: "uuid", nullable: false),
                    system_quantity_snapshot = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    counted_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    variance_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    unit_cost_override = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    posted_variance_value = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    offset_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    count_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    posted_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    posted_valuation_entry_id = table.Column<Guid>(type: "uuid", nullable: true),
                    posted_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_counts", x => x.stock_count_id);
                    table.CheckConstraint("ck_stock_counts_nonneg", "counted_quantity >= 0");
                    table.CheckConstraint("ck_stock_counts_status", "status IN ('SUBMITTED', 'POSTED')");
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_type",
                schema: "inventory",
                table: "valuation_entries",
                sql: "entry_type IN ('OPENING_BALANCE', 'RECEIPT_ACCEPTANCE', 'OPERATIONAL_ISSUE', 'INVOICE_PRICE_ADJUSTMENT', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND', 'INVENTORY_ADJUSTMENT', 'STOCK_COUNT_VARIANCE', 'BONUS_GOODS_RECEIPT', 'TRANSFER_DISPATCH', 'TRANSFER_RECEIPT')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries",
                sql: "previous_pool_base_quantity >= 0 AND previous_pool_carrying_value >= 0 AND previous_moving_average_cost >= 0 AND new_pool_base_quantity >= 0 AND new_pool_carrying_value >= 0 AND new_moving_average_cost >= 0 AND ((entry_type IN ('OPENING_BALANCE', 'RECEIPT_ACCEPTANCE', 'TRANSFER_RECEIPT') AND quantity_delta > 0 AND value_delta > 0 AND unit_cost_applied > 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type IN ('OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND', 'TRANSFER_DISPATCH') AND quantity_delta < 0 AND value_delta < 0 AND unit_cost_applied > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type = 'INVOICE_PRICE_ADJUSTMENT' AND quantity_delta = 0 AND value_delta <> 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND gl_journal_id IS NOT NULL) OR (entry_type = 'BONUS_GOODS_RECEIPT' AND quantity_delta > 0 AND value_delta = 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (entry_type IN ('INVENTORY_ADJUSTMENT', 'STOCK_COUNT_VARIANCE') AND gl_journal_id IS NOT NULL AND ((quantity_delta > 0 AND value_delta > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (quantity_delta < 0 AND value_delta < 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (quantity_delta = 0 AND value_delta <> 0 AND new_pool_carrying_value > 0))))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements",
                sql: "movement_type IN ('OPENING_BALANCE', 'PURCHASE_RECEIPT_ACCEPTANCE', 'LOCATION_TRANSFER', 'QUALITY_STATUS_CHANGE', 'OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND', 'INVENTORY_ADJUSTMENT', 'STOCK_COUNT_VARIANCE', 'BONUS_GOODS_RECEIPT', 'TRANSFER_DISPATCH', 'TRANSFER_RECEIPT')");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_adjustments_tenant_id_legal_entity_id_adjustment_~",
                schema: "inventory",
                table: "inventory_adjustments",
                columns: new[] { "tenant_id", "legal_entity_id", "adjustment_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfer_orders_tenant_id_legal_entity_id_transfe~",
                schema: "inventory",
                table: "inventory_transfer_orders",
                columns: new[] { "tenant_id", "legal_entity_id", "transfer_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_counts_tenant_id_legal_entity_id_count_number",
                schema: "inventory",
                table: "stock_counts",
                columns: new[] { "tenant_id", "legal_entity_id", "count_number" },
                unique: true);

            migrationBuilder.Sql("""
                ALTER TABLE inventory.inventory_adjustments ENABLE ROW LEVEL SECURITY;
                ALTER TABLE inventory.inventory_adjustments FORCE ROW LEVEL SECURITY;
                ALTER TABLE inventory.stock_counts ENABLE ROW LEVEL SECURITY;
                ALTER TABLE inventory.stock_counts FORCE ROW LEVEL SECURITY;
                ALTER TABLE inventory.inventory_transfer_orders ENABLE ROW LEVEL SECURITY;
                ALTER TABLE inventory.inventory_transfer_orders FORCE ROW LEVEL SECURITY;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE ON TABLE inventory.inventory_adjustments TO athera_app;
                    GRANT SELECT, INSERT, UPDATE ON TABLE inventory.stock_counts TO athera_app;
                    GRANT SELECT, INSERT, UPDATE ON TABLE inventory.inventory_transfer_orders TO athera_app;
                    CREATE POLICY p_inv_adj_sel ON inventory.inventory_adjustments FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_inv_adj_ins ON inventory.inventory_adjustments FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_inv_adj_upd ON inventory.inventory_adjustments FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_stock_cnt_sel ON inventory.stock_counts FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_stock_cnt_ins ON inventory.stock_counts FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_stock_cnt_upd ON inventory.stock_counts FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_inv_trf_sel ON inventory.inventory_transfer_orders FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_inv_trf_ins ON inventory.inventory_transfer_orders FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_inv_trf_upd ON inventory.inventory_transfer_orders FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_inv_adj_mig ON inventory.inventory_adjustments FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_stock_cnt_mig ON inventory.stock_counts FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_inv_trf_mig ON inventory.inventory_transfer_orders FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inventory_adjustments",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "inventory_transfer_orders",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "stock_counts",
                schema: "inventory");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_type",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements");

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

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements",
                sql: "movement_type IN ('OPENING_BALANCE', 'PURCHASE_RECEIPT_ACCEPTANCE', 'LOCATION_TRANSFER', 'QUALITY_STATUS_CHANGE', 'OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND')");
        }
    }
}
