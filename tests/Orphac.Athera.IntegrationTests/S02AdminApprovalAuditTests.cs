using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.IntegrationTests;

public sealed class S02AdminApprovalAuditTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task ChangedSecurityStampRejectsExistingCookieOnNextRequest()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var account = await fx.CreateTestUserAsync("stamp@test.local", "Stamp Test", "Pass!word1234");
        using var factory = fx.CreateApiFactory();
        using var client = await CreateSignedInClientAsync(factory, account.Email, account.Password);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(account.UserId.ToString());
            Assert.NotNull(user);
            Assert.True((await users.UpdateSecurityStampAsync(user)).Succeeded);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    private sealed record S02SeedWorld(
        Guid TenantAId,
        Guid EntityA1Id,
        Guid EntityA2Id,
        Guid TenantBId,
        Guid EntityB1Id,
        Guid AdminId,
        string AdminEmail,
        Guid SecondApproverId,
        string SecondApproverEmail,
        Guid OperatorId,
        string OperatorEmail,
        Guid UnassignedId,
        string UnassignedEmail,
        string Password);

    [Fact]
    public async Task S02_PG_01_M02MigrationUpDownUpAndForcedRlsVerified()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();

        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261117180435_M01_TenantAndLegalEntityWorkspace");

        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var downCmd = conn.CreateCommand();
            downCmd.CommandText = """
                SELECT count(*) FROM information_schema.tables
                WHERE table_schema IN ('approval', 'audit', 'integration')
                   OR (table_schema = 'identity' AND table_name = 'user_invitations');
                """;
            Assert.Equal(0L, Convert.ToInt64(await downCmd.ExecuteScalarAsync()));
        }

        await db.Database.MigrateAsync();

        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var rlsCmd = conn.CreateCommand();
            rlsCmd.CommandText = """
                SELECT count(*)
                FROM pg_class c
                JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE (
                    (n.nspname = 'identity' AND c.relname = 'user_invitations')
                    OR (n.nspname = 'approval' AND c.relname IN ('approval_policies', 'approval_cases', 'approval_decisions'))
                    OR (n.nspname = 'audit' AND c.relname = 'audit_events')
                    OR (n.nspname = 'integration' AND c.relname IN ('outbox_messages', 'inbox_receipts', 'command_idempotency'))
                )
                AND c.relrowsecurity
                AND c.relforcerowsecurity;
                """;
            Assert.Equal(8L, Convert.ToInt64(await rlsCmd.ExecuteScalarAsync()));
        }
    }

    [Fact]
    public async Task S02_PG_02_AuditEventsAndApprovalDecisionsAreAppendOnlyUnderRuntimeRole()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        var now = DateTimeOffset.UtcNow;
        var eventId = Guid.NewGuid();
        var caseId = Guid.NewGuid();
        var decisionId = Guid.NewGuid();

        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var policy = await migDb.ApprovalPolicies.FirstAsync(
                p => p.TenantId == world.TenantAId && p.LegalEntityId == world.EntityA1Id && p.PolicyCode == "SENSITIVE_ACCESS_CHANGE");

            var approvalCase = ApprovalCase.Create(
                caseId,
                world.TenantAId,
                world.EntityA1Id,
                policy.PolicyId,
                ApprovalActionTypes.EntityAccessGrantRequest,
                world.OperatorId,
                PermissionCodes.InventoryRead,
                "Audit append-only check",
                world.OperatorId,
                now);
            approvalCase.RecordDecision(world.AdminId, ApprovalDecisions.Approved, "Approved", now.AddSeconds(1));

            migDb.ApprovalCases.Add(approvalCase);
            migDb.ApprovalDecisions.Add(ApprovalDecision.Create(
                decisionId,
                world.TenantAId,
                world.EntityA1Id,
                caseId,
                world.OperatorId,
                world.AdminId,
                ApprovalDecisions.Approved,
                "Approved",
                false,
                now.AddSeconds(1)));
            migDb.AuditEvents.Add(AuditEvent.Append(
                eventId,
                world.TenantAId,
                world.EntityA1Id,
                world.AdminId,
                "TEST_EVENT",
                "Entity",
                world.EntityA1Id.ToString("D"),
                "Immutable event",
                "{}",
                now));
            await migDb.SaveChangesAsync();
        }

        await using var appConn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await appConn.OpenAsync();
        await using var tx = await appConn.BeginTransactionAsync();

        await using (var scopeCmd = appConn.CreateCommand())
        {
            scopeCmd.Transaction = tx;
            scopeCmd.CommandText = "SELECT set_config('app.tenant_id', @tid, true), set_config('app.actor_user_id', @uid, true);";
            scopeCmd.Parameters.AddWithValue("tid", world.TenantAId.ToString("D"));
            scopeCmd.Parameters.AddWithValue("uid", world.AdminId.ToString("D"));
            await scopeCmd.ExecuteNonQueryAsync();
        }

        // SELECT allowed inside tenant
        await using (var readAudit = appConn.CreateCommand())
        {
            readAudit.Transaction = tx;
            readAudit.CommandText = "SELECT count(*) FROM audit.audit_events WHERE event_id = @eid;";
            readAudit.Parameters.AddWithValue("eid", eventId);
            Assert.Equal(1L, Convert.ToInt64(await readAudit.ExecuteScalarAsync()));
        }

        // UPDATE / DELETE rejected with 42501 on audit_events and approval_decisions
        await AssertUpdateDeleteDeniedAsync(appConn, tx, "UPDATE audit.audit_events SET summary = 'tamper' WHERE event_id = @id;", eventId);
        await AssertUpdateDeleteDeniedAsync(appConn, tx, "DELETE FROM audit.audit_events WHERE event_id = @id;", eventId);
        await AssertUpdateDeleteDeniedAsync(appConn, tx, "UPDATE approval.approval_decisions SET reason = 'tamper' WHERE decision_id = @id;", decisionId);
        await AssertUpdateDeleteDeniedAsync(appConn, tx, "DELETE FROM approval.approval_decisions WHERE decision_id = @id;", decisionId);
    }

    [Fact]
    public async Task S02_API_01_InvitationExpiryRevocationAndRejoinNeverReactivatesStaleGrants()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        // Unassigned user holds an ACTIVE tenant membership with entity-scoped REVOKED A2
        // grants (sibling-entity revoke never touches tenant membership). Rejoin via a new
        // A1 invitation must not reactivate the stale A2 grants.
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var now = DateTimeOffset.UtcNow.AddMinutes(-20);
            migDb.TenantMemberships.Add(TenantMembership.Create(Guid.NewGuid(), world.TenantAId, world.UnassignedId, now));
            var staleA2Grants = new[]
            {
                EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA2Id, world.UnassignedId, PermissionCodes.WorkspaceView, now, null, now),
                EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA2Id, world.UnassignedId, PermissionCodes.FinanceRead, now, null, now)
            };
            foreach (var grant in staleA2Grants)
            {
                grant.Revoke(now.AddMinutes(10));
            }
            migDb.EntityAccessGrants.AddRange(staleA2Grants);
            await migDb.SaveChangesAsync();
        }

        using var factory = fx.CreateApiFactory();
        using var adminClient = await CreateSignedInClientAsync(factory, world.AdminEmail, world.Password);

        // Invitation create is step-up gated: unelevated call is denied before
        // any write, then the same request succeeds after proof.
        var createDenied = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest(world.UnassignedEmail, RoleTemplates.ProcurementOfficer, 24));
        Assert.Equal(HttpStatusCode.Forbidden, createDenied.StatusCode);
        Assert.Contains("step_up_required", await createDenied.Content.ReadAsStringAsync());
        await TestAuthFlow.StepUpWithPasswordAsync(adminClient, world.Password);

        // Create invite #1 and immediately revoke it
        var inv1Res = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest(world.UnassignedEmail, RoleTemplates.ProcurementOfficer, 24));
        Assert.Equal(HttpStatusCode.Created, inv1Res.StatusCode);
        var inv1 = await inv1Res.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);

        // Revoke via a fresh session (no inherited sudo) proves its own gate.
        using var revokeClient = await CreateSignedInClientAsync(factory, world.AdminEmail, world.Password);
        var revokeDenied = await revokeClient.PostAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations/{inv1!.InvitationId}/revoke",
            null);
        Assert.Equal(HttpStatusCode.Forbidden, revokeDenied.StatusCode);
        Assert.Contains("step_up_required", await revokeDenied.Content.ReadAsStringAsync());
        await TestAuthFlow.StepUpWithPasswordAsync(revokeClient, world.Password);
        var revokeInvRes = await revokeClient.PostAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations/{inv1.InvitationId}/revoke",
            null);
        Assert.Equal(HttpStatusCode.OK, revokeInvRes.StatusCode);

        // Create invite #2 and mark expired in DB
        var inv2Res = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest(world.UnassignedEmail, RoleTemplates.ProcurementOfficer, 24));
        var inv2 = await inv2Res.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var createdBack = DateTimeOffset.UtcNow.AddHours(-2);
            var expiredBack = DateTimeOffset.UtcNow.AddMinutes(-5);
            await migDb.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE identity.user_invitations SET created_at_utc = {createdBack}, expires_at_utc = {expiredBack} WHERE invitation_id = {inv2!.InvitationId}");
        }

        // Create invite #3 valid ONLY for A1 (NUSA-JKT)
        var inv3Res = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest(world.UnassignedEmail, RoleTemplates.ProcurementOfficer, 24));
        var inv3 = await inv3Res.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);

        // Wrong user email attempting to accept -> 403 (after step-up so the
        // denial is the original mismatch, not the elevation gate)
        using var wrongUserClient = await CreateSignedInClientAsync(factory, world.OperatorEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(wrongUserClient, world.Password);
        var mismatchRes = await wrongUserClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv3!.InviteToken));
        Assert.Equal(HttpStatusCode.Forbidden, mismatchRes.StatusCode);

        using var rejoinClient = await CreateSignedInClientAsync(factory, world.UnassignedEmail, world.Password);

        // Accept is step-up gated as well: denied without proof, then the
        // original denial/success matrix applies once elevated.
        var acceptDenied = await rejoinClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv3.InviteToken));
        Assert.Equal(HttpStatusCode.Forbidden, acceptDenied.StatusCode);
        Assert.Contains("step_up_required", await acceptDenied.Content.ReadAsStringAsync());
        await TestAuthFlow.StepUpWithPasswordAsync(rejoinClient, world.Password);

        // Revoked -> 409, Expired -> 410
        Assert.Equal(HttpStatusCode.Conflict, (await rejoinClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv1.InviteToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Gone, (await rejoinClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv2.InviteToken))).StatusCode);

        // Valid accept -> 200
        var acceptRes = await rejoinClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv3.InviteToken));
        Assert.Equal(HttpStatusCode.OK, acceptRes.StatusCode);

        // A1 accessible, stale A2 MUST remain inaccessible (404)!
        Assert.Equal(HttpStatusCode.OK, (await rejoinClient.GetAsync($"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await rejoinClient.GetAsync($"/api/workspaces/{world.TenantAId}/entities/{world.EntityA2Id}")).StatusCode);

        // A pre-existing privileged invitation (issued before the sensitive
        // classification) is refused at accept time with no persisted effect
        var (legacyInvite, legacyToken) = UserInvitation.Create(
            Guid.NewGuid(), world.TenantAId, world.EntityA1Id, world.UnassignedEmail,
            RoleTemplates.FinanceOfficer, world.AdminId,
            DateTimeOffset.UtcNow.AddHours(24), DateTimeOffset.UtcNow);
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            migDb.UserInvitations.Add(legacyInvite);
            await migDb.SaveChangesAsync();
        }

        var legacyAccept = await rejoinClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(legacyToken));
        Assert.Equal(HttpStatusCode.Forbidden, legacyAccept.StatusCode);
        Assert.Contains("sensitive_grant_requires_approval", await legacyAccept.Content.ReadAsStringAsync());

        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var legacy = await migDb.UserInvitations.SingleAsync(i => i.InvitationId == legacyInvite.InvitationId);
            Assert.Equal(InvitationStatuses.Pending, legacy.Status);
            var unassignedGrants = await migDb.EntityAccessGrants
                .Where(g => g.TenantId == world.TenantAId && g.UserId == world.UnassignedId && g.Status != GrantStatuses.Revoked)
                .Select(g => g.PermissionCode)
                .ToListAsync();
            Assert.DoesNotContain(unassignedGrants, PermissionCodes.IsSensitive);
        }
    }

    [Theory]
    [InlineData("SUSPENDED")]
    [InlineData("REVOKED")]
    public async Task S02_API_01b_InactiveTenantMembershipCannotAcceptInvitation(string seededStatus)
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        var now = DateTimeOffset.UtcNow;
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var inactive = TenantMembership.Create(Guid.NewGuid(), world.TenantAId, world.UnassignedId, now);
            if (seededStatus == "SUSPENDED")
            {
                inactive.Suspend(now);
            }
            else
            {
                inactive.Revoke(now);
            }
            migDb.TenantMemberships.Add(inactive);
            await migDb.SaveChangesAsync();
        }

        using var factory = fx.CreateApiFactory();
        using var adminClient = await CreateSignedInClientAsync(factory, world.AdminEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(adminClient, world.Password);

        var invRes = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest(world.UnassignedEmail, RoleTemplates.ProcurementOfficer, 24));
        Assert.Equal(HttpStatusCode.Created, invRes.StatusCode);
        var inv = await invRes.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);

        using var inviteeClient = await CreateSignedInClientAsync(factory, world.UnassignedEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(inviteeClient, world.Password);
        var acceptRes = await inviteeClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv!.InviteToken));
        Assert.Equal(HttpStatusCode.Forbidden, acceptRes.StatusCode);
        Assert.Contains("membership_inactive", await acceptRes.Content.ReadAsStringAsync());

        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var membership = await migDb.TenantMemberships.SingleAsync(
                m => m.TenantId == world.TenantAId && m.UserId == world.UnassignedId);
            Assert.Equal(seededStatus, membership.Status);

            var invitation = await migDb.UserInvitations.SingleAsync(i => i.InvitationId == inv.InvitationId);
            Assert.Equal(InvitationStatuses.Pending, invitation.Status);

            Assert.False(await migDb.EntityAccessGrants.AnyAsync(
                g => g.TenantId == world.TenantAId && g.LegalEntityId == world.EntityA1Id && g.UserId == world.UnassignedId));
        }
    }

    [Fact]
    public async Task S02_API_02_PrivilegeEscalationAndEntityBoundariesBlocked()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        using var factory = fx.CreateApiFactory();
        using var opClient = await CreateSignedInClientAsync(factory, world.OperatorEmail, world.Password);
        using var adminClient = await CreateSignedInClientAsync(factory, world.AdminEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(adminClient, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(opClient, world.Password);

        // Operator without admin.manage cannot invite or grant
        var opInvite = await opClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest("new@test.local", RoleTemplates.ProcurementOfficer, 24));
        Assert.Equal(HttpStatusCode.Forbidden, opInvite.StatusCode);

        var opGrant = await opClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/grants",
            new GrantPermissionRequest(world.OperatorId, PermissionCodes.AdminManage));
        Assert.Equal(HttpStatusCode.Forbidden, opGrant.StatusCode);

        // Operator without admin.manage targeting a DIFFERENT user is still denied
        var opOtherGrant = await opClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/grants",
            new GrantPermissionRequest(world.UnassignedId, PermissionCodes.InventoryRead));
        Assert.Equal(HttpStatusCode.Forbidden, opOtherGrant.StatusCode);

        // Unknown / escalated permission rejected with 400 Bad Request
        var craftGrant = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/grants",
            new GrantPermissionRequest(world.OperatorId, "superadmin.root"));
        Assert.Equal(HttpStatusCode.BadRequest, craftGrant.StatusCode);

        // Authorized admin self-grant refused with 403 self_grant_forbidden and no grant persisted
        var selfGrant = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/grants",
            new GrantPermissionRequest(world.AdminId, PermissionCodes.InventoryRead));
        Assert.Equal(HttpStatusCode.Forbidden, selfGrant.StatusCode);
        Assert.Contains("self_grant_forbidden", await selfGrant.Content.ReadAsStringAsync());
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            Assert.False(await migDb.EntityAccessGrants.AnyAsync(
                g => g.TenantId == world.TenantAId
                    && g.LegalEntityId == world.EntityA1Id
                    && g.UserId == world.AdminId
                    && g.PermissionCode == PermissionCodes.InventoryRead));
        }

        // Sensitive permissions cannot be granted directly, even by an
        // authorized elevated admin — they require a decided approval case
        foreach (var sensitivePerm in new[] { PermissionCodes.AdminManage, PermissionCodes.FinanceRead })
        {
            var sensitiveGrant = await adminClient.PostAsJsonAsync(
                $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/grants",
                new GrantPermissionRequest(world.OperatorId, sensitivePerm));
            Assert.Equal(HttpStatusCode.Forbidden, sensitiveGrant.StatusCode);
            Assert.Contains("sensitive_grant_requires_approval", await sensitiveGrant.Content.ReadAsStringAsync());
        }

        // Privileged role templates cannot be issued as invitations either
        foreach (var sensitiveTemplate in new[] { RoleTemplates.FinanceOfficer, RoleTemplates.EntityAdmin })
        {
            var sensitiveInvite = await adminClient.PostAsJsonAsync(
                $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
                new CreateInvitationRequest("new@test.local", sensitiveTemplate, 24));
            Assert.Equal(HttpStatusCode.Forbidden, sensitiveInvite.StatusCode);
            Assert.Contains("sensitive_grant_requires_approval", await sensitiveInvite.Content.ReadAsStringAsync());
        }

        // Self-issued invitation cannot be accepted by its own issuer
        // (non-sensitive template so self-denial is what is exercised)
        var selfInviteRes = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest(world.AdminEmail, RoleTemplates.ProcurementOfficer, 24));
        Assert.Equal(HttpStatusCode.Created, selfInviteRes.StatusCode);
        var selfInvite = await selfInviteRes.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);

        var selfAccept = await adminClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(selfInvite!.InviteToken));
        Assert.Equal(HttpStatusCode.Forbidden, selfAccept.StatusCode);
        Assert.Contains("self_grant_forbidden", await selfAccept.Content.ReadAsStringAsync());
        await using (var migDb2 = fx.CreateMigratorDbContext())
        {
            var invite = await migDb2.UserInvitations.SingleAsync(i => i.InvitationId == selfInvite.InvitationId);
            Assert.Equal(InvitationStatuses.Pending, invite.Status);
        }
    }

    [Fact]
    public async Task S02_API_02b_EntityScopedSuspendRevokePreservesSiblingAccess()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        var (a2OnlyId, _, _) = await fx.CreateTestUserAsync("a2only.s02@test.local", "A2 Only Member", world.Password);
        var (dualId, dualEmail, _) = await fx.CreateTestUserAsync("dual.s02@test.local", "Dual Entity Member", world.Password);

        var now = DateTimeOffset.UtcNow;
        var (siblingInvite, _) = UserInvitation.Create(
            Guid.NewGuid(), world.TenantAId, world.EntityA2Id, dualEmail,
            RoleTemplates.InventoryClerk, world.AdminId, now.AddHours(24), now);
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            migDb.TenantMemberships.AddRange(
                TenantMembership.Create(Guid.NewGuid(), world.TenantAId, a2OnlyId, now),
                TenantMembership.Create(Guid.NewGuid(), world.TenantAId, dualId, now));
            migDb.EntityAccessGrants.AddRange(
                EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA2Id, a2OnlyId, PermissionCodes.WorkspaceView, now, null, now),
                EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, dualId, PermissionCodes.WorkspaceView, now, null, now),
                EntityAccessGrant.Create(Guid.NewGuid(), world.TenantAId, world.EntityA2Id, dualId, PermissionCodes.WorkspaceView, now, null, now));
            migDb.UserInvitations.Add(siblingInvite);
            await migDb.SaveChangesAsync();
        }

        using var factory = fx.CreateApiFactory();
        using var adminClient = await CreateSignedInClientAsync(factory, world.AdminEmail, world.Password);
        using var dualClient = await CreateSignedInClientAsync(factory, dualEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(adminClient, world.Password);

        var overviewRes = await adminClient.GetAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/overview");
        Assert.Equal(HttpStatusCode.OK, overviewRes.StatusCode);
        var overview = await overviewRes.Content.ReadFromJsonAsync<AdminOverviewResponse>(JsonOptions);
        Assert.NotNull(overview);
        Assert.DoesNotContain(overview!.Members, m => m.UserId == a2OnlyId);
        Assert.Contains(overview.Members, m => m.UserId == dualId && m.MembershipStatus == "ACTIVE");

        // A2-only member cannot be suspended or revoked through entity A1
        Assert.Equal(HttpStatusCode.NotFound, (await adminClient.PostAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/members/{a2OnlyId}/suspend", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await adminClient.PostAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/members/{a2OnlyId}/revoke", null)).StatusCode);

        // Outstanding A1 invitation for the target exists before the transition
        var inv1Res = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest(dualEmail, RoleTemplates.InventoryClerk, 24));
        Assert.Equal(HttpStatusCode.Created, inv1Res.StatusCode);
        var inv1 = await inv1Res.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);

        // Suspend dual member on A1: scoped grant suspended, sibling A2 access preserved
        var suspendRes = await adminClient.PostAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/members/{dualId}/suspend", null);
        Assert.Equal(HttpStatusCode.OK, suspendRes.StatusCode);
        var suspend = await suspendRes.Content.ReadFromJsonAsync<MemberStatusResponse>(JsonOptions);
        Assert.Equal("SUSPENDED", suspend!.MembershipStatus);
        Assert.Equal(1, suspend.AffectedGrants);

        // Suspend canceled the outstanding A1 invitation (step up first so the
        // observed denial is the original invitation state, not the gate)
        await TestAuthFlow.StepUpWithPasswordAsync(dualClient, world.Password);
        var staleAccept = await dualClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv1!.InviteToken));
        Assert.Equal(HttpStatusCode.Conflict, staleAccept.StatusCode);
        Assert.Contains("invitation_revoked", await staleAccept.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NotFound, (await dualClient.GetAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await dualClient.GetAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA2Id}")).StatusCode);

        // A second invite issued after suspend is canceled by the revoke transition
        var inv2Res = await adminClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/invitations",
            new CreateInvitationRequest(dualEmail, RoleTemplates.InventoryClerk, 24));
        Assert.Equal(HttpStatusCode.Created, inv2Res.StatusCode);
        var inv2 = await inv2Res.Content.ReadFromJsonAsync<CreateInvitationResponse>(JsonOptions);

        // Revoke dual member on A1: all remaining A1 grants revoked, tenant membership intact
        var revokeRes = await adminClient.PostAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/members/{dualId}/revoke", null);
        Assert.Equal(HttpStatusCode.OK, revokeRes.StatusCode);
        var revoke = await revokeRes.Content.ReadFromJsonAsync<MemberStatusResponse>(JsonOptions);
        Assert.Equal("REVOKED", revoke!.MembershipStatus);
        Assert.Equal(1, revoke.AffectedGrants);

        // Revoke also canceled the second outstanding A1 invitation
        var staleAccept2 = await dualClient.PostAsJsonAsync("/api/invitations/accept", new AcceptInvitationRequest(inv2!.InviteToken));
        Assert.Equal(HttpStatusCode.Conflict, staleAccept2.StatusCode);
        Assert.Contains("invitation_revoked", await staleAccept2.Content.ReadAsStringAsync());

        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var a1Statuses = await migDb.EntityAccessGrants
                .Where(g => g.TenantId == world.TenantAId && g.LegalEntityId == world.EntityA1Id && g.UserId == dualId)
                .Select(g => g.Status)
                .ToListAsync();
            Assert.NotEmpty(a1Statuses);
            Assert.All(a1Statuses, s => Assert.Equal(GrantStatuses.Revoked, s));

            var a2Statuses = await migDb.EntityAccessGrants
                .Where(g => g.TenantId == world.TenantAId && g.LegalEntityId == world.EntityA2Id && g.UserId == dualId)
                .Select(g => g.Status)
                .ToListAsync();
            Assert.All(a2Statuses, s => Assert.Equal(GrantStatuses.Active, s));

            var membership = await migDb.TenantMemberships.SingleAsync(
                m => m.TenantId == world.TenantAId && m.UserId == dualId);
            Assert.Equal(MembershipStatuses.Active, membership.Status);

            // Sibling-entity invitation untouched by A1 transitions
            var a2Invite = await migDb.UserInvitations.SingleAsync(i => i.InvitationId == siblingInvite.InvitationId);
            Assert.Equal(InvitationStatuses.Pending, a2Invite.Status);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await dualClient.GetAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await dualClient.GetAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA2Id}")).StatusCode);

        var overview2Res = await adminClient.GetAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/overview");
        var overview2 = await overview2Res.Content.ReadFromJsonAsync<AdminOverviewResponse>(JsonOptions);
        Assert.Contains(overview2!.Members, m => m.UserId == dualId && m.MembershipStatus == "REVOKED" && m.Permissions.Count == 0);
    }

    [Fact]
    public async Task S02_API_03_ApprovalQueueRequiresWorkflowPermissionAndFiltersRequesterView()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        using var factory = fx.CreateApiFactory();
        using var requesterClient = await CreateSignedInClientAsync(factory, world.OperatorEmail, world.Password);
        using var reviewerClient = await CreateSignedInClientAsync(factory, world.SecondApproverEmail, world.Password);
        using var adminClient = await CreateSignedInClientAsync(factory, world.AdminEmail, world.Password);
        var casesPath = $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases";

        var requesterCreate = await requesterClient.PostAsJsonAsync(
            casesPath,
            new CreateApprovalCaseRequest("SENSITIVE_ACCESS_CHANGE", PermissionCodes.InventoryRead, "Requester-visible case"));
        Assert.Equal(HttpStatusCode.Created, requesterCreate.StatusCode);
        var requesterCase = await requesterCreate.Content.ReadFromJsonAsync<ApprovalCaseDto>(JsonOptions);

        var peerCreate = await adminClient.PostAsJsonAsync(
            casesPath,
            new CreateApprovalCaseRequest("SENSITIVE_ACCESS_CHANGE", PermissionCodes.InventoryManage, "Reviewer-only peer case"));
        Assert.Equal(HttpStatusCode.Created, peerCreate.StatusCode);
        var peerCase = await peerCreate.Content.ReadFromJsonAsync<ApprovalCaseDto>(JsonOptions);

        var requesterList = await requesterClient.GetAsync(casesPath);
        Assert.Equal(HttpStatusCode.OK, requesterList.StatusCode);
        var requesterPayload = await requesterList.Content.ReadFromJsonAsync<ApprovalCasesResponse>(JsonOptions);
        Assert.Contains(requesterPayload!.Cases, item => item.CaseId == requesterCase!.CaseId);
        Assert.DoesNotContain(requesterPayload.Cases, item => item.CaseId == peerCase!.CaseId);
        Assert.NotEmpty(requesterPayload.Policies);
        Assert.Contains(PermissionCodes.InventoryRead, requesterPayload.RequestablePermissions);

        var reviewerList = await reviewerClient.GetAsync(casesPath);
        Assert.Equal(HttpStatusCode.OK, reviewerList.StatusCode);
        var reviewerPayload = await reviewerList.Content.ReadFromJsonAsync<ApprovalCasesResponse>(JsonOptions);
        Assert.Contains(reviewerPayload!.Cases, item => item.CaseId == requesterCase!.CaseId);
        Assert.Contains(reviewerPayload.Cases, item => item.CaseId == peerCase!.CaseId);

        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var requestGrant = await migDb.EntityAccessGrants.SingleAsync(
                grant => grant.TenantId == world.TenantAId
                    && grant.LegalEntityId == world.EntityA1Id
                    && grant.UserId == world.OperatorId
                    && grant.PermissionCode == PermissionCodes.ApprovalRequest);
            requestGrant.Revoke(DateTimeOffset.UtcNow);
            await migDb.SaveChangesAsync();
        }

        var unrelatedGrantList = await requesterClient.GetAsync(casesPath);
        Assert.Equal(HttpStatusCode.Forbidden, unrelatedGrantList.StatusCode);
        var denialBody = await unrelatedGrantList.Content.ReadAsStringAsync();
        Assert.Contains("insufficient_entity_permission", denialBody);
        Assert.DoesNotContain("Requester-visible case", denialBody);
        Assert.DoesNotContain("Reviewer-only peer case", denialBody);
        Assert.DoesNotContain("SENSITIVE_ACCESS_CHANGE", denialBody);
        Assert.DoesNotContain(PermissionCodes.AdminManage, denialBody);
    }

    [Fact]
    public async Task S02_API_03_FourEyesApprovalIdempotencyConcurrencyAndMfaEnforcement()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        using var factory = fx.CreateApiFactory();
        using var requesterClient = await CreateSignedInClientAsync(factory, world.OperatorEmail, world.Password);
        using var approver1Client = await CreateSignedInClientAsync(factory, world.AdminEmail, world.Password);
        using var approver2Client = await CreateSignedInClientAsync(factory, world.SecondApproverEmail, world.Password);

        // Grant Operator approval.request on A1 cleanly before test
        var requestBody = new CreateApprovalCaseRequest("SENSITIVE_ACCESS_CHANGE", PermissionCodes.InventoryRead, "Cycle count support");

        using var req1 = new HttpRequestMessage(HttpMethod.Post, $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases")
        {
            Content = JsonContent.Create(requestBody)
        };
        req1.Headers.Add("Idempotency-Key", "s02-case-001");
        var res1 = await requesterClient.SendAsync(req1);
        Assert.Equal(HttpStatusCode.Created, res1.StatusCode);
        var createdCase = await res1.Content.ReadFromJsonAsync<ApprovalCaseDto>(JsonOptions);

        // Repeat with same Idempotency-Key returns same CaseId without duplicate creation
        using var req2 = new HttpRequestMessage(HttpMethod.Post, $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases")
        {
            Content = JsonContent.Create(requestBody)
        };
        req2.Headers.Add("Idempotency-Key", "s02-case-001");
        var res2 = await requesterClient.SendAsync(req2);
        var repeatedCase = await res2.Content.ReadFromJsonAsync<ApprovalCaseDto>(JsonOptions);
        Assert.Equal(createdCase!.CaseId, repeatedCase!.CaseId);

        // Self-approval rejected 403
        var selfApproveRes = await requesterClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases/{createdCase.CaseId}/decide",
            new DecideApprovalCaseRequest(ApprovalDecisions.Approved, "Try self-approve"));
        Assert.Equal(HttpStatusCode.Forbidden, selfApproveRes.StatusCode);

        // DB constraint proof: raw update setting decided_by_user_id = requested_by_user_id fails with 23514
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var checkEx = await Assert.ThrowsAsync<PostgresException>(async () =>
                await migDb.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE approval.approval_cases SET decided_by_user_id = requested_by_user_id WHERE case_id = {createdCase.CaseId}"));
            Assert.Equal("23514", checkEx.SqlState);
        }

        // Concurrent dual-approver race: 1 succeeds (200), 1 fails (409 Conflict)
        var t1 = approver1Client.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases/{createdCase.CaseId}/decide",
            new DecideApprovalCaseRequest(ApprovalDecisions.Approved, "Controller 1 approves"));
        var t2 = approver2Client.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases/{createdCase.CaseId}/decide",
            new DecideApprovalCaseRequest(ApprovalDecisions.Approved, "Controller 2 approves"));

        var responses = await Task.WhenAll(t1, t2);
        var codes = responses.Select(r => r.StatusCode).OrderBy(c => c).ToArray();
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], codes);

        // Sensitive target permission is pinned to the high-risk policy
        // regardless of the submitted (weaker) policy code
        var sensReq = await requesterClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases",
            new CreateApprovalCaseRequest("SENSITIVE_ACCESS_CHANGE", PermissionCodes.FinanceRead, "Temporary ledger review", world.SecondApproverId));
        Assert.Equal(HttpStatusCode.Created, sensReq.StatusCode);
        var sensCase = await sensReq.Content.ReadFromJsonAsync<ApprovalCaseDto>(JsonOptions);
        Assert.Equal("HIGH_RISK_PRIVILEGE_ESCALATION", sensCase!.PolicyCode);
        Assert.Equal(ApprovalCaseStatuses.Pending, sensCase.Status);

        await using (var migDb = fx.CreateMigratorDbContext())
        {
            Assert.False(await migDb.EntityAccessGrants.AnyAsync(
                g => g.TenantId == world.TenantAId
                    && g.LegalEntityId == world.EntityA1Id
                    && g.UserId == world.SecondApproverId
                    && g.PermissionCode == PermissionCodes.FinanceRead));
        }

        // The beneficiary cannot decide their own privilege case
        var beneficiaryDecide = await approver2Client.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases/{sensCase.CaseId}/decide",
            new DecideApprovalCaseRequest(ApprovalDecisions.Approved, "Beneficiary self-approval attempt"));
        Assert.Equal(HttpStatusCode.Forbidden, beneficiaryDecide.StatusCode);
        Assert.Contains("four_eyes_beneficiary_forbidden", await beneficiaryDecide.Content.ReadAsStringAsync());

        // Without MFA enabled -> 403 mfa_required
        var noMfaApprove = await approver1Client.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases/{sensCase.CaseId}/decide",
            new DecideApprovalCaseRequest(ApprovalDecisions.Approved, "Approve without MFA"));
        Assert.Equal(HttpStatusCode.Forbidden, noMfaApprove.StatusCode);
        var noMfaBody = await noMfaApprove.Content.ReadAsStringAsync();
        Assert.Contains("mfa_required", noMfaBody, StringComparison.OrdinalIgnoreCase);

        // Enroll and verify RFC 6238 TOTP MFA via ASP.NET Core Identity
        // (guarded routes demand a fresh step-up on this session first)
        await TestAuthFlow.StepUpWithPasswordAsync(approver1Client, world.Password);
        var setupRes = await approver1Client.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.OK, setupRes.StatusCode);
        var mfaSetup = await setupRes.Content.ReadFromJsonAsync<MfaSetupResponse>(JsonOptions);
        var totpCode = ComputeTotpCode(mfaSetup!.SharedKey);

        var verifyRes = await approver1Client.PostAsJsonAsync("/api/auth/mfa/verify", new MfaVerifyRequest(totpCode));
        Assert.Equal(HttpStatusCode.OK, verifyRes.StatusCode);

        // Second setup on an already-enrolled authenticator -> 409 problem with no key or URI
        var secondSetupRes = await approver1Client.PostAsync("/api/auth/mfa/setup", null);
        Assert.Equal(HttpStatusCode.Conflict, secondSetupRes.StatusCode);
        var secondSetupBody = await secondSetupRes.Content.ReadAsStringAsync();
        Assert.Contains("mfa_already_enabled", secondSetupBody);
        Assert.DoesNotContain("otpauth://", secondSetupBody, StringComparison.Ordinal);
        Assert.DoesNotContain("sharedKey", secondSetupBody, StringComparison.OrdinalIgnoreCase);

        // Retry approval after MFA verified -> 200 OK and the grant takes effect
        var withMfaApprove = await approver1Client.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases/{sensCase.CaseId}/decide",
            new DecideApprovalCaseRequest(ApprovalDecisions.Approved, "MFA verified approval"));
        Assert.Equal(HttpStatusCode.OK, withMfaApprove.StatusCode);
        var decidedDto = await withMfaApprove.Content.ReadFromJsonAsync<ApprovalCaseDto>(JsonOptions);
        Assert.True(decidedDto!.ApproverMfaVerified);

        await using (var migDb = fx.CreateMigratorDbContext())
        {
            Assert.True(await migDb.EntityAccessGrants.AnyAsync(
                g => g.TenantId == world.TenantAId
                    && g.LegalEntityId == world.EntityA1Id
                    && g.UserId == world.SecondApproverId
                    && g.PermissionCode == PermissionCodes.FinanceRead
                    && g.Status == GrantStatuses.Active));
        }

        // A pre-existing sensitive case bound to the weak policy cannot be
        // approved — only rejected so it can be re-requested correctly
        var weakCaseId = Guid.NewGuid();
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            var weakPolicy = await migDb.ApprovalPolicies.SingleAsync(
                p => p.TenantId == world.TenantAId && p.LegalEntityId == world.EntityA1Id && p.PolicyCode == "SENSITIVE_ACCESS_CHANGE");
            migDb.ApprovalCases.Add(ApprovalCase.Create(
                weakCaseId,
                world.TenantAId,
                world.EntityA1Id,
                weakPolicy.PolicyId,
                ApprovalActionTypes.EntityAccessGrantRequest,
                world.OperatorId,
                PermissionCodes.AdminRead,
                "Legacy weak-policy case",
                world.SecondApproverId,
                DateTimeOffset.UtcNow));
            await migDb.SaveChangesAsync();
        }

        var weakApprove = await approver1Client.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases/{weakCaseId}/decide",
            new DecideApprovalCaseRequest(ApprovalDecisions.Approved, "Approve legacy weak case"));
        Assert.Equal(HttpStatusCode.Forbidden, weakApprove.StatusCode);
        Assert.Contains("approval_policy_unsafe", await weakApprove.Content.ReadAsStringAsync());

        var weakReject = await approver1Client.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases/{weakCaseId}/decide",
            new DecideApprovalCaseRequest(ApprovalDecisions.Rejected, "Re-request under high-risk policy"));
        Assert.Equal(HttpStatusCode.OK, weakReject.StatusCode);

        // Fail closed when the mandated policy is missing: deactivate it, then a
        // sensitive request must not fall back to a weaker policy
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            await migDb.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE approval.approval_policies SET is_active = false WHERE tenant_id = {world.TenantAId} AND legal_entity_id = {world.EntityA1Id} AND policy_code = {"HIGH_RISK_PRIVILEGE_ESCALATION"}");
        }
        var closedReq = await requesterClient.PostAsJsonAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/approvals/cases",
            new CreateApprovalCaseRequest("SENSITIVE_ACCESS_CHANGE", PermissionCodes.AdminRead, "Escalation after policy removal"));
        Assert.Equal(HttpStatusCode.NotFound, closedReq.StatusCode);
        Assert.Contains("approval_policy_not_found", await closedReq.Content.ReadAsStringAsync());
    }

    private static string ComputeTotpCode(string base32Secret)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var cleaned = base32Secret.Replace(" ", string.Empty).Trim().ToUpperInvariant();
        var bytes = new List<byte>();
        var buffer = 0;
        var bitsLeft = 0;
        foreach (var c in cleaned)
        {
            var val = alphabet.IndexOf(c);
            if (val < 0) continue;
            buffer = (buffer << 5) | val;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bytes.Add((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                bitsLeft -= 8;
            }
        }

        var timestep = (ulong)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        Span<byte> counter = stackalloc byte[8];
        for (var i = 7; i >= 0; i--)
        {
            counter[i] = (byte)(timestep & 0xFF);
            timestep >>= 8;
        }

        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(bytes.ToArray(), counter, hash);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24)
            | ((hash[offset + 1] & 0xFF) << 16)
            | ((hash[offset + 2] & 0xFF) << 8)
            | (hash[offset + 3] & 0xFF);
        return (binary % 1_000_000).ToString("D6");
    }

    [Fact]
    public async Task S02_PG_04_TenantSafeOutboxRetryIdempotencyAndZeroPoolLeakage()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        var msgId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await using (var migDb = fx.CreateMigratorDbContext())
        {
            migDb.OutboxMessages.Add(OutboxMessage.Create(
                msgId,
                world.TenantAId,
                world.EntityA1Id,
                "approval.case.decided.v1",
                $"case:{msgId:N}",
                "{\"ok\":true}",
                now));
            await migDb.SaveChangesAsync();
        }

        var poolConnStr = new NpgsqlConnectionStringBuilder(fx.RuntimeConnectionString)
        {
            MaxPoolSize = 4,
            Pooling = true
        }.ConnectionString;

        await using var dataSource = NpgsqlDataSource.Create(poolConnStr);
        var options = new DbContextOptionsBuilder<Orphac.Athera.Modules.Persistence.AtheraDbContext>()
            .UseAtheraNpgsql(dataSource)
            .Options;

        await using (var db = new Orphac.Athera.Modules.Persistence.AtheraDbContext(options))
        {
            var processor = new TenantOutboxProcessor(db);

            // First attempt simulates failure -> AttemptCount = 1, Failed/retryable
            var attempt = 0;
            var firstRun = await processor.ProcessPendingForTenantAsync(
                world.TenantAId,
                (_, _) =>
                {
                    attempt++;
                    if (attempt == 1)
                    {
                        throw new InvalidOperationException("Simulated transient relay failure");
                    }
                    return Task.CompletedTask;
                },
                CancellationToken.None);

            Assert.Equal(1, firstRun.FailedCount);

            // Reset next_attempt_at so immediate retry runs cleanly
            await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT set_config('app.tenant_id', {world.TenantAId.ToString("D")}, true);");
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE integration.outbox_messages SET next_attempt_at_utc = {DateTimeOffset.UtcNow.AddSeconds(-5)} WHERE message_id = {msgId}");
            await db.Database.CommitTransactionAsync();

            // Retry succeeds and records InboxReceipt
            var deliveryCount = 0;
            var secondRun = await processor.ProcessPendingForTenantAsync(
                world.TenantAId,
                (_, _) =>
                {
                    deliveryCount++;
                    return Task.CompletedTask;
                },
                CancellationToken.None);

            Assert.Equal(1, secondRun.ProcessedCount);
            Assert.Equal(1, deliveryCount);

            // Re-running does not double-deliver (idempotent InboxReceipt)
            var thirdRun = await processor.ProcessPendingForTenantAsync(
                world.TenantAId,
                (_, _) =>
                {
                    deliveryCount++;
                    return Task.CompletedTask;
                },
                CancellationToken.None);

            Assert.Equal(0, thirdRun.ProcessedCount);
            Assert.Equal(1, deliveryCount);
        }

        // Verify pooled sessions hold no stale app.tenant_id
        for (var i = 0; i < 4; i++)
        {
            await using var conn = await dataSource.OpenConnectionAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(current_setting('app.tenant_id', true), '');";
            Assert.Equal(string.Empty, (string?)await cmd.ExecuteScalarAsync());
        }
    }

    [Fact]
    public async Task S02_API_04_EntityScopedOutboxAdministrationPreservesSiblingMessages()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        var entityMessageId = Guid.NewGuid();
        var siblingMessageId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await using (var migDb = fx.CreateMigratorDbContext())
        {
            migDb.OutboxMessages.AddRange(
                OutboxMessage.Create(
                    entityMessageId,
                    world.TenantAId,
                    world.EntityA1Id,
                    "admin.entity-a.changed.v1",
                    $"entity-a:{entityMessageId:N}",
                    "{}",
                    now),
                OutboxMessage.Create(
                    siblingMessageId,
                    world.TenantAId,
                    world.EntityA2Id,
                    "admin.entity-b.changed.v1",
                    $"entity-b:{siblingMessageId:N}",
                    "{}",
                    now));
            await migDb.SaveChangesAsync();
        }

        using var factory = fx.CreateApiFactory();
        using var adminClient = await CreateSignedInClientAsync(factory, world.AdminEmail, world.Password);

        var overviewResponse = await adminClient.GetAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/overview");
        Assert.Equal(HttpStatusCode.OK, overviewResponse.StatusCode);
        var overview = await overviewResponse.Content.ReadFromJsonAsync<AdminOverviewResponse>(JsonOptions);
        Assert.Equal(1, overview!.OutboxSummary.PendingCount);

        var dispatchResponse = await adminClient.PostAsync(
            $"/api/workspaces/{world.TenantAId}/entities/{world.EntityA1Id}/admin/outbox/dispatch",
            content: null);
        Assert.Equal(HttpStatusCode.OK, dispatchResponse.StatusCode);
        var dispatch = await dispatchResponse.Content.ReadFromJsonAsync<OutboxDispatchResponse>(JsonOptions);
        Assert.NotNull(dispatch);
        Assert.Equal(1, dispatch!.ProcessedCount);
        Assert.Equal(0, dispatch.FailedCount);
        Assert.Equal(new OutboxSummaryDto(0, 1, 0), dispatch.OutboxSummary);

        await using var checkDb = fx.CreateMigratorDbContext();
        var entityMessage = await checkDb.OutboxMessages.SingleAsync(m => m.MessageId == entityMessageId);
        var siblingMessage = await checkDb.OutboxMessages.SingleAsync(m => m.MessageId == siblingMessageId);
        Assert.Equal(OutboxStatuses.Processed, entityMessage.Status);
        Assert.Equal(OutboxStatuses.Pending, siblingMessage.Status);
        Assert.True(await checkDb.InboxReceipts.AnyAsync(r => r.MessageId == entityMessageId));
        Assert.False(await checkDb.InboxReceipts.AnyAsync(r => r.MessageId == siblingMessageId));
    }

    private static async Task AssertUpdateDeleteDeniedAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        string sql,
        Guid id)
    {
        await tx.SaveAsync("sp_deny_check");
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("id", id);

        var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
        Assert.Equal("42501", ex.SqlState);
        await tx.RollbackAsync("sp_deny_check");
    }

    private static async Task<HttpClient> CreateSignedInClientAsync(
        WebApplicationFactory<Program> factory,
        string email,
        string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        client.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:3200");

        var csrfPayload = await (await client.GetAsync("/api/auth/csrf")).Content.ReadFromJsonAsync<CsrfTokenResponse>(JsonOptions);
        using var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password, false))
        };
        loginReq.Headers.Add(csrfPayload!.HeaderName, csrfPayload.RequestToken);
        var loginRes = await client.SendAsync(loginReq);
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        var session = await loginRes.Content.ReadFromJsonAsync<AuthSessionResponse>(JsonOptions);
        client.DefaultRequestHeaders.Add("X-CSRF-Token", session!.CsrfToken);
        return client;
    }

    private static async Task<S02SeedWorld> SeedWorldAsync(PostgresTestDatabaseFixture fx)
    {
        const string pw = "Pass!word1234";
        var (adminId, adminEmail, _) = await fx.CreateTestUserAsync("admin.s02@test.local", "Budi Admin", pw);
        var (approver2Id, approver2Email, _) = await fx.CreateTestUserAsync("approver2.s02@test.local", "Sari Approver", pw);
        var (opId, opEmail, _) = await fx.CreateTestUserAsync("operator.s02@test.local", "Rina Operator", pw);
        var (unassignedId, unassignedEmail, _) = await fx.CreateTestUserAsync("unassigned.s02@test.local", "Hendra Unassigned", pw);

        var now = DateTimeOffset.UtcNow.AddMinutes(-10);
        var tenantAId = Guid.NewGuid();
        var entityA1Id = Guid.NewGuid();
        var entityA2Id = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var entityB1Id = Guid.NewGuid();

        await using var db = fx.CreateMigratorDbContext();
        db.Tenants.AddRange(
            Tenant.Create(tenantAId, "NUSA", "PT Nusantara Niaga Utama", now),
            Tenant.Create(tenantBId, "SMDR", "CV Samudra Teknik Mandiri", now));

        db.LegalEntities.AddRange(
            LegalEntity.Create(entityA1Id, tenantAId, "NUSA-JKT", "PT Nusantara Distribusi Jakarta", "01.111.111.1-011.000", "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityA2Id, tenantAId, "NUSA-SBY", "PT Nusantara Niaga Surabaya", "01.111.111.1-601.000", "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityB1Id, tenantBId, "SMDR-BDG", "CV Samudra Teknik Bandung", "02.222.222.2-421.000", "IDR", "ID", "Asia/Jakarta", now));

        db.TenantMemberships.AddRange(
            TenantMembership.Create(Guid.NewGuid(), tenantAId, adminId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantAId, approver2Id, now),
            TenantMembership.Create(Guid.NewGuid(), tenantAId, opId, now));

        db.EntityAccessGrants.AddRange(
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, adminId, PermissionCodes.WorkspaceView, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, adminId, PermissionCodes.AdminRead, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, adminId, PermissionCodes.AdminManage, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, adminId, PermissionCodes.ApprovalRequest, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, adminId, PermissionCodes.ApprovalDecide, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, approver2Id, PermissionCodes.WorkspaceView, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, approver2Id, PermissionCodes.ApprovalDecide, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, opId, PermissionCodes.WorkspaceView, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, opId, PermissionCodes.ProcurementRead, now, null, now),
            EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, opId, PermissionCodes.ApprovalRequest, now, null, now));

        db.ApprovalPolicies.AddRange(
            ApprovalPolicy.Create(Guid.NewGuid(), tenantAId, entityA1Id, "SENSITIVE_ACCESS_CHANGE", "Sensitive Entity Grant Change", requiresFourEyes: true, requiresApproverMfa: false, now),
            ApprovalPolicy.Create(Guid.NewGuid(), tenantAId, entityA1Id, "HIGH_RISK_PRIVILEGE_ESCALATION", "High-Risk Privilege Escalation (MFA)", requiresFourEyes: true, requiresApproverMfa: true, now));

        await db.SaveChangesAsync();

        return new S02SeedWorld(
            tenantAId, entityA1Id, entityA2Id, tenantBId, entityB1Id,
            adminId, adminEmail, approver2Id, approver2Email, opId, opEmail, unassignedId, unassignedEmail, pw);
    }
}
