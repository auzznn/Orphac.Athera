using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M60_OperatorUserActions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_operator') THEN
                    GRANT UPDATE (is_active, updated_at_utc, version) ON TABLE identity.user_accounts TO athera_operator;
                    GRANT UPDATE (revoked_at) ON TABLE identity.user_sessions TO athera_operator;
                    GRANT INSERT ON TABLE audit.account_security_events TO athera_operator;

                    CREATE POLICY p_user_accounts_operator_update
                      ON identity.user_accounts FOR UPDATE TO athera_operator
                      USING (operator.current_operator_is_active())
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_user_sessions_operator_update
                      ON identity.user_sessions FOR UPDATE TO athera_operator
                      USING (operator.current_operator_is_active())
                      WITH CHECK (operator.current_operator_is_active());
                    CREATE POLICY p_account_security_events_operator_insert
                      ON audit.account_security_events FOR INSERT TO athera_operator
                      WITH CHECK (operator.current_operator_is_active());
                  END IF;
                END $$;
                """);
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY IF EXISTS p_user_accounts_operator_update ON identity.user_accounts;
                DROP POLICY IF EXISTS p_user_sessions_operator_update ON identity.user_sessions;
                DROP POLICY IF EXISTS p_account_security_events_operator_insert ON audit.account_security_events;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_operator') THEN
                    REVOKE UPDATE (is_active, updated_at_utc, version) ON TABLE identity.user_accounts FROM athera_operator;
                    REVOKE UPDATE (revoked_at) ON TABLE identity.user_sessions FROM athera_operator;
                    REVOKE INSERT ON TABLE audit.account_security_events FROM athera_operator;
                  END IF;
                END $$;
                """);
        }

    }
}
