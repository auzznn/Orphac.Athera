using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Modules.Identity;

namespace Orphac.Athera.IntegrationTests.Infrastructure;

/// <summary>Period helpers shared by tests: test-only status changes and the S21 four-eyes reopen flow.</summary>
public static class PeriodTestFlow
{
    public const string ApproverPassword = "Pass!word1234";

    /// <summary>Test setup only: moves a period's status directly, bypassing the close gate the test is not about.</summary>
    public static async Task SetStatusAsync(PostgresTestDatabaseFixture fx, Guid periodId, string status)
    {
        await using var db = fx.CreateMigratorDbContext();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE gl.financial_periods SET status = {status}, closed_at_utc = CASE WHEN {status} = 'OPEN' THEN NULL ELSE now() END WHERE period_id = {periodId}");
    }

    /// <summary>Creates a user holding finance.period.approve on one entity and returns a signed-in, stepped-up client.</summary>
    public static async Task<HttpClient> SignInPeriodApproverAsync(
        PostgresTestDatabaseFixture fx, Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory, Guid tenantId, Guid entityId, string email)
    {
        var (userId, createdEmail, _) = await fx.CreateTestUserAsync(email, "Period Approver", ApproverPassword);
        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        await using (var db = fx.CreateMigratorDbContext())
        {
            db.TenantMemberships.Add(TenantMembership.Create(Guid.NewGuid(), tenantId, userId, now));
            foreach (var p in new[] { PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.FinancePeriodApprove })
            {
                db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantId, entityId, userId, p, now, null, now));
            }

            await db.SaveChangesAsync();
        }

        var client = await TestAuthFlow.SignInAsync(factory, createdEmail, ApproverPassword);
        await TestAuthFlow.StepUpWithPasswordAsync(client, ApproverPassword);
        return client;
    }

    public static async Task<ReopenRequestDto> RequestAndApproveReopenAsync(HttpClient requester, HttpClient approver, string reportsBase, Guid periodId, string reason)
    {
        var submit = await requester.PostAsJsonAsync($"{reportsBase}/periods/{periodId:D}/reopen", new ReopenPeriodRequest(reason));
        Assert.True(submit.StatusCode == HttpStatusCode.Created, await submit.Content.ReadAsStringAsync());
        var request = (await submit.Content.ReadFromJsonAsync<ReopenRequestDto>(TestAuthFlow.JsonOptions))!;
        var decided = await approver.PostAsJsonAsync($"{reportsBase}/reopen-requests/{request.RequestId:D}/decision",
            new DecideReopenRequestRequest("APPROVED", "Approved for correction"));
        Assert.True(decided.StatusCode == HttpStatusCode.OK, await decided.Content.ReadAsStringAsync());
        return (await decided.Content.ReadFromJsonAsync<ReopenRequestDto>(TestAuthFlow.JsonOptions))!;
    }
}
