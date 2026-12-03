using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M37_StandardAndLandedCosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_items_costing_method",
                schema: "catalog",
                table: "items");

            migrationBuilder.CreateTable(
                name: "standard_cost_versions",
                schema: "inventory",
                columns: table => new
                {
                    standard_cost_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    standard_unit_cost = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    evidence_reference = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prepared_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revaluation_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    variance_department_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_standard_cost_versions", x => x.standard_cost_version_id);
                    table.CheckConstraint("ck_standard_cost_version_amount", "standard_unit_cost > 0");
                    table.CheckConstraint("ck_standard_cost_version_approval", "(status = 'DRAFT' AND approved_by_user_id IS NULL AND approved_at_utc IS NULL AND revaluation_journal_id IS NULL) OR (status = 'APPROVED' AND approved_by_user_id IS NOT NULL AND approved_by_user_id <> prepared_by_user_id AND approved_at_utc IS NOT NULL AND approved_at_utc >= prepared_at_utc)");
                    table.ForeignKey(
                        name: "FK_standard_cost_versions_items_tenant_id_item_id",
                        columns: x => new { x.tenant_id, x.item_id },
                        principalSchema: "catalog",
                        principalTable: "items",
                        principalColumns: new[] { "tenant_id", "item_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_standard_cost_versions_journal_entries_tenant_id_legal_enti~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.revaluation_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_standard_cost_versions_legal_entities_tenant_id_legal_entit~",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_items_costing_method",
                schema: "catalog",
                table: "items",
                sql: "costing_method IN ('MOVING_AVERAGE', 'FIFO', 'STANDARD') AND (item_kind = 'STOCKED_GOOD' OR costing_method = 'MOVING_AVERAGE')");

            migrationBuilder.CreateIndex(
                name: "IX_standard_cost_versions_tenant_id_item_id",
                schema: "inventory",
                table: "standard_cost_versions",
                columns: new[] { "tenant_id", "item_id" });

            migrationBuilder.CreateIndex(
                name: "IX_standard_cost_versions_tenant_id_legal_entity_id_revaluatio~",
                schema: "inventory",
                table: "standard_cost_versions",
                columns: new[] { "tenant_id", "legal_entity_id", "revaluation_journal_id" });

            migrationBuilder.CreateIndex(
                name: "ux_standard_cost_item_date",
                schema: "inventory",
                table: "standard_cost_versions",
                columns: new[] { "tenant_id", "legal_entity_id", "item_id", "effective_from" },
                unique: true);
            migrationBuilder.Sql("""
                ALTER TABLE inventory.standard_cost_versions ENABLE ROW LEVEL SECURITY;
                ALTER TABLE inventory.standard_cost_versions FORCE ROW LEVEL SECURITY;
                GRANT SELECT, INSERT ON inventory.standard_cost_versions TO athera_app;
                GRANT UPDATE (status, approved_by_user_id, approved_at_utc, revaluation_journal_id, variance_department_id)
                    ON inventory.standard_cost_versions TO athera_app;
                CREATE POLICY p_standard_cost_read ON inventory.standard_cost_versions FOR SELECT TO athera_app
                    USING (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_standard_cost_insert ON inventory.standard_cost_versions FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status = 'DRAFT');
                CREATE POLICY p_standard_cost_approve ON inventory.standard_cost_versions FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id() AND status = 'DRAFT')
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status = 'APPROVED');
                CREATE POLICY p_standard_cost_migrator ON inventory.standard_cost_versions TO athera_migrator
                    USING (true) WITH CHECK (true);
                CREATE FUNCTION inventory.protect_standard_cost_version() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'DELETE' OR OLD.status = 'APPROVED' OR NEW.status <> 'APPROVED'
                        OR NEW.tenant_id <> OLD.tenant_id OR NEW.legal_entity_id <> OLD.legal_entity_id
                        OR NEW.standard_cost_version_id <> OLD.standard_cost_version_id OR NEW.item_id <> OLD.item_id
                        OR NEW.effective_from <> OLD.effective_from OR NEW.standard_unit_cost <> OLD.standard_unit_cost
                        OR NEW.evidence_reference <> OLD.evidence_reference OR NEW.prepared_by_user_id <> OLD.prepared_by_user_id
                        OR NEW.prepared_at_utc <> OLD.prepared_at_utc THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'A standard cost draft permits only a one-time approval.';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER trg_standard_cost_version_immutable BEFORE UPDATE OR DELETE ON inventory.standard_cost_versions
                    FOR EACH ROW EXECUTE FUNCTION inventory.protect_standard_cost_version();
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_gl_period_close_tasks_code",
                schema: "gl",
                table: "period_close_tasks");

            migrationBuilder.AddCheckConstraint(
                name: "ck_gl_period_close_tasks_code",
                schema: "gl",
                table: "period_close_tasks",
                sql: "task_code IN ('DISPATCHED_UNINVOICED_REVIEWED', 'STANDARD_COST_VARIANCE_REVIEWED')");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_standard_cost_versions_tenant_id_legal_entity_id_standard_c~",
                schema: "inventory",
                table: "standard_cost_versions",
                columns: new[] { "tenant_id", "legal_entity_id", "standard_cost_version_id" });

            migrationBuilder.CreateTable(
                name: "landed_cost_vouchers",
                schema: "inventory",
                columns: table => new
                {
                    voucher_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_bill_id = table.Column<Guid>(type: "uuid", nullable: false),
                    corrects_voucher_id = table.Column<Guid>(type: "uuid", nullable: true),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    basis = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    evidence = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prepared_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    journal_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_landed_cost_vouchers", x => x.voucher_id);
                    table.UniqueConstraint("AK_landed_cost_vouchers_tenant_id_legal_entity_id_voucher_id", x => new { x.tenant_id, x.legal_entity_id, x.voucher_id });
                    table.CheckConstraint("ck_landed_cost_voucher_approval", "(status = 'DRAFT' AND journal_id IS NULL AND approved_by_user_id IS NULL AND approved_at_utc IS NULL) OR (status = 'POSTED' AND journal_id IS NOT NULL AND approved_by_user_id IS NOT NULL AND approved_by_user_id <> prepared_by_user_id AND approved_at_utc IS NOT NULL)");
                    table.CheckConstraint("ck_landed_cost_voucher_basis", "basis IN ('QUANTITY', 'VALUE', 'WEIGHT') AND ((corrects_voucher_id IS NULL AND amount > 0) OR (corrects_voucher_id IS NOT NULL AND amount < 0))");
                    table.ForeignKey(
                        name: "FK_landed_cost_vouchers_journal_entries_tenant_id_legal_entity~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_landed_cost_vouchers_landed_cost_vouchers_tenant_id_legal_e~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.corrects_voucher_id },
                        principalSchema: "inventory",
                        principalTable: "landed_cost_vouchers",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "voucher_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_landed_cost_vouchers_supplier_bills_tenant_id_legal_entity_~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.source_bill_id },
                        principalSchema: "ap",
                        principalTable: "supplier_bills",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "supplier_bill_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "standard_cost_transit_adjustments",
                schema: "inventory",
                columns: table => new
                {
                    adjustment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transfer_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    value_delta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_standard_cost_transit_adjustments", x => x.adjustment_id);
                    table.CheckConstraint("ck_standard_transit_adjustment_value", "value_delta <> 0");
                    table.ForeignKey(
                        name: "FK_standard_cost_transit_adjustments_inventory_transfer_orders~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.transfer_order_id },
                        principalSchema: "inventory",
                        principalTable: "inventory_transfer_orders",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "transfer_order_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_standard_cost_transit_adjustments_standard_cost_versions_te~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.version_id },
                        principalSchema: "inventory",
                        principalTable: "standard_cost_versions",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "standard_cost_version_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "landed_cost_voucher_lines",
                schema: "inventory",
                columns: table => new
                {
                    line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    voucher_id = table.Column<Guid>(type: "uuid", nullable: false),
                    receipt_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    verified_weight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    on_hand_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    in_transit_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    expense_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    standard_variance_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_landed_cost_voucher_lines", x => x.line_id);
                    table.UniqueConstraint("AK_landed_cost_voucher_lines_tenant_id_legal_entity_id_line_id", x => new { x.tenant_id, x.legal_entity_id, x.line_id });
                    table.CheckConstraint("ck_landed_cost_line_amounts", "(on_hand_amount IS NULL AND in_transit_amount IS NULL AND expense_amount IS NULL AND standard_variance_amount IS NULL) OR (on_hand_amount IS NOT NULL AND on_hand_amount >= 0 AND in_transit_amount IS NOT NULL AND in_transit_amount >= 0 AND expense_amount IS NOT NULL AND expense_amount >= 0 AND standard_variance_amount IS NOT NULL AND standard_variance_amount >= 0) OR (on_hand_amount <= 0 AND in_transit_amount <= 0 AND expense_amount <= 0 AND standard_variance_amount <= 0 AND on_hand_amount IS NOT NULL AND in_transit_amount IS NOT NULL AND expense_amount IS NOT NULL AND standard_variance_amount IS NOT NULL)");
                    table.CheckConstraint("ck_landed_cost_verified_weight", "verified_weight IS NULL OR verified_weight > 0");
                    table.ForeignKey(
                        name: "FK_landed_cost_voucher_lines_landed_cost_vouchers_tenant_id_le~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.voucher_id },
                        principalSchema: "inventory",
                        principalTable: "landed_cost_vouchers",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "voucher_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_landed_cost_voucher_lines_valued_acceptance_lines_tenant_id~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.receipt_line_id },
                        principalSchema: "procurement",
                        principalTable: "valued_acceptance_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "valued_acceptance_line_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "landed_cost_transit_fragments",
                schema: "inventory",
                columns: table => new
                {
                    fragment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    voucher_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transfer_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dispatch_activity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    value_delta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_landed_cost_transit_fragments", x => x.fragment_id);
                    table.CheckConstraint("ck_landed_cost_transit_value", "value_delta <> 0");
                    table.ForeignKey(
                        name: "FK_landed_cost_transit_fragments_cost_layer_activity_tenant_id~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.dispatch_activity_id },
                        principalSchema: "inventory",
                        principalTable: "cost_layer_activity",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "activity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_landed_cost_transit_fragments_inventory_transfer_orders_ten~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.transfer_order_id },
                        principalSchema: "inventory",
                        principalTable: "inventory_transfer_orders",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "transfer_order_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_landed_cost_transit_fragments_landed_cost_voucher_lines_ten~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.voucher_line_id },
                        principalSchema: "inventory",
                        principalTable: "landed_cost_voucher_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "line_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_landed_cost_transit_fragments_tenant_id_legal_entity_id_dis~",
                schema: "inventory",
                table: "landed_cost_transit_fragments",
                columns: new[] { "tenant_id", "legal_entity_id", "dispatch_activity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_landed_cost_transit_fragments_tenant_id_legal_entity_id_tra~",
                schema: "inventory",
                table: "landed_cost_transit_fragments",
                columns: new[] { "tenant_id", "legal_entity_id", "transfer_order_id" });

            migrationBuilder.CreateIndex(
                name: "IX_landed_cost_transit_fragments_tenant_id_legal_entity_id_vou~",
                schema: "inventory",
                table: "landed_cost_transit_fragments",
                columns: new[] { "tenant_id", "legal_entity_id", "voucher_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_landed_cost_transit_fragments_voucher_line_id_dispatch_acti~",
                schema: "inventory",
                table: "landed_cost_transit_fragments",
                columns: new[] { "voucher_line_id", "dispatch_activity_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_landed_cost_voucher_lines_tenant_id_legal_entity_id_receipt~",
                schema: "inventory",
                table: "landed_cost_voucher_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "receipt_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_landed_cost_voucher_lines_tenant_id_legal_entity_id_voucher~",
                schema: "inventory",
                table: "landed_cost_voucher_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "voucher_id", "receipt_line_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_landed_cost_vouchers_tenant_id_legal_entity_id_journal_id",
                schema: "inventory",
                table: "landed_cost_vouchers",
                columns: new[] { "tenant_id", "legal_entity_id", "journal_id" });

            migrationBuilder.CreateIndex(
                name: "ux_landed_cost_correction",
                schema: "inventory",
                table: "landed_cost_vouchers",
                columns: new[] { "tenant_id", "legal_entity_id", "corrects_voucher_id" },
                unique: true,
                filter: "corrects_voucher_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_landed_cost_source",
                schema: "inventory",
                table: "landed_cost_vouchers",
                columns: new[] { "tenant_id", "legal_entity_id", "source_bill_id" },
                unique: true,
                filter: "corrects_voucher_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_standard_cost_transit_adjustments_tenant_id_legal_entity_i~1",
                schema: "inventory",
                table: "standard_cost_transit_adjustments",
                columns: new[] { "tenant_id", "legal_entity_id", "version_id", "transfer_order_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_standard_cost_transit_adjustments_tenant_id_legal_entity_id~",
                schema: "inventory",
                table: "standard_cost_transit_adjustments",
                columns: new[] { "tenant_id", "legal_entity_id", "transfer_order_id" });

            migrationBuilder.Sql("""
                DO $$ DECLARE name text;
                BEGIN
                    FOREACH name IN ARRAY ARRAY['standard_cost_transit_adjustments', 'landed_cost_vouchers',
                                               'landed_cost_voucher_lines', 'landed_cost_transit_fragments']
                    LOOP
                        EXECUTE format('ALTER TABLE inventory.%I ENABLE ROW LEVEL SECURITY', name);
                        EXECUTE format('ALTER TABLE inventory.%I FORCE ROW LEVEL SECURITY', name);
                        EXECUTE format('GRANT SELECT, INSERT ON inventory.%I TO athera_app', name);
                        EXECUTE format('CREATE POLICY p_cost_read ON inventory.%I FOR SELECT TO athera_app
                            USING (tenant_id = platform.current_tenant_id())', name);
                        EXECUTE format('CREATE POLICY p_cost_migrator ON inventory.%I TO athera_migrator
                            USING (true) WITH CHECK (true)', name);
                    END LOOP;
                END $$;

                CREATE POLICY p_cost_insert ON inventory.standard_cost_transit_adjustments FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_cost_insert ON inventory.landed_cost_transit_fragments FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY p_cost_insert ON inventory.landed_cost_vouchers FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status = 'DRAFT');
                CREATE POLICY p_cost_insert ON inventory.landed_cost_voucher_lines FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND on_hand_amount IS NULL AND EXISTS (
                        SELECT 1 FROM inventory.landed_cost_vouchers v WHERE v.tenant_id = landed_cost_voucher_lines.tenant_id
                            AND v.legal_entity_id = landed_cost_voucher_lines.legal_entity_id
                            AND v.voucher_id = landed_cost_voucher_lines.voucher_id AND v.status = 'DRAFT'));
                GRANT UPDATE (status, journal_id, approved_by_user_id, approved_at_utc) ON inventory.landed_cost_vouchers TO athera_app;
                GRANT UPDATE (on_hand_amount, in_transit_amount, expense_amount, standard_variance_amount)
                    ON inventory.landed_cost_voucher_lines TO athera_app;
                CREATE POLICY p_cost_approve ON inventory.landed_cost_vouchers FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id())
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status = 'POSTED');
                CREATE POLICY p_cost_allocate ON inventory.landed_cost_voucher_lines FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id() AND on_hand_amount IS NULL)
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND on_hand_amount IS NOT NULL);

                CREATE FUNCTION inventory.protect_landed_voucher() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP <> 'UPDATE' OR OLD.status <> 'DRAFT' OR NEW.status <> 'POSTED' OR
                        (to_jsonb(OLD) - ARRAY['status','journal_id','approved_by_user_id','approved_at_utc']) IS DISTINCT FROM
                        (to_jsonb(NEW) - ARRAY['status','journal_id','approved_by_user_id','approved_at_utc']) THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'A landed cost draft permits only a one-time approval.';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER trg_landed_voucher_immutable BEFORE UPDATE OR DELETE ON inventory.landed_cost_vouchers
                    FOR EACH ROW EXECUTE FUNCTION inventory.protect_landed_voucher();

                CREATE FUNCTION inventory.protect_landed_line() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP <> 'UPDATE' OR OLD.on_hand_amount IS NOT NULL OR NEW.on_hand_amount IS NULL OR
                        (to_jsonb(OLD) - ARRAY['on_hand_amount','in_transit_amount','expense_amount','standard_variance_amount']) IS DISTINCT FROM
                        (to_jsonb(NEW) - ARRAY['on_hand_amount','in_transit_amount','expense_amount','standard_variance_amount']) THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'A landed cost line permits only a one-time allocation.';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER trg_landed_line_immutable BEFORE UPDATE OR DELETE ON inventory.landed_cost_voucher_lines
                    FOR EACH ROW EXECUTE FUNCTION inventory.protect_landed_line();

                CREATE FUNCTION inventory.protect_transit_cost() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Posted transit adjustments are immutable.';
                END $$;
                CREATE TRIGGER trg_landed_transit_immutable BEFORE UPDATE OR DELETE ON inventory.landed_cost_transit_fragments
                    FOR EACH ROW EXECUTE FUNCTION inventory.protect_transit_cost();
                CREATE TRIGGER trg_standard_transit_immutable BEFORE UPDATE OR DELETE ON inventory.standard_cost_transit_adjustments
                    FOR EACH ROW EXECUTE FUNCTION inventory.protect_transit_cost();

                CREATE FUNCTION inventory.check_landed_voucher_total() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NEW.status = 'POSTED' AND NOT EXISTS (
                        SELECT 1 FROM inventory.landed_cost_voucher_lines line
                        WHERE line.tenant_id = NEW.tenant_id AND line.legal_entity_id = NEW.legal_entity_id
                            AND line.voucher_id = NEW.voucher_id
                        GROUP BY line.voucher_id
                        HAVING count(*) = count(line.on_hand_amount)
                            AND sum(line.on_hand_amount + line.in_transit_amount + line.expense_amount + line.standard_variance_amount) = NEW.amount
                    ) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Landed cost allocations must reconcile to the source amount.';
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE CONSTRAINT TRIGGER trg_landed_voucher_total AFTER INSERT OR UPDATE ON inventory.landed_cost_vouchers
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION inventory.check_landed_voucher_total();
                """);

            migrationBuilder.AddColumn<bool>(
                name: "is_standard_cost_variance",
                schema: "gl",
                table: "journal_lines",
                type: "boolean",
                nullable: false,
                defaultValue: false);
            ReplaceAcceptanceBacking(migrationBuilder, usesStandardCost: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM gl.journal_lines WHERE is_standard_cost_variance) THEN
                        RAISE EXCEPTION 'Cannot remove the standard cost variance marker while marked journals exist.';
                    END IF;
                END $$;
                """);
            ReplaceAcceptanceBacking(migrationBuilder, usesStandardCost: false);
            migrationBuilder.DropColumn(
                name: "is_standard_cost_variance",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM inventory.landed_cost_vouchers) OR
                       EXISTS (SELECT 1 FROM inventory.standard_cost_transit_adjustments) THEN
                        RAISE EXCEPTION 'Cannot remove landed cost or standard transit tables while costing records exist.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "landed_cost_transit_fragments",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "standard_cost_transit_adjustments",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "landed_cost_voucher_lines",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "landed_cost_vouchers",
                schema: "inventory");

            migrationBuilder.Sql("""
                DROP FUNCTION inventory.protect_landed_voucher();
                DROP FUNCTION inventory.protect_landed_line();
                DROP FUNCTION inventory.protect_transit_cost();
                DROP FUNCTION inventory.check_landed_voucher_total();
                """);

            migrationBuilder.DropUniqueConstraint(
                name: "AK_standard_cost_versions_tenant_id_legal_entity_id_standard_c~",
                schema: "inventory",
                table: "standard_cost_versions");

            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM gl.period_close_tasks WHERE task_code = 'STANDARD_COST_VARIANCE_REVIEWED') THEN
                        RAISE EXCEPTION 'Cannot remove standard cost review while period close evidence exists.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropCheckConstraint(
                name: "ck_gl_period_close_tasks_code",
                schema: "gl",
                table: "period_close_tasks");

            migrationBuilder.AddCheckConstraint(
                name: "ck_gl_period_close_tasks_code",
                schema: "gl",
                table: "period_close_tasks",
                sql: "task_code IN ('DISPATCHED_UNINVOICED_REVIEWED')");

            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM inventory.standard_cost_versions) OR
                        EXISTS (SELECT 1 FROM catalog.items WHERE costing_method = 'STANDARD') THEN
                        RAISE EXCEPTION 'Cannot remove standard costing while its records exist.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "standard_cost_versions",
                schema: "inventory");

            migrationBuilder.Sql("DROP FUNCTION inventory.protect_standard_cost_version();");

            migrationBuilder.DropCheckConstraint(
                name: "ck_items_costing_method",
                schema: "catalog",
                table: "items");

            migrationBuilder.AddCheckConstraint(
                name: "ck_items_costing_method",
                schema: "catalog",
                table: "items",
                sql: "costing_method IN ('MOVING_AVERAGE', 'FIFO') AND (item_kind = 'STOCKED_GOOD' OR costing_method = 'MOVING_AVERAGE')");
        }

        private static void ReplaceAcceptanceBacking(MigrationBuilder migrationBuilder, bool usesStandardCost)
        {
            const string originalJournalEvidence = "je.total_debit = NEW.total_accepted_amount";
            const string standardJournalEvidence = """
                (
                    (NOT EXISTS (
                        SELECT 1 FROM gl.journal_lines line
                        WHERE line.tenant_id = je.tenant_id AND line.legal_entity_id = je.legal_entity_id
                            AND line.journal_id = je.journal_id AND line.is_standard_cost_variance
                    ) AND je.total_debit = NEW.total_accepted_amount)
                    OR EXISTS (
                        SELECT 1 FROM gl.receipt_accruals accrual
                        JOIN gl.journal_lines line ON line.tenant_id = accrual.tenant_id
                            AND line.legal_entity_id = accrual.legal_entity_id AND line.journal_id = accrual.journal_id
                        WHERE accrual.tenant_id = NEW.tenant_id AND accrual.legal_entity_id = NEW.legal_entity_id
                            AND accrual.receipt_accrual_id = NEW.receipt_accrual_id
                            AND accrual.journal_id = je.journal_id AND accrual.accrued_amount = NEW.total_accepted_amount
                        GROUP BY accrual.inventory_asset_account_id, accrual.grni_account_id
                        HAVING bool_or(line.is_standard_cost_variance)
                            AND bool_and(line.is_standard_cost_variance OR line.account_id IN (accrual.inventory_asset_account_id, accrual.grni_account_id))
                            AND sum(line.credit_amount - line.debit_amount) FILTER (WHERE line.account_id = accrual.grni_account_id) = NEW.total_accepted_amount
                            AND sum(line.debit_amount - line.credit_amount) FILTER (WHERE line.account_id = accrual.inventory_asset_account_id) = (
                                SELECT sum(entry.value_delta) FROM inventory.valuation_entries entry
                                WHERE entry.tenant_id = NEW.tenant_id AND entry.legal_entity_id = NEW.legal_entity_id
                                    AND entry.stock_movement_id = NEW.stock_movement_id AND entry.entry_type = 'RECEIPT_ACCEPTANCE'
                                    AND entry.gl_journal_id = je.journal_id
                            )
                    )
                )
                """;
            var journalEvidence = usesStandardCost ? standardJournalEvidence : originalJournalEvidence;
            migrationBuilder.Sql($$"""
                CREATE OR REPLACE FUNCTION procurement.enforce_valued_acceptance_backing()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                BEGIN
                  IF NOT EXISTS (
                    SELECT 1
                    FROM inventory.stock_movements sm
                    WHERE sm.tenant_id = NEW.tenant_id
                      AND sm.legal_entity_id = NEW.legal_entity_id
                      AND sm.stock_movement_id = NEW.stock_movement_id
                      AND sm.source_document_id = NEW.valued_acceptance_id
                  ) THEN
                    RAISE EXCEPTION 'valued_acceptance_missing_stock_movement: ValuedAcceptance % lacks matching StockMovement %.', NEW.valued_acceptance_id, NEW.stock_movement_id
                      USING ERRCODE = '23514';
                  END IF;

                  IF NOT EXISTS (
                    SELECT 1
                    FROM gl.receipt_accruals ra
                    WHERE ra.tenant_id = NEW.tenant_id
                      AND ra.legal_entity_id = NEW.legal_entity_id
                      AND ra.receipt_accrual_id = NEW.receipt_accrual_id
                      AND ra.valued_acceptance_id = NEW.valued_acceptance_id
                      AND ra.journal_id = NEW.gl_journal_id
                  ) THEN
                    RAISE EXCEPTION 'valued_acceptance_missing_grni_accrual: ValuedAcceptance % lacks matching ReceiptAccrual %.', NEW.valued_acceptance_id, NEW.receipt_accrual_id
                      USING ERRCODE = '23514';
                  END IF;

                  IF NOT EXISTS (
                    SELECT 1
                    FROM gl.journal_entries je
                    WHERE je.tenant_id = NEW.tenant_id
                      AND je.legal_entity_id = NEW.legal_entity_id
                      AND je.journal_id = NEW.gl_journal_id
                      AND je.entry_kind = 'STANDARD'
                      AND je.total_debit = je.total_credit
                      AND {{journalEvidence}}
                  ) THEN
                    RAISE EXCEPTION 'valued_acceptance_missing_posted_journal: ValuedAcceptance % lacks matching balanced GL Journal %.', NEW.valued_acceptance_id, NEW.gl_journal_id
                      USING ERRCODE = '23514';
                  END IF;

                  IF NOT EXISTS (
                    SELECT 1
                    FROM procurement.goods_receipts gr
                    WHERE gr.tenant_id = NEW.tenant_id
                      AND gr.legal_entity_id = NEW.legal_entity_id
                      AND gr.goods_receipt_id = NEW.goods_receipt_id
                      AND gr.has_financial_posting = true
                      AND gr.total_valued_accepted_base_quantity > 0
                  ) THEN
                    RAISE EXCEPTION 'valued_acceptance_missing_receipt_projection: GoodsReceipt % missing valued posting projection.', NEW.goods_receipt_id
                      USING ERRCODE = '23514';
                  END IF;

                  RETURN NULL;
                END;
                $$;
                """);
        }
    }
}
