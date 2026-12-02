using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M36_FifoCostLayerStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_valuation_entries_tenant_id_legal_entity_id_valuation_pool_~",
                schema: "inventory",
                table: "valuation_entries",
                columns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id", "valuation_entry_id" });

            migrationBuilder.CreateTable(
                name: "cost_layers",
                schema: "inventory",
                columns: table => new
                {
                    cost_layer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    valuation_pool_id = table.Column<Guid>(type: "uuid", nullable: false),
                    receipt_valuation_entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    receipt_sequence = table.Column<long>(type: "bigint", nullable: false),
                    remaining_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    remaining_value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unbilled_quantity = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cost_layers", x => x.cost_layer_id);
                    table.UniqueConstraint("AK_cost_layers_tenant_id_legal_entity_id_valuation_pool_id_cos~", x => new { x.tenant_id, x.legal_entity_id, x.valuation_pool_id, x.cost_layer_id });
                    table.CheckConstraint("ck_cost_layers_balance", "remaining_quantity >= 0 AND remaining_value >= 0 AND unbilled_quantity BETWEEN 0 AND remaining_quantity AND (remaining_quantity > 0 OR remaining_value = 0)");
                    table.CheckConstraint("ck_cost_layers_sequence", "receipt_sequence > 0");
                    table.ForeignKey(
                        name: "FK_cost_layers_valuation_entries_tenant_id_legal_entity_id_val~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.valuation_pool_id, x.receipt_valuation_entry_id },
                        principalSchema: "inventory",
                        principalTable: "valuation_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id", "valuation_entry_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cost_layers_valuation_pools_tenant_id_legal_entity_id_valua~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.valuation_pool_id },
                        principalSchema: "inventory",
                        principalTable: "valuation_pools",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cost_layer_activity",
                schema: "inventory",
                columns: table => new
                {
                    activity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    valuation_pool_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cost_layer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    valuation_entry_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_bill_line_id = table.Column<Guid>(type: "uuid", nullable: true),
                    quantity_delta = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    value_delta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unbilled_quantity_delta = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cost_layer_activity", x => x.activity_id);
                    table.CheckConstraint("ck_cost_layer_activity_source", "(valuation_entry_id IS NOT NULL AND supplier_bill_line_id IS NULL AND quantity_delta < 0 AND value_delta <= 0 AND unbilled_quantity_delta BETWEEN quantity_delta AND 0) OR (valuation_entry_id IS NULL AND supplier_bill_line_id IS NOT NULL AND quantity_delta = 0 AND unbilled_quantity_delta < 0)");
                    table.ForeignKey(
                        name: "FK_cost_layer_activity_cost_layers_tenant_id_legal_entity_id_v~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.valuation_pool_id, x.cost_layer_id },
                        principalSchema: "inventory",
                        principalTable: "cost_layers",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id", "cost_layer_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cost_layer_activity_supplier_bill_lines_tenant_id_legal_ent~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.supplier_bill_line_id },
                        principalSchema: "ap",
                        principalTable: "supplier_bill_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "supplier_bill_line_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cost_layer_activity_valuation_entries_tenant_id_legal_entit~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.valuation_pool_id, x.valuation_entry_id },
                        principalSchema: "inventory",
                        principalTable: "valuation_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id", "valuation_entry_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cost_layer_activity_cost_layer_id_supplier_bill_line_id",
                schema: "inventory",
                table: "cost_layer_activity",
                columns: new[] { "cost_layer_id", "supplier_bill_line_id" },
                unique: true,
                filter: "supplier_bill_line_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_cost_layer_activity_cost_layer_id_valuation_entry_id",
                schema: "inventory",
                table: "cost_layer_activity",
                columns: new[] { "cost_layer_id", "valuation_entry_id" },
                unique: true,
                filter: "valuation_entry_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_cost_layer_activity_tenant_id_legal_entity_id_supplier_bill~",
                schema: "inventory",
                table: "cost_layer_activity",
                columns: new[] { "tenant_id", "legal_entity_id", "supplier_bill_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_cost_layer_activity_tenant_id_legal_entity_id_valuation_po~1",
                schema: "inventory",
                table: "cost_layer_activity",
                columns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id", "valuation_entry_id" });

            migrationBuilder.CreateIndex(
                name: "IX_cost_layer_activity_tenant_id_legal_entity_id_valuation_poo~",
                schema: "inventory",
                table: "cost_layer_activity",
                columns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id", "cost_layer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cost_layers_pool_sequence",
                schema: "inventory",
                table: "cost_layers",
                columns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id", "receipt_sequence" },
                filter: "remaining_quantity > 0");

            migrationBuilder.CreateIndex(
                name: "IX_cost_layers_receipt_valuation_entry_id",
                schema: "inventory",
                table: "cost_layers",
                column: "receipt_valuation_entry_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cost_layers_tenant_id_legal_entity_id_valuation_pool_id_rec~",
                schema: "inventory",
                table: "cost_layers",
                columns: new[] { "tenant_id", "legal_entity_id", "valuation_pool_id", "receipt_valuation_entry_id" });

            migrationBuilder.Sql("""
                ALTER TABLE inventory.cost_layers ENABLE ROW LEVEL SECURITY;
                ALTER TABLE inventory.cost_layers FORCE ROW LEVEL SECURITY;
                ALTER TABLE inventory.cost_layer_activity ENABLE ROW LEVEL SECURITY;
                ALTER TABLE inventory.cost_layer_activity FORCE ROW LEVEL SECURITY;

                GRANT SELECT, INSERT ON inventory.cost_layers, inventory.cost_layer_activity TO athera_app;
                GRANT UPDATE (remaining_quantity, remaining_value, unbilled_quantity) ON inventory.cost_layers TO athera_app;

                CREATE POLICY p_cost_layers_read ON inventory.cost_layers FOR SELECT TO athera_app
                    USING (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_cost_layers_insert ON inventory.cost_layers FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_cost_layers_update ON inventory.cost_layers FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_cost_activity_read ON inventory.cost_layer_activity FOR SELECT TO athera_app
                    USING (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_cost_activity_insert ON inventory.cost_layer_activity FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_cost_layers_migrator ON inventory.cost_layers TO athera_migrator
                    USING (true) WITH CHECK (true);
                CREATE POLICY p_cost_activity_migrator ON inventory.cost_layer_activity TO athera_migrator
                    USING (true) WITH CHECK (true);

                CREATE FUNCTION inventory.validate_cost_layer_receipt() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM inventory.valuation_entries AS entry
                        WHERE entry.tenant_id = NEW.tenant_id
                          AND entry.legal_entity_id = NEW.legal_entity_id
                          AND entry.valuation_pool_id = NEW.valuation_pool_id
                          AND entry.valuation_entry_id = NEW.receipt_valuation_entry_id
                          AND entry.pool_sequence_number = NEW.receipt_sequence
                          AND entry.quantity_delta = NEW.remaining_quantity
                          AND entry.quantity_delta > 0
                          AND entry.value_delta = NEW.remaining_value
                    ) THEN
                        RAISE EXCEPTION USING ERRCODE = 'check_violation',
                            MESSAGE = 'A cost layer must open at its source receipt quantity, value and sequence.';
                    END IF;
                    RETURN NEW;
                END $$;

                CREATE TRIGGER trg_cost_layer_receipt BEFORE INSERT ON inventory.cost_layers
                    FOR EACH ROW EXECUTE FUNCTION inventory.validate_cost_layer_receipt();

                CREATE FUNCTION inventory.reject_cost_layer_activity_change() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    RAISE EXCEPTION USING ERRCODE = '55000',
                        MESSAGE = 'Cost layer activity is append-only.';
                END $$;

                CREATE TRIGGER trg_cost_layer_activity_immutable BEFORE UPDATE OR DELETE ON inventory.cost_layer_activity
                    FOR EACH ROW EXECUTE FUNCTION inventory.reject_cost_layer_activity_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM inventory.cost_layers) THEN
                        RAISE EXCEPTION 'Cannot remove FIFO cost-layer storage while layer history exists.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "cost_layer_activity",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "cost_layers",
                schema: "inventory");

            migrationBuilder.Sql("DROP FUNCTION inventory.validate_cost_layer_receipt();");
            migrationBuilder.Sql("DROP FUNCTION inventory.reject_cost_layer_activity_change();");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_valuation_entries_tenant_id_legal_entity_id_valuation_pool_~",
                schema: "inventory",
                table: "valuation_entries");
        }
    }
}
