using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M61_OperatorRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE operator.operators ADD COLUMN role text NULL;
                UPDATE operator.operators SET role = 'SUPER_ADMIN' WHERE role IS NULL;
                ALTER TABLE operator.operators ALTER COLUMN role SET NOT NULL;
                ALTER TABLE operator.operators ADD CONSTRAINT ck_operators_role CHECK (role IN ('SALES', 'SUPPORT', 'SUPER_ADMIN'));

                CREATE TABLE operator.super_admin_requests (
                  request_id uuid NOT NULL,
                  target_user_id uuid NOT NULL,
                  requested_by_user_id uuid NOT NULL,
                  reason text NOT NULL,
                  status text NOT NULL,
                  created_at_utc timestamptz NOT NULL,
                  expires_at_utc timestamptz NOT NULL,
                  decided_by_user_id uuid NULL,
                  decided_at_utc timestamptz NULL,
                  decision_reason text NULL,
                  version bigint NOT NULL,
                  CONSTRAINT pk_super_admin_requests PRIMARY KEY (request_id),
                  CONSTRAINT fk_sar_target FOREIGN KEY (target_user_id) REFERENCES operator.operators (user_id) ON DELETE RESTRICT,
                  CONSTRAINT fk_sar_requester FOREIGN KEY (requested_by_user_id) REFERENCES operator.operators (user_id) ON DELETE RESTRICT,
                  CONSTRAINT fk_sar_decider FOREIGN KEY (decided_by_user_id) REFERENCES operator.operators (user_id) ON DELETE RESTRICT,
                  CONSTRAINT ck_sar_status CHECK (status IN ('PENDING', 'APPROVED', 'REJECTED', 'CANCELLED', 'EXPIRED')),
                  CONSTRAINT ck_sar_not_self_request CHECK (requested_by_user_id <> target_user_id),
                  CONSTRAINT ck_sar_approval_not_requester CHECK (status <> 'APPROVED' OR decided_by_user_id IS DISTINCT FROM requested_by_user_id),
                  CONSTRAINT ck_sar_reason_len CHECK (length(reason) BETWEEN 1 AND 500)
                );

                CREATE UNIQUE INDEX uq_super_admin_requests_pending_target
                  ON operator.super_admin_requests (target_user_id) WHERE status = 'PENDING';

                ALTER TABLE operator.super_admin_requests ENABLE ROW LEVEL SECURITY;
                ALTER TABLE operator.super_admin_requests FORCE ROW LEVEL SECURITY;

                CREATE FUNCTION operator.current_operator_role()
                RETURNS text
                LANGUAGE sql
                STABLE
                SECURITY DEFINER
                SET search_path = pg_catalog
                AS $$
                  SELECT o.role
                  FROM operator.operators o
                  WHERE o.user_id = platform.current_actor_user_id()
                    AND o.status = 'ACTIVE'
                $$;
                ALTER FUNCTION operator.current_operator_role() OWNER TO athera_migrator;
                REVOKE ALL ON FUNCTION operator.current_operator_role() FROM PUBLIC;

                CREATE POLICY p_super_admin_requests_migrator_all
                  ON operator.super_admin_requests FOR ALL TO athera_migrator USING (true) WITH CHECK (true);

                CREATE FUNCTION operator.enforce_super_admin_approval()
                RETURNS trigger
                LANGUAGE plpgsql
                SECURITY DEFINER
                SET search_path = pg_catalog
                AS $$
                BEGIN
                  IF session_user = 'athera_operator'
                     AND NEW.role = 'SUPER_ADMIN'
                     AND NEW.status = 'ACTIVE'
                     AND (OLD.role IS DISTINCT FROM 'SUPER_ADMIN' OR OLD.status IS DISTINCT FROM 'ACTIVE') THEN
                    IF NOT EXISTS (
                      SELECT 1
                      FROM operator.super_admin_requests r
                      WHERE r.target_user_id = NEW.user_id
                        AND r.status = 'APPROVED'
                        AND r.decided_by_user_id = platform.current_actor_user_id()
                        AND r.decided_at_utc = now()
                        AND r.expires_at_utc > r.decided_at_utc
                    ) THEN
                      RAISE EXCEPTION 'promotion to super admin requires an approved request by the acting super admin in the same transaction' USING ERRCODE = 'raise_exception';
                    END IF;
                  END IF;
                  RETURN NEW;
                END;
                $$;
                ALTER FUNCTION operator.enforce_super_admin_approval() OWNER TO athera_migrator;

                CREATE TRIGGER trg_operators_enforce_super_admin_approval
                  BEFORE UPDATE ON operator.operators
                  FOR EACH ROW EXECUTE FUNCTION operator.enforce_super_admin_approval();

                DROP POLICY IF EXISTS p_operators_operator_own_active ON operator.operators;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_operator') THEN
                    GRANT EXECUTE ON FUNCTION operator.current_operator_role() TO athera_operator;
                    GRANT INSERT ON TABLE operator.operators TO athera_operator;
                    GRANT UPDATE (role, status, disabled_at_utc, version) ON TABLE operator.operators TO athera_operator;
                    GRANT SELECT, INSERT ON TABLE operator.super_admin_requests TO athera_operator;
                    GRANT UPDATE (status, decided_by_user_id, decided_at_utc, decision_reason, version) ON TABLE operator.super_admin_requests TO athera_operator;

                    CREATE POLICY p_operators_operator_select_roster
                      ON operator.operators FOR SELECT TO athera_operator
                      USING (operator.current_operator_role() IS NOT NULL);
                    CREATE POLICY p_operators_operator_insert
                      ON operator.operators FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_role() = 'SUPER_ADMIN' AND role <> 'SUPER_ADMIN');
                    CREATE POLICY p_operators_operator_update
                      ON operator.operators FOR UPDATE TO athera_operator
                      USING (operator.current_operator_role() = 'SUPER_ADMIN')
                      WITH CHECK (operator.current_operator_role() = 'SUPER_ADMIN');
                    CREATE POLICY p_super_admin_requests_operator_select
                      ON operator.super_admin_requests FOR SELECT TO athera_operator
                      USING (operator.current_operator_role() = 'SUPER_ADMIN');
                    CREATE POLICY p_super_admin_requests_operator_insert
                      ON operator.super_admin_requests FOR INSERT TO athera_operator
                      WITH CHECK (
                        operator.current_operator_role() = 'SUPER_ADMIN'
                        AND requested_by_user_id = platform.current_actor_user_id()
                        AND status = 'PENDING'
                        AND decided_by_user_id IS NULL
                        AND decided_at_utc IS NULL);
                    CREATE POLICY p_super_admin_requests_operator_update
                      ON operator.super_admin_requests FOR UPDATE TO athera_operator
                      USING (operator.current_operator_role() = 'SUPER_ADMIN' AND status = 'PENDING')
                      WITH CHECK (
                        operator.current_operator_role() = 'SUPER_ADMIN'
                        AND (decided_by_user_id = platform.current_actor_user_id()
                             OR (status = 'EXPIRED' AND decided_by_user_id IS NULL)));
                  END IF;
                END $$;
                """);
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY IF EXISTS p_operators_operator_select_roster ON operator.operators;
                DROP POLICY IF EXISTS p_operators_operator_insert ON operator.operators;
                DROP POLICY IF EXISTS p_operators_operator_update ON operator.operators;
                DROP POLICY IF EXISTS p_super_admin_requests_operator_select ON operator.super_admin_requests;
                DROP POLICY IF EXISTS p_super_admin_requests_operator_insert ON operator.super_admin_requests;
                DROP POLICY IF EXISTS p_super_admin_requests_operator_update ON operator.super_admin_requests;
                DROP POLICY IF EXISTS p_super_admin_requests_migrator_all ON operator.super_admin_requests;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_operator') THEN
                    REVOKE INSERT ON TABLE operator.operators FROM athera_operator;
                    REVOKE UPDATE (role, status, disabled_at_utc, version) ON TABLE operator.operators FROM athera_operator;
                    REVOKE SELECT, INSERT ON TABLE operator.super_admin_requests FROM athera_operator;
                    REVOKE UPDATE (status, decided_by_user_id, decided_at_utc, decision_reason, version) ON TABLE operator.super_admin_requests FROM athera_operator;
                    REVOKE EXECUTE ON FUNCTION operator.current_operator_role() FROM athera_operator;
                  END IF;
                END $$;

                DROP TRIGGER IF EXISTS trg_operators_enforce_super_admin_approval ON operator.operators;
                DROP FUNCTION IF EXISTS operator.enforce_super_admin_approval();
                DROP TABLE operator.super_admin_requests;
                DROP FUNCTION IF EXISTS operator.current_operator_role();

                CREATE POLICY p_operators_operator_own_active
                  ON operator.operators FOR SELECT TO athera_operator
                  USING (user_id = platform.current_actor_user_id() AND status = 'ACTIVE');

                ALTER TABLE operator.operators DROP CONSTRAINT ck_operators_role;
                ALTER TABLE operator.operators DROP COLUMN role;
                """);
        }

    }
}
