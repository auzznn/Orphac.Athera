using Microsoft.AspNetCore.Http;
using System.Collections;
using System.Net.Mime;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Orphac.Athera.Api.Security;
using Orphac.Athera.IntegrationTests.Infrastructure;

namespace Orphac.Athera.IntegrationTests;

public sealed class S45AssistantEndpointsPostgresTests
{
    [Fact]
    public async Task S45_API_00_ListedEndpointsProduceJsonContentOnly()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        using var factory = fx.CreateApiFactory();
        _ = factory.CreateClient();

        var endpoints = factory.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        foreach (var name in AssistantReadableEndpoints.All)
        {
            if (string.Equals(name, "GetAssistantAttachmentContent", StringComparison.Ordinal))
            {
                continue;
            }

            var endpoint = endpoints.SingleOrDefault(e =>
                string.Equals(e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName, name, StringComparison.Ordinal));
            Assert.NotNull(endpoint);
            var produced = new List<string>();
            foreach (var metadata in endpoint!.Metadata)
            {
                var contentTypes = metadata.GetType().GetProperty("ContentTypes")?.GetValue(metadata) as IEnumerable;
                if (contentTypes is null)
                {
                    continue;
                }
                foreach (var contentType in contentTypes)
                {
                    if (contentType is string value && value.Length > 0)
                    {
                        produced.Add(value);
                    }
                }
            }
            foreach (var contentType in produced.Distinct(StringComparer.Ordinal))
            {
                var mediaType = contentType.Split(';')[0].Trim();
                Assert.True(
                    string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase)
                    || mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase),
                    $"{name} produces non-JSON content type {contentType}");
            }
        }
    }
}
