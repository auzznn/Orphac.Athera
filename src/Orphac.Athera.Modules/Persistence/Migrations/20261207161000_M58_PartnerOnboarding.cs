using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M58_PartnerOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE operator.workspace_profiles (
                  tenant_id uuid NOT NULL,
                  legal_name text NOT NULL,
                  contact_name text NOT NULL,
                  contact_email text NOT NULL,
                  contact_phone text NULL,
                  account_owner_user_id uuid NULL,
                  notes text NULL,
                  updated_at_utc timestamptz NOT NULL,
                  updated_by_user_id uuid NOT NULL,
                  version bigint NOT NULL,
                  CONSTRAINT pk_workspace_profiles PRIMARY KEY (tenant_id),
                  CONSTRAINT fk_workspace_profiles_tenant FOREIGN KEY (tenant_id) REFERENCES platform.tenants (tenant_id) ON DELETE RESTRICT,
                  CONSTRAINT fk_workspace_profiles_owner FOREIGN KEY (account_owner_user_id) REFERENCES operator.operators (user_id) ON DELETE RESTRICT,
                  CONSTRAINT ck_workspace_profiles_notes_len CHECK (notes IS NULL OR length(notes) <= 4000)
                );

                CREATE TABLE identity.account_setup_tokens (
                  token_id uuid NOT NULL,
                  user_id uuid NOT NULL,
                  purpose text NOT NULL,
                  token_hash text NOT NULL,
                  expires_at_utc timestamptz NOT NULL,
                  used_at_utc timestamptz NULL,
                  revoked_at_utc timestamptz NULL,
                  issued_by_operator_user_id uuid NULL,
                  created_at_utc timestamptz NOT NULL,
                  CONSTRAINT pk_account_setup_tokens PRIMARY KEY (token_id),
                  CONSTRAINT uq_account_setup_tokens_hash UNIQUE (token_hash),
                  CONSTRAINT fk_account_setup_tokens_user FOREIGN KEY (user_id) REFERENCES identity.asp_net_users ("Id") ON DELETE RESTRICT,
                  CONSTRAINT fk_account_setup_tokens_operator FOREIGN KEY (issued_by_operator_user_id) REFERENCES operator.operators (user_id) ON DELETE RESTRICT,
                  CONSTRAINT ck_account_setup_tokens_purpose CHECK (purpose IN ('SETUP', 'RESET')),
                  CONSTRAINT ck_account_setup_tokens_not_both CHECK (used_at_utc IS NULL OR revoked_at_utc IS NULL)
                );

                CREATE INDEX ix_account_setup_tokens_user ON identity.account_setup_tokens (user_id, created_at_utc DESC);

                ALTER TABLE operator.workspace_profiles ENABLE ROW LEVEL SECURITY;
                ALTER TABLE operator.workspace_profiles FORCE ROW LEVEL SECURITY;
                ALTER TABLE identity.account_setup_tokens ENABLE ROW LEVEL SECURITY;
                ALTER TABLE identity.account_setup_tokens FORCE ROW LEVEL SECURITY;

                CREATE FUNCTION platform.current_setup_token_hash()
                RETURNS text
                LANGUAGE sql
                STABLE
                SECURITY INVOKER
                SET search_path = pg_catalog
                AS $$
                  SELECT NULLIF(current_setting('app.setup_token_hash', true), '');
                $$;

                CREATE POLICY p_workspace_profiles_migrator_all
                  ON operator.workspace_profiles FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                CREATE POLICY p_account_setup_tokens_migrator_all
                  ON identity.account_setup_tokens FOR ALL TO athera_migrator USING (true) WITH CHECK (true);

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT EXECUTE ON FUNCTION platform.current_setup_token_hash() TO athera_app;
                    GRANT SELECT ON TABLE identity.account_setup_tokens TO athera_app;
                    GRANT UPDATE (used_at_utc) ON TABLE identity.account_setup_tokens TO athera_app;

                    CREATE POLICY p_account_setup_tokens_app_select
                      ON identity.account_setup_tokens FOR SELECT TO athera_app
                      USING (token_hash = platform.current_setup_token_hash());
                    CREATE POLICY p_account_setup_tokens_app_update
                      ON identity.account_setup_tokens FOR UPDATE TO athera_app
                      USING (token_hash = platform.current_setup_token_hash())
                      WITH CHECK (token_hash = platform.current_setup_token_hash());
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_operator') THEN
                    GRANT USAGE ON SCHEMA approval, procurement, ap, inventory TO athera_operator;
                    GRANT INSERT ON TABLE platform.tenants TO athera_operator;
                    GRANT UPDATE (status, name, updated_at_utc, version) ON TABLE platform.tenants TO athera_operator;
                    GRANT INSERT ON TABLE platform.legal_entities TO athera_operator;
                    GRANT INSERT ("Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "EmailConfirmed", "SecurityStamp", "ConcurrencyStamp", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount") ON TABLE identity.asp_net_users TO athera_operator;
                    GRANT INSERT ON TABLE identity.user_accounts TO athera_operator;
                    GRANT INSERT ON TABLE identity.tenant_memberships TO athera_operator;
                    GRANT INSERT ON TABLE identity.entity_access_grants TO athera_operator;
                    GRANT INSERT ON TABLE audit.audit_events TO athera_operator;
                    GRANT INSERT ON TABLE approval.approval_policies TO athera_operator;
                    GRANT INSERT ON TABLE procurement.delivery_tolerance_policies TO athera_operator;
                    GRANT INSERT ON TABLE ap.invoice_match_policies TO athera_operator;
                    GRANT INSERT ON TABLE inventory.warehouses TO athera_operator;
                    GRANT INSERT ON TABLE inventory.locations TO athera_operator;
                    GRANT SELECT, INSERT, UPDATE ON TABLE operator.workspace_profiles TO athera_operator;
                    GRANT INSERT ON TABLE identity.account_setup_tokens TO athera_operator;
                    GRANT SELECT (token_id, user_id, purpose, expires_at_utc, used_at_utc, revoked_at_utc, issued_by_operator_user_id, created_at_utc) ON TABLE identity.account_setup_tokens TO athera_operator;
                    GRANT UPDATE (revoked_at_utc) ON TABLE identity.account_setup_tokens TO athera_operator;
                    GRANT EXECUTE ON FUNCTION platform.current_setup_token_hash() TO athera_operator;

                    CREATE POLICY p_tenants_operator_insert
                      ON platform.tenants FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_tenants_operator_update
                      ON platform.tenants FOR UPDATE TO athera_operator
                      USING (operator.current_operator_is_active())
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_legal_entities_operator_insert
                      ON platform.legal_entities FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_asp_net_users_operator_insert
                      ON identity.asp_net_users FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_user_accounts_operator_insert
                      ON identity.user_accounts FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_tenant_memberships_operator_insert
                      ON identity.tenant_memberships FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_entity_access_grants_operator_insert
                      ON identity.entity_access_grants FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_audit_events_operator_insert
                      ON audit.audit_events FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_approval_policies_operator_insert
                      ON approval.approval_policies FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_delivery_tolerance_policies_operator_insert
                      ON procurement.delivery_tolerance_policies FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_invoice_match_policies_operator_insert
                      ON ap.invoice_match_policies FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_warehouses_operator_insert
                      ON inventory.warehouses FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_locations_operator_insert
                      ON inventory.locations FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());

                    CREATE POLICY p_workspace_profiles_operator_select
                      ON operator.workspace_profiles FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_workspace_profiles_operator_insert
                      ON operator.workspace_profiles FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_workspace_profiles_operator_update
                      ON operator.workspace_profiles FOR UPDATE TO athera_operator
                      USING (operator.current_operator_is_active())
                      WITH CHECK (operator.current_operator_is_active());

                    CREATE POLICY p_account_setup_tokens_operator_select
                      ON identity.account_setup_tokens FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_account_setup_tokens_operator_insert
                      ON identity.account_setup_tokens FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_account_setup_tokens_operator_update
                      ON identity.account_setup_tokens FOR UPDATE TO athera_operator
                      USING (operator.current_operator_is_active())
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
                    REVOKE INSERT ON TABLE platform.tenants FROM athera_operator;
                    REVOKE UPDATE (status, name, updated_at_utc, version) ON TABLE platform.tenants FROM athera_operator;
                    REVOKE INSERT ON TABLE platform.legal_entities FROM athera_operator;
                    REVOKE INSERT ("Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "EmailConfirmed", "SecurityStamp", "ConcurrencyStamp", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount") ON TABLE identity.asp_net_users FROM athera_operator;
                    REVOKE INSERT ON TABLE identity.user_accounts FROM athera_operator;
                    REVOKE INSERT ON TABLE identity.tenant_memberships FROM athera_operator;
                    REVOKE INSERT ON TABLE identity.entity_access_grants FROM athera_operator;
                    REVOKE INSERT ON TABLE audit.audit_events FROM athera_operator;
                    REVOKE INSERT ON TABLE approval.approval_policies FROM athera_operator;
                    REVOKE INSERT ON TABLE procurement.delivery_tolerance_policies FROM athera_operator;
                    REVOKE INSERT ON TABLE ap.invoice_match_policies FROM athera_operator;
                    REVOKE INSERT ON TABLE inventory.warehouses FROM athera_operator;
                    REVOKE INSERT ON TABLE inventory.locations FROM athera_operator;
                    REVOKE EXECUTE ON FUNCTION platform.current_setup_token_hash() FROM athera_operator;
                    REVOKE USAGE ON SCHEMA approval, procurement, ap, inventory FROM athera_operator;
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    REVOKE EXECUTE ON FUNCTION platform.current_setup_token_hash() FROM athera_app;
                  END IF;
                END $$;

                DROP POLICY IF EXISTS p_tenants_operator_insert ON platform.tenants;
                DROP POLICY IF EXISTS p_tenants_operator_update ON platform.tenants;
                DROP POLICY IF EXISTS p_legal_entities_operator_insert ON platform.legal_entities;
                DROP POLICY IF EXISTS p_asp_net_users_operator_insert ON identity.asp_net_users;
                DROP POLICY IF EXISTS p_user_accounts_operator_insert ON identity.user_accounts;
                DROP POLICY IF EXISTS p_tenant_memberships_operator_insert ON identity.tenant_memberships;
                DROP POLICY IF EXISTS p_entity_access_grants_operator_insert ON identity.entity_access_grants;
                DROP POLICY IF EXISTS p_audit_events_operator_insert ON audit.audit_events;
                DROP POLICY IF EXISTS p_approval_policies_operator_insert ON approval.approval_policies;
                DROP POLICY IF EXISTS p_delivery_tolerance_policies_operator_insert ON procurement.delivery_tolerance_policies;
                DROP POLICY IF EXISTS p_invoice_match_policies_operator_insert ON ap.invoice_match_policies;
                DROP POLICY IF EXISTS p_warehouses_operator_insert ON inventory.warehouses;
                DROP POLICY IF EXISTS p_locations_operator_insert ON inventory.locations;
                DROP POLICY IF EXISTS p_account_setup_tokens_app_select ON identity.account_setup_tokens;
                DROP POLICY IF EXISTS p_account_setup_tokens_app_update ON identity.account_setup_tokens;
                DROP POLICY IF EXISTS p_account_setup_tokens_migrator_all ON identity.account_setup_tokens;

                DROP FUNCTION IF EXISTS platform.current_setup_token_hash();
                DROP TABLE IF EXISTS identity.account_setup_tokens;
                DROP TABLE IF EXISTS operator.workspace_profiles;
                """);

        }
    }
}
