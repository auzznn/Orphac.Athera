using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M22_DevWorkspaceSubscription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "dev_subscription_paused",
                schema: "platform",
                table: "tenants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT UPDATE (dev_subscription_paused) ON TABLE platform.tenants TO athera_app;

                    CREATE POLICY p_tenants_dev_subscription_update
                      ON platform.tenants
                      FOR UPDATE
                      TO athera_app
                      USING (
                        tenant_id = platform.current_tenant_id()
                        AND platform.current_actor_user_id() = '11111111-1111-1111-1111-1111111111d0'::uuid
                        AND tenant_id IN (
                          'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01'::uuid,
                          'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01'::uuid
                        )
                      )
                      WITH CHECK (
                        tenant_id = platform.current_tenant_id()
                        AND platform.current_actor_user_id() = '11111111-1111-1111-1111-1111111111d0'::uuid
                        AND tenant_id IN (
                          'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01'::uuid,
                          'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01'::uuid
                        )
                      );
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY IF EXISTS p_tenants_dev_subscription_update ON platform.tenants;
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    REVOKE UPDATE (dev_subscription_paused) ON TABLE platform.tenants FROM athera_app;
                  END IF;
                END $$;
                """);

            migrationBuilder.DropColumn(
                name: "dev_subscription_paused",
                schema: "platform",
                table: "tenants");
        }
    }
}
