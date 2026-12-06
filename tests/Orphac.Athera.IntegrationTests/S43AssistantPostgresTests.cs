using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Assistant;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.IntegrationTests;

public sealed class S43AssistantPostgresTests
{
    private const string ServiceKey = "s43-test-service-key-0123456789abcdef";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record AssistantWorld(
        Guid TenantAId,
        Guid EntityA1Id,
        Guid EntityA2Id,
        Guid TenantBId,
        Guid EntityB1Id,
        Guid MainUserId,
        string MainEmail,
        Guid NoAssistantUserId,
        string NoAssistantEmail,
        Guid NoProcurementUserId,
        string NoProcurementEmail,
        Guid OtherUserId,
        string OtherEmail,
        string Password);

    [Fact]
    public async Task S43_API_00_AssistantReadableEndpointsAreGetEndpointsUnderEntityRoute()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateApiFactory();
        _ = factory.CreateClient();

        var endpoints = factory.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();
        const string entityRoute = "/api/workspaces/{tenantId:guid}/entities/{entityId:guid}";

        foreach (var name in AssistantReadableEndpoints.All)
        {
            var endpoint = endpoints.SingleOrDefault(e =>
                string.Equals(e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName, name, StringComparison.Ordinal));
            Assert.NotNull(endpoint);
            var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods;
            Assert.NotNull(methods);
            var method = Assert.Single(methods!);
            Assert.Equal("GET", method);
            var pattern = endpoint.RoutePattern.RawText;
            Assert.True(
                string.Equals(pattern, entityRoute, StringComparison.Ordinal)
                || pattern?.StartsWith(entityRoute + "/", StringComparison.Ordinal) == true,
                $"{name} is not under the entity route: {pattern}");
        }
    }

    [Fact]
    public async Task S43_API_01_HappyPathCompletesRunLogsAllowedReadsAndAppendsAudit()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        var observed = new List<(HttpStatusCode Status, string Path)>();
        handler.BeforeRespond = async context =>
        {
            var workspacePath = EntityPath(context.TenantId, context.EntityId, "");
            var purchaseOrdersPath = EntityPath(context.TenantId, context.EntityId, "/procurement/purchase-orders");
            observed.Add((await ReadStatusAsync(context.ApiClient, workspacePath), workspacePath));
            observed.Add((await ReadStatusAsync(context.ApiClient, purchaseOrdersPath), purchaseOrdersPath));
        };

        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);

        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "What purchase orders are open?", "en-US", null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        Assert.NotNull(payload);
        Assert.Equal("The purchase order PO-TEST-0001 is open.", payload!.Answer);
        Assert.NotNull(payload.Activity);
        Assert.Equal(new[] { "workspace", "purchasing" }, payload.Activity.Steps.Select(step => step.Kind));
        Assert.True(payload.Activity.Steps[0].OffsetMilliseconds <= payload.Activity.Steps[1].OffsetMilliseconds);
        var citation = Assert.Single(payload.Citations);
        Assert.Equal(AssistantRecordTypes.PurchaseOrder, citation.RecordType);
        Assert.Equal("PO-TEST-0001", citation.Number);
        Assert.Equal(2, observed.Count);
        Assert.All(observed, x => Assert.Equal(HttpStatusCode.OK, x.Status));

        var captured = Assert.Single(handler.CapturedRuns);
        Assert.Equal(ServiceKey, captured.ServiceKey);
        Assert.Equal(payload.RunId, captured.RunId);
        Assert.Equal(world.TenantAId, captured.TenantId);
        Assert.Equal(world.EntityA1Id, captured.EntityId);
        Assert.Equal("What purchase orders are open?", captured.RequestBody.GetProperty("message").GetString());
        Assert.Equal(0, captured.RequestBody.GetProperty("history").GetArrayLength());
        Assert.Contains("procurement.read", captured.RequestBody.GetProperty("permissions").EnumerateArray().Select(x => x.GetString()).ToArray());
        Assert.Contains("ListPurchaseOrders", captured.RequestBody.GetProperty("readableEndpoints").EnumerateArray().Select(x => x.GetString()).ToArray());

        await using var db = fx.CreateMigratorDbContext();
        var run = await db.AssistantRuns.SingleAsync(r => r.RunId == payload.RunId);
        Assert.Equal(AssistantRunStatuses.Completed, run.Status);
        Assert.Equal(payload.Answer, run.Answer);
        Assert.NotNull(run.TranscriptJson);
        Assert.Equal("s43-test-model", run.ModelId);
        Assert.Equal("s43.1", run.PromptVersion);
        Assert.Equal(11, run.InputTokens);
        Assert.Equal(7, run.OutputTokens);
        Assert.Equal(1, run.ModelRequests);
        Assert.NotNull(run.CompletedAtUtc);

        var reads = await db.AssistantRunReads.Where(r => r.RunId == payload.RunId).OrderBy(r => r.OccurredAtUtc).ToListAsync();
        Assert.Equal(2, reads.Count);
        Assert.All(reads, r => Assert.Equal(AssistantReadOutcomes.Allowed, r.Outcome));
        Assert.Contains(reads, r => r.EndpointName == "GetEntityWorkspaceDetail");
        Assert.Contains(reads, r => r.EndpointName == "ListPurchaseOrders");

        var audit = await db.AuditEvents.SingleAsync(e => e.EventType == "ASSISTANT_RUN_COMPLETED" && e.SubjectId == payload.RunId.ToString("D"));
        Assert.Equal("ASSISTANT_RUN", audit.SubjectType);
        using var auditPayload = JsonDocument.Parse(audit.PayloadJson);
        Assert.Equal(payload.RunId, auditPayload.RootElement.GetProperty("runId").GetGuid());
        Assert.Equal(2, auditPayload.RootElement.GetProperty("readCount").GetInt32());
        Assert.False(auditPayload.RootElement.TryGetProperty("question", out _));
        Assert.DoesNotContain("What purchase orders are open?", audit.PayloadJson, StringComparison.Ordinal);
        Assert.DoesNotContain(payload.Answer, audit.PayloadJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task S43_API_02_RunTokenRejectsUnsafeMethodsUnlistedAndOutOfScopeEndpointsAndDoesNotOutliveRun()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        var observed = new List<(HttpStatusCode Status, string Method, string Path)>();
        handler.BeforeRespond = async context =>
        {
            var workspacePath = EntityPath(context.TenantId, context.EntityId, "");
            foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
            {
                using var request = new HttpRequestMessage(method, workspacePath);
                using var response = await context.ApiClient.SendAsync(request);
                observed.Add((response.StatusCode, method.Method, workspacePath));
            }

            var unlisted = new[]
            {
                EntityPath(context.TenantId, context.EntityId, $"/documents/{Guid.NewGuid()}/download-token"),
                EntityPath(context.TenantId, context.EntityId, "/documents/audit-export.csv"),
                "/api/auth/sessions",
                EntityPath(context.TenantId, context.EntityId, "/assistant/status")
            };
            foreach (var path in unlisted)
            {
                observed.Add((await ReadStatusAsync(context.ApiClient, path), "GET", path));
            }

            observed.Add((await ReadStatusAsync(context.ApiClient, EntityPath(context.TenantId, world.EntityA2Id, "")), "GET", "other-entity"));
            observed.Add((await ReadStatusAsync(context.ApiClient, EntityPath(world.TenantBId, world.EntityB1Id, "")), "GET", "other-tenant"));
        };

        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Probe boundaries", "en-US", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        Assert.NotNull(payload);

        Assert.Equal(10, observed.Count);
        Assert.All(observed, x => Assert.Equal(HttpStatusCode.Forbidden, x.Status));

        await using var db = fx.CreateMigratorDbContext();
        var reads = await db.AssistantRunReads.Where(r => r.RunId == payload!.RunId).ToListAsync();
        Assert.Equal(4, reads.Count(r => r.Outcome == AssistantReadOutcomes.DeniedMethod));
        Assert.Equal(3, reads.Count(r => r.Outcome == AssistantReadOutcomes.DeniedEndpoint));
        Assert.Equal(3, reads.Count(r => r.Outcome == AssistantReadOutcomes.DeniedScope));

        var captured = handler.CapturedRuns.Single();
        using var direct = factory.Server.CreateClient();
        direct.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("AtheraRun", captured.RunToken);
        var afterFinish = await direct.GetAsync(EntityPath(world.TenantAId, world.EntityA1Id, ""));
        Assert.Equal(HttpStatusCode.Forbidden, afterFinish.StatusCode);
        Assert.Contains("assistant_read_not_permitted", await afterFinish.Content.ReadAsStringAsync());

        await using var dbAfterFinish = fx.CreateMigratorDbContext();
        var finishedReads = await dbAfterFinish.AssistantRunReads.Where(r => r.RunId == payload.RunId).ToListAsync();
        Assert.Equal(11, finishedReads.Count);
        Assert.Equal(AssistantReadOutcomes.DeniedRunState, finishedReads.OrderBy(r => r.OccurredAtUtc).Last().Outcome);

        var invalidAttemptsBefore = finishedReads.Count;
        var tampered = Tamper(captured.RunToken);
        direct.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("AtheraRun", tampered);
        var tamperedResponse = await direct.GetAsync(EntityPath(world.TenantAId, world.EntityA1Id, ""));
        Assert.Equal(HttpStatusCode.Unauthorized, tamperedResponse.StatusCode);
        Assert.Contains("assistant_run_token_invalid", await tamperedResponse.Content.ReadAsStringAsync());

        var tokens = factory.Services.GetRequiredService<AssistantRunToken>();
        var expired = tokens.Protect(
            new AssistantRunTokenPayload(payload.RunId, world.MainUserId, world.TenantAId, world.EntityA1Id),
            TimeSpan.FromMilliseconds(5));
        await Task.Delay(50);
        direct.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("AtheraRun", expired);
        var expiredResponse = await direct.GetAsync(EntityPath(world.TenantAId, world.EntityA1Id, ""));
        Assert.Equal(HttpStatusCode.Unauthorized, expiredResponse.StatusCode);
        Assert.Contains("assistant_run_token_invalid", await expiredResponse.Content.ReadAsStringAsync());

        await using var dbFinal = fx.CreateMigratorDbContext();
        Assert.Equal(invalidAttemptsBefore, await dbFinal.AssistantRunReads.CountAsync(r => r.RunId == payload.RunId));
    }

    [Fact]
    public async Task S43_API_03_SessionCookieWithRunTokenDoesNotWidenEndpointPermissions()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        var observed = new List<HttpStatusCode>();
        handler.BeforeRespond = async context =>
        {
            var purchaseOrdersPath = EntityPath(context.TenantId, context.EntityId, "/procurement/purchase-orders");
            observed.Add(await ReadStatusAsync(context.ApiClient, purchaseOrdersPath));

            using var cookieClient = await TestAuthFlow.SignInAsync(context.Factory, world.MainEmail, world.Password);
            cookieClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("AtheraRun", context.RunToken);
            using var widenedAttempt = await cookieClient.GetAsync(purchaseOrdersPath);
            observed.Add(widenedAttempt.StatusCode);
        };

        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.NoProcurementEmail, world.Password);
        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Read purchase orders", "en-US", null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([HttpStatusCode.Forbidden, HttpStatusCode.Forbidden], observed);

        var payload = await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        await using var db = fx.CreateMigratorDbContext();
        var reads = await db.AssistantRunReads.Where(r => r.RunId == payload!.RunId).ToListAsync();
        Assert.Equal(2, reads.Count);
        Assert.All(reads, r => Assert.Equal(AssistantReadOutcomes.Allowed, r.Outcome));
        Assert.All(reads, r => Assert.Equal("ListPurchaseOrders", r.EndpointName));
    }

    [Fact]
    public async Task S43_API_04_StartRunRequiresCsrfAndAssistantUseAndEnabledService()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);

        using var noAssistantClient = await TestAuthFlow.SignInAsync(factory, world.NoAssistantEmail, world.Password);
        var noPermission = await noAssistantClient.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Can I use the assistant?", "en-US", null));
        Assert.Equal(HttpStatusCode.Forbidden, noPermission.StatusCode);
        Assert.Contains("insufficient_entity_permission", await noPermission.Content.ReadAsStringAsync());

        using var csrflessClient = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        Assert.True(csrflessClient.DefaultRequestHeaders.Remove("X-CSRF-Token"));
        var withoutCsrf = await csrflessClient.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "No CSRF", "en-US", null));
        Assert.Equal(HttpStatusCode.Forbidden, withoutCsrf.StatusCode);
        Assert.Contains("csrf_validation_failed", await withoutCsrf.Content.ReadAsStringAsync());

        using var disabledFactory = fx.CreateApiFactory();
        using var disabledClient = await TestAuthFlow.SignInAsync(disabledFactory, world.MainEmail, world.Password);
        var disabled = await disabledClient.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Is the assistant enabled?", "en-US", null));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, disabled.StatusCode);
        Assert.Contains("assistant_disabled", await disabled.Content.ReadAsStringAsync());

        await using var db = fx.CreateMigratorDbContext();
        Assert.False(await db.AssistantRuns.AnyAsync());
        Assert.Empty(handler.CapturedRuns);
    }

    [Fact]
    public async Task S43_API_05_AssistantRowsEnforceActorAndTenantRlsAndThreadOwnership()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        handler.BeforeRespond = async context =>
        {
            using var read = await context.ApiClient.GetAsync(EntityPath(context.TenantId, context.EntityId, ""));
            Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        };
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Make a thread", "en-US", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        Assert.NotNull(payload);

        var ownThread = await client.GetAsync(AssistantPath(world.TenantAId, world.EntityA1Id, $"/threads/{payload!.ThreadId}"));
        Assert.Equal(HttpStatusCode.OK, ownThread.StatusCode);
        var thread = await ownThread.Content.ReadFromJsonAsync<AssistantThreadResponse>(JsonOptions);
        Assert.NotNull(thread);
        var turn = Assert.Single(thread!.Turns);
        Assert.Equal(payload.RunId, turn.RunId);

        using var otherClient = await TestAuthFlow.SignInAsync(factory, world.OtherEmail, world.Password);
        var otherThread = await otherClient.GetAsync(AssistantPath(world.TenantAId, world.EntityA1Id, $"/threads/{payload.ThreadId}"));
        Assert.Equal(HttpStatusCode.NotFound, otherThread.StatusCode);

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        Assert.Equal(0L, await ScalarLongAsync(conn, "SELECT count(*) FROM assistant.runs;"));
        Assert.Equal(0L, await ScalarLongAsync(conn, "SELECT count(*) FROM assistant.run_reads;"));

        await using (var insert = conn.CreateCommand())
        {
            insert.CommandText = """
                INSERT INTO assistant.runs
                    (tenant_id, legal_entity_id, run_id, thread_id, actor_user_id, status, locale, question, started_at_utc)
                VALUES
                    (@tenant, @entity, @run, @thread, @actor, 'RUNNING', 'en-US', 'hostile insert', now());
                """;
            insert.Parameters.AddWithValue("tenant", world.TenantAId);
            insert.Parameters.AddWithValue("entity", world.EntityA1Id);
            insert.Parameters.AddWithValue("run", Guid.NewGuid());
            insert.Parameters.AddWithValue("thread", Guid.NewGuid());
            insert.Parameters.AddWithValue("actor", world.MainUserId);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync());
            Assert.Equal("42501", ex.SqlState);
        }

        Assert.Equal(1L, await ScalarLongWithScopeAsync(conn, world.TenantAId, world.MainUserId, "SELECT count(*) FROM assistant.runs;"));
        Assert.Equal(1L, await ScalarLongWithScopeAsync(conn, world.TenantAId, world.MainUserId, "SELECT count(*) FROM assistant.run_reads;"));
        Assert.Equal(0L, await ScalarLongWithScopeAsync(conn, world.TenantAId, world.OtherUserId, "SELECT count(*) FROM assistant.runs;"));
        Assert.Equal(0L, await ScalarLongWithScopeAsync(conn, world.TenantAId, world.OtherUserId, "SELECT count(*) FROM assistant.run_reads;"));
        Assert.Equal(0L, await ScalarLongWithScopeAsync(conn, world.TenantBId, world.MainUserId, "SELECT count(*) FROM assistant.runs;"));
        Assert.Equal(0L, await ScalarLongWithScopeAsync(conn, world.TenantBId, world.MainUserId, "SELECT count(*) FROM assistant.run_reads;"));
    }

    [Fact]
    public async Task S43_API_06_CompletedAndFailedRunsCannotBeUpdatedAndRuntimeRoleCannotDelete()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Complete this run", "en-US", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        Assert.NotNull(payload);

        var now = DateTimeOffset.UtcNow.AddMinutes(-2);
        var failedRun = AssistantRun.Start(world.TenantAId, world.EntityA1Id, Guid.NewGuid(), Guid.NewGuid(), world.MainUserId, "en-US", "failed seed", null, null, now);
        failedRun.Fail("service_unavailable", now.AddSeconds(5));
        await using (var db = fx.CreateMigratorDbContext())
        {
            db.AssistantRuns.Add(failedRun);
            await db.SaveChangesAsync();
        }

        var completedUpdate = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(
            fx, world.TenantAId, world.MainUserId,
            $"UPDATE assistant.runs SET answer = 'tampered' WHERE run_id = '{payload!.RunId}'::uuid;"));
        Assert.Equal("P0001", completedUpdate.SqlState);

        var failedUpdate = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(
            fx, world.TenantAId, world.MainUserId,
            $"UPDATE assistant.runs SET error_code = 'tampered' WHERE run_id = '{failedRun.RunId}'::uuid;"));
        Assert.Equal("P0001", failedUpdate.SqlState);

        var deleteRun = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(
            fx, world.TenantAId, world.MainUserId,
            $"DELETE FROM assistant.runs WHERE run_id = '{failedRun.RunId}'::uuid;"));
        Assert.Equal("42501", deleteRun.SqlState);

        var deleteRead = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(
            fx, world.TenantAId, world.MainUserId,
            $"DELETE FROM assistant.run_reads WHERE run_id = '{payload!.RunId}'::uuid;"));
        Assert.Equal("42501", deleteRead.SqlState);
    }

    [Fact]
    public async Task S43_API_07_SecondRunningRunConflictsAndStaleRunningRunIsAbandoned()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        var serviceEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseService = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        handler.BeforeRespond = async _ =>
        {
            serviceEntered.TrySetResult();
            await releaseService.Task;
        };

        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        var firstTask = client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "First run", "en-US", null));
        await serviceEntered.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var second = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Second run", "en-US", null));
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("assistant_run_in_progress", await second.Content.ReadAsStringAsync());

        releaseService.TrySetResult();
        var first = await firstTask;
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        handler.BeforeRespond = null;
        var staleStarted = DateTimeOffset.UtcNow.AddMinutes(-5);
        var staleRun = AssistantRun.Start(world.TenantAId, world.EntityA1Id, Guid.NewGuid(), Guid.NewGuid(), world.MainUserId, "en-US", "stale", null, null, staleStarted);
        await using (var db = fx.CreateMigratorDbContext())
        {
            db.AssistantRuns.Add(staleRun);
            await db.SaveChangesAsync();
        }

        var replacement = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Replacement", "en-US", null));
        Assert.Equal(HttpStatusCode.OK, replacement.StatusCode);

        await using var verify = fx.CreateMigratorDbContext();
        var stale = await verify.AssistantRuns.SingleAsync(r => r.RunId == staleRun.RunId);
        Assert.Equal(AssistantRunStatuses.Failed, stale.Status);
        Assert.Equal("abandoned", stale.ErrorCode);
        Assert.NotNull(stale.CompletedAtUtc);
    }

    [Fact]
    public async Task S43_API_08_ServiceDownFailsRunAndReturns503()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        using var factory = CreateAssistantFactory(fx, new ThrowingAssistantServiceHandler());
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);

        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Will the service answer?", "en-US", null));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("assistant_unavailable", await response.Content.ReadAsStringAsync());

        await using var db = fx.CreateMigratorDbContext();
        var run = await db.AssistantRuns.SingleAsync();
        Assert.Equal(AssistantRunStatuses.Failed, run.Status);
        Assert.Equal("service_unavailable", run.ErrorCode);
        Assert.NotNull(run.CompletedAtUtc);
        Assert.True(await db.AuditEvents.AnyAsync(e => e.EventType == "ASSISTANT_RUN_FAILED" && e.SubjectId == run.RunId.ToString("D")));
    }

    [Fact]
    public async Task S43_API_09_ServiceStepLimitFailsRunAndReturns422()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler
        {
            ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
            {
                Content = new StringContent("{\"errorCode\":\"step_limit_exceeded\"}", Encoding.UTF8, "application/json")
            }
        };
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);

        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Use too many steps", "en-US", null));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("assistant_step_limit", await response.Content.ReadAsStringAsync());

        await using var db = fx.CreateMigratorDbContext();
        var run = await db.AssistantRuns.SingleAsync();
        Assert.Equal(AssistantRunStatuses.Failed, run.Status);
        Assert.Equal("step_limit_exceeded", run.ErrorCode);
        Assert.True(await db.AuditEvents.AnyAsync(e => e.EventType == "ASSISTANT_RUN_FAILED" && e.SubjectId == run.RunId.ToString("D")));
    }

    [Fact]
    public async Task S43_API_10_TokenForMissingRunReturns403AndWritesNoReadEvidence()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        using var factory = CreateAssistantFactory(fx, new StubAssistantServiceHandler());

        var tokens = factory.Services.GetRequiredService<AssistantRunToken>();
        var missingRunToken = tokens.Protect(
            new AssistantRunTokenPayload(Guid.NewGuid(), world.MainUserId, world.TenantAId, world.EntityA1Id),
            TimeSpan.FromMinutes(5));
        using var direct = factory.Server.CreateClient();
        direct.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("AtheraRun", missingRunToken);

        var response = await direct.GetAsync(EntityPath(world.TenantAId, world.EntityA1Id, ""));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("assistant_read_not_permitted", await response.Content.ReadAsStringAsync());
        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(0, await db.AssistantRunReads.CountAsync());
    }

    [Fact]
    public async Task S43_API_11_ThreadReadRequiresCurrentAssistantUseGrant()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        var started = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Create a thread before revocation", "en-US", null));
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        var payload = await started.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        Assert.NotNull(payload);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var grant = await db.EntityAccessGrants.SingleAsync(g =>
                g.TenantId == world.TenantAId
                && g.LegalEntityId == world.EntityA1Id
                && g.UserId == world.MainUserId
                && g.PermissionCode == PermissionCodes.AssistantUse);
            grant.Revoke(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        var forbidden = await client.GetAsync(AssistantPath(world.TenantAId, world.EntityA1Id, $"/threads/{payload!.ThreadId}"));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Contains("insufficient_entity_permission", await forbidden.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task S43_API_12_ThreadHistoryContainsCompletedQuestionAnswerPairsAndSkipsFailures()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler
        {
            AnswerFactory = message => $"Answer for {message}"
        };
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);

        const string firstQuestion = "First thread question";
        var first = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, firstQuestion, "en-US", null));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstPayload = await first.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        Assert.NotNull(firstPayload);

        const string secondQuestion = "Second thread question";
        var second = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(firstPayload!.ThreadId, secondQuestion, "en-US", null));
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        Assert.Equal(2, handler.CapturedRuns.Count);
        var secondHistory = handler.CapturedRuns[1].RequestBody.GetProperty("history");
        Assert.Equal(1, secondHistory.GetArrayLength());
        Assert.Equal(firstQuestion, secondHistory[0].GetProperty("question").GetString());
        Assert.Equal($"Answer for {firstQuestion}", secondHistory[0].GetProperty("answer").GetString());
        Assert.False(handler.CapturedRuns[1].RequestBody.GetProperty("history")[0].TryGetProperty("transcript", out _));

        handler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
        {
            Content = new StringContent("{\"errorCode\":\"model_unavailable\"}", Encoding.UTF8, "application/json")
        };
        const string failedQuestion = "Failed thread question";
        var failed = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(firstPayload.ThreadId, failedQuestion, "en-US", null));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);

        handler.ResponseFactory = null;
        const string fourthQuestion = "Fourth thread question";
        var fourth = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(firstPayload.ThreadId, fourthQuestion, "en-US", null));
        Assert.Equal(HttpStatusCode.OK, fourth.StatusCode);

        Assert.Equal(4, handler.CapturedRuns.Count);
        var fourthHistory = handler.CapturedRuns[3].RequestBody.GetProperty("history");
        Assert.Equal(2, fourthHistory.GetArrayLength());
        var historyQuestions = fourthHistory.EnumerateArray().Select(x => x.GetProperty("question").GetString()).ToArray();
        var historyAnswers = fourthHistory.EnumerateArray().Select(x => x.GetProperty("answer").GetString()).ToArray();
        Assert.Equal(firstQuestion, historyQuestions[0]);
        Assert.Equal(secondQuestion, historyQuestions[1]);
        Assert.Equal($"Answer for {firstQuestion}", historyAnswers[0]);
        Assert.Equal($"Answer for {secondQuestion}", historyAnswers[1]);
        Assert.DoesNotContain(failedQuestion, historyQuestions);
    }

    [Fact]
    public async Task S43_API_13_ServiceCitationAndAnswerBoundsAreEnforced()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);

        static object Citation(string recordType, Guid recordId, string number, string? label) =>
            new { recordType, recordId, number, label };

        var citations = new List<object>
        {
            Citation("UNKNOWN_TYPE", Guid.NewGuid(), "PO-BAD-TYPE", "bad"),
            Citation(AssistantRecordTypes.PurchaseOrder, Guid.Empty, "PO-BAD-ID", "bad"),
            Citation(AssistantRecordTypes.PurchaseOrder, Guid.NewGuid(), "", "bad"),
            Citation(AssistantRecordTypes.PurchaseOrder, Guid.NewGuid(), new string('X', 81), "bad"),
            Citation(AssistantRecordTypes.PurchaseOrder, Guid.NewGuid(), "PO-VALID-001", new string('L', 161)),
            Citation(AssistantRecordTypes.PurchaseOrder, Guid.NewGuid(), "PO-VALID-002", "  trimmed label  "),
            Citation(AssistantRecordTypes.PurchaseOrder, Guid.NewGuid(), "PO-VALID-003", "   ")
        };
        for (var i = 4; i <= 22; i++)
        {
            citations.Add(Citation(AssistantRecordTypes.PurchaseOrder, Guid.NewGuid(), $"PO-VALID-{i:000}", $"label {i}"));
        }

        var handler = new StubAssistantServiceHandler
        {
            ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    answer = "Citation boundary answer",
                    citations,
                    transcript = new[] { new { role = "assistant", content = "Citation boundary answer" } },
                    modelId = "s43-test-model",
                    promptVersion = "s43.1",
                    usage = new { inputTokens = 11, outputTokens = 7, requests = 1 }
                })
            }
        };
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);

        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Check citation bounds", "en-US", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        Assert.NotNull(payload);
        Assert.Equal(20, payload!.Citations.Count);
        Assert.Equal("PO-VALID-001", payload.Citations[0].Number);
        Assert.Null(payload.Citations[0].Label);
        Assert.Equal("trimmed label", payload.Citations[1].Label);
        Assert.Null(payload.Citations[2].Label);
        Assert.All(payload.Citations, citation =>
        {
            Assert.Equal(AssistantRecordTypes.PurchaseOrder, citation.RecordType);
            Assert.NotEqual(Guid.Empty, citation.RecordId);
            Assert.InRange(citation.Number.Length, 1, 80);
        });
        Assert.DoesNotContain(payload.Citations, citation => citation.Number.Contains("BAD", StringComparison.Ordinal));
        Assert.DoesNotContain(payload.Citations, citation => citation.Number == "PO-VALID-021");
        Assert.DoesNotContain(payload.Citations, citation => citation.Number == "PO-VALID-022");

        await using (var db = fx.CreateMigratorDbContext())
        {
            var stored = await db.AssistantRuns.SingleAsync(r => r.RunId == payload.RunId);
            using var storedCitations = JsonDocument.Parse(stored.CitationsJson);
            Assert.Equal(20, storedCitations.RootElement.GetArrayLength());
            Assert.Equal(JsonValueKind.Null, storedCitations.RootElement[0].GetProperty("label").ValueKind);
            Assert.Equal("trimmed label", storedCitations.RootElement[1].GetProperty("label").GetString());
            Assert.Equal(JsonValueKind.Null, storedCitations.RootElement[2].GetProperty("label").ValueKind);
        }

        handler.ResponseFactory = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                answer = new string('x', 20_001),
                citations = Array.Empty<object>(),
                transcript = new[] { new { role = "assistant", content = "too long" } },
                modelId = "s43-test-model",
                promptVersion = "s43.1",
                usage = new { inputTokens = 11, outputTokens = 7, requests = 1 }
            })
        };
        var tooLong = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Return an over-long answer", "en-US", null));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, tooLong.StatusCode);
        Assert.Contains("assistant_unavailable", await tooLong.Content.ReadAsStringAsync());

        await using var verify = fx.CreateMigratorDbContext();
        var failedRun = await verify.AssistantRuns.SingleAsync(r => r.Question == "Return an over-long answer");
        Assert.Equal(AssistantRunStatuses.Failed, failedRun.Status);
        Assert.Equal("service_unavailable", failedRun.ErrorCode);
    }

    [Fact]
    public async Task S43_API_14_AssistantUseRevokedDuringRunBlocksTokenReadWithoutEvidence()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        HttpStatusCode? tokenReadStatus = null;
        handler.BeforeRespond = async context =>
        {
            await using (var db = fx.CreateMigratorDbContext())
            {
                var grant = await db.EntityAccessGrants.SingleAsync(g =>
                    g.TenantId == world.TenantAId
                    && g.LegalEntityId == world.EntityA1Id
                    && g.UserId == world.MainUserId
                    && g.PermissionCode == PermissionCodes.AssistantUse);
                grant.Revoke(DateTimeOffset.UtcNow);
                await db.SaveChangesAsync();
            }

            tokenReadStatus = await ReadStatusAsync(context.ApiClient, EntityPath(context.TenantId, context.EntityId, ""));
        };

        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        var response = await client.PostAsJsonAsync(AssistantPath(world.TenantAId, world.EntityA1Id, "/runs"),
            new StartAssistantRunRequest(null, "Revoke access while this run is active", "en-US", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions);
        Assert.NotNull(payload);

        Assert.Equal(HttpStatusCode.Forbidden, tokenReadStatus);
        await using var verify = fx.CreateMigratorDbContext();
        Assert.Equal(0, await verify.AssistantRunReads.CountAsync(r => r.RunId == payload!.RunId));
    }

    [Fact]
    public async Task S43_Chat_CancelsScopedStreamingRunAndReleasesTheRunSlot()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        handler.BeforeRespond = async context =>
        {
            entered.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, context.CancellationToken);
        };
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        using var other = await TestAuthFlow.SignInAsync(factory, world.OtherEmail, world.Password);
        var runs = AssistantPath(world.TenantAId, world.EntityA1Id, "/runs");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var request = new HttpRequestMessage(HttpMethod.Post, runs)
        {
            Content = JsonContent.Create(new StartAssistantRunRequest(null, "Slow answer", "en-US", null))
        };
        request.Headers.Accept.ParseAdd("text/event-stream");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(deadline.Token));
        var start = await reader.ReadLineAsync(deadline.Token);
        Assert.StartsWith("data: ", start);
        using var frame = JsonDocument.Parse(start![6..]);
        Assert.Equal("started", frame.RootElement.GetProperty("type").GetString());
        var ids = frame.RootElement.GetProperty("data");
        var runId = ids.GetProperty("runId").GetGuid();
        var threadId = ids.GetProperty("threadId").GetGuid();
        await entered.Task.WaitAsync(deadline.Token);

        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync($"{runs}/{runId}/cancel", null, deadline.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"{runs}/{runId}/cancel", null, deadline.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"{runs}/{runId}/cancel", null, deadline.Token)).StatusCode);
        Assert.Contains(""" "type":"cancelled" """.Trim(), await reader.ReadToEndAsync(deadline.Token));

        var threadPath = AssistantPath(world.TenantAId, world.EntityA1Id, $"/threads/{threadId}");
        var thread = await client.GetFromJsonAsync<AssistantThreadResponse>(threadPath, deadline.Token);
        var turn = Assert.Single(thread!.Turns);
        Assert.Equal(AssistantRunStatuses.Cancelled, turn.Status);
        Assert.Null(turn.Answer);
        Assert.NotNull(turn.Activity);
        await using var db = fx.CreateMigratorDbContext();
        Assert.Single(await db.AuditEvents.Where(e =>
            e.SubjectId == runId.ToString("D") && e.EventType == "ASSISTANT_RUN_CANCELLED").ToListAsync(deadline.Token));

        handler.BeforeRespond = null;
        var next = await client.PostAsJsonAsync(runs, new StartAssistantRunRequest(threadId, "Ask again", "en-US", null), deadline.Token);
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
        Assert.Empty(handler.CapturedRuns[^1].RequestBody.GetProperty("history").EnumerateArray());
    }

    [Fact]
    public async Task S43_Chat_EditsForkHistoryAndRatingsStayOwnedAndAppendOnly()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubAssistantServiceHandler { AnswerFactory = question => "Answer to " + question };
        using var factory = CreateAssistantFactory(fx, handler);
        handler.AttachFactory(factory);
        using var client = await TestAuthFlow.SignInAsync(factory, world.MainEmail, world.Password);
        using var other = await TestAuthFlow.SignInAsync(factory, world.OtherEmail, world.Password);
        var runs = AssistantPath(world.TenantAId, world.EntityA1Id, "/runs");
        var threads = AssistantPath(world.TenantAId, world.EntityA1Id, "/threads");

        async Task<AssistantRunResponse> Send(Guid? thread, string question, Guid? edit = null)
        {
            using var response = await client.PostAsJsonAsync(runs, new StartAssistantRunRequest(thread, question, "en-US", null, ReplacesRunId: edit));
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions))!;
        }

        var first = await Send(null, "First");
        var second = await Send(first.ThreadId, "Second");
        await Send(first.ThreadId, "Third");

        var rating = $"{runs}/{second.RunId}/rating";
        var helpful = new RateAssistantRunRequest("helpful");
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(rating, helpful)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(rating, helpful)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(rating, helpful)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(rating, new RateAssistantRunRequest("unhelpful"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(runs,
            new StartAssistantRunRequest(first.ThreadId, "Foreign edit", "en-US", null, ReplacesRunId: second.RunId))).StatusCode);

        var edited = await Send(first.ThreadId, "Different second", second.RunId);
        Assert.NotEqual(first.ThreadId, edited.ThreadId);
        Assert.Equal("First", Assert.Single(handler.CapturedRuns[^1].RequestBody.GetProperty("history").EnumerateArray()).GetProperty("question").GetString());
        await Send(edited.ThreadId, "Branch follow-up");
        Assert.Equal(new[] { "First", "Different second" }, handler.CapturedRuns[^1].RequestBody.GetProperty("history")
            .EnumerateArray().Select(r => r.GetProperty("question").GetString()));

        var branch = await client.GetFromJsonAsync<AssistantThreadResponse>($"{threads}/{edited.ThreadId}");
        Assert.Equal(first.ThreadId, branch!.ParentThreadId);
        Assert.Equal(new[] { "First", "Different second", "Branch follow-up" }, branch.Turns.Select(t => t.Question));
        var original = await client.GetFromJsonAsync<AssistantThreadResponse>($"{threads}/{first.ThreadId}");
        Assert.Equal(edited.ThreadId, Assert.Single(original!.EditedThreadIds!));
        Assert.Equal(new[] { "First", "Second", "Third" }, original.Turns.Select(t => t.Question));
        Assert.Equal("helpful", original.Turns[1].Rating);
        Assert.Equal("Answer to Second", original.Turns[1].Answer);
    }

    private static async Task<AssistantWorld> SeedWorldAsync(PostgresTestDatabaseFixture fx)
    {
        const string password = "Pass!word1234";
        var (mainId, mainEmail, _) = await fx.CreateTestUserAsync("assistant.main.s43@test.local", "Main Assistant", password);
        var (noAssistantId, noAssistantEmail, _) = await fx.CreateTestUserAsync("assistant.noassistant.s43@test.local", "No Assistant", password);
        var (noProcurementId, noProcurementEmail, _) = await fx.CreateTestUserAsync("assistant.noproc.s43@test.local", "No Procurement", password);
        var (otherId, otherEmail, _) = await fx.CreateTestUserAsync("assistant.other.s43@test.local", "Other Assistant", password);

        var now = DateTimeOffset.UtcNow.AddMinutes(-10);
        var tenantAId = Guid.NewGuid();
        var entityA1Id = Guid.NewGuid();
        var entityA2Id = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var entityB1Id = Guid.NewGuid();

        await using var db = fx.CreateMigratorDbContext();
        db.Tenants.AddRange(
            Tenant.Create(tenantAId, "AS43A", "PT Assistant A", now),
            Tenant.Create(tenantBId, "AS43B", "PT Assistant B", now));
        db.LegalEntities.AddRange(
            LegalEntity.Create(entityA1Id, tenantAId, "AS43A-1", "Assistant A One", null, "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityA2Id, tenantAId, "AS43A-2", "Assistant A Two", null, "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityB1Id, tenantBId, "AS43B-1", "Assistant B One", null, "IDR", "ID", "Asia/Jakarta", now));
        foreach (var userId in new[] { mainId, noAssistantId, noProcurementId, otherId })
        {
            db.TenantMemberships.Add(TenantMembership.Create(Guid.NewGuid(), tenantAId, userId, now));
        }

        void Grant(Guid userId, string permission) =>
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, userId, permission, now, null, now));

        foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.AssistantUse, PermissionCodes.ProcurementRead }) Grant(mainId, permission);
        foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.ProcurementRead }) Grant(noAssistantId, permission);
        foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.AssistantUse }) Grant(noProcurementId, permission);
        foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.AssistantUse, PermissionCodes.ProcurementRead }) Grant(otherId, permission);

        await db.SaveChangesAsync();
        return new AssistantWorld(
            tenantAId, entityA1Id, entityA2Id, tenantBId, entityB1Id,
            mainId, mainEmail, noAssistantId, noAssistantEmail, noProcurementId, noProcurementEmail, otherId, otherEmail, password);
    }

    private static WebApplicationFactory<Program> CreateAssistantFactory(
        PostgresTestDatabaseFixture fx,
        HttpMessageHandler serviceHandler)
    {
        return fx.CreateApiFactory(
            services =>
            {
                services.AddHttpClient<AssistantServiceClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => serviceHandler);
            },
            additionalSettings: new Dictionary<string, string?>
            {
                ["Assistant:ServiceUrl"] = "http://127.0.0.1:59999/",
                ["Assistant:ServiceKey"] = ServiceKey,
                ["Assistant:TimeoutSeconds"] = "30"
            });
    }

    private static string EntityPath(Guid tenantId, Guid entityId, string suffix) =>
        $"/api/workspaces/{tenantId}/entities/{entityId}{suffix}";

    private static string AssistantPath(Guid tenantId, Guid entityId, string suffix) =>
        EntityPath(tenantId, entityId, "/assistant" + suffix);

    private static async Task<HttpStatusCode> ReadStatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return response.StatusCode;
    }

    private static string Tamper(string token)
    {
        var middle = token.Length / 2;
        var replacement = token[middle] == 'A' ? 'B' : 'A';
        return token[..middle] + replacement + token[(middle + 1)..];
    }

    private static async Task<long> ScalarLongAsync(NpgsqlConnection conn, string sql)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private static async Task<long> ScalarLongWithScopeAsync(NpgsqlConnection conn, Guid tenantId, Guid actorUserId, string sql)
    {
        await using var tx = await conn.BeginTransactionAsync();
        await using (var scope = conn.CreateCommand())
        {
            scope.Transaction = tx;
            scope.CommandText = "SELECT set_config('app.tenant_id', @tenant, true), set_config('app.actor_user_id', @actor, true);";
            scope.Parameters.AddWithValue("tenant", tenantId.ToString("D"));
            scope.Parameters.AddWithValue("actor", actorUserId.ToString("D"));
            await scope.ExecuteNonQueryAsync();
        }

        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        var result = Convert.ToInt64(await cmd.ExecuteScalarAsync());
        await tx.RollbackAsync();
        return result;
    }

    private static async Task ExecuteScopedSqlAsync(PostgresTestDatabaseFixture fx, Guid tenantId, Guid actorUserId, string sql)
    {
        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await using (var scope = conn.CreateCommand())
        {
            scope.Transaction = tx;
            scope.CommandText = "SELECT set_config('app.tenant_id', @tenant, true), set_config('app.actor_user_id', @actor, true);";
            scope.Parameters.AddWithValue("tenant", tenantId.ToString("D"));
            scope.Parameters.AddWithValue("actor", actorUserId.ToString("D"));
            await scope.ExecuteNonQueryAsync();
        }

        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
        await tx.CommitAsync();
    }

    private sealed record CapturedAssistantRun(
        Guid RunId,
        string RunToken,
        Guid TenantId,
        Guid EntityId,
        string? ServiceKey,
        JsonElement RequestBody);

    private sealed class StubRunContext(
        Guid runId,
        string runToken,
        Guid tenantId,
        Guid entityId,
        HttpClient apiClient,
        WebApplicationFactory<Program> factory,
        CancellationToken cancellationToken)
    {
        public CancellationToken CancellationToken { get; } = cancellationToken;
        public Guid RunId { get; } = runId;
        public string RunToken { get; } = runToken;
        public Guid TenantId { get; } = tenantId;
        public Guid EntityId { get; } = entityId;
        public HttpClient ApiClient { get; } = apiClient;
        public WebApplicationFactory<Program> Factory { get; } = factory;
    }

    private sealed class StubAssistantServiceHandler : HttpMessageHandler
    {
        private WebApplicationFactory<Program>? _factory;

        public List<CapturedAssistantRun> CapturedRuns { get; } = [];
        public Func<StubRunContext, Task>? BeforeRespond { get; set; }
        public Func<StubRunContext, HttpResponseMessage>? ResponseFactory { get; set; }
        public Func<string, string>? AnswerFactory { get; set; }

        public void AttachFactory(WebApplicationFactory<Program> factory) => _factory = factory;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/v1/runs", request.RequestUri?.AbsolutePath);
            var body = await request.Content!.ReadAsStringAsync(cancellationToken);
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement.Clone();
            var runToken = root.GetProperty("runToken").GetString()!;
            var message = root.GetProperty("message").GetString()!;
            var captured = new CapturedAssistantRun(
                root.GetProperty("runId").GetGuid(),
                runToken,
                root.GetProperty("tenantId").GetGuid(),
                root.GetProperty("entityId").GetGuid(),
                request.Headers.GetValues("X-Athera-Service-Key").SingleOrDefault(),
                root);
            CapturedRuns.Add(captured);

            var apiClient = _factory!.Server.CreateClient();
            apiClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("AtheraRun", runToken);
            var context = new StubRunContext(captured.RunId, runToken, captured.TenantId, captured.EntityId, apiClient, _factory, cancellationToken);
            try
            {
                if (BeforeRespond is not null)
                {
                    await BeforeRespond(context);
                }

                if (ResponseFactory is not null)
                {
                    return ResponseFactory(context);
                }

                return SuccessResponse(AnswerFactory?.Invoke(message));
            }
            finally
            {
                apiClient.Dispose();
            }
        }

        private static HttpResponseMessage SuccessResponse(string? answerOverride = null)
        {
            var answer = answerOverride ?? "The purchase order PO-TEST-0001 is open.";
            var payload = new
            {
                answer,
                citations = new[]
                {
                    new
                    {
                        recordType = "PURCHASE_ORDER",
                        recordId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        number = "PO-TEST-0001",
                        label = "Stub purchase order"
                    }
                },
                transcript = new[] { new { role = "assistant", content = answer } },
                modelId = "s43-test-model",
                promptVersion = "s43.1",
                usage = new { inputTokens = 11, outputTokens = 7, requests = 1 }
            };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(payload)
            };
        }
    }

    private sealed class ThrowingAssistantServiceHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("stub service unavailable");
    }
}
