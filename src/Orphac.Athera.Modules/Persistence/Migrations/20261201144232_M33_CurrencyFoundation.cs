using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M33_CurrencyFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "gl",
                table: "journal_request_lines",
                type: "numeric(18,8)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "transaction_credit_amount",
                schema: "gl",
                table: "journal_request_lines",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "transaction_currency_code",
                schema: "gl",
                table: "journal_request_lines",
                type: "char(3)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "transaction_debit_amount",
                schema: "gl",
                table: "journal_request_lines",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "gl",
                table: "journal_lines",
                type: "numeric(18,8)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "transaction_credit_amount",
                schema: "gl",
                table: "journal_lines",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "transaction_currency_code",
                schema: "gl",
                table: "journal_lines",
                type: "char(3)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "transaction_debit_amount",
                schema: "gl",
                table: "journal_lines",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                schema: "gl",
                table: "journal_entries",
                type: "numeric(18,8)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "transaction_currency_code",
                schema: "gl",
                table: "journal_entries",
                type: "char(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "currency_code",
                schema: "gl",
                table: "accounts",
                type: "char(3)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "revalue_at_period_end",
                schema: "gl",
                table: "accounts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "currencies",
                schema: "gl",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    currency_code = table.Column<string>(type: "char(3)", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    symbol = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    decimal_places = table.Column<int>(type: "integer", nullable: false, defaultValue: 2),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_currencies", x => new { x.tenant_id, x.currency_code });
                    table.CheckConstraint("ck_gl_currencies_code", "currency_code ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_gl_currencies_decimals", "decimal_places BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_gl_currencies_status", "status IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_currencies_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "tenant_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "exchange_rates",
                schema: "gl",
                columns: table => new
                {
                    exchange_rate_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_currency_code = table.Column<string>(type: "char(3)", nullable: false),
                    to_currency_code = table.Column<string>(type: "char(3)", nullable: false),
                    rate_type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    effective_date = table.Column<DateOnly>(type: "date", nullable: false),
                    rate = table.Column<decimal>(type: "numeric(18,8)", nullable: false),
                    source_reference = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    rejection_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exchange_rates", x => x.exchange_rate_id);
                    table.UniqueConstraint("AK_exchange_rates_tenant_id_exchange_rate_id", x => new { x.tenant_id, x.exchange_rate_id });
                    table.CheckConstraint("ck_gl_exchange_rates_four_eyes", "status NOT IN ('APPROVED', 'REJECTED') OR (approved_by_user_id IS NOT NULL AND approved_by_user_id <> created_by_user_id)");
                    table.CheckConstraint("ck_gl_exchange_rates_pair", "from_currency_code <> to_currency_code AND from_currency_code ~ '^[A-Z]{3}$' AND to_currency_code ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_gl_exchange_rates_positive", "rate > 0");
                    table.CheckConstraint("ck_gl_exchange_rates_status", "status IN ('DRAFT', 'APPROVED', 'REJECTED')");
                    table.CheckConstraint("ck_gl_exchange_rates_type", "rate_type IN ('ACCOUNTING', 'TAX')");
                    table.ForeignKey(
                        name: "FK_exchange_rates_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "tenant_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_gl_journal_request_lines_fx",
                schema: "gl",
                table: "journal_request_lines",
                sql: "(transaction_currency_code IS NULL AND exchange_rate IS NULL AND transaction_debit_amount IS NULL AND transaction_credit_amount IS NULL) OR (transaction_currency_code IS NOT NULL AND exchange_rate > 0 AND transaction_debit_amount >= 0 AND transaction_credit_amount >= 0 AND NOT (transaction_debit_amount > 0 AND transaction_credit_amount > 0))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_gl_lines_fx",
                schema: "gl",
                table: "journal_lines",
                sql: "(transaction_currency_code IS NULL AND exchange_rate IS NULL AND transaction_debit_amount IS NULL AND transaction_credit_amount IS NULL) OR (transaction_currency_code IS NOT NULL AND exchange_rate > 0 AND transaction_debit_amount >= 0 AND transaction_credit_amount >= 0 AND NOT (transaction_debit_amount > 0 AND transaction_credit_amount > 0))");

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_tenant_id_from_currency_code_to_currency_cod~",
                schema: "gl",
                table: "exchange_rates",
                columns: new[] { "tenant_id", "from_currency_code", "to_currency_code", "rate_type", "status", "effective_date" });

            migrationBuilder.CreateIndex(
                name: "ux_gl_exchange_rates_approved_date",
                schema: "gl",
                table: "exchange_rates",
                columns: new[] { "tenant_id", "from_currency_code", "to_currency_code", "rate_type", "effective_date" },
                unique: true,
                filter: "status = 'APPROVED'");

            migrationBuilder.Sql("""
                ALTER TABLE gl.currencies ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.currencies FORCE ROW LEVEL SECURITY;
                ALTER TABLE gl.exchange_rates ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gl.exchange_rates FORCE ROW LEVEL SECURITY;

                CREATE OR REPLACE FUNCTION platform.enforce_legal_entity_functional_currency_immutable()
                RETURNS TRIGGER
                LANGUAGE plpgsql
                SECURITY DEFINER
                SET search_path = pg_catalog, pg_temp
                AS $$
                BEGIN
                  IF NEW.functional_currency_code IS DISTINCT FROM OLD.functional_currency_code THEN
                    IF EXISTS (
                      SELECT 1 FROM gl.journal_entries j
                      WHERE j.tenant_id = OLD.tenant_id AND j.legal_entity_id = OLD.legal_entity_id
                    ) THEN
                      RAISE EXCEPTION 'functional_currency_immutable: Functional currency cannot change after postings exist for legal entity %.', OLD.legal_entity_id;
                    END IF;
                  END IF;
                  RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_legal_entity_functional_currency_immutable
                BEFORE UPDATE ON platform.legal_entities
                FOR EACH ROW EXECUTE FUNCTION platform.enforce_legal_entity_functional_currency_immutable();

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE ON TABLE gl.currencies TO athera_app;
                    GRANT SELECT, INSERT, UPDATE ON TABLE gl.exchange_rates TO athera_app;
                    CREATE POLICY p_gl_currencies_sel ON gl.currencies FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_currencies_ins ON gl.currencies FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_currencies_upd ON gl.currencies FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_exchange_rates_sel ON gl.exchange_rates FOR SELECT TO athera_app USING (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_exchange_rates_ins ON gl.exchange_rates FOR INSERT TO athera_app WITH CHECK (tenant_id = platform.current_tenant_id());
                    CREATE POLICY p_gl_exchange_rates_upd ON gl.exchange_rates FOR UPDATE TO athera_app USING (tenant_id = platform.current_tenant_id()) WITH CHECK (tenant_id = platform.current_tenant_id());
                  END IF;
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_gl_currencies_mig ON gl.currencies FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_gl_exchange_rates_mig ON gl.exchange_rates FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_legal_entity_functional_currency_immutable ON platform.legal_entities;
                DROP FUNCTION IF EXISTS platform.enforce_legal_entity_functional_currency_immutable();
                """);

            migrationBuilder.DropTable(
                name: "currencies",
                schema: "gl");

            migrationBuilder.DropTable(
                name: "exchange_rates",
                schema: "gl");

            migrationBuilder.DropCheckConstraint(
                name: "ck_gl_journal_request_lines_fx",
                schema: "gl",
                table: "journal_request_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_gl_lines_fx",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "gl",
                table: "journal_request_lines");

            migrationBuilder.DropColumn(
                name: "transaction_credit_amount",
                schema: "gl",
                table: "journal_request_lines");

            migrationBuilder.DropColumn(
                name: "transaction_currency_code",
                schema: "gl",
                table: "journal_request_lines");

            migrationBuilder.DropColumn(
                name: "transaction_debit_amount",
                schema: "gl",
                table: "journal_request_lines");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropColumn(
                name: "transaction_credit_amount",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropColumn(
                name: "transaction_currency_code",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropColumn(
                name: "transaction_debit_amount",
                schema: "gl",
                table: "journal_lines");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                schema: "gl",
                table: "journal_entries");

            migrationBuilder.DropColumn(
                name: "transaction_currency_code",
                schema: "gl",
                table: "journal_entries");

            migrationBuilder.DropColumn(
                name: "currency_code",
                schema: "gl",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "revalue_at_period_end",
                schema: "gl",
                table: "accounts");
        }
    }
}
