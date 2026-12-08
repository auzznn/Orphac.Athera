using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M59_SubscriptionTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "seat_limit",
                schema: "platform",
                table: "tenants",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                ALTER TABLE platform.tenants
                  ADD CONSTRAINT ck_tenants_seat_limit CHECK (seat_limit IS NULL OR seat_limit >= 1);

                CREATE TABLE operator.subscription_terms (
                  term_id uuid NOT NULL,
                  tenant_id uuid NOT NULL,
                  version integer NOT NULL,
                  plan_name text NOT NULL,
                  status text NOT NULL,
                  billing_cycle text NOT NULL,
                  price_amount numeric(18,2) NOT NULL,
                  currency_code char(3) NOT NULL DEFAULT 'IDR',
                  seat_limit integer NULL,
                  starts_on date NOT NULL,
                  paid_through date NULL,
                  notes text NULL,
                  reason text NOT NULL,
                  recorded_by_user_id uuid NOT NULL,
                  recorded_at_utc timestamptz NOT NULL,
                  CONSTRAINT pk_subscription_terms PRIMARY KEY (term_id),
                  CONSTRAINT uq_subscription_terms_tenant_version UNIQUE (tenant_id, version),
                  CONSTRAINT fk_subscription_terms_tenant FOREIGN KEY (tenant_id) REFERENCES platform.tenants (tenant_id) ON DELETE RESTRICT,
                  CONSTRAINT ck_subscription_terms_version CHECK (version >= 1),
                  CONSTRAINT ck_subscription_terms_plan_name CHECK (length(plan_name) BETWEEN 1 AND 80),
                  CONSTRAINT ck_subscription_terms_status CHECK (status IN ('TRIAL', 'ACTIVE', 'CANCELLED')),
                  CONSTRAINT ck_subscription_terms_billing_cycle CHECK (billing_cycle IN ('MONTHLY', 'ANNUAL')),
                  CONSTRAINT ck_subscription_terms_price CHECK (price_amount >= 0),
                  CONSTRAINT ck_subscription_terms_currency CHECK (currency_code ~ '^[A-Z]{3}$'),
                  CONSTRAINT ck_subscription_terms_seat_limit CHECK (seat_limit IS NULL OR seat_limit >= 1),
                  CONSTRAINT ck_subscription_terms_paid_through CHECK (paid_through IS NULL OR paid_through >= starts_on),
                  CONSTRAINT ck_subscription_terms_notes_len CHECK (notes IS NULL OR length(notes) <= 2000),
                  CONSTRAINT ck_subscription_terms_reason CHECK (length(reason) BETWEEN 1 AND 500)
                );

                CREATE INDEX ix_subscription_terms_tenant ON operator.subscription_terms (tenant_id, version DESC);

                ALTER TABLE operator.subscription_terms ENABLE ROW LEVEL SECURITY;
                ALTER TABLE operator.subscription_terms FORCE ROW LEVEL SECURITY;

                CREATE FUNCTION operator.deny_subscription_term_mutation()
                RETURNS trigger
                LANGUAGE plpgsql
                SET search_path = pg_catalog
                AS $$
                BEGIN
                  RAISE EXCEPTION 'operator.subscription_terms is append-only';
                END;
                $$;

                CREATE TRIGGER trg_subscription_terms_append_only
                  BEFORE UPDATE OR DELETE ON operator.subscription_terms
                  FOR EACH ROW EXECUTE FUNCTION operator.deny_subscription_term_mutation();

                CREATE POLICY p_subscription_terms_migrator_all
                  ON operator.subscription_terms FOR ALL TO athera_migrator USING (true) WITH CHECK (true);

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_operator') THEN
                    GRANT SELECT, INSERT ON TABLE operator.subscription_terms TO athera_operator;
                    GRANT UPDATE (seat_limit) ON TABLE platform.tenants TO athera_operator;

                    CREATE POLICY p_subscription_terms_operator_select
                      ON operator.subscription_terms FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_subscription_terms_operator_insert
                      ON operator.subscription_terms FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_operator') THEN
                    REVOKE UPDATE (seat_limit) ON TABLE platform.tenants FROM athera_operator;
                  END IF;
                END $$;

                DROP TABLE IF EXISTS operator.subscription_terms;
                DROP FUNCTION IF EXISTS operator.deny_subscription_term_mutation();

                ALTER TABLE platform.tenants DROP CONSTRAINT IF EXISTS ck_tenants_seat_limit;
                """);

            migrationBuilder.DropColumn(
                name: "seat_limit",
                schema: "platform",
                table: "tenants");
        }
    }
}
