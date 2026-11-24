using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Orphac.Athera.IntegrationTests.Infrastructure;

namespace Orphac.Athera.IntegrationTests;

public sealed class SecurityBoundaryTests
{
    [Fact]
    public void NonDevelopmentWithoutDocumentDownloadSigningKeyFailsClosed()
    {
        TestDataProtection.Shared.Value.ApplyEnvironment();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["Security:DocumentDownloadSigningKey"] = "   "
                };
                TestDataProtection.Shared.Value.AddTo(settings);
                config.AddInMemoryCollection(settings);
            });
        });

        var ex = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains("Security:DocumentDownloadSigningKey", ex.Message);
    }

    [Fact]
    public async Task DevelopmentServesOpenApiDocument()
    {
        TestDataProtection.Shared.Value.ApplyEnvironment();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                var settings = new Dictionary<string, string?>();
                TestDataProtection.Shared.Value.AddTo(settings);
                config.AddInMemoryCollection(settings);
            });
        });

        using var client = factory.CreateClient();
        var res = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("openapi", out _));
        Assert.True(doc.RootElement.TryGetProperty("paths", out var paths));
        Assert.Contains(paths.EnumerateObject(), p => p.Name.Contains("/api/auth/login", StringComparison.Ordinal));
    }
}
