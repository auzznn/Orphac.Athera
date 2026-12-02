using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M36C_FifoTransitBilling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_inventory_transfer_orders_tenant_id_legal_entity_id_transfe~",
                schema: "inventory",
                table: "inventory_transfer_orders",
                columns: new[] { "tenant_id", "legal_entity_id", "transfer_order_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_cost_layer_activity_tenant_id_legal_entity_id_activity_id",
                schema: "inventory",
                table: "cost_layer_activity",
                columns: new[] { "tenant_id", "legal_entity_id", "activity_id" });

            migrationBuilder.CreateTable(
                name: "fifo_transit_bill_adjustments",
                schema: "inventory",
                columns: table => new
                {
                    adjustment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transfer_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dispatch_activity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_bill_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    covered_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    value_delta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fifo_transit_bill_adjustments", x => x.adjustment_id);
                    table.CheckConstraint("ck_fifo_transit_bill_qty", "covered_quantity > 0");
                    table.ForeignKey(
                        name: "FK_fifo_transit_bill_adjustments_cost_layer_activity_tenant_id~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.dispatch_activity_id },
                        principalSchema: "inventory",
                        principalTable: "cost_layer_activity",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "activity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fifo_transit_bill_adjustments_inventory_transfer_orders_ten~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.transfer_order_id },
                        principalSchema: "inventory",
                        principalTable: "inventory_transfer_orders",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "transfer_order_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fifo_transit_bill_adjustments_supplier_bill_lines_tenant_id~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.supplier_bill_line_id },
                        principalSchema: "ap",
                        principalTable: "supplier_bill_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "supplier_bill_line_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_fifo_transit_bill_adjustments_dispatch_activity_id_supplier~",
                schema: "inventory",
                table: "fifo_transit_bill_adjustments",
                columns: new[] { "dispatch_activity_id", "supplier_bill_line_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fifo_transit_bill_adjustments_tenant_id_legal_entity_id_dis~",
                schema: "inventory",
                table: "fifo_transit_bill_adjustments",
                columns: new[] { "tenant_id", "legal_entity_id", "dispatch_activity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_fifo_transit_bill_adjustments_tenant_id_legal_entity_id_sup~",
                schema: "inventory",
                table: "fifo_transit_bill_adjustments",
                columns: new[] { "tenant_id", "legal_entity_id", "supplier_bill_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_fifo_transit_bill_adjustments_tenant_id_legal_entity_id_tra~",
                schema: "inventory",
                table: "fifo_transit_bill_adjustments",
                columns: new[] { "tenant_id", "legal_entity_id", "transfer_order_id" });
            migrationBuilder.Sql("""
                ALTER TABLE inventory.fifo_transit_bill_adjustments ENABLE ROW LEVEL SECURITY;
                ALTER TABLE inventory.fifo_transit_bill_adjustments FORCE ROW LEVEL SECURITY;
                GRANT SELECT, INSERT ON inventory.fifo_transit_bill_adjustments TO athera_app;
                CREATE POLICY p_fifo_transit_bill_read ON inventory.fifo_transit_bill_adjustments FOR SELECT TO athera_app
                    USING (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_fifo_transit_bill_insert ON inventory.fifo_transit_bill_adjustments FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_fifo_transit_bill_migrator ON inventory.fifo_transit_bill_adjustments TO athera_migrator
                    USING (true) WITH CHECK (true);
                CREATE TRIGGER trg_fifo_transit_bill_immutable
                    BEFORE UPDATE OR DELETE ON inventory.fifo_transit_bill_adjustments
                    FOR EACH ROW EXECUTE FUNCTION inventory.reject_cost_layer_activity_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM inventory.fifo_transit_bill_adjustments) THEN
                        RAISE EXCEPTION 'Cannot remove FIFO transit billing while posted adjustments exist.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "fifo_transit_bill_adjustments",
                schema: "inventory");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_inventory_transfer_orders_tenant_id_legal_entity_id_transfe~",
                schema: "inventory",
                table: "inventory_transfer_orders");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_cost_layer_activity_tenant_id_legal_entity_id_activity_id",
                schema: "inventory",
                table: "cost_layer_activity");
        }
    }
}
