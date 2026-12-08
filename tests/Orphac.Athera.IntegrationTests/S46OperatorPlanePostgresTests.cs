using System.Diagnostics;
using System.Security.Cryptography;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.IntegrationTests;

public sealed class S46OperatorPlanePostgresTests
{
    private const string Password = "Pass!word1234";
    private const string OperatorCliPassword = "Operator!Pass12345";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task OperatorConsole_RoutesAbsentOnCustomerPlaneAndStartupGuardsThrow()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        using var operatorHost = fx.CreateOperatorPlaneFactory();
        var endpoints = operatorHost.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        Assert.Contains(endpoints, e => e.RoutePattern.RawText == "/api/operator/partners");

        using var customerHost = fx.CreateApiFactory();
        Assert.DoesNotContain(
            customerHost.Services.GetRequiredService<EndpointDataSource>().Endpoints,
            e => e.DisplayName?.Contains("/api/operator", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(
            customerHost.Services.GetRequiredService<EndpointDataSource>().Endpoints,
            e => (e as RouteEndpoint)?.RoutePattern.RawText == "/api/operator/partners");

        var missingConnection = Assert.ThrowsAny<Exception>(() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["Athera:Plane"] = "Operator",
                    ["ConnectionStrings:Runtime"] = fx.RuntimeConnectionString,
                    ["ConnectionStrings:Migrator"] = fx.MigratorConnectionString,
                    ["Security:AllowedBrowserOrigins:0"] = "http://127.0.0.1:3200",
                    ["Security:DocumentDownloadSigningKey"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
                };
                TestDataProtection.Shared.Value.AddTo(settings);
                config.AddInMemoryCollection(settings);
            });
        }).CreateClient());
        Assert.Contains("ConnectionStrings:Operator", missingConnection.ToString());

        var customerWithOperatorConnection = Assert.ThrowsAny<Exception>(() => fx.CreateApiFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["ConnectionStrings:Operator"] = fx.OperatorConnectionString
        }).CreateClient());
        Assert.Contains("ConnectionStrings:Operator", customerWithOperatorConnection.ToString());
    }

    [Fact]
    public async Task OperatorConsole_DeniesAnonymousNonOperatorPasswordOnlyAndDisabledOperator()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var world = await SeedWorldAsync(fx, factory);

        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/operator/partners")).StatusCode);

        // S51: a customer account cannot even authenticate on the operator plane —
        // the wrong-plane failure is indistinguishable from a wrong password.
        using var adminProbe = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        adminProbe.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");
        var csrf = await (await adminProbe.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(world.AdminEmail, Password, false))
        };
        loginReq.Headers.Add(csrf!.HeaderName, csrf.RequestToken);
        var wrongPlaneLogin = await adminProbe.SendAsync(loginReq);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPlaneLogin.StatusCode);
        Assert.Contains("invalid_credentials", await wrongPlaneLogin.Content.ReadAsStringAsync());

        using var passwordOnly = await TestAuthFlow.SignInAsync(factory, world.OperatorEmail, Password);
        var mfaDenied = await passwordOnly.GetAsync("/api/operator/partners");
        Assert.Equal(HttpStatusCode.Forbidden, mfaDenied.StatusCode);
        Assert.Contains("operator_mfa_required", await mfaDenied.Content.ReadAsStringAsync());

        using var mfaClient = await SignInOperatorWithMfaAsync(factory, world.OperatorEmail);
        Assert.Equal(HttpStatusCode.OK, (await mfaClient.GetAsync("/api/operator/partners")).StatusCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE operator.operators
                SET status = 'DISABLED', disabled_at_utc = {DateTimeOffset.UtcNow}, version = version + 1
                WHERE user_id = {world.OperatorId}
                """);
        }

        var disabledDenied = await mfaClient.GetAsync("/api/operator/partners");
        Assert.Equal(HttpStatusCode.Forbidden, disabledDenied.StatusCode);
        Assert.Contains("operator_forbidden", await disabledDenied.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OperatorConsole_ReadsSeededDirectoryAndNeverSerializesSecretMaterial()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var world = await SeedWorldAsync(fx, factory);
        using var client = await SignInOperatorWithMfaAsync(factory, world.OperatorEmail);

        var me = await client.GetFromJsonAsync<CurrentUserResponse>("/api/auth/me", JsonOptions);
        Assert.NotNull(me);
        Assert.True(me!.IsOperator);

        var partnersResponse = await client.GetAsync("/api/operator/partners");
        Assert.Equal(HttpStatusCode.OK, partnersResponse.StatusCode);
        var partnersBody = await partnersResponse.Content.ReadAsStringAsync();
        AssertSecretMaterialAbsent(partnersBody);
        var partners = JsonSerializer.Deserialize<OperatorPartnerListResponse>(partnersBody, JsonOptions);
        Assert.NotNull(partners);
        Assert.Equal(2, partners!.TotalCount);
        Assert.Equal(2, partners.Partners.Count);
        var nusa = partners.Partners.Single(p => p.Code == "NUSA");
        Assert.Equal(2, nusa.EntityCount);
        Assert.Equal(2, nusa.SeatsUsed);
        var smdr = partners.Partners.Single(p => p.Code == "SMDR");
        Assert.Equal(1, smdr.EntityCount);
        Assert.Equal(1, smdr.SeatsUsed);

        var detailResponse = await client.GetAsync($"/api/operator/partners/{world.NusaTenantId}");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detailBody = await detailResponse.Content.ReadAsStringAsync();
        AssertSecretMaterialAbsent(detailBody);
        var detail = JsonSerializer.Deserialize<OperatorPartnerDetailResponse>(detailBody, JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(2, detail!.Entities.Count);
        Assert.Equal(2, detail.Members.Count);
        Assert.Contains(detail.Members, m => m.Email == world.AdminEmail && m.MembershipStatus == "ACTIVE");
        Assert.Single(detail.PendingInvitations);
        Assert.Equal("invitee.s46@test.local", detail.PendingInvitations[0].Email);

        var usersResponse = await client.GetAsync("/api/operator/users?search=s46");
        Assert.Equal(HttpStatusCode.OK, usersResponse.StatusCode);
        var usersBody = await usersResponse.Content.ReadAsStringAsync();
        AssertSecretMaterialAbsent(usersBody);
        var users = JsonSerializer.Deserialize<OperatorUserListResponse>(usersBody, JsonOptions);
        Assert.NotNull(users);
        Assert.True(users!.TotalCount >= 3);
        Assert.Contains(users.Users, u => u.Email == world.OperatorEmail && u.IsOperator && u.WorkspaceCount == 0);

        var userDetailResponse = await client.GetAsync($"/api/operator/users/{world.AdminId}");
        Assert.Equal(HttpStatusCode.OK, userDetailResponse.StatusCode);
        var userDetailBody = await userDetailResponse.Content.ReadAsStringAsync();
        AssertSecretMaterialAbsent(userDetailBody);
        var userDetail = JsonSerializer.Deserialize<OperatorUserDetailResponse>(userDetailBody, JsonOptions);
        Assert.NotNull(userDetail);
        Assert.Equal("NUSA", Assert.Single(userDetail!.Memberships).TenantCode);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/operator/partners/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/operator/users/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task OperatorRole_NoActorOrNonOperatorActorReadsZeroRowsAndCannotReachBusinessTables()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var world = await SeedWorldAsync(fx, factory);

        await using var conn = new NpgsqlConnection(fx.OperatorConnectionString);
        await conn.OpenAsync();

        foreach (var actor in new[] { string.Empty, world.AdminId.ToString("D") })
        {
            await using var tx = await conn.BeginTransactionAsync();
            await using (var set = conn.CreateCommand())
            {
                set.Transaction = tx;
                set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
                set.Parameters.AddWithValue("actor", actor);
                await set.ExecuteNonQueryAsync();
            }

            foreach (var table in new[]
            {
                "platform.tenants",
                "platform.legal_entities",
                "identity.asp_net_users",
                "identity.user_accounts",
                "identity.tenant_memberships",
                "identity.entity_access_grants",
                "identity.user_invitations",
                "identity.user_sessions",
                "operator.operators",
                "operator.audit_events"
            })
            {
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = $"SELECT count(*) FROM {table}";
                Assert.Equal(0L, await cmd.ExecuteScalarAsync());
            }

            await tx.RollbackAsync();
        }

        await using var activeTx = await conn.BeginTransactionAsync();
        await using (var set = conn.CreateCommand())
        {
            set.Transaction = activeTx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
            set.Parameters.AddWithValue("actor", world.OperatorId.ToString("D"));
            await set.ExecuteNonQueryAsync();
        }

        await using (var allowed = conn.CreateCommand())
        {
            allowed.Transaction = activeTx;
            allowed.CommandText = "SELECT count(*) FROM platform.tenants";
            Assert.Equal(2L, await allowed.ExecuteScalarAsync());
        }

        await using var business = conn.CreateCommand();
        business.Transaction = activeTx;
        business.CommandText = "SELECT count(*) FROM gl.journal_entries";
        var pg = await Assert.ThrowsAsync<PostgresException>(() => business.ExecuteScalarAsync());
        Assert.Equal("42501", pg.SqlState);
        await activeTx.RollbackAsync();
    }

    [Fact]
    public async Task OperatorRole_GrantMatrixMatchesExactlyTheS50AllowList()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
        await conn.OpenAsync();

        await using (var role = conn.CreateCommand())
        {
            role.CommandText = "SELECT rolbypassrls, rolsuper, rolcreatedb, rolcreaterole FROM pg_roles WHERE rolname = 'athera_operator'";
            await using var reader = await role.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.False(reader.GetBoolean(0));
            Assert.False(reader.GetBoolean(1));
            Assert.False(reader.GetBoolean(2));
            Assert.False(reader.GetBoolean(3));
        }

        var fullTableAllowList = new HashSet<string>
        {
            "platform.tenants:SELECT",
            "platform.tenants:INSERT",
            "platform.legal_entities:SELECT",
            "platform.legal_entities:INSERT",
            "identity.user_accounts:SELECT",
            "identity.user_accounts:INSERT",
            "identity.tenant_memberships:SELECT",
            "identity.tenant_memberships:INSERT",
            "identity.entity_access_grants:SELECT",
            "identity.entity_access_grants:INSERT",
            "operator.operators:SELECT",
            "operator.operators:INSERT",
            "operator.super_admin_requests:SELECT",
            "operator.super_admin_requests:INSERT",
            "operator.audit_events:SELECT",
            "operator.audit_events:INSERT",
            "operator.workspace_profiles:SELECT",
            "operator.workspace_profiles:INSERT",
            "operator.workspace_profiles:UPDATE",
            "operator.subscription_terms:SELECT",
            "operator.subscription_terms:INSERT",
            "identity.account_setup_tokens:INSERT",
            "audit.audit_events:INSERT",
            "audit.account_security_events:INSERT",
            "approval.approval_policies:INSERT",
            "procurement.delivery_tolerance_policies:INSERT",
            "ap.invoice_match_policies:INSERT",
            "inventory.warehouses:INSERT",
            "inventory.locations:INSERT"
        };
        var actual = new HashSet<string>();
        var tables = new List<(string Schema, string Table)>();
        await using (var list = conn.CreateCommand())
        {
            list.CommandText = """
                SELECT schemaname, tablename
                FROM pg_tables
                WHERE schemaname NOT IN ('pg_catalog', 'information_schema')
                ORDER BY schemaname, tablename
                """;
            await using var reader = await list.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tables.Add((reader.GetString(0), reader.GetString(1)));
            }
        }

        foreach (var (schema, table) in tables)
        {
            foreach (var privilege in new[] { "SELECT", "INSERT", "UPDATE", "DELETE" })
            {
                await using var check = conn.CreateCommand();
                check.CommandText = "SELECT has_table_privilege('athera_operator', @table, @privilege)";
                check.Parameters.AddWithValue("table", $"{schema}.{table}");
                check.Parameters.AddWithValue("privilege", privilege);
                if ((bool)(await check.ExecuteScalarAsync())!)
                {
                    actual.Add($"{schema}.{table}:{privilege}");
                }
            }
        }

        // Column-only tables deliberately fail the table-wide privilege probe;
        // their exact columns are checked below.
        actual.Remove("identity.asp_net_users:SELECT");
        actual.Remove("identity.asp_net_users:INSERT");
        actual.Remove("identity.user_sessions:SELECT");
        actual.Remove("identity.user_invitations:SELECT");
        actual.Remove("identity.account_setup_tokens:SELECT");
        actual.Remove("identity.account_setup_tokens:UPDATE");
        actual.Remove("platform.tenants:UPDATE");
        actual.Remove("identity.user_accounts:UPDATE");
        actual.Remove("identity.user_sessions:UPDATE");
        actual.Remove("operator.operators:UPDATE");
        actual.Remove("operator.super_admin_requests:UPDATE");
        Assert.Equal(fullTableAllowList, actual);

        // platform.tenants UPDATE is column-only; the exact columns are pinned here.
        Assert.Equal(
            new HashSet<string> { "status", "name", "updated_at_utc", "version", "seat_limit" },
            await GrantedColumns(conn, "platform", "tenants", "UPDATE"));
        Assert.Equal(
            new HashSet<string> { "Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "EmailConfirmed", "SecurityStamp", "ConcurrencyStamp", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount" },
            await GrantedColumns(conn, "identity", "asp_net_users", "INSERT"));
        Assert.Equal(
            new HashSet<string> { "token_id", "user_id", "purpose", "expires_at_utc", "used_at_utc", "revoked_at_utc", "issued_by_operator_user_id", "created_at_utc" },
            await GrantedColumns(conn, "identity", "account_setup_tokens", "SELECT"));
        Assert.Equal(
            new HashSet<string> { "revoked_at_utc" },
            await GrantedColumns(conn, "identity", "account_setup_tokens", "UPDATE"));
        Assert.Equal(
            new HashSet<string> { "is_active", "updated_at_utc", "version" },
            await GrantedColumns(conn, "identity", "user_accounts", "UPDATE"));
        Assert.Equal(
            new HashSet<string> { "revoked_at" },
            await GrantedColumns(conn, "identity", "user_sessions", "UPDATE"));
        Assert.Equal(
            new HashSet<string> { "role", "status", "disabled_at_utc", "version" },
            await GrantedColumns(conn, "operator", "operators", "UPDATE"));
        Assert.Equal(
            new HashSet<string> { "status", "decided_by_user_id", "decided_at_utc", "decision_reason", "version" },
            await GrantedColumns(conn, "operator", "super_admin_requests", "UPDATE"));

        Assert.Equal(
            new HashSet<string> { "Id", "Email", "NormalizedEmail", "UserName", "TwoFactorEnabled", "LockoutEnd", "EmailConfirmed" },
            await GrantedColumns(conn, "identity", "asp_net_users"));
        Assert.Equal(
            new HashSet<string> { "session_id", "user_id", "created_at", "last_seen_at", "absolute_expiry", "idle_expiry", "revoked_at", "retired_at", "ip", "user_agent" },
            await GrantedColumns(conn, "identity", "user_sessions"));
        Assert.Equal(
            new HashSet<string>
            {
                "invitation_id", "tenant_id", "legal_entity_id", "invited_email", "role_template_code", "status",
                "invited_by_user_id", "accepted_by_user_id", "expires_at_utc", "created_at_utc", "updated_at_utc",
                "accepted_at_utc", "revoked_at_utc", "version"
            },
            await GrantedColumns(conn, "identity", "user_invitations"));
    }

    [Fact]
    public async Task OperatorMembershipTriggerAndAppendOnlyAuditAreEnforced()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var world = await SeedWorldAsync(fx, factory);

        await using (var db = fx.CreateMigratorDbContext())
        {
            db.TenantMemberships.Add(TenantMembership.Create(Guid.NewGuid(), world.NusaTenantId, world.OperatorId, DateTimeOffset.UtcNow));
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Contains("operator accounts cannot hold tenant memberships", ex.InnerException?.Message);
        }

        await using (var conn = new NpgsqlConnection(fx.OperatorConnectionString))
        {
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();
            await using var set = conn.CreateCommand();
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true)";
            set.Parameters.AddWithValue("actor", world.OperatorId.ToString("D"));
            await set.ExecuteNonQueryAsync();

            await using var insert = conn.CreateCommand();
            insert.Transaction = tx;
            insert.CommandText = """
                INSERT INTO operator.audit_events
                  (event_id, operator_user_id, session_id, event_type, tenant_id, subject_type, subject_id, reason, payload_json, ip, user_agent, occurred_at_utc)
                VALUES
                  (gen_random_uuid(), @operator, NULL, 'TEST_EVENT', NULL, 'Test', '1', NULL, '{}'::jsonb, NULL, NULL, now())
                """;
            insert.Parameters.AddWithValue("operator", world.OperatorId);
            Assert.Equal(1, await insert.ExecuteNonQueryAsync());

            foreach (var sql in new[]
            {
                "UPDATE operator.audit_events SET reason = 'changed'",
                "DELETE FROM operator.audit_events"
            })
            {
                await using (var savepoint = conn.CreateCommand())
                {
                    savepoint.Transaction = tx;
                    savepoint.CommandText = "SAVEPOINT before_mutation";
                    await savepoint.ExecuteNonQueryAsync();
                }
                await using var mutate = conn.CreateCommand();
                mutate.Transaction = tx;
                mutate.CommandText = sql;
                var ex = await Assert.ThrowsAsync<PostgresException>(() => mutate.ExecuteNonQueryAsync());
                Assert.Equal("42501", ex.SqlState);
                await using var rollback = conn.CreateCommand();
                rollback.Transaction = tx;
                rollback.CommandText = "ROLLBACK TO SAVEPOINT before_mutation";
                await rollback.ExecuteNonQueryAsync();
            }

            await tx.RollbackAsync();
        }

        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();
            await using (var insert = conn.CreateCommand())
            {
                insert.Transaction = tx;
                insert.CommandText = """
                    INSERT INTO operator.audit_events
                      (event_id, operator_user_id, session_id, event_type, tenant_id, subject_type, subject_id, reason, payload_json, ip, user_agent, occurred_at_utc)
                    VALUES
                      (gen_random_uuid(), @operator, NULL, 'TEST_EVENT', NULL, 'Test', '1', NULL, '{}'::jsonb, NULL, NULL, now())
                    """;
                insert.Parameters.AddWithValue("operator", world.OperatorId);
                Assert.Equal(1, await insert.ExecuteNonQueryAsync());
            }

            foreach (var sql in new[]
            {
                "UPDATE operator.audit_events SET reason = 'changed'",
                "DELETE FROM operator.audit_events"
            })
            {
                await using (var savepoint = conn.CreateCommand())
                {
                    savepoint.Transaction = tx;
                    savepoint.CommandText = "SAVEPOINT before_mutation";
                    await savepoint.ExecuteNonQueryAsync();
                }
                await using var mutate = conn.CreateCommand();
                mutate.Transaction = tx;
                mutate.CommandText = sql;
                var ex = await Assert.ThrowsAsync<PostgresException>(() => mutate.ExecuteNonQueryAsync());
                Assert.Contains("append-only", ex.Message);
                await using var rollback = conn.CreateCommand();
                rollback.Transaction = tx;
                rollback.CommandText = "ROLLBACK TO SAVEPOINT before_mutation";
                await rollback.ExecuteNonQueryAsync();
            }

            await tx.RollbackAsync();
        }
    }

    [Fact]
    public async Task OperatorCliCreatesAuditsDisablesAndRevokesSessions()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        const string email = "cli.operator@test.local";
        var create = await RunApiCliAsync(fx,
        [
            "--create-operator", email,
            "--name", "CLI Operator"
        ], new Dictionary<string, string?>());
        Assert.Equal(0, create.ExitCode);
        Assert.Contains("Operator created", create.StandardOutput);
        var setupToken = ExtractSetupToken(create.StandardOutput);

        Guid operatorId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            operatorId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            var row = await db.Database.SqlQuery<string>($"SELECT status AS \"Value\" FROM operator.operators WHERE user_id = {operatorId}").SingleAsync();
            Assert.Equal("ACTIVE", row);
            var events = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.audit_events WHERE event_type = 'OPERATOR_CREATED' AND operator_user_id IS NULL").SingleAsync();
            Assert.Equal(1, events);
        }

        using var factory = fx.CreateOperatorPlaneFactory();
        await TestAuthFlow.RedeemAccountSetupAsync(factory, setupToken, OperatorCliPassword);
        using var signedIn = await TestAuthFlow.SignInAsync(factory, email, OperatorCliPassword);
        var disable = await RunApiCliAsync(fx, ["--disable-operator", email], new Dictionary<string, string?>());
        Assert.Equal(0, disable.ExitCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var status = await db.Database.SqlQuery<string>($"SELECT status AS \"Value\" FROM operator.operators WHERE user_id = {operatorId}").SingleAsync();
            Assert.Equal("DISABLED", status);
            var liveSessions = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM identity.user_sessions WHERE user_id = {operatorId} AND revoked_at IS NULL AND retired_at IS NULL").SingleAsync();
            Assert.Equal(0, liveSessions);
            var events = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.audit_events WHERE event_type = 'OPERATOR_DISABLED' AND operator_user_id IS NULL").SingleAsync();
            Assert.Equal(1, events);
        }

        const string existingEmail = "existing.operator@test.local";
        const string oldPassword = "Old!Pass12345";
        await fx.CreateTestUserAsync(existingEmail, "Existing Operator", oldPassword);
        var refuse = await RunApiCliAsync(fx,
        [
            "--create-operator", existingEmail,
            "--name", "Existing Operator"
        ], new Dictionary<string, string?>());
        Assert.NotEqual(0, refuse.ExitCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var existingUserId = await db.Users.Where(u => u.Email == existingEmail).Select(u => u.Id).SingleAsync();
            var operatorRows = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.operators WHERE user_id = {existingUserId}").SingleAsync();
            Assert.Equal(0, operatorRows);
            var createdEvents = await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM operator.audit_events WHERE event_type = 'OPERATOR_CREATED'").SingleAsync();
            Assert.Equal(1, createdEvents);
        }

        // The refused account is not an operator; as a customer subject it signs in on the customer plane.
        using var customerFactory = fx.CreateApiFactory();
        using var oldPasswordSignIn = await TestAuthFlow.SignInAsync(customerFactory, existingEmail, oldPassword);
    }


    [Fact]
    public async Task OperatorMigration_DownUpUpRestoresTheOperatorPlane()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using var db = fx.CreateMigratorDbContext();

        await db.Database.MigrateAsync("20261206015204_M56_AssistantConversationControls");
        var schemaAfterDown = await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM pg_namespace WHERE nspname = 'operator') AS \"Value\"").SingleAsync();
        Assert.False(schemaAfterDown);
        var platformFunctionAfterDown = await db.Database.SqlQuery<bool>($"""
            SELECT EXISTS (
              SELECT 1
              FROM pg_proc p
              JOIN pg_namespace n ON n.oid = p.pronamespace
              CROSS JOIN LATERAL aclexplode(p.proacl) acl
              JOIN pg_roles r ON r.oid = acl.grantee
              WHERE n.nspname = 'platform'
                AND p.proname = 'current_actor_user_id'
                AND r.rolname = 'athera_operator'
                AND acl.privilege_type = 'EXECUTE'
            ) AS "Value"
            """).SingleAsync();
        Assert.False(platformFunctionAfterDown);

        await db.Database.MigrateAsync();
        var schemaAfterUp = await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM pg_namespace WHERE nspname = 'operator') AS \"Value\"").SingleAsync();
        Assert.True(schemaAfterUp);
        var triggerAfterUp = await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM pg_trigger WHERE tgname = 'trg_tenant_memberships_reject_operator') AS \"Value\"").SingleAsync();
        Assert.True(triggerAfterUp);
        var platformFunctionAfterUp = await db.Database.SqlQuery<bool>($"""
            SELECT EXISTS (
              SELECT 1
              FROM pg_proc p
              JOIN pg_namespace n ON n.oid = p.pronamespace
              CROSS JOIN LATERAL aclexplode(p.proacl) acl
              JOIN pg_roles r ON r.oid = acl.grantee
              WHERE n.nspname = 'platform'
                AND p.proname = 'current_actor_user_id'
                AND r.rolname = 'athera_operator'
                AND acl.privilege_type = 'EXECUTE'
            ) AS "Value"
            """).SingleAsync();
        Assert.True(platformFunctionAfterUp);

        await db.Database.MigrateAsync();
        var schemaAfterSecondUp = await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM pg_namespace WHERE nspname = 'operator') AS \"Value\"").SingleAsync();
        Assert.True(schemaAfterSecondUp);
    }

    [Fact]
    public async Task AppRoleKeepsTenantIsolationAndOperatorMembershipInsertFails()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateOperatorPlaneFactory();
        var world = await SeedWorldAsync(fx, factory);

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await using (var set = conn.CreateCommand())
        {
            set.Transaction = tx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true), set_config('app.tenant_id', @tenant, true)";
            set.Parameters.AddWithValue("actor", world.AdminId.ToString("D"));
            set.Parameters.AddWithValue("tenant", world.NusaTenantId.ToString("D"));
            await set.ExecuteNonQueryAsync();
        }

        await using (var tenants = conn.CreateCommand())
        {
            tenants.Transaction = tx;
            tenants.CommandText = "SELECT code FROM platform.tenants ORDER BY code";
            await using var reader = await tenants.ExecuteReaderAsync();
            var codes = new List<string>();
            while (await reader.ReadAsync())
            {
                codes.Add(reader.GetString(0));
            }
            Assert.Equal(["NUSA"], codes);
        }

        await using (var ownOperatorRows = conn.CreateCommand())
        {
            ownOperatorRows.Transaction = tx;
            ownOperatorRows.CommandText = "SELECT count(*) FROM operator.operators";
            Assert.Equal(0L, await ownOperatorRows.ExecuteScalarAsync());
        }

        await using (var insert = conn.CreateCommand())
        {
            insert.Transaction = tx;
            insert.CommandText = """
                INSERT INTO identity.tenant_memberships
                  (membership_id, tenant_id, user_id, status, created_at_utc, updated_at_utc, revoked_at_utc, version)
                VALUES
                  (gen_random_uuid(), @tenant, @operator, 'ACTIVE', now(), now(), NULL, 1)
                """;
            insert.Parameters.AddWithValue("tenant", world.NusaTenantId);
            insert.Parameters.AddWithValue("operator", world.OperatorId);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync());
            Assert.Contains("operator accounts cannot hold tenant memberships", ex.Message);
        }

        await tx.RollbackAsync();

        await using var operatorTx = await conn.BeginTransactionAsync();
        await using (var set = conn.CreateCommand())
        {
            set.Transaction = operatorTx;
            set.CommandText = "SELECT set_config('app.actor_user_id', @actor, true), set_config('app.tenant_id', '', true)";
            set.Parameters.AddWithValue("actor", world.OperatorId.ToString("D"));
            await set.ExecuteNonQueryAsync();
        }
        await using (var ownOperatorRows = conn.CreateCommand())
        {
            ownOperatorRows.Transaction = operatorTx;
            ownOperatorRows.CommandText = "SELECT count(*) FROM operator.operators WHERE user_id = @operator";
            ownOperatorRows.Parameters.AddWithValue("operator", world.OperatorId);
            Assert.Equal(1L, await ownOperatorRows.ExecuteScalarAsync());
        }
        await operatorTx.RollbackAsync();
    }

    private static async Task<HashSet<string>> GrantedColumns(NpgsqlConnection conn, string schema, string table, string privilege = "SELECT")
    {
        var granted = new HashSet<string>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT column_name
            FROM information_schema.columns
            WHERE table_schema = @schema AND table_name = @table
            ORDER BY ordinal_position
            """;
        cmd.Parameters.AddWithValue("schema", schema);
        cmd.Parameters.AddWithValue("table", table);
        var columns = new List<string>();
        await using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                columns.Add(reader.GetString(0));
            }
        }

        foreach (var column in columns)
        {
            await using var check = conn.CreateCommand();
            check.CommandText = "SELECT has_column_privilege('athera_operator', @tableName, @column, @privilege)";
            check.Parameters.AddWithValue("privilege", privilege);
            check.Parameters.AddWithValue("tableName", $"{schema}.{table}");
            check.Parameters.AddWithValue("column", column);
            if ((bool)(await check.ExecuteScalarAsync())!)
            {
                granted.Add(column);
            }
        }

        return granted;
    }

    private static void AssertSecretMaterialAbsent(string body)
    {
        foreach (var forbidden in new[] { "passwordHash", "PasswordHash", "securityStamp", "SecurityStamp", "protectedTicket", "protected_ticket", "tokenHash", "token_hash", "passkeyState", "passkey_state" })
        {
            Assert.DoesNotContain(forbidden, body);
        }
    }

    private sealed record World(
        Guid OperatorId,
        string OperatorEmail,
        Guid AdminId,
        string AdminEmail,
        Guid MemberId,
        string MemberEmail,
        Guid InviteeId,
        Guid NusaTenantId,
        Guid SamudraTenantId);

    private static async Task<World> SeedWorldAsync(PostgresTestDatabaseFixture fx, WebApplicationFactory<Program> factory)
    {
        var operatorId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var inviteeId = Guid.NewGuid();
        const string operatorEmail = "operator.s46@test.local";
        const string adminEmail = "admin.s46@test.local";
        const string memberEmail = "member.s46@test.local";
        var nusa = Guid.NewGuid();
        var smdr = Guid.NewGuid();

        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var (id, email) in new[]
            {
                (operatorId, operatorEmail),
                (adminId, adminEmail),
                (memberId, memberEmail),
                (inviteeId, "invitee.s46@test.local")
            })
            {
                var result = await users.CreateAsync(new ApplicationUser
                {
                    Id = id,
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                }, Password);
                Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        await using var db = fx.CreateMigratorDbContext();
        db.UserAccounts.AddRange(
            UserAccount.Create(operatorId, "Sales Operator", "en-US", now),
            UserAccount.Create(adminId, "Nusa Admin", "en-US", now),
            UserAccount.Create(memberId, "Nusa Member", "en-US", now),
            UserAccount.Create(inviteeId, "invitee.s46@test.local", "en-US", now));
        db.Tenants.AddRange(
            Tenant.Create(nusa, "NUSA", "PT Nusantara Niaga Utama", now),
            Tenant.Create(smdr, "SMDR", "CV Samudra Teknik Mandiri", now));
        var nusaJakarta = Guid.NewGuid();
        var nusaSurabaya = Guid.NewGuid();
        var smdrBandung = Guid.NewGuid();
        db.LegalEntities.AddRange(
            LegalEntity.Create(nusaJakarta, nusa, "NUSA-JKT", "PT Nusantara Distribusi Jakarta", null, "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(nusaSurabaya, nusa, "NUSA-SBY", "PT Nusantara Niaga Surabaya", null, "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(smdrBandung, smdr, "SMDR-BDG", "CV Samudra Teknik Bandung", null, "IDR", "ID", "Asia/Jakarta", now));
        db.TenantMemberships.AddRange(
            TenantMembership.Create(Guid.NewGuid(), nusa, adminId, now),
            TenantMembership.Create(Guid.NewGuid(), nusa, memberId, now),
            TenantMembership.Create(Guid.NewGuid(), smdr, memberId, now));
        db.EntityAccessGrants.AddRange(
            EntityAccessGrant.Create(Guid.NewGuid(), nusa, nusaJakarta, adminId, PermissionCodes.AdminManage, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), nusa, nusaJakarta, memberId, PermissionCodes.WorkspaceView, now, null, now));
        var (invitation, _) = UserInvitation.Create(
            Guid.NewGuid(), nusa, nusaJakarta, "invitee.s46@test.local", RoleTemplates.ProcurementOfficer,
            adminId, now.AddDays(2), now);
        db.UserInvitations.Add(invitation);
        await db.SaveChangesAsync();

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO operator.operators (user_id, display_name, role, status, created_at_utc, created_by, disabled_at_utc, version)
            VALUES ({operatorId}, 'Sales Operator', 'SUPER_ADMIN', 'ACTIVE', {now}, 'test', NULL, 1)
            """);
        return new World(operatorId, operatorEmail, adminId, adminEmail, memberId, memberEmail, inviteeId, nusa, smdr);
    }

    private static async Task<HttpClient> SignInOperatorWithMfaAsync(WebApplicationFactory<Program> factory, string email)
    {
        var client = await TestAuthFlow.SignInAsync(factory, email, Password);
        await TestAuthFlow.StepUpWithPasswordAsync(client, Password);
        var setup = await client.PostAsync("/api/auth/mfa/setup", null);
        if (setup.StatusCode == HttpStatusCode.OK)
        {
            var factor = (await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions))!;
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/mfa/verify",
                new MfaVerifyRequest(TestAuthFlow.ComputeTotpCode(factor.SharedKey)))).StatusCode);
        }
        else
        {
            Assert.Equal(HttpStatusCode.Conflict, setup.StatusCode);
        }

        return client;
    }


    private static string ExtractSetupToken(string cliOutput)
    {
        var match = System.Text.RegularExpressions.Regex.Match(cliOutput, @"#token=([^\s]+)");
        Assert.True(match.Success, $"CLI output did not contain a setup link: {cliOutput}");
        return match.Groups[1].Value;
    }

    private sealed record CliResult(int ExitCode, string StandardOutput, string StandardError);

    private static async Task<CliResult> RunApiCliAsync(
        PostgresTestDatabaseFixture fx,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string?> extraEnvironment)
    {
        var start = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.ArgumentList.Add("Orphac.Athera.Api.dll");
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["ConnectionStrings__Migrator"] = fx.MigratorConnectionString;
        start.Environment["ATHERA_DEMO_PASSWORD"] = "Different!Pass123";
        start.Environment["OperatorConsole__CustomerAppBaseUrl"] = "http://127.0.0.1:3200";
        start.Environment["OperatorConsole__BaseUrl"] = "http://127.0.0.1:3300";
        foreach (var (key, value) in extraEnvironment)
        {
            if (value is not null)
            {
                start.Environment[key] = value;
            }
        }

        using var process = Process.Start(start)!;
        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return new CliResult(process.ExitCode, stdout, stderr);
    }
}
