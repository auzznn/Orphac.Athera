using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M57_OperatorPlane : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE SCHEMA operator;

                CREATE TABLE operator.operators (
                  user_id uuid NOT NULL,
                  display_name text NOT NULL,
                  status text NOT NULL,
                  created_at_utc timestamptz NOT NULL,
                  created_by text NOT NULL,
                  disabled_at_utc timestamptz NULL,
                  version bigint NOT NULL,
                  CONSTRAINT pk_operators PRIMARY KEY (user_id),
                  CONSTRAINT fk_operators_user FOREIGN KEY (user_id) REFERENCES identity.asp_net_users ("Id") ON DELETE RESTRICT,
                  CONSTRAINT ck_operators_status CHECK (status IN ('ACTIVE', 'DISABLED')),
                  CONSTRAINT ck_operators_disabled_timestamp CHECK ((status = 'DISABLED') = (disabled_at_utc IS NOT NULL))
                );

                CREATE TABLE operator.audit_events (
                  event_id uuid NOT NULL,
                  operator_user_id uuid NULL,
                  session_id uuid NULL,
                  event_type text NOT NULL,
                  tenant_id uuid NULL,
                  subject_type text NOT NULL,
                  subject_id text NOT NULL,
                  reason text NULL,
                  payload_json jsonb NOT NULL,
                  ip inet NULL,
                  user_agent text NULL,
                  occurred_at_utc timestamptz NOT NULL,
                  CONSTRAINT pk_operator_audit_events PRIMARY KEY (event_id),
                  CONSTRAINT fk_operator_audit_operator FOREIGN KEY (operator_user_id) REFERENCES operator.operators (user_id) ON DELETE RESTRICT,
                  CONSTRAINT fk_operator_audit_session FOREIGN KEY (session_id) REFERENCES identity.user_sessions (session_id) ON DELETE RESTRICT,
                  CONSTRAINT fk_operator_audit_tenant FOREIGN KEY (tenant_id) REFERENCES platform.tenants (tenant_id) ON DELETE RESTRICT
                );

                CREATE INDEX ix_operator_audit_events_occurred_at ON operator.audit_events (occurred_at_utc DESC);
                CREATE INDEX ix_operator_audit_events_tenant ON operator.audit_events (tenant_id, occurred_at_utc DESC);

                ALTER TABLE operator.operators ENABLE ROW LEVEL SECURITY;
                ALTER TABLE operator.operators FORCE ROW LEVEL SECURITY;
                ALTER TABLE operator.audit_events ENABLE ROW LEVEL SECURITY;
                ALTER TABLE operator.audit_events FORCE ROW LEVEL SECURITY;

                CREATE FUNCTION operator.deny_audit_event_mutation()
                RETURNS trigger
                LANGUAGE plpgsql
                SET search_path = pg_catalog
                AS $$
                BEGIN
                  RAISE EXCEPTION 'operator.audit_events is append-only';
                END;
                $$;

                CREATE TRIGGER trg_operator_audit_events_append_only
                  BEFORE UPDATE OR DELETE ON operator.audit_events
                  FOR EACH ROW EXECUTE FUNCTION operator.deny_audit_event_mutation();

                CREATE FUNCTION operator.current_operator_is_active()
                RETURNS boolean
                LANGUAGE sql
                STABLE
                SECURITY INVOKER
                SET search_path = pg_catalog
                AS $$
                  SELECT EXISTS (
                    SELECT 1
                    FROM operator.operators o
                    WHERE o.user_id = platform.current_actor_user_id()
                      AND o.status = 'ACTIVE'
                  )
                $$;

                CREATE FUNCTION operator.is_operator(subject_user_id uuid)
                RETURNS boolean
                LANGUAGE sql
                STABLE
                SECURITY DEFINER
                SET search_path = pg_catalog
                AS $$
                  SELECT EXISTS (
                    SELECT 1
                    FROM operator.operators o
                    WHERE o.user_id = subject_user_id
                  )
                $$;
                ALTER FUNCTION operator.is_operator(uuid) OWNER TO athera_migrator;
                REVOKE ALL ON FUNCTION operator.is_operator(uuid) FROM PUBLIC;

                CREATE FUNCTION operator.reject_operator_tenant_membership()
                RETURNS trigger
                LANGUAGE plpgsql
                SET search_path = pg_catalog
                AS $$
                BEGIN
                  IF operator.is_operator(NEW.user_id) THEN
                    RAISE EXCEPTION 'operator accounts cannot hold tenant memberships' USING ERRCODE = 'raise_exception';
                  END IF;
                  RETURN NEW;
                END;
                $$;

                CREATE TRIGGER trg_tenant_memberships_reject_operator
                  BEFORE INSERT OR UPDATE ON identity.tenant_memberships
                  FOR EACH ROW EXECUTE FUNCTION operator.reject_operator_tenant_membership();

                ALTER TABLE identity.asp_net_users ENABLE ROW LEVEL SECURITY;
                ALTER TABLE identity.asp_net_users FORCE ROW LEVEL SECURITY;
                ALTER TABLE identity.user_accounts ENABLE ROW LEVEL SECURITY;
                ALTER TABLE identity.user_accounts FORCE ROW LEVEL SECURITY;

                CREATE POLICY p_operators_migrator_all
                  ON operator.operators FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                CREATE POLICY p_operator_audit_events_migrator_all
                  ON operator.audit_events FOR ALL TO athera_migrator USING (true) WITH CHECK (true);

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT USAGE ON SCHEMA operator TO athera_app;
                    GRANT SELECT ON TABLE operator.operators TO athera_app;
                    GRANT EXECUTE ON FUNCTION operator.is_operator(uuid) TO athera_app;
                    CREATE POLICY p_operators_app_own
                      ON operator.operators FOR SELECT TO athera_app
                      USING (user_id = platform.current_actor_user_id());

                    CREATE POLICY p_asp_net_users_app_all
                      ON identity.asp_net_users FOR ALL TO athera_app USING (true) WITH CHECK (true);
                    CREATE POLICY p_user_accounts_app_all
                      ON identity.user_accounts FOR ALL TO athera_app USING (true) WITH CHECK (true);
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_asp_net_users_migrator_all
                      ON identity.asp_net_users FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_user_accounts_migrator_all
                      ON identity.user_accounts FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_operator') THEN
                    GRANT USAGE ON SCHEMA operator, platform, identity, audit TO athera_operator;
                    GRANT SELECT ON TABLE platform.tenants TO athera_operator;
                    GRANT SELECT ON TABLE platform.legal_entities TO athera_operator;
                    GRANT SELECT ON TABLE identity.user_accounts TO athera_operator;
                    GRANT SELECT ON TABLE identity.tenant_memberships TO athera_operator;
                    GRANT SELECT ON TABLE identity.entity_access_grants TO athera_operator;
                    GRANT SELECT ("Id", "Email", "NormalizedEmail", "UserName", "TwoFactorEnabled", "LockoutEnd", "EmailConfirmed") ON TABLE identity.asp_net_users TO athera_operator;
                    GRANT SELECT (session_id, user_id, created_at, last_seen_at, absolute_expiry, idle_expiry, revoked_at, retired_at, ip, user_agent) ON TABLE identity.user_sessions TO athera_operator;
                    GRANT SELECT (invitation_id, tenant_id, legal_entity_id, invited_email, role_template_code, status, invited_by_user_id, accepted_by_user_id, expires_at_utc, created_at_utc, updated_at_utc, accepted_at_utc, revoked_at_utc, version) ON TABLE identity.user_invitations TO athera_operator;
                    GRANT SELECT ON TABLE operator.operators TO athera_operator;
                    GRANT SELECT, INSERT ON TABLE operator.audit_events TO athera_operator;
                    GRANT EXECUTE ON FUNCTION platform.current_actor_user_id() TO athera_operator;
                    GRANT EXECUTE ON FUNCTION operator.current_operator_is_active() TO athera_operator;
                    GRANT EXECUTE ON FUNCTION operator.is_operator(uuid) TO athera_operator;

                    CREATE POLICY p_operators_operator_own_active
                      ON operator.operators FOR SELECT TO athera_operator
                      USING (user_id = platform.current_actor_user_id() AND status = 'ACTIVE');
                    CREATE POLICY p_operator_audit_events_operator_select
                      ON operator.audit_events FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_operator_audit_events_operator_insert
                      ON operator.audit_events FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());

                    CREATE POLICY p_tenants_operator_select
                      ON platform.tenants FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_legal_entities_operator_select
                      ON platform.legal_entities FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_asp_net_users_operator_select
                      ON identity.asp_net_users FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_user_accounts_operator_select
                      ON identity.user_accounts FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_tenant_memberships_operator_select
                      ON identity.tenant_memberships FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_entity_access_grants_operator_select
                      ON identity.entity_access_grants FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_user_invitations_operator_select
                      ON identity.user_invitations FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
                    CREATE POLICY p_user_sessions_operator_select
                      ON identity.user_sessions FOR SELECT TO athera_operator
                      USING (operator.current_operator_is_active());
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
                    REVOKE SELECT ON TABLE platform.tenants FROM athera_operator;
                    REVOKE SELECT ON TABLE platform.legal_entities FROM athera_operator;
                    REVOKE SELECT ON TABLE identity.user_accounts FROM athera_operator;
                    REVOKE SELECT ON TABLE identity.tenant_memberships FROM athera_operator;
                    REVOKE SELECT ON TABLE identity.entity_access_grants FROM athera_operator;
                    REVOKE SELECT ("Id", "Email", "NormalizedEmail", "UserName", "TwoFactorEnabled", "LockoutEnd", "EmailConfirmed") ON TABLE identity.asp_net_users FROM athera_operator;
                    REVOKE SELECT (session_id, user_id, created_at, last_seen_at, absolute_expiry, idle_expiry, revoked_at, retired_at, ip, user_agent) ON TABLE identity.user_sessions FROM athera_operator;
                    REVOKE SELECT (invitation_id, tenant_id, legal_entity_id, invited_email, role_template_code, status, invited_by_user_id, accepted_by_user_id, expires_at_utc, created_at_utc, updated_at_utc, accepted_at_utc, revoked_at_utc, version) ON TABLE identity.user_invitations FROM athera_operator;
                    REVOKE EXECUTE ON FUNCTION platform.current_actor_user_id() FROM athera_operator;
                    REVOKE USAGE ON SCHEMA operator, platform, identity, audit FROM athera_operator;
                  END IF;
                END $$;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    REVOKE USAGE ON SCHEMA operator FROM athera_app;
                  END IF;
                END $$;

                DROP POLICY IF EXISTS p_operators_app_own ON operator.operators;
                DROP POLICY IF EXISTS p_asp_net_users_app_all ON identity.asp_net_users;
                DROP POLICY IF EXISTS p_user_accounts_app_all ON identity.user_accounts;
                DROP POLICY IF EXISTS p_asp_net_users_migrator_all ON identity.asp_net_users;
                DROP POLICY IF EXISTS p_user_accounts_migrator_all ON identity.user_accounts;

                ALTER TABLE identity.asp_net_users NO FORCE ROW LEVEL SECURITY;
                ALTER TABLE identity.asp_net_users DISABLE ROW LEVEL SECURITY;
                ALTER TABLE identity.user_accounts NO FORCE ROW LEVEL SECURITY;
                ALTER TABLE identity.user_accounts DISABLE ROW LEVEL SECURITY;

                DROP TRIGGER IF EXISTS trg_tenant_memberships_reject_operator ON identity.tenant_memberships;
                DROP SCHEMA operator CASCADE;
                """);
        }
    }
}
