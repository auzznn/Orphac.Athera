using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M50_BankMatchingRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bank_matching_rule_sets",
                schema: "cash",
                columns: table => new
                {
                    rule_set_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bank_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    revision = table.Column<int>(type: "integer", nullable: false),
                    rules = table.Column<string>(type: "jsonb", nullable: false),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decision_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_matching_rule_sets", x => x.rule_set_id);
                    table.CheckConstraint("ck_bank_rule_set_decision", "(status = 'PENDING' AND decided_by_user_id IS NULL AND decided_at_utc IS NULL AND decision_reason IS NULL)\nOR (status IN ('APPROVED', 'REJECTED') AND decided_by_user_id IS NOT NULL AND decided_by_user_id <> requested_by_user_id\n    AND decided_at_utc IS NOT NULL AND decision_reason IS NOT NULL AND length(trim(decision_reason)) > 0)");
                    table.ForeignKey(
                        name: "FK_bank_matching_rule_sets_bank_accounts_tenant_id_legal_entit~",
                        columns: x => new { x.tenant_id, x.legal_entity_id, x.bank_account_id },
                        principalSchema: "cash",
                        principalTable: "bank_accounts",
                        principalColumns: new[] { "tenant_id", "legal_entity_id", "bank_account_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bank_matching_rule_sets_tenant_id_legal_entity_id_bank_acc~1",
                schema: "cash",
                table: "bank_matching_rule_sets",
                columns: new[] { "tenant_id", "legal_entity_id", "bank_account_id", "revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bank_matching_rule_sets_tenant_id_legal_entity_id_bank_acco~",
                schema: "cash",
                table: "bank_matching_rule_sets",
                columns: new[] { "tenant_id", "legal_entity_id", "bank_account_id" },
                unique: true,
                filter: "status = 'PENDING'");

            migrationBuilder.Sql("""
                ALTER TABLE cash.bank_matching_rule_sets ENABLE ROW LEVEL SECURITY;
                ALTER TABLE cash.bank_matching_rule_sets FORCE ROW LEVEL SECURITY;
                CREATE POLICY bank_rule_runtime ON cash.bank_matching_rule_sets TO athera_app
                    USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                CREATE POLICY bank_rule_migrator ON cash.bank_matching_rule_sets TO athera_migrator USING (true) WITH CHECK (true);
                GRANT SELECT, INSERT ON cash.bank_matching_rule_sets TO athera_app;
                GRANT UPDATE (status, decided_by_user_id, decided_at_utc, decision_reason) ON cash.bank_matching_rule_sets TO athera_app;
                REVOKE DELETE ON cash.bank_matching_rule_sets FROM athera_app;

                CREATE FUNCTION cash.guard_bank_rule_revision() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'INSERT' THEN
                        IF NEW.status = 'PENDING' THEN RETURN NEW; END IF;
                    ELSIF TG_OP = 'UPDATE' THEN
                        IF OLD.status = 'PENDING' AND NEW.status IN ('APPROVED', 'REJECTED')
                           AND (to_jsonb(OLD) - ARRAY['status','decided_by_user_id','decided_at_utc','decision_reason'])
                               = (to_jsonb(NEW) - ARRAY['status','decided_by_user_id','decided_at_utc','decision_reason'])
                        THEN RETURN NEW; END IF;
                    END IF;
                    RAISE EXCEPTION 'Bank matching rules must be proposed and decided once, without editing the revision'
                        USING ERRCODE = '55000';
                END;
                $$;
                CREATE TRIGGER trg_bank_rule_revision BEFORE INSERT OR UPDATE OR DELETE ON cash.bank_matching_rule_sets
                    FOR EACH ROW EXECUTE FUNCTION cash.guard_bank_rule_revision();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bank_matching_rule_sets",
                schema: "cash");
            migrationBuilder.Sql("DROP FUNCTION cash.guard_bank_rule_revision();");
        }
    }
}
