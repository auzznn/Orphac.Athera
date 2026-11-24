using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orphac.Athera.Modules.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M19_AccountSessionSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "asp_net_user_passkeys",
                schema: "identity",
                columns: table => new
                {
                    CredentialId = table.Column<byte[]>(type: "bytea", maxLength: 1024, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Data = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asp_net_user_passkeys", x => x.CredentialId);
                    table.ForeignKey(
                        name: "FK_asp_net_user_passkeys_asp_net_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "asp_net_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "login_challenges",
                schema: "identity",
                columns: table => new
                {
                    challenge_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    security_stamp = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    remember_me = table.Column<bool>(type: "boolean", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_login_challenges", x => x.challenge_id);
                    table.ForeignKey(
                        name: "FK_login_challenges_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "asp_net_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_sessions",
                schema: "identity",
                columns: table => new
                {
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    absolute_expiry = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    idle_expiry = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    auth_time = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    amr = table.Column<string[]>(type: "text[]", nullable: false),
                    sudo_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ip = table.Column<IPAddress>(type: "inet", nullable: true),
                    user_agent = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    protected_ticket = table.Column<byte[]>(type: "bytea", nullable: false),
                    passkey_state = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    passkey_operation = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    passkey_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_sessions", x => x.session_id);
                    table.ForeignKey(
                        name: "FK_user_sessions_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "asp_net_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "account_security_events",
                schema: "audit",
                columns: table => new
                {
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    event_type = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    ip = table.Column<IPAddress>(type: "inet", nullable: true),
                    user_agent = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_security_events", x => x.event_id);
                    table.ForeignKey(
                        name: "FK_account_security_events_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "asp_net_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_account_security_events_user_sessions_session_id",
                        column: x => x.session_id,
                        principalSchema: "identity",
                        principalTable: "user_sessions",
                        principalColumn: "session_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (
                    SELECT 1 FROM identity.asp_net_user_tokens
                    WHERE "Value" IS NOT NULL AND left("Value", 4) <> 'dp1:'
                  ) THEN
                    RAISE EXCEPTION 'identity.asp_net_user_tokens contains unprotected values. Run --protect-identity-tokens with migrator credentials and the Data Protection ring before applying M19.';
                  END IF;
                END $$;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "ck_asp_net_user_tokens_protected",
                schema: "identity",
                table: "asp_net_user_tokens",
                sql: "\"Value\" IS NULL OR left(\"Value\", 4) = 'dp1:'");

            migrationBuilder.Sql("""
                ALTER TABLE identity.user_sessions ENABLE ROW LEVEL SECURITY;
                ALTER TABLE identity.user_sessions FORCE ROW LEVEL SECURITY;

                ALTER TABLE identity.login_challenges ENABLE ROW LEVEL SECURITY;
                ALTER TABLE identity.login_challenges FORCE ROW LEVEL SECURITY;

                ALTER TABLE identity.asp_net_user_tokens ENABLE ROW LEVEL SECURITY;
                ALTER TABLE identity.asp_net_user_tokens FORCE ROW LEVEL SECURITY;

                ALTER TABLE identity.asp_net_user_passkeys ENABLE ROW LEVEL SECURITY;
                ALTER TABLE identity.asp_net_user_passkeys FORCE ROW LEVEL SECURITY;

                ALTER TABLE audit.account_security_events ENABLE ROW LEVEL SECURITY;
                ALTER TABLE audit.account_security_events FORCE ROW LEVEL SECURITY;

                CREATE OR REPLACE FUNCTION audit.deny_account_security_event_mutation()
                RETURNS trigger
                LANGUAGE plpgsql
                SET search_path = pg_catalog
                AS $$
                BEGIN
                  RAISE EXCEPTION 'audit.account_security_events is append-only';
                END;
                $$;

                CREATE TRIGGER trg_account_security_events_append_only
                  BEFORE UPDATE OR DELETE ON audit.account_security_events
                  FOR EACH ROW EXECUTE FUNCTION audit.deny_account_security_event_mutation();

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT SELECT, INSERT, UPDATE ON TABLE identity.user_sessions TO athera_app;
                    GRANT SELECT, INSERT, DELETE ON TABLE identity.login_challenges TO athera_app;
                    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE identity.asp_net_user_passkeys TO athera_app;
                    GRANT SELECT, INSERT ON TABLE audit.account_security_events TO athera_app;

                    REVOKE DELETE ON TABLE identity.asp_net_users, identity.user_accounts FROM athera_app;

                    CREATE POLICY p_user_sessions_actor
                      ON identity.user_sessions FOR ALL TO athera_app
                      USING (user_id = platform.current_actor_user_id())
                      WITH CHECK (user_id = platform.current_actor_user_id());

                    CREATE POLICY p_login_challenges_actor
                      ON identity.login_challenges FOR ALL TO athera_app
                      USING (user_id = platform.current_actor_user_id())
                      WITH CHECK (user_id = platform.current_actor_user_id());

                    CREATE POLICY p_asp_net_user_tokens_actor
                      ON identity.asp_net_user_tokens FOR ALL TO athera_app
                      USING ("UserId" = platform.current_actor_user_id())
                      WITH CHECK ("UserId" = platform.current_actor_user_id());

                    CREATE POLICY p_asp_net_user_passkeys_actor
                      ON identity.asp_net_user_passkeys FOR ALL TO athera_app
                      USING ("UserId" = platform.current_actor_user_id())
                      WITH CHECK ("UserId" = platform.current_actor_user_id());

                    CREATE POLICY p_account_security_events_select
                      ON audit.account_security_events FOR SELECT TO athera_app
                      USING (user_id = platform.current_actor_user_id());

                    CREATE POLICY p_account_security_events_insert
                      ON audit.account_security_events FOR INSERT TO athera_app
                      WITH CHECK (user_id IS NOT DISTINCT FROM platform.current_actor_user_id());
                  END IF;

                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_migrator') THEN
                    CREATE POLICY p_user_sessions_migrator_all ON identity.user_sessions FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_login_challenges_migrator_all ON identity.login_challenges FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_asp_net_user_tokens_migrator_all ON identity.asp_net_user_tokens FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_asp_net_user_passkeys_migrator_all ON identity.asp_net_user_passkeys FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                    CREATE POLICY p_account_security_events_migrator_all ON audit.account_security_events FOR ALL TO athera_migrator USING (true) WITH CHECK (true);
                  END IF;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_account_security_events_session_id",
                schema: "audit",
                table: "account_security_events",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "IX_account_security_events_user_id",
                schema: "audit",
                table: "account_security_events",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_asp_net_user_passkeys_UserId",
                schema: "identity",
                table: "asp_net_user_passkeys",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_login_challenges_user_id",
                schema: "identity",
                table: "login_challenges",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_user_id",
                schema: "identity",
                table: "user_sessions",
                column: "user_id");
        }

        /// <inheritdoc />
        /// <remarks>
        /// Forward-only for real data: refuses to drop populated session,
        /// passkey, challenge or account-security audit rows rather than
        /// silently destroying them, and refuses to downgrade ciphertext in
        /// identity.asp_net_user_tokens back to plaintext-readable form.
        /// Empty-schema rollback remains supported for migration tests.
        /// </remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM identity.user_sessions)
                     OR EXISTS (SELECT 1 FROM audit.account_security_events)
                     OR EXISTS (SELECT 1 FROM identity.login_challenges)
                     OR EXISTS (SELECT 1 FROM identity.asp_net_user_passkeys) THEN
                    RAISE EXCEPTION 'M19 down-migration is guarded: session, challenge, passkey and account-security audit rows are not destroyed automatically.';
                  END IF;
                  IF EXISTS (
                    SELECT 1 FROM identity.asp_net_user_tokens
                    WHERE "Value" IS NOT NULL
                  ) THEN
                    RAISE EXCEPTION 'M19 down-migration is guarded: identity.asp_net_user_tokens still holds sealed dp1: values; decrypting them to plaintext via migration is not supported.';
                  END IF;
                END $$;
                """);

            migrationBuilder.Sql("""
                DROP POLICY IF EXISTS p_account_security_events_select ON audit.account_security_events;
                DROP POLICY IF EXISTS p_account_security_events_insert ON audit.account_security_events;
                DROP POLICY IF EXISTS p_account_security_events_migrator_all ON audit.account_security_events;
                DROP POLICY IF EXISTS p_asp_net_user_tokens_actor ON identity.asp_net_user_tokens;
                DROP POLICY IF EXISTS p_asp_net_user_tokens_migrator_all ON identity.asp_net_user_tokens;
                DROP POLICY IF EXISTS p_asp_net_user_passkeys_actor ON identity.asp_net_user_passkeys;
                DROP POLICY IF EXISTS p_asp_net_user_passkeys_migrator_all ON identity.asp_net_user_passkeys;

                DROP TRIGGER IF EXISTS trg_account_security_events_append_only ON audit.account_security_events;
                DROP FUNCTION IF EXISTS audit.deny_account_security_event_mutation();

                ALTER TABLE identity.asp_net_user_tokens DISABLE ROW LEVEL SECURITY;

                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'athera_app') THEN
                    GRANT DELETE ON TABLE identity.asp_net_users, identity.user_accounts TO athera_app;
                  END IF;
                END $$;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_asp_net_user_tokens_protected",
                schema: "identity",
                table: "asp_net_user_tokens");

            migrationBuilder.DropTable(
                name: "account_security_events",
                schema: "audit");

            migrationBuilder.DropTable(
                name: "asp_net_user_passkeys",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "login_challenges",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_sessions",
                schema: "identity");
        }
    }
}
