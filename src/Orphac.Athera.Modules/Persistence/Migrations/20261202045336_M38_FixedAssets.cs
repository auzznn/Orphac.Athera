using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M38_FixedAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "fixed_assets");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_journal_lines_tenant_id_legal_entity_id_journal_id_line_id",
                schema: "gl",
                table: "journal_lines",
                columns: new[] { "tenant_id", "legal_entity_id", "journal_id", "line_id" });

            migrationBuilder.CreateTable(
                name: "asset_classes",
                schema: "fixed_assets",
                columns: table => new
                {
                    class_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    default_life_months = table.Column<int>(type: "integer", nullable: false),
                    cost_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    accumulated_depreciation_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    depreciation_expense_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    accumulated_impairment_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    impairment_expense_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disposal_clearing_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disposal_gain_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disposal_loss_account_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_classes", x => x.class_id);
                    table.UniqueConstraint("AK_asset_classes_tenant_id_legal_entity_id_class_id", x => new { x.tenant_id, x.legal_entity_id, x.class_id });
                    table.CheckConstraint("ck_fa_class_life", "default_life_months BETWEEN 2 AND 1200");
                    table.ForeignKey(
                        name: "FK_asset_classes_accounts_tenant_id_legal_entity_id_accumulate~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.accumulated_depreciation_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_classes_accounts_tenant_id_legal_entity_id_accumulat~1",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.accumulated_impairment_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_classes_accounts_tenant_id_legal_entity_id_cost_accou~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.cost_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_classes_accounts_tenant_id_legal_entity_id_depreciati~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.depreciation_expense_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_classes_accounts_tenant_id_legal_entity_id_disposal_c~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.disposal_clearing_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_classes_accounts_tenant_id_legal_entity_id_disposal_g~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.disposal_gain_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_classes_accounts_tenant_id_legal_entity_id_disposal_l~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.disposal_loss_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_classes_accounts_tenant_id_legal_entity_id_impairment~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.impairment_expense_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_classes_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "policies",
                schema: "fixed_assets",
                columns: table => new
                {
                    policy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    minimum_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    minimum_life_months = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_policies", x => x.policy_id);
                    table.UniqueConstraint("AK_policies_tenant_id_legal_entity_id_policy_id", x => new { x.tenant_id, x.legal_entity_id, x.policy_id });
                    table.CheckConstraint("ck_fa_policy_limits", "minimum_cost > 0 AND minimum_life_months BETWEEN 1 AND 1199");
                    table.ForeignKey(
                        name: "FK_policies_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assets",
                schema: "fixed_assets",
                columns: table => new
                {
                    asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    class_id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_journal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_bill_id = table.Column<Guid>(type: "uuid", nullable: true),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    currency_code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ready_on = table.Column<DateOnly>(type: "date", nullable: false),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    life_months = table.Column<int>(type: "integer", nullable: false),
                    cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prepared_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    decision_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decision_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    capitalization_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reversal_journal_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assets", x => new { x.tenant_id, x.legal_entity_id, x.asset_id });
                    table.CheckConstraint("ck_fa_asset_cost", "cost > 0 AND life_months BETWEEN 2 AND 1200 AND posting_date >= ready_on");
                    table.CheckConstraint("ck_fa_asset_decision", "(status = 'DRAFT' AND decision_by_user_id IS NULL AND decision_at_utc IS NULL AND capitalization_journal_id IS NULL AND reversal_journal_id IS NULL)\nOR (status = 'CANCELLED' AND decision_by_user_id IS NOT NULL AND decision_at_utc IS NOT NULL AND capitalization_journal_id IS NULL AND reversal_journal_id IS NULL)\nOR (status IN ('POSTED', 'REVERSED') AND decision_by_user_id IS NOT NULL AND decision_by_user_id <> prepared_by_user_id AND decision_at_utc IS NOT NULL\n    AND capitalization_journal_id IS NOT NULL AND ((status = 'REVERSED') = (reversal_journal_id IS NOT NULL)))");
                    table.ForeignKey(
                        name: "FK_assets_asset_classes_tenant_id_legal_entity_id_class_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.class_id },
                        principalSchema: "fixed_assets",
                        principalTable: "asset_classes",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "class_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_dimension_values_tenant_id_department_id",
                        columns: x => new { x.tenant_id, x.department_id },
                        principalSchema: "gl",
                        principalTable: "dimension_values",
                        principalColumns: new[] { "tenant_id", "dimension_value_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_journal_entries_tenant_id_legal_entity_id_capitaliza~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.capitalization_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_journal_entries_tenant_id_legal_entity_id_reversal_j~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.reversal_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_journal_entries_tenant_id_legal_entity_id_source_jou~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.source_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_journal_lines_tenant_id_legal_entity_id_source_journ~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.source_journal_id, x.source_line_id },
                        principalSchema: "gl",
                        principalTable: "journal_lines",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id", "line_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_policies_tenant_id_legal_entity_id_policy_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.policy_id },
                        principalSchema: "fixed_assets",
                        principalTable: "policies",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "policy_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_supplier_bills_tenant_id_legal_entity_id_source_bill~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.source_bill_id },
                        principalSchema: "ap",
                        principalTable: "supplier_bills",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "supplier_bill_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fiscal_rows",
                schema: "fixed_assets",
                columns: table => new
                {
                    fiscal_row_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_year = table.Column<int>(type: "integer", nullable: false),
                    group_code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    annual_rate_percent = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    evidence_reference = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    recorded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recorded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_rows", x => x.fiscal_row_id);
                    table.CheckConstraint("ck_fa_fiscal_values", "fiscal_year BETWEEN 1900 AND 9999 AND annual_rate_percent BETWEEN 0 AND 100 AND amount >= 0");
                    table.ForeignKey(
                        name: "FK_fiscal_rows_assets_tenant_id_legal_entity_id_asset_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.asset_id },
                        principalSchema: "fixed_assets",
                        principalTable: "assets",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "asset_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fiscal_rows_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "postings",
                schema: "fixed_assets",
                columns: table => new
                {
                    posting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    asset_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reverses_posting_id = table.Column<Guid>(type: "uuid", nullable: true),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    input_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    impact_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    asset_count = table.Column<int>(type: "integer", nullable: false),
                    plan_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prepared_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    decision_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decision_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    journal_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_postings", x => new { x.tenant_id, x.legal_entity_id, x.posting_id });
                    table.CheckConstraint("ck_fa_post_decision", "(status = 'DRAFT' AND decision_by_user_id IS NULL AND decision_at_utc IS NULL AND journal_id IS NULL)\nOR (status = 'CANCELLED' AND decision_by_user_id IS NOT NULL AND decision_at_utc IS NOT NULL AND journal_id IS NULL)\nOR (status = 'POSTED' AND decision_by_user_id IS NOT NULL AND decision_by_user_id <> prepared_by_user_id AND decision_at_utc IS NOT NULL)");
                    table.CheckConstraint("ck_fa_post_kind", "(kind = 'DEPRECIATE' AND asset_id IS NULL AND reverses_posting_id IS NULL AND input_amount = 0)\nOR (kind IN ('IMPAIR', 'DISPOSE') AND asset_id IS NOT NULL AND reverses_posting_id IS NULL AND input_amount >= 0)\nOR (kind = 'REVERSE' AND ((asset_id IS NULL) <> (reverses_posting_id IS NULL)) AND input_amount = 0)");
                    table.CheckConstraint("ck_fa_post_plan", "asset_count > 0 AND length(plan_hash) = 64");
                    table.ForeignKey(
                        name: "FK_postings_assets_tenant_id_legal_entity_id_asset_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.asset_id },
                        principalSchema: "fixed_assets",
                        principalTable: "assets",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "asset_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_postings_financial_periods_tenant_id_legal_entity_id_period~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.period_id },
                        principalSchema: "gl",
                        principalTable: "financial_periods",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "period_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_postings_journal_entries_tenant_id_legal_entity_id_journal_~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_postings_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_postings_postings_tenant_id_legal_entity_id_reverses_postin~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.reverses_posting_id },
                        principalSchema: "fixed_assets",
                        principalTable: "postings",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "posting_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "movements",
                schema: "fixed_assets",
                columns: table => new
                {
                    movement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    posting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    depreciation_delta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    impairment_delta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    disposal_delta = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movements", x => x.movement_id);
                    table.CheckConstraint("ck_fa_move_sequence", "sequence > 0");
                    table.ForeignKey(
                        name: "FK_movements_assets_tenant_id_legal_entity_id_asset_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.asset_id },
                        principalSchema: "fixed_assets",
                        principalTable: "assets",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "asset_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movements_legal_entities_tenant_id_legal_entity_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movements_postings_tenant_id_legal_entity_id_posting_id",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.posting_id },
                        principalSchema: "fixed_assets",
                        principalTable: "postings",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "posting_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_gl_fixed_asset_account_type",
                schema: "gl",
                table: "accounts",
                sql: "account_category NOT IN ('FIXED_ASSET_CONTROL', 'FIXED_ASSET_CONTRA') OR (account_type = 'ASSET' AND is_control_account AND NOT revalue_at_period_end AND ((account_category = 'FIXED_ASSET_CONTRA' AND normal_balance = 'CREDIT') OR (account_category = 'FIXED_ASSET_CONTROL' AND normal_balance = 'DEBIT')))");

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_accumulated_depreci~",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "accumulated_depreciation_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_accumulated_impairm~",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "accumulated_impairment_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_code",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_cost_account_id",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "cost_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_depreciation_expens~",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "depreciation_expense_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_disposal_clearing_a~",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "disposal_clearing_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_disposal_gain_accou~",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "disposal_gain_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_disposal_loss_accou~",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "disposal_loss_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_asset_classes_tenant_id_legal_entity_id_impairment_expense_~",
                schema: "fixed_assets",
                table: "asset_classes",
                columns: new[] { "tenant_id", "legal_entity_id", "impairment_expense_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_department_id",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "department_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_capitalization_journal_id",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "capitalization_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_class_id",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "class_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_code",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "code" },
                unique: true,
                filter: "status <> 'CANCELLED'");

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_policy_id",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "policy_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_reversal_journal_id",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "reversal_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_source_bill_id",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "source_bill_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_source_journal_id",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "source_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_source_journal_id_source_l~",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "source_journal_id", "source_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_assets_tenant_id_legal_entity_id_source_line_id",
                schema: "fixed_assets",
                table: "assets",
                columns: new[] { "tenant_id", "legal_entity_id", "source_line_id" },
                unique: true,
                filter: "status IN ('DRAFT', 'POSTED')");

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_rows_tenant_id_legal_entity_id_asset_id_fiscal_year",
                schema: "fixed_assets",
                table: "fiscal_rows",
                columns: new[] { "tenant_id", "legal_entity_id", "asset_id", "fiscal_year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_movements_tenant_id_legal_entity_id_asset_id_sequence",
                schema: "fixed_assets",
                table: "movements",
                columns: new[] { "tenant_id", "legal_entity_id", "asset_id", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_movements_tenant_id_legal_entity_id_posting_id_asset_id",
                schema: "fixed_assets",
                table: "movements",
                columns: new[] { "tenant_id", "legal_entity_id", "posting_id", "asset_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_policies_tenant_id_legal_entity_id_effective_from",
                schema: "fixed_assets",
                table: "policies",
                columns: new[] { "tenant_id", "legal_entity_id", "effective_from" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_postings_tenant_id_legal_entity_id_asset_id",
                schema: "fixed_assets",
                table: "postings",
                columns: new[] { "tenant_id", "legal_entity_id", "asset_id" });

            migrationBuilder.CreateIndex(
                name: "IX_postings_tenant_id_legal_entity_id_journal_id",
                schema: "fixed_assets",
                table: "postings",
                columns: new[] { "tenant_id", "legal_entity_id", "journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_postings_tenant_id_legal_entity_id_period_id_kind_status",
                schema: "fixed_assets",
                table: "postings",
                columns: new[] { "tenant_id", "legal_entity_id", "period_id", "kind", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_postings_tenant_id_legal_entity_id_reverses_posting_id",
                schema: "fixed_assets",
                table: "postings",
                columns: new[] { "tenant_id", "legal_entity_id", "reverses_posting_id" },
                unique: true,
                filter: "status = 'POSTED' AND reverses_posting_id IS NOT NULL");
            migrationBuilder.Sql("""
                REVOKE ALL ON SCHEMA fixed_assets FROM PUBLIC;
                GRANT USAGE ON SCHEMA fixed_assets TO athera_app;

                DO $$
                DECLARE relation_name text;
                BEGIN
                    FOREACH relation_name IN ARRAY ARRAY['policies','asset_classes','assets','postings','movements','fiscal_rows']
                    LOOP
                        EXECUTE format('ALTER TABLE fixed_assets.%I ENABLE ROW LEVEL SECURITY', relation_name);
                        EXECUTE format('ALTER TABLE fixed_assets.%I FORCE ROW LEVEL SECURITY', relation_name);
                        EXECUTE format('REVOKE ALL ON fixed_assets.%I FROM PUBLIC, athera_app', relation_name);
                        EXECUTE format('GRANT SELECT, INSERT ON fixed_assets.%I TO athera_app', relation_name);
                        EXECUTE format('CREATE POLICY p_fixed_asset_read ON fixed_assets.%I FOR SELECT TO athera_app
                            USING (tenant_id = platform.current_tenant_id())', relation_name);
                        EXECUTE format('CREATE POLICY p_fixed_asset_migrator ON fixed_assets.%I TO athera_migrator
                            USING (true) WITH CHECK (true)', relation_name);
                    END LOOP;
                    FOREACH relation_name IN ARRAY ARRAY['policies','asset_classes','movements','fiscal_rows']
                    LOOP
                        EXECUTE format('CREATE POLICY p_fixed_asset_insert ON fixed_assets.%I FOR INSERT TO athera_app
                            WITH CHECK (tenant_id = platform.current_tenant_id())', relation_name);
                    END LOOP;
                END $$;

                CREATE POLICY p_fa_asset_insert ON fixed_assets.assets FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status = 'DRAFT');
                CREATE POLICY p_fa_post_insert ON fixed_assets.postings FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status = 'DRAFT');
                CREATE POLICY p_fa_asset_decide ON fixed_assets.assets FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id() AND status IN ('DRAFT','POSTED'))
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status IN ('POSTED','CANCELLED','REVERSED'));
                CREATE POLICY p_fa_post_decide ON fixed_assets.postings FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id() AND status = 'DRAFT')
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND status IN ('POSTED','CANCELLED'));

                GRANT UPDATE (status, decision_by_user_id, decision_at_utc, capitalization_journal_id, reversal_journal_id)
                    ON fixed_assets.assets TO athera_app;
                GRANT UPDATE (status, decision_by_user_id, decision_at_utc, journal_id)
                    ON fixed_assets.postings TO athera_app;

                CREATE FUNCTION fixed_assets.protect_asset_request() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Fixed asset requests retain their history.';
                    END IF;
                    IF (to_jsonb(NEW) - ARRAY['status','decision_by_user_id','decision_at_utc','capitalization_journal_id','reversal_journal_id'])
                        IS DISTINCT FROM (to_jsonb(OLD) - ARRAY['status','decision_by_user_id','decision_at_utc','capitalization_journal_id','reversal_journal_id']) THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Prepared assets cannot be edited.';
                    END IF;
                    IF OLD.status = 'DRAFT' AND NEW.status IN ('POSTED','CANCELLED') THEN
                        RETURN NEW;
                    END IF;
                    IF OLD.status = 'POSTED' AND NEW.status = 'REVERSED'
                        AND NEW.decision_by_user_id IS NOT DISTINCT FROM OLD.decision_by_user_id
                        AND NEW.decision_at_utc IS NOT DISTINCT FROM OLD.decision_at_utc
                        AND NEW.capitalization_journal_id = OLD.capitalization_journal_id THEN
                        RETURN NEW;
                    END IF;
                    RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Invalid fixed asset status transition.';
                END $$;
                CREATE TRIGGER tr_fa_asset_immutable BEFORE UPDATE OR DELETE ON fixed_assets.assets
                    FOR EACH ROW EXECUTE FUNCTION fixed_assets.protect_asset_request();

                CREATE FUNCTION fixed_assets.protect_posting_request() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'DELETE' OR OLD.status <> 'DRAFT' OR NEW.status NOT IN ('POSTED','CANCELLED') OR
                        (to_jsonb(NEW) - ARRAY['status','decision_by_user_id','decision_at_utc','journal_id'])
                        IS DISTINCT FROM (to_jsonb(OLD) - ARRAY['status','decision_by_user_id','decision_at_utc','journal_id']) THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Fixed asset postings permit one decision and retain their history.';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER tr_fa_post_immutable BEFORE UPDATE OR DELETE ON fixed_assets.postings
                    FOR EACH ROW EXECUTE FUNCTION fixed_assets.protect_posting_request();

                CREATE FUNCTION fixed_assets.verify_capitalization() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NEW.status NOT IN ('POSTED','REVERSED') THEN
                        RETURN NULL;
                    END IF;
                    IF NOT EXISTS (SELECT 1 FROM gl.journal_entries journal
                        JOIN gl.journal_lines line ON line.tenant_id = journal.tenant_id AND line.legal_entity_id = journal.legal_entity_id
                            AND line.journal_id = journal.journal_id
                        WHERE journal.tenant_id = NEW.tenant_id AND journal.legal_entity_id = NEW.legal_entity_id
                            AND journal.journal_id = NEW.source_journal_id AND journal.currency_code = NEW.currency_code
                            AND line.line_id = NEW.source_line_id AND line.debit_amount = NEW.cost)
                        OR NOT EXISTS (SELECT 1 FROM gl.journal_entries journal
                            WHERE journal.tenant_id = NEW.tenant_id AND journal.legal_entity_id = NEW.legal_entity_id
                                AND journal.journal_id = NEW.capitalization_journal_id AND journal.source_module = 'FIXED_ASSETS'
                                AND journal.source_document_type = 'CAPITALIZE' AND journal.source_document_id = NEW.asset_id::text
                                AND journal.posting_date = NEW.posting_date AND journal.currency_code = NEW.currency_code) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Fixed asset capitalization requires matching acquisition and ledger evidence.';
                    END IF;
                    IF NEW.status = 'REVERSED' AND NOT EXISTS (SELECT 1 FROM gl.journal_entries journal
                        WHERE journal.tenant_id = NEW.tenant_id AND journal.legal_entity_id = NEW.legal_entity_id
                            AND journal.journal_id = NEW.reversal_journal_id AND journal.source_module = 'FIXED_ASSETS'
                            AND journal.reversal_of_journal_id = NEW.capitalization_journal_id
                            AND journal.posting_date = NEW.posting_date) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Fixed asset reversal requires its linked compensation journal.';
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE CONSTRAINT TRIGGER tr_fa_asset_backing AFTER UPDATE ON fixed_assets.assets
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION fixed_assets.verify_capitalization();

                CREATE FUNCTION fixed_assets.verify_posting() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NEW.status <> 'POSTED' THEN
                        RETURN NULL;
                    END IF;
                    IF (SELECT count(*) FROM fixed_assets.movements movement
                        WHERE movement.tenant_id = NEW.tenant_id AND movement.legal_entity_id = NEW.legal_entity_id
                            AND movement.posting_id = NEW.posting_id) <> NEW.asset_count THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Fixed asset posting does not match its movement count.';
                    END IF;
                    IF NEW.journal_id IS NULL THEN
                        IF NEW.kind NOT IN ('DEPRECIATE','REVERSE') OR NEW.impact_amount <> 0 THEN
                            RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'A valued fixed asset posting requires its journal.';
                        END IF;
                    ELSIF NOT EXISTS (SELECT 1 FROM gl.journal_entries journal WHERE journal.tenant_id = NEW.tenant_id
                        AND journal.legal_entity_id = NEW.legal_entity_id AND journal.journal_id = NEW.journal_id
                        AND journal.period_id = NEW.period_id AND journal.posting_date = NEW.posting_date AND journal.source_module = 'FIXED_ASSETS') THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Fixed asset posting journal is not scoped to its period or module.';
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE CONSTRAINT TRIGGER tr_fa_post_backing AFTER UPDATE ON fixed_assets.postings
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION fixed_assets.verify_posting();

                CREATE FUNCTION fixed_assets.verify_movement() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM fixed_assets.postings posting WHERE posting.tenant_id = NEW.tenant_id
                        AND posting.legal_entity_id = NEW.legal_entity_id AND posting.posting_id = NEW.posting_id
                        AND posting.status = 'POSTED' AND posting.asset_count = (SELECT count(*) FROM fixed_assets.movements move
                            WHERE move.tenant_id = NEW.tenant_id AND move.legal_entity_id = NEW.legal_entity_id
                            AND move.posting_id = NEW.posting_id)) THEN
                        RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Asset movements require a matching posted asset request.';
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE CONSTRAINT TRIGGER tr_fa_movement_backing AFTER INSERT ON fixed_assets.movements
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION fixed_assets.verify_movement();

                CREATE FUNCTION fixed_assets.protect_source_reversal() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NEW.reversal_of_journal_id IS NOT NULL THEN
                        PERFORM pg_advisory_xact_lock(hashtext('fixed-assets-source'), hashtext(NEW.reversal_of_journal_id::text));
                        IF EXISTS (SELECT 1 FROM fixed_assets.assets asset WHERE asset.tenant_id = NEW.tenant_id
                            AND asset.legal_entity_id = NEW.legal_entity_id AND asset.source_journal_id = NEW.reversal_of_journal_id
                            AND asset.status = 'POSTED') THEN
                            RAISE EXCEPTION USING ERRCODE = '23514', MESSAGE = 'Reverse the linked fixed asset before reversing its acquisition source.';
                        END IF;
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER tr_fa_source_reversal BEFORE INSERT ON gl.journal_entries
                    FOR EACH ROW WHEN (NEW.reversal_of_journal_id IS NOT NULL) EXECUTE FUNCTION fixed_assets.protect_source_reversal();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM fixed_assets.assets) OR EXISTS (SELECT 1 FROM fixed_assets.asset_classes)
                        OR EXISTS (SELECT 1 FROM fixed_assets.policies)
                        OR EXISTS (SELECT 1 FROM gl.accounts WHERE account_category IN ('FIXED_ASSET_CONTROL','FIXED_ASSET_CONTRA')) THEN
                        RAISE EXCEPTION USING ERRCODE = '55000', MESSAGE = 'Fixed asset history and controls block this downgrade.';
                    END IF;
                END $$;
                DROP TRIGGER tr_fa_source_reversal ON gl.journal_entries;
                """);

            migrationBuilder.DropTable(
                name: "fiscal_rows",
                schema: "fixed_assets");

            migrationBuilder.DropTable(
                name: "movements",
                schema: "fixed_assets");

            migrationBuilder.DropTable(
                name: "postings",
                schema: "fixed_assets");

            migrationBuilder.DropTable(
                name: "assets",
                schema: "fixed_assets");

            migrationBuilder.DropTable(
                name: "asset_classes",
                schema: "fixed_assets");

            migrationBuilder.DropTable(
                name: "policies",
                schema: "fixed_assets");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_journal_lines_tenant_id_legal_entity_id_journal_id_line_id",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_gl_fixed_asset_account_type",
                schema: "gl",
                table: "accounts");
            migrationBuilder.Sql("""
                DROP FUNCTION fixed_assets.protect_source_reversal();
                DROP FUNCTION fixed_assets.verify_movement();
                DROP FUNCTION fixed_assets.verify_posting();
                DROP FUNCTION fixed_assets.verify_capitalization();
                DROP FUNCTION fixed_assets.protect_posting_request();
                DROP FUNCTION fixed_assets.protect_asset_request();
                DROP SCHEMA fixed_assets;
                """);
        }
    }
}
