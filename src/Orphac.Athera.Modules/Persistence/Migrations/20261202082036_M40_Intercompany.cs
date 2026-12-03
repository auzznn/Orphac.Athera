using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M40_Intercompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "intercompany");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_sales_order_revisions_tenant_id_legal_entity_id_sales_order~",
                schema: "sales",
                table: "sales_order_revisions",
                columns: new[] { "tenant_id", "legal_entity_id", "sales_order_id", "revision_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_purchase_order_revisions_tenant_id_legal_entity_id_purchase~",
                schema: "procurement",
                table: "purchase_order_revisions",
                columns: new[] { "tenant_id", "legal_entity_id", "purchase_order_id", "revision_id" });

            migrationBuilder.CreateTable(
                name: "entity_hierarchy",
                schema: "intercompany",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    child_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parent_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_entity_hierarchy", x => new { x.tenant_id, x.child_entity_id });
                    table.CheckConstraint("ck_ic_distinct_hierarchy", "child_entity_id <> parent_entity_id");
                    table.ForeignKey(
                        name: "FK_entity_hierarchy_legal_entities_tenant_id_child_entity_id",
                        columns: x => new { x.tenant_id, x.child_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_entity_hierarchy_legal_entities_tenant_id_parent_entity_id",
                        columns: x => new { x.tenant_id, x.parent_entity_id },
                        principalSchema: "platform",
                        principalTable: "legal_entities",
                        principalColumns: new[] { "tenant_id", "legal_entity_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_pairs",
                schema: "intercompany",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    receivable_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payable_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    receivable_offset_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payable_offset_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    due_from_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    due_to_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reverses_request_id = table.Column<Guid>(type: "uuid", nullable: true),
                    posting_date = table.Column<DateOnly>(type: "date", nullable: false),
                    transaction_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    transaction_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    receivable_functional_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    payable_functional_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    receivable_rate = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    payable_rate = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    receivable_rate_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payable_rate_id = table.Column<Guid>(type: "uuid", nullable: true),
                    receivable_department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payable_department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    prepared_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prepared_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    receivable_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payable_journal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    withdrawn_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_pairs", x => new { x.tenant_id, x.request_id });
                    table.CheckConstraint("ck_ic_journal_basis", "receivable_entity_id <> payable_entity_id AND transaction_amount > 0\nAND receivable_rate > 0 AND payable_rate > 0 AND (reverses_request_id IS NULL OR request_id <> reverses_request_id)");
                    table.CheckConstraint("ck_ic_journal_decision", "(approved_by_user_id IS NULL AND approved_at_utc IS NULL AND receivable_journal_id IS NULL AND payable_journal_id IS NULL)\nOR (approved_by_user_id IS NOT NULL AND approved_by_user_id <> prepared_by_user_id\n    AND approved_at_utc IS NOT NULL AND receivable_journal_id IS NOT NULL AND payable_journal_id IS NOT NULL AND withdrawn_at_utc IS NULL)");
                    table.ForeignKey(
                        name: "FK_journal_pairs_accounts_tenant_id_payable_entity_id_due_to_a~",
                        columns: x => new { x.tenant_id, x.payable_entity_id, x.due_to_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_pairs_accounts_tenant_id_payable_entity_id_payable_~",
                        columns: x => new { x.tenant_id, x.payable_entity_id, x.payable_offset_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_pairs_accounts_tenant_id_receivable_entity_id_due_f~",
                        columns: x => new { x.tenant_id, x.receivable_entity_id, x.due_from_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_pairs_accounts_tenant_id_receivable_entity_id_recei~",
                        columns: x => new { x.tenant_id, x.receivable_entity_id, x.receivable_offset_account_id },
                        principalSchema: "gl",
                        principalTable: "accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "account_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_pairs_journal_entries_tenant_id_payable_entity_id_p~",
                        columns: x => new { x.tenant_id, x.payable_entity_id, x.payable_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_pairs_journal_entries_tenant_id_receivable_entity_i~",
                        columns: x => new { x.tenant_id, x.receivable_entity_id, x.receivable_journal_id },
                        principalSchema: "gl",
                        principalTable: "journal_entries",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "journal_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_pairs_journal_pairs_tenant_id_reverses_request_id",
                        columns: x => new { x.tenant_id, x.reverses_request_id },
                        principalSchema: "intercompany",
                        principalTable: "journal_pairs",
                        principalColumns: new[] { "tenant_id", "request_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_pairs",
                schema: "intercompany",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pair_id = table.Column<Guid>(type: "uuid", nullable: false),
                    buyer_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seller_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sales_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sales_revision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_pairs", x => new { x.tenant_id, x.pair_id });
                    table.CheckConstraint("ck_ic_distinct_order_entities", "buyer_entity_id <> seller_entity_id");
                    table.ForeignKey(
                        name: "FK_order_pairs_purchase_order_revisions_tenant_id_buyer_entity~",
                        columns: x => new { x.tenant_id, x.buyer_entity_id, x.purchase_order_id, x.purchase_revision_id },
                        principalSchema: "procurement",
                        principalTable: "purchase_order_revisions",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "purchase_order_id", "revision_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_order_pairs_purchase_orders_tenant_id_buyer_entity_id_purch~",
                        columns: x => new { x.tenant_id, x.buyer_entity_id, x.purchase_order_id },
                        principalSchema: "procurement",
                        principalTable: "purchase_orders",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "purchase_order_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_order_pairs_sales_order_revisions_tenant_id_seller_entity_i~",
                        columns: x => new { x.tenant_id, x.seller_entity_id, x.sales_order_id, x.sales_revision_id },
                        principalSchema: "sales",
                        principalTable: "sales_order_revisions",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "sales_order_id", "revision_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_order_pairs_sales_orders_tenant_id_seller_entity_id_sales_o~",
                        columns: x => new { x.tenant_id, x.seller_entity_id, x.sales_order_id },
                        principalSchema: "sales",
                        principalTable: "sales_orders",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "sales_order_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_gl_intercompany_account_type",
                schema: "gl",
                table: "accounts",
                sql: "account_category NOT IN ('INTERCOMPANY_DUE_FROM', 'INTERCOMPANY_DUE_TO') OR\n(is_control_account AND ((account_category = 'INTERCOMPANY_DUE_FROM' AND account_type = 'ASSET' AND normal_balance = 'DEBIT')\nOR (account_category = 'INTERCOMPANY_DUE_TO' AND account_type = 'LIABILITY' AND normal_balance = 'CREDIT')))");

            migrationBuilder.CreateIndex(
                name: "IX_entity_hierarchy_tenant_id_parent_entity_id",
                schema: "intercompany",
                table: "entity_hierarchy",
                columns: new[] { "tenant_id", "parent_entity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_pairs_tenant_id_payable_entity_id_due_to_account_id",
                schema: "intercompany",
                table: "journal_pairs",
                columns: new[] { "tenant_id", "payable_entity_id", "due_to_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_pairs_tenant_id_payable_entity_id_payable_journal_id",
                schema: "intercompany",
                table: "journal_pairs",
                columns: new[] { "tenant_id", "payable_entity_id", "payable_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_pairs_tenant_id_payable_entity_id_payable_offset_ac~",
                schema: "intercompany",
                table: "journal_pairs",
                columns: new[] { "tenant_id", "payable_entity_id", "payable_offset_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_pairs_tenant_id_receivable_entity_id_due_from_accou~",
                schema: "intercompany",
                table: "journal_pairs",
                columns: new[] { "tenant_id", "receivable_entity_id", "due_from_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_pairs_tenant_id_receivable_entity_id_receivable_jou~",
                schema: "intercompany",
                table: "journal_pairs",
                columns: new[] { "tenant_id", "receivable_entity_id", "receivable_journal_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_pairs_tenant_id_receivable_entity_id_receivable_off~",
                schema: "intercompany",
                table: "journal_pairs",
                columns: new[] { "tenant_id", "receivable_entity_id", "receivable_offset_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_pairs_tenant_id_reverses_request_id",
                schema: "intercompany",
                table: "journal_pairs",
                columns: new[] { "tenant_id", "reverses_request_id" },
                unique: true,
                filter: "withdrawn_at_utc IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_order_pairs_tenant_id_buyer_entity_id_purchase_order_id",
                schema: "intercompany",
                table: "order_pairs",
                columns: new[] { "tenant_id", "buyer_entity_id", "purchase_order_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_pairs_tenant_id_buyer_entity_id_purchase_order_id_pur~",
                schema: "intercompany",
                table: "order_pairs",
                columns: new[] { "tenant_id", "buyer_entity_id", "purchase_order_id", "purchase_revision_id" });

            migrationBuilder.CreateIndex(
                name: "IX_order_pairs_tenant_id_seller_entity_id_sales_order_id",
                schema: "intercompany",
                table: "order_pairs",
                columns: new[] { "tenant_id", "seller_entity_id", "sales_order_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_pairs_tenant_id_seller_entity_id_sales_order_id_sales~",
                schema: "intercompany",
                table: "order_pairs",
                columns: new[] { "tenant_id", "seller_entity_id", "sales_order_id", "sales_revision_id" });

            migrationBuilder.Sql("""
                REVOKE ALL ON SCHEMA intercompany FROM PUBLIC;
                GRANT USAGE ON SCHEMA intercompany TO athera_app;
                DO $$
                DECLARE relation_name text;
                BEGIN
                    FOREACH relation_name IN ARRAY ARRAY['entity_hierarchy','journal_pairs','order_pairs']
                    LOOP
                        EXECUTE format('ALTER TABLE intercompany.%I ENABLE ROW LEVEL SECURITY', relation_name);
                        EXECUTE format('ALTER TABLE intercompany.%I FORCE ROW LEVEL SECURITY', relation_name);
                        EXECUTE format('REVOKE ALL ON intercompany.%I FROM PUBLIC, athera_app', relation_name);
                        EXECUTE format('GRANT SELECT, INSERT ON intercompany.%I TO athera_app', relation_name);
                        EXECUTE format('CREATE POLICY p_ic_read ON intercompany.%I FOR SELECT TO athera_app
                            USING (tenant_id = platform.current_tenant_id())', relation_name);
                        EXECUTE format('CREATE POLICY p_ic_owner ON intercompany.%I TO athera_migrator
                            USING (true) WITH CHECK (true)', relation_name);
                    END LOOP;
                END $$;

                CREATE POLICY p_ic_hierarchy_insert ON intercompany.entity_hierarchy FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND created_by_user_id = platform.current_actor_user_id());
                CREATE POLICY p_ic_order_insert ON intercompany.order_pairs FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND created_by_user_id = platform.current_actor_user_id());
                CREATE POLICY p_ic_prepare ON intercompany.journal_pairs FOR INSERT TO athera_app
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND prepared_by_user_id = platform.current_actor_user_id()
                        AND approved_by_user_id IS NULL AND withdrawn_at_utc IS NULL);
                CREATE POLICY p_ic_decide ON intercompany.journal_pairs FOR UPDATE TO athera_app
                    USING (tenant_id = platform.current_tenant_id() AND approved_by_user_id IS NULL AND withdrawn_at_utc IS NULL)
                    WITH CHECK (tenant_id = platform.current_tenant_id() AND
                        (approved_by_user_id = platform.current_actor_user_id()
                         OR (withdrawn_at_utc IS NOT NULL AND prepared_by_user_id = platform.current_actor_user_id())));
                GRANT UPDATE (approved_by_user_id, approved_at_utc, receivable_journal_id, payable_journal_id, withdrawn_at_utc)
                    ON intercompany.journal_pairs TO athera_app;

                CREATE FUNCTION intercompany.check_hierarchy() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    PERFORM pg_advisory_xact_lock(hashtext('intercompany:' || NEW.tenant_id::text || ':hierarchy'), hashtext(NEW.tenant_id::text));
                    IF EXISTS (
                        WITH RECURSIVE ancestors(entity_id) AS (
                            SELECT NEW.parent_entity_id
                            UNION
                            SELECT link.parent_entity_id
                            FROM intercompany.entity_hierarchy link JOIN ancestors a ON a.entity_id = link.child_entity_id
                            WHERE link.tenant_id = NEW.tenant_id
                        )
                        SELECT 1 FROM ancestors WHERE entity_id = NEW.child_entity_id
                    ) THEN
                        RAISE EXCEPTION 'Intercompany hierarchy must be acyclic' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER tr_ic_hierarchy_cycle BEFORE INSERT ON intercompany.entity_hierarchy
                    FOR EACH ROW EXECUTE FUNCTION intercompany.check_hierarchy();

                CREATE FUNCTION intercompany.check_journal_pair() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM intercompany.journal_pairs pair
                        WHERE pair.tenant_id = NEW.tenant_id AND pair.request_id::text = NEW.source_document_id
                        AND pair.approved_by_user_id = NEW.posted_by_user_id AND pair.posting_date = NEW.posting_date
                        AND ((pair.receivable_entity_id = NEW.legal_entity_id AND pair.receivable_journal_id = NEW.journal_id)
                            OR (pair.payable_entity_id = NEW.legal_entity_id AND pair.payable_journal_id = NEW.journal_id))
                    ) THEN
                        RAISE EXCEPTION 'An intercompany posting requires its approved bilateral pair' USING ERRCODE = '23514';
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE CONSTRAINT TRIGGER tr_ic_journal_pair AFTER INSERT ON gl.journal_entries
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW WHEN (NEW.source_module = 'INTERCOMPANY')
                    EXECUTE FUNCTION intercompany.check_journal_pair();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM intercompany.entity_hierarchy)
                        OR EXISTS (SELECT 1 FROM intercompany.journal_pairs)
                        OR EXISTS (SELECT 1 FROM intercompany.order_pairs)
                        OR EXISTS (SELECT 1 FROM gl.accounts WHERE account_category IN ('INTERCOMPANY_DUE_FROM', 'INTERCOMPANY_DUE_TO')) THEN
                        RAISE EXCEPTION 'Cannot downgrade a populated intercompany schema.';
                    END IF;
                END $$;
                DROP TRIGGER tr_ic_journal_pair ON gl.journal_entries;
                DROP FUNCTION intercompany.check_journal_pair();
                DROP TRIGGER tr_ic_hierarchy_cycle ON intercompany.entity_hierarchy;
                DROP FUNCTION intercompany.check_hierarchy();
                """);

            migrationBuilder.DropTable(
                name: "entity_hierarchy",
                schema: "intercompany");

            migrationBuilder.DropTable(
                name: "journal_pairs",
                schema: "intercompany");

            migrationBuilder.DropTable(
                name: "order_pairs",
                schema: "intercompany");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_sales_order_revisions_tenant_id_legal_entity_id_sales_order~",
                schema: "sales",
                table: "sales_order_revisions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_purchase_order_revisions_tenant_id_legal_entity_id_purchase~",
                schema: "procurement",
                table: "purchase_order_revisions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_gl_intercompany_account_type",
                schema: "gl",
                table: "accounts");

            migrationBuilder.Sql("DROP SCHEMA intercompany;");
        }
    }
}
