using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Assistant;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Sales;

namespace Orphac.Athera.IntegrationTests;

public sealed class S44AssistantProposalsPostgresTests
{
    private const string ServiceKey = "s44-test-service-key-0123456789abcdef";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly byte[] PdfBytes = "%PDF-1.4\n1 0 obj<<>>endobj\n%%EOF\n"u8.ToArray();

    private sealed record World(
        Guid TenantAId, Guid EntityA1Id, Guid TenantBId, Guid EntityB1Id,
        Guid SellerId, string SellerEmail, Guid AssistantOnlyId, string AssistantOnlyEmail,
        Guid OtherId, string OtherEmail, Guid TenantBUserId, string TenantBUserEmail,
        Guid CustomerId, Guid ItemId, Guid UomId, string Password);

    [Fact]
    public async Task S44_API_01_UploadValidationContentOwnershipAndRunTokenAttachmentRule()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubHandler();
        using var factory = CreateFactory(fx, handler);
        handler.AttachFactory(factory);
        using var seller = await TestAuthFlow.SignInAsync(factory, world.SellerEmail, world.Password);
        using var other = await TestAuthFlow.SignInAsync(factory, world.OtherEmail, world.Password);
        var basePath = AssistantPath(world.TenantAId, world.EntityA1Id, "");

        var good = await UploadAsync(seller, basePath, "customer-po.pdf", PdfBytes);
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
        var attachment = (await good.Content.ReadFromJsonAsync<AssistantAttachmentDto>(JsonOptions))!;
        Assert.Equal(PdfBytes.Length, attachment.ByteSize);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(PdfBytes)).ToLowerInvariant(), attachment.Sha256Hash);

        var badType = await seller.PostAsJsonAsync(basePath + "/attachments", new UploadAssistantAttachmentRequest("x.pdf", "text/plain", Convert.ToBase64String(PdfBytes)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badType.StatusCode);
        Assert.Contains("assistant_attachment_not_pdf", await badType.Content.ReadAsStringAsync());
        var wrongBytes = await seller.PostAsJsonAsync(basePath + "/attachments", new UploadAssistantAttachmentRequest("x.pdf", "application/pdf", Convert.ToBase64String("not a pdf"u8.ToArray())));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongBytes.StatusCode);
        var oversize = await seller.PostAsJsonAsync(basePath + "/attachments", new UploadAssistantAttachmentRequest("x.pdf", "application/pdf", Convert.ToBase64String(OversizePdf())));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversize.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await seller.GetAsync($"{basePath}/attachments/{attachment.AttachmentId}/content")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"{basePath}/attachments/{attachment.AttachmentId}/content")).StatusCode);

        var second = await UploadAsync(seller, basePath, "other.pdf", PdfBytes);
        var secondId = ((await second.Content.ReadFromJsonAsync<AssistantAttachmentDto>(JsonOptions))!).AttachmentId;
        var observed = new List<HttpStatusCode>();
        handler.BeforeRespond = async context =>
        {
            observed.Add((await context.ApiClient.GetAsync($"{basePath}/attachments/{attachment.AttachmentId}/content")).StatusCode);
            observed.Add((await context.ApiClient.GetAsync($"{basePath}/attachments/{secondId}/content")).StatusCode);
        };
        var run = await seller.PostAsJsonAsync(basePath + "/runs", new StartAssistantRunRequest(null, "", "en-US", null, attachment.AttachmentId));
        Assert.Equal(HttpStatusCode.OK, run.StatusCode);
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.NotFound], observed);
    }

    [Fact]
    public async Task S44_API_02_RunWithAttachmentStoresPendingProposalAndMalformedProposalIsDropped()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubHandler();
        using var factory = CreateFactory(fx, handler);
        handler.AttachFactory(factory);
        using var seller = await TestAuthFlow.SignInAsync(factory, world.SellerEmail, world.Password);
        var basePath = AssistantPath(world.TenantAId, world.EntityA1Id, "");
        var attachment = await UploadAttachmentAsync(seller, basePath, "customer-po.pdf");

        var response = await seller.PostAsJsonAsync(basePath + "/runs", new StartAssistantRunRequest(null, "", "en-US", null, attachment.AttachmentId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = (await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions))!;
        Assert.NotNull(dto.Proposal);
        Assert.Equal("PENDING", dto.Proposal!.Status);
        Assert.Equal("CPO-100", dto.Proposal.CustomerReference);
        Assert.Equal("PT Graha Ritel Nusantara", dto.Proposal.CustomerName);
        Assert.Equal(1, dto.Proposal.LineCount);
        Assert.Equal(2, dto.Proposal.AttentionCount);

        await using var db = fx.CreateMigratorDbContext();
        var run = await db.AssistantRuns.SingleAsync(r => r.RunId == dto.RunId);
        Assert.Equal(attachment.AttachmentId, run.AttachmentId);
        Assert.Equal("customer-po.pdf", run.Question);
        var proposal = await db.AssistantProposals.SingleAsync(p => p.RunId == dto.RunId);
        Assert.Equal(AssistantProposalStatuses.Pending, proposal.Status);
        Assert.Equal(attachment.AttachmentId, proposal.AttachmentId);
        using var storedPayload = JsonDocument.Parse(proposal.ProposedPayloadJson);
        Assert.Equal("SALES_ORDER_DRAFT", storedPayload.RootElement.GetProperty("kind").GetString());

        var captured = handler.Captured.Single();
        Assert.Equal(attachment.AttachmentId, captured.Body.GetProperty("attachment").GetProperty("attachmentId").GetGuid());
        Assert.Equal("customer-po.pdf", captured.Body.GetProperty("attachment").GetProperty("fileName").GetString());
        Assert.Equal(0, captured.Body.GetProperty("threadProposals").GetArrayLength());

        handler.ResponseModifier = root =>
        {
            root["proposal"] = new { kind = "UNKNOWN" };
        };
        var malformed = await seller.PostAsJsonAsync(basePath + "/runs", new StartAssistantRunRequest(dto.ThreadId, "again", "en-US", null, attachment.AttachmentId));
        Assert.Equal(HttpStatusCode.OK, malformed.StatusCode);
        var malformedDto = (await malformed.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions))!;
        Assert.Null(malformedDto.Proposal);
        await using var verify = fx.CreateMigratorDbContext();
        Assert.False(await verify.AssistantProposals.AnyAsync(p => p.RunId == malformedDto.RunId));
        var secondCapture = handler.Captured[1];
        var threadProposal = Assert.Single(secondCapture.Body.GetProperty("threadProposals").EnumerateArray());
        Assert.Equal("PENDING", threadProposal.GetProperty("status").GetString());
        Assert.Equal("CPO-100", threadProposal.GetProperty("customerReference").GetString());
        var thread = await seller.GetAsync($"{basePath}/threads/{dto.ThreadId}");
        Assert.Equal(HttpStatusCode.OK, thread.StatusCode);
        var threadDto = (await thread.Content.ReadFromJsonAsync<AssistantThreadResponse>(JsonOptions))!;
        Assert.Equal(2, threadDto.Turns.Count);
        Assert.NotNull(threadDto.Turns[0].Proposal);
        Assert.Equal("PENDING", threadDto.Turns[0].Proposal!.Status);
        Assert.Null(threadDto.Turns[1].Proposal);
    }

    [Fact]
    public async Task S44_API_03_OversizedProposalIsDroppedAndRunCompletes()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubHandler();
        using var factory = CreateFactory(fx, handler);
        handler.AttachFactory(factory);
        using var seller = await TestAuthFlow.SignInAsync(factory, world.SellerEmail, world.Password);
        var basePath = AssistantPath(world.TenantAId, world.EntityA1Id, "");
        var attachment = await UploadAttachmentAsync(seller, basePath, "customer-po.pdf");
        handler.ResponseModifier = root =>
        {
            root["proposal"] = BuildProposalPayload(attachment.AttachmentId, world.CustomerId, world.ItemId, world.UomId, new string('x', 270 * 1024));
        };
        var response = await seller.PostAsJsonAsync(basePath + "/runs", new StartAssistantRunRequest(null, "", "en-US", null, attachment.AttachmentId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = (await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions))!;
        Assert.Null(dto.Proposal);
        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(AssistantRunStatuses.Completed, (await db.AssistantRuns.SingleAsync(r => r.RunId == dto.RunId)).Status);
        Assert.Equal(0, await db.AssistantProposals.CountAsync());
    }

    [Fact]
    public async Task S44_API_04_ConfirmCreatesOrderDocumentFinalPayloadAuditAndSecondConfirm409()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var (factory, seller, basePath, proposal) = await CreatePendingProposalAsync(fx, world);
        using (factory)
        using (seller)
        {
            var request = ValidSalesOrderRequest(world);
            var confirm = await seller.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", request);
            Assert.Equal(HttpStatusCode.Created, confirm.StatusCode);
            var detail = (await confirm.Content.ReadFromJsonAsync<SalesOrderDetailDto>(JsonOptions))!;
            Assert.Equal(world.CustomerId, detail.CustomerPartnerId);
            Assert.Equal("CPO-100", detail.CustomerReference);

            await using var db = fx.CreateMigratorDbContext();
            var stored = await db.AssistantProposals.SingleAsync(p => p.ProposalId == proposal.ProposalId);
            Assert.Equal(AssistantProposalStatuses.Confirmed, stored.Status);
            Assert.Equal(detail.SalesOrderId, stored.ResultRecordId);
            Assert.Equal(detail.DraftCode, stored.ResultRecordNumber);
            Assert.NotNull(stored.FinalPayloadJson);
            Assert.Equal(world.SellerId, stored.DecidedByUserId);
            Assert.Equal(1L, await ScalarLongWithScopeAsync(fx, world.TenantAId, world.SellerId, "SELECT count(*) FROM documents.business_documents;"));
            var documentHash = Convert.ToString(await ScalarWithScopeAsync(fx, world.TenantAId, world.SellerId, "SELECT sha256_hash FROM documents.business_documents LIMIT 1;"));
            Assert.Equal(proposal.AttachmentSha256, documentHash);
            Assert.Equal("SALES", Convert.ToString(await ScalarWithScopeAsync(fx, world.TenantAId, world.SellerId, "SELECT source_module FROM documents.document_links LIMIT 1;")));
            Assert.Equal("SALES_ORDER", Convert.ToString(await ScalarWithScopeAsync(fx, world.TenantAId, world.SellerId, "SELECT source_document_type FROM documents.document_links LIMIT 1;")));
            Assert.Equal(detail.SalesOrderId.ToString("D"), Convert.ToString(await ScalarWithScopeAsync(fx, world.TenantAId, world.SellerId, "SELECT source_document_id FROM documents.document_links LIMIT 1;")));
            var audit = await db.AuditEvents.SingleAsync(e => e.EventType == "ASSISTANT_PROPOSAL_CONFIRMED" && e.SubjectId == proposal.ProposalId.ToString("D"));
            Assert.DoesNotContain("%PDF", audit.PayloadJson);

            var second = await seller.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", request);
            Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
            var body = await second.Content.ReadAsStringAsync();
            Assert.Contains("assistant_proposal_already_decided", body);
            Assert.Contains(detail.SalesOrderId.ToString("D"), body);
            Assert.Equal(1, await db.SalesOrders.CountAsync(o => o.TenantId == world.TenantAId));
        }
    }

    [Fact]
    public async Task S44_API_05_ConcurrentConfirmsCreateExactlyOneOrder()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var (factory, seller, basePath, proposal) = await CreatePendingProposalAsync(fx, world);
        using (factory)
        using (seller)
        {
            var first = seller.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", ValidSalesOrderRequest(world));
            var second = seller.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", ValidSalesOrderRequest(world));
            var responses = await Task.WhenAll(first, second);
            Assert.True(responses.Count(r => r.StatusCode == HttpStatusCode.Created) == 1, $"statuses={string.Join(",", responses.Select(r => ((int)r.StatusCode).ToString()))}");
            Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
            await using var db = fx.CreateMigratorDbContext();
            Assert.Equal(1, await db.SalesOrders.CountAsync(o => o.TenantId == world.TenantAId));
            Assert.Equal(1L, await ScalarLongWithScopeAsync(fx, world.TenantAId, world.SellerId, "SELECT count(*) FROM documents.business_documents;"));
        }
    }

    [Fact]
    public async Task S44_API_06_ConfirmWithoutSalesManageForbiddenAndCreatesNothing()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var (factory, assistantOnly, basePath, proposal) = await CreatePendingProposalAsync(fx, world, world.AssistantOnlyEmail);
        using (factory)
        using (assistantOnly)
        {
            var response = await assistantOnly.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", ValidSalesOrderRequest(world));
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            await using var db = fx.CreateMigratorDbContext();
            Assert.Equal(AssistantProposalStatuses.Pending, (await db.AssistantProposals.SingleAsync()).Status);
            Assert.Equal(0, await db.SalesOrders.CountAsync());
            Assert.Equal(0L, await ScalarLongWithScopeAsync(fx, world.TenantAId, world.SellerId, "SELECT count(*) FROM documents.business_documents;"));
        }
    }

    [Fact]
    public async Task S44_API_07_InvalidItemRollsBackAndLeavesProposalPending()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var (factory, seller, basePath, proposal) = await CreatePendingProposalAsync(fx, world);
        using (factory)
        using (seller)
        {
            var bad = ValidSalesOrderRequest(world) with
            {
                Lines = [new SoLineInputDto(null, Guid.NewGuid(), world.UomId, 2m, 1000m)]
            };
            var response = await seller.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", bad);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Contains("item_not_found", await response.Content.ReadAsStringAsync());
            await using var db = fx.CreateMigratorDbContext();
            Assert.Equal(AssistantProposalStatuses.Pending, (await db.AssistantProposals.SingleAsync()).Status);
            Assert.Equal(0, await db.SalesOrders.CountAsync());
            Assert.Equal(0L, await ScalarLongWithScopeAsync(fx, world.TenantAId, world.SellerId, "SELECT count(*) FROM documents.business_documents;"));
        }
    }

    [Fact]
    public async Task S44_API_08_DismissRecordsAuditThenConfirm409()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var (factory, seller, basePath, proposal) = await CreatePendingProposalAsync(fx, world);
        using (factory)
        using (seller)
        {
            var dismiss = await seller.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/dismiss", new DismissAssistantProposalRequest("not needed"));
            Assert.Equal(HttpStatusCode.NoContent, dismiss.StatusCode);
            await using var db = fx.CreateMigratorDbContext();
            var stored = await db.AssistantProposals.SingleAsync();
            Assert.Equal(AssistantProposalStatuses.Dismissed, stored.Status);
            Assert.Equal("not needed", stored.DismissalReason);
            Assert.Equal(1, await db.AuditEvents.CountAsync(e => e.EventType == "ASSISTANT_PROPOSAL_DISMISSED"));
            var confirm = await seller.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", ValidSalesOrderRequest(world));
            Assert.Equal(HttpStatusCode.Conflict, confirm.StatusCode);
        }
    }

    [Fact]
    public async Task S44_API_09_OtherPersonAndTenantGet404ForReadConfirmDismissAndContent()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var (factory, _, basePath, proposal) = await CreatePendingProposalAsync(fx, world);
        using (factory)
        {
            using var other = await TestAuthFlow.SignInAsync(factory, world.OtherEmail, world.Password);
            Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"{basePath}/proposals/{proposal.ProposalId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", ValidSalesOrderRequest(world))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/dismiss", new DismissAssistantProposalRequest(null))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"{basePath}/attachments/{proposal.AttachmentId}/content")).StatusCode);

            using var tenantB = await TestAuthFlow.SignInAsync(factory, world.TenantBUserEmail, world.Password);
            var bPath = AssistantPath(world.TenantBId, world.EntityB1Id, "");
            Assert.Equal(HttpStatusCode.NotFound, (await tenantB.GetAsync($"{bPath}/proposals/{proposal.ProposalId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await tenantB.PostAsJsonAsync($"{bPath}/proposals/{proposal.ProposalId}/confirm", ValidSalesOrderRequest(world))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await tenantB.PostAsJsonAsync($"{bPath}/proposals/{proposal.ProposalId}/dismiss", new DismissAssistantProposalRequest(null))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await tenantB.GetAsync($"{bPath}/attachments/{proposal.AttachmentId}/content")).StatusCode);
        }
    }

    [Fact]
    public async Task S44_API_10_ForcedRlsImmutabilityAndNoDeleteOnAttachmentsAndProposals()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var (factory, seller, basePath, proposal) = await CreatePendingProposalAsync(fx, world);
        Guid pendingProposalId;
        using (factory)
        using (seller)
        {
            Assert.Equal(HttpStatusCode.Created, (await seller.PostAsJsonAsync($"{basePath}/proposals/{proposal.ProposalId}/confirm", ValidSalesOrderRequest(world))).StatusCode);
            var secondRunResponse = await seller.PostAsJsonAsync(basePath + "/runs", new StartAssistantRunRequest(null, "", "en-US", null, proposal.AttachmentId));
            Assert.Equal(HttpStatusCode.OK, secondRunResponse.StatusCode);
            pendingProposalId = ((await secondRunResponse.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions))!).Proposal!.ProposalId;
        }

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname='assistant' AND c.relname IN ('attachments','proposals') AND c.relrowsecurity AND c.relforcerowsecurity;
                """;
            Assert.Equal(2L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT count(*) FROM assistant.proposals;";
            Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }

        var updateAttachment = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(fx, world.TenantAId, world.SellerId,
            $"UPDATE assistant.attachments SET file_name='tampered.pdf' WHERE attachment_id='{proposal.AttachmentId}'::uuid;"));
        Assert.Equal("42501", updateAttachment.SqlState);
        var updateDecided = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(fx, world.TenantAId, world.SellerId,
            $"UPDATE assistant.proposals SET result_record_number='TAMPERED' WHERE proposal_id='{proposal.ProposalId}'::uuid;"));
        Assert.Equal("P0001", updateDecided.SqlState);
        var updatePendingPayload = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(fx, world.TenantAId, world.SellerId,
            $"UPDATE assistant.proposals SET proposed_payload='{{}}'::jsonb WHERE proposal_id='{pendingProposalId}'::uuid;"));
        Assert.Equal("P0001", updatePendingPayload.SqlState);
        var deleteAttachment = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(fx, world.TenantAId, world.SellerId,
            $"DELETE FROM assistant.attachments WHERE attachment_id='{proposal.AttachmentId}'::uuid;"));
        Assert.Equal("42501", deleteAttachment.SqlState);
        var deleteProposal = await Assert.ThrowsAsync<PostgresException>(() => ExecuteScopedSqlAsync(fx, world.TenantAId, world.SellerId,
            $"DELETE FROM assistant.proposals WHERE proposal_id='{proposal.ProposalId}'::uuid;"));
        Assert.Equal("42501", deleteProposal.SqlState);
    }

    [Fact]
    public async Task S44_API_11_RunTokenCannotUploadConfirmOrDismissAndAttemptsAreLogged()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var handler = new StubHandler();
        var observed = new List<HttpStatusCode>();
        using var factory = CreateFactory(fx, handler);
        handler.AttachFactory(factory);
        using var seller = await TestAuthFlow.SignInAsync(factory, world.SellerEmail, world.Password);
        var basePath = AssistantPath(world.TenantAId, world.EntityA1Id, "");
        handler.BeforeRespond = async context =>
        {
            observed.Add((await context.ApiClient.PostAsJsonAsync(basePath + "/attachments", new UploadAssistantAttachmentRequest("x.pdf", "application/pdf", Convert.ToBase64String(PdfBytes)))).StatusCode);
            observed.Add((await context.ApiClient.PostAsJsonAsync($"{basePath}/proposals/{Guid.NewGuid()}/confirm", ValidSalesOrderRequest(world))).StatusCode);
            observed.Add((await context.ApiClient.PostAsJsonAsync($"{basePath}/proposals/{Guid.NewGuid()}/dismiss", new DismissAssistantProposalRequest(null))).StatusCode);
        };
        var response = await seller.PostAsJsonAsync(basePath + "/runs", new StartAssistantRunRequest(null, "probe writes", "en-US", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden], observed);
        var runId = (await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions))!.RunId;
        await using var db = fx.CreateMigratorDbContext();
        Assert.Equal(3, await db.AssistantRunReads.CountAsync(r => r.RunId == runId && r.Outcome == AssistantReadOutcomes.DeniedMethod));
    }

    private static async Task<(WebApplicationFactory<Program> Factory, HttpClient Client, string BasePath, PendingProposal Proposal)> CreatePendingProposalAsync(PostgresTestDatabaseFixture fx, World world, string? ownerEmail = null)
    {
        var handler = new StubHandler();
        var factory = CreateFactory(fx, handler);
        handler.AttachFactory(factory);
        var seller = await TestAuthFlow.SignInAsync(factory, ownerEmail ?? world.SellerEmail, world.Password);
        var basePath = AssistantPath(world.TenantAId, world.EntityA1Id, "");
        var attachment = await UploadAttachmentAsync(seller, basePath, "customer-po.pdf");
        var response = await seller.PostAsJsonAsync(basePath + "/runs", new StartAssistantRunRequest(null, "", "en-US", null, attachment.AttachmentId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var run = (await response.Content.ReadFromJsonAsync<AssistantRunResponse>(JsonOptions))!;
        Assert.NotNull(run.Proposal);
        return (factory, seller, basePath, new PendingProposal(run.Proposal!.ProposalId, attachment.AttachmentId, attachment.Sha256Hash));
    }

    private sealed record PendingProposal(Guid ProposalId, Guid AttachmentId, string AttachmentSha256);

    private static CreateSalesOrderRequest ValidSalesOrderRequest(World world) =>
        new(world.CustomerId, "IDR", DateOnly.FromDateTime(DateTime.UtcNow), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)),
            "Jakarta delivery address", 30, "CPO-100", false, "assistant intake",
            [new SoLineInputDto(null, world.ItemId, world.UomId, 2m, 125000m)]);

    private static object BuildProposalPayload(Guid attachmentId, Guid customerId, Guid itemId, Guid uomId, string? oversize = null) => new
    {
        kind = "SALES_ORDER_DRAFT",
        source = new { attachmentId, fileName = "customer-po.pdf", pages = 1, methods = new[] { "text" } },
        document = new { buyerName = "PT Graha Ritel Nusantara", supplierName = "PT Nusantara Distribusi Jakarta", poNumber = "CPO-100", poDate = "2026-12-01", requestedDeliveryDate = "2026-12-10", paymentTermsDays = 30, deliveryAddress = "Jakarta", currency = "IDR", notes = (string?)null, subtotal = "250.000", taxAmount = (string?)null, total = "250.000" },
        draft = new
        {
            customerPartnerId = customerId.ToString("D"),
            customerCandidates = new[] { new { partnerId = customerId.ToString("D"), code = "CUST-ALL", name = "PT Graha Ritel Nusantara" } },
            customerReference = "CPO-100",
            requestedDeliveryDate = "2026-12-10",
            deliveryAddress = "Jakarta",
            paymentTermsDays = 30,
            notes = (string?)null,
            lines = new[] { new { printed = new { page = 1, lineNumber = "1", itemCode = "ITM-STK", description = "Karton Lipat", quantity = "2", unit = "PCS", unitPrice = "125.000", amount = "250.000" }, itemId = itemId.ToString("D"), itemCandidates = Array.Empty<object>(), matchedBy = "code", orderedUomId = uomId.ToString("D"), orderedQuantity = "2", unitPrice = "125000", flags = new[] { "quantity_unreadable" } } }
        },
        warnings = new[] { "totals_mismatch" },
        oversize
    };

    private static byte[] OversizePdf()
    {
        var bytes = new byte[5 * 1024 * 1024 + 1];
        bytes[0] = (byte)'%'; bytes[1] = (byte)'P'; bytes[2] = (byte)'D'; bytes[3] = (byte)'F'; bytes[4] = (byte)'-';
        return bytes;
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string basePath, string fileName, byte[] bytes) =>
        await client.PostAsJsonAsync(basePath + "/attachments", new UploadAssistantAttachmentRequest(fileName, "application/pdf", Convert.ToBase64String(bytes)));

    private static async Task<AssistantAttachmentDto> UploadAttachmentAsync(HttpClient client, string basePath, string fileName)
    {
        var response = await UploadAsync(client, basePath, fileName, PdfBytes);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AssistantAttachmentDto>(JsonOptions))!;
    }

    private static string AssistantPath(Guid tenantId, Guid entityId, string suffix) =>
        $"/api/workspaces/{tenantId}/entities/{entityId}/assistant{suffix}";

    private static WebApplicationFactory<Program> CreateFactory(PostgresTestDatabaseFixture fx, HttpMessageHandler handler) =>
        fx.CreateApiFactory(
            services => services.AddHttpClient<AssistantServiceClient>().ConfigurePrimaryHttpMessageHandler(() => handler),
            additionalSettings: new Dictionary<string, string?>
            {
                ["Assistant:ServiceUrl"] = "http://127.0.0.1:59999/",
                ["Assistant:ServiceKey"] = ServiceKey,
                ["Assistant:TimeoutSeconds"] = "30"
            });

    private static async Task<long> ScalarLongWithScopeAsync(PostgresTestDatabaseFixture fx, Guid tenantId, Guid actorUserId, string sql) =>
        Convert.ToInt64(await ScalarWithScopeAsync(fx, tenantId, actorUserId, sql));

    private static async Task<object?> ScalarWithScopeAsync(PostgresTestDatabaseFixture fx, Guid tenantId, Guid actorUserId, string sql)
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
        var result = await cmd.ExecuteScalarAsync();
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

    private static async Task<World> SeedWorldAsync(PostgresTestDatabaseFixture fx)
    {
        const string pw = "Pass!word1234";
        var (sellerId, sellerEmail, _) = await fx.CreateTestUserAsync("seller.s44@test.local", "Seller", pw);
        var (assistantOnlyId, assistantOnlyEmail, _) = await fx.CreateTestUserAsync("assistantonly.s44@test.local", "Assistant Only", pw);
        var (otherId, otherEmail, _) = await fx.CreateTestUserAsync("other.s44@test.local", "Other", pw);
        var (tenantBUserId, tenantBUserEmail, _) = await fx.CreateTestUserAsync("tenantb.s44@test.local", "Tenant B", pw);
        var now = DateTimeOffset.UtcNow.AddMinutes(-20);
        var tenantAId = Guid.NewGuid();
        var entityA1Id = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var entityB1Id = Guid.NewGuid();

        await using var db = fx.CreateMigratorDbContext();
        db.Tenants.AddRange(Tenant.Create(tenantAId, "S44A", "PT S44 A", now), Tenant.Create(tenantBId, "S44B", "PT S44 B", now));
        db.LegalEntities.AddRange(
            LegalEntity.Create(entityA1Id, tenantAId, "S44A-1", "S44 A One", null, "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityB1Id, tenantBId, "S44B-1", "S44 B One", null, "IDR", "ID", "Asia/Jakarta", now));
        db.TenantMemberships.AddRange(
            TenantMembership.Create(Guid.NewGuid(), tenantAId, sellerId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantAId, assistantOnlyId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantAId, otherId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantBId, tenantBUserId, now));
        void Grant(Guid tenantId, Guid entityId, Guid userId, string permission) =>
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantId, entityId, userId, permission, now, null, now));
        foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.AssistantUse, PermissionCodes.SalesRead, PermissionCodes.SalesManage }) Grant(tenantAId, entityA1Id, sellerId, permission);
        foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.AssistantUse }) Grant(tenantAId, entityA1Id, assistantOnlyId, permission);
        foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.AssistantUse, PermissionCodes.SalesRead, PermissionCodes.SalesManage }) Grant(tenantAId, entityA1Id, otherId, permission);
        foreach (var permission in new[] { PermissionCodes.WorkspaceView, PermissionCodes.AssistantUse, PermissionCodes.SalesRead, PermissionCodes.SalesManage }) Grant(tenantBId, entityB1Id, tenantBUserId, permission);

        var customer = Partner.Create(Guid.NewGuid(), tenantAId, "CUST-ALL", "PT Graha Ritel Nusantara", "Graha Ritel", false, true, null, "UNKNOWN", EntityScopeModes.AllEntities, now);
        db.Partners.Add(customer);
        var pcs = UnitOfMeasure.Create(Guid.NewGuid(), tenantAId, "PCS", "Pieces", 0, now);
        db.UnitsOfMeasure.Add(pcs);
        var item = Item.Create(Guid.NewGuid(), tenantAId, "ITM-STK", "Karton Lipat", ItemKinds.StockedGood, pcs.UomId, pcs.UomId, pcs.UomId, EntityScopeModes.AllEntities, now);
        db.Items.Add(item);
        var stock = StockPosition.CreateInitial(Guid.NewGuid(), tenantAId, entityA1Id, item.ItemId, pcs.UomId, now);
        stock.ApplyInboundReceipt(50m, StockStatuses.Unrestricted, now);
        db.StockPositions.Add(stock);
        await db.SaveChangesAsync();
        return new World(tenantAId, entityA1Id, tenantBId, entityB1Id, sellerId, sellerEmail, assistantOnlyId, assistantOnlyEmail, otherId, otherEmail, tenantBUserId, tenantBUserEmail, customer.PartnerId, item.ItemId, pcs.UomId, pw);
    }

    private sealed record CapturedRun(string Token, JsonElement Body);

    private sealed class StubContext(string token, HttpClient apiClient)
    {
        public string Token { get; } = token;
        public HttpClient ApiClient { get; } = apiClient;
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private WebApplicationFactory<Program>? _factory;
        public List<CapturedRun> Captured { get; } = [];
        public Func<StubContext, Task>? BeforeRespond { get; set; }
        public Action<Dictionary<string, object?>>? ResponseModifier { get; set; }

        public void AttachFactory(WebApplicationFactory<Program> factory) => _factory = factory;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = await request.Content!.ReadAsStringAsync(cancellationToken);
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement.Clone();
            var token = root.GetProperty("runToken").GetString()!;
            Captured.Add(new CapturedRun(token, root));
            var apiClient = _factory!.Server.CreateClient();
            apiClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("AtheraRun", token);
            try
            {
                if (BeforeRespond is not null) await BeforeRespond(new StubContext(token, apiClient));
                var responseBody = new Dictionary<string, object?>
                {
                    ["answer"] = "Draft prepared.",
                    ["citations"] = Array.Empty<object>(),
                    ["transcript"] = new[] { new { role = "assistant", content = "Draft prepared." } },
                    ["modelId"] = "s44-test-model",
                    ["promptVersion"] = "s44.1",
                    ["usage"] = new { inputTokens = 1, outputTokens = 1, requests = 1 }
                };
                if (root.TryGetProperty("attachment", out var attachment) && attachment.ValueKind == JsonValueKind.Object)
                {
                    responseBody["proposal"] = BuildProposalPayload(
                        attachment.GetProperty("attachmentId").GetGuid(),
                        Guid.Empty,
                        Guid.Empty,
                        Guid.Empty);
                }
                ResponseModifier?.Invoke(responseBody);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(responseBody) };
            }
            finally
            {
                apiClient.Dispose();
            }
        }
    }
}
