using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Orphac.Athera.Modules.Persistence.Migrations;

[DbContext(typeof(AtheraDbContext))]
[Migration("20261203121937_M53_LoginThrottles")]
public sealed class M53_LoginThrottles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            CREATE TABLE identity.login_throttles (
                user_id uuid NOT NULL,
                consecutive_failures integer NOT NULL,
                blocked_until timestamp with time zone NULL,
                updated_at timestamp with time zone NOT NULL,
                CONSTRAINT pk_login_throttles PRIMARY KEY (user_id),
                CONSTRAINT fk_login_throttles_asp_net_users_user_id
                    FOREIGN KEY (user_id) REFERENCES identity.asp_net_users("Id") ON DELETE CASCADE
            );

            ALTER TABLE identity.login_throttles ENABLE ROW LEVEL SECURITY;
            ALTER TABLE identity.login_throttles FORCE ROW LEVEL SECURITY;

            DO $$
            BEGIN
              IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE identity.login_throttles TO athera_app;

                CREATE POLICY p_login_throttles_actor
                  ON identity.login_throttles FOR ALL TO athera_app
                  USING (user_id = platform.current_actor_user_id())
                  WITH CHECK (user_id = platform.current_actor_user_id());
              END IF;

              IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                CREATE POLICY p_login_throttles_migrator_all
                  ON identity.login_throttles FOR ALL TO athera_migrator
                  USING (true)
                  WITH CHECK (true);
              END IF;
            END $$;
            """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            DROP TABLE identity.login_throttles;
            """);
}
