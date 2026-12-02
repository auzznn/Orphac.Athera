using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    public partial class M36B_FifoPosting : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "costing_method",
                schema: "catalog",
                table: "items",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "MOVING_AVERAGE");

            migrationBuilder.AddColumn<bool>(
                name: "costing_method_locked",
                schema: "catalog",
                table: "items",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "ck_items_costing_method",
                schema: "catalog",
                table: "items",
                sql: "costing_method IN ('MOVING_AVERAGE', 'FIFO') AND (item_kind = 'STOCKED_GOOD' OR costing_method = 'MOVING_AVERAGE')");

            migrationBuilder.Sql("""
                UPDATE catalog.items AS item SET costing_method_locked = true
                WHERE EXISTS (SELECT 1 FROM inventory.valuation_entries AS entry
                    WHERE entry.tenant_id = item.tenant_id AND entry.item_id = item.item_id);

                CREATE FUNCTION catalog.protect_item_costing_method() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF OLD.costing_method_locked AND
                        (NOT NEW.costing_method_locked OR NEW.costing_method <> OLD.costing_method) THEN
                        RAISE EXCEPTION USING ERRCODE = '55000',
                            MESSAGE = 'item_costing_method_locked: The first valued movement has fixed the costing method.';
                    END IF;
                    RETURN NEW;
                END $$;

                CREATE TRIGGER trg_catalog_item_costing_method BEFORE UPDATE OF costing_method, costing_method_locked
                    ON catalog.items FOR EACH ROW EXECUTE FUNCTION catalog.protect_item_costing_method();

                CREATE FUNCTION inventory.freeze_item_costing_method() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    UPDATE catalog.items SET costing_method_locked = true, version = version + 1
                    WHERE tenant_id = NEW.tenant_id AND item_id = NEW.item_id AND NOT costing_method_locked;
                    RETURN NEW;
                END $$;

                CREATE TRIGGER trg_valuation_freeze_item_costing_method AFTER INSERT ON inventory.valuation_entries
                    FOR EACH ROW EXECUTE FUNCTION inventory.freeze_item_costing_method();
                """);

            migrationBuilder.AlterColumn<decimal>(
                name: "total_cogs_amount",
                schema: "fulfillment",
                table: "shipments",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "line_cogs_amount",
                schema: "fulfillment",
                table: "shipment_lines",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cost_layer_activity_source",
                schema: "inventory",
                table: "cost_layer_activity");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cost_layer_activity_source",
                schema: "inventory",
                table: "cost_layer_activity",
                sql: "(valuation_entry_id IS NOT NULL AND supplier_bill_line_id IS NULL AND ((quantity_delta < 0 AND value_delta <= 0 AND unbilled_quantity_delta BETWEEN quantity_delta AND 0) OR (quantity_delta > 0 AND value_delta >= 0 AND unbilled_quantity_delta BETWEEN 0 AND quantity_delta) OR (quantity_delta = 0 AND value_delta <> 0 AND unbilled_quantity_delta = 0))) OR (valuation_entry_id IS NULL AND supplier_bill_line_id IS NOT NULL AND quantity_delta = 0 AND unbilled_quantity_delta < 0)");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.AlterColumn<string>(
                name: "gl_journal_number",
                schema: "fulfillment",
                table: "shipments",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40);

            migrationBuilder.AlterColumn<Guid>(
                name: "gl_journal_id",
                schema: "fulfillment",
                table: "shipments",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries",
                sql: "previous_pool_base_quantity >= 0 AND previous_pool_carrying_value >= 0 AND previous_moving_average_cost >= 0 AND new_pool_base_quantity >= 0 AND new_pool_carrying_value >= 0 AND new_moving_average_cost >= 0 AND ((entry_type IN ('OPENING_BALANCE', 'RECEIPT_ACCEPTANCE', 'TRANSFER_RECEIPT') AND quantity_delta > 0 AND value_delta > 0 AND unit_cost_applied > 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type IN ('OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND', 'TRANSFER_DISPATCH') AND quantity_delta < 0 AND value_delta < 0 AND unit_cost_applied > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type IN ('OPERATIONAL_ISSUE', 'SALES_DISPATCH_OUTBOUND', 'TRANSFER_DISPATCH', 'PURCHASE_RETURN_OUTBOUND', 'INVENTORY_ADJUSTMENT', 'STOCK_COUNT_VARIANCE', 'TRANSFER_RECEIPT') AND ((entry_type = 'TRANSFER_RECEIPT' AND quantity_delta > 0) OR (entry_type <> 'TRANSFER_RECEIPT' AND quantity_delta < 0)) AND value_delta = 0 AND unit_cost_applied = 0 AND previous_pool_carrying_value = new_pool_carrying_value AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND (entry_type = 'PURCHASE_RETURN_OUTBOUND' OR gl_journal_id IS NULL)) OR (entry_type = 'INVOICE_PRICE_ADJUSTMENT' AND quantity_delta = 0 AND value_delta <> 0 AND new_pool_base_quantity > 0 AND gl_journal_id IS NOT NULL) OR (entry_type = 'BONUS_GOODS_RECEIPT' AND quantity_delta > 0 AND value_delta = 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (entry_type IN ('INVENTORY_ADJUSTMENT', 'STOCK_COUNT_VARIANCE') AND gl_journal_id IS NOT NULL AND ((quantity_delta > 0 AND value_delta > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (quantity_delta < 0 AND value_delta < 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (quantity_delta = 0 AND value_delta <> 0 AND new_pool_carrying_value > 0))))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shipments_journal",
                schema: "fulfillment",
                table: "shipments",
                sql: "(gl_journal_id IS NOT NULL AND gl_journal_number IS NOT NULL) OR (gl_journal_id IS NULL AND gl_journal_number IS NULL AND total_cogs_amount = 0)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM catalog.items WHERE costing_method = 'FIFO') THEN
                        RAISE EXCEPTION 'Cannot remove FIFO posting support while a FIFO item exists.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_shipments_journal",
                schema: "fulfillment",
                table: "shipments");

            migrationBuilder.AlterColumn<string>(
                name: "gl_journal_number",
                schema: "fulfillment",
                table: "shipments",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "gl_journal_id",
                schema: "fulfillment",
                table: "shipments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropCheckConstraint(
                name: "ck_cost_layer_activity_source",
                schema: "inventory",
                table: "cost_layer_activity");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cost_layer_activity_source",
                schema: "inventory",
                table: "cost_layer_activity",
                sql: "(valuation_entry_id IS NOT NULL AND supplier_bill_line_id IS NULL AND quantity_delta < 0 AND value_delta <= 0 AND unbilled_quantity_delta BETWEEN quantity_delta AND 0) OR (valuation_entry_id IS NULL AND supplier_bill_line_id IS NOT NULL AND quantity_delta = 0 AND unbilled_quantity_delta < 0)");

            migrationBuilder.AlterColumn<decimal>(
                name: "total_cogs_amount",
                schema: "fulfillment",
                table: "shipments",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.AlterColumn<decimal>(
                name: "line_cogs_amount",
                schema: "fulfillment",
                table: "shipment_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.Sql("""
                DROP TRIGGER trg_valuation_freeze_item_costing_method ON inventory.valuation_entries;
                DROP FUNCTION inventory.freeze_item_costing_method();
                DROP TRIGGER trg_catalog_item_costing_method ON catalog.items;
                DROP FUNCTION catalog.protect_item_costing_method();
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_items_costing_method",
                schema: "catalog",
                table: "items");

            migrationBuilder.DropColumn(
                name: "costing_method",
                schema: "catalog",
                table: "items");

            migrationBuilder.DropColumn(
                name: "costing_method_locked",
                schema: "catalog",
                table: "items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_valuation_entries_values",
                schema: "inventory",
                table: "valuation_entries",
                sql: "previous_pool_base_quantity >= 0 AND previous_pool_carrying_value >= 0 AND previous_moving_average_cost >= 0 AND new_pool_base_quantity >= 0 AND new_pool_carrying_value >= 0 AND new_moving_average_cost >= 0 AND ((entry_type IN ('OPENING_BALANCE', 'RECEIPT_ACCEPTANCE', 'TRANSFER_RECEIPT') AND quantity_delta > 0 AND value_delta > 0 AND unit_cost_applied > 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type IN ('OPERATIONAL_ISSUE', 'PURCHASE_RETURN_OUTBOUND', 'SALES_DISPATCH_OUTBOUND', 'TRANSFER_DISPATCH') AND quantity_delta < 0 AND value_delta < 0 AND unit_cost_applied > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL AND gl_journal_id IS NOT NULL) OR (entry_type = 'INVOICE_PRICE_ADJUSTMENT' AND quantity_delta = 0 AND value_delta <> 0 AND new_pool_base_quantity > 0 AND new_pool_carrying_value > 0 AND new_moving_average_cost > 0 AND gl_journal_id IS NOT NULL) OR (entry_type = 'BONUS_GOODS_RECEIPT' AND quantity_delta > 0 AND value_delta = 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (entry_type IN ('INVENTORY_ADJUSTMENT', 'STOCK_COUNT_VARIANCE') AND gl_journal_id IS NOT NULL AND ((quantity_delta > 0 AND value_delta > 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (quantity_delta < 0 AND value_delta < 0 AND stock_movement_id IS NOT NULL AND movement_line_id IS NOT NULL) OR (quantity_delta = 0 AND value_delta <> 0 AND new_pool_carrying_value > 0))))");
        }
    }
}
