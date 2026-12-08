using Microsoft.AspNetCore.Mvc.Testing;

namespace Orphac.Athera.IntegrationTests.Infrastructure;

/// <summary>
/// S51: the two planes as separate in-memory hosts over one fixture database.
/// The customer host never sees the operator connection or routes; the operator
/// host maps only auth + operator endpoints and uses the athera_operator role.
/// </summary>
public sealed class PlaneHosts : IAsyncDisposable
{
    private PlaneHosts(PostgresTestDatabaseFixture fixture)
    {
        Fixture = fixture;
    }

    public PostgresTestDatabaseFixture Fixture { get; }
    public WebApplicationFactory<Program> Customer { get; private set; } = null!;
    public WebApplicationFactory<Program> Operator { get; private set; } = null!;

    public static async Task<PlaneHosts> CreateAsync()
    {
        var fixture = new PostgresTestDatabaseFixture();
        try
        {
            await fixture.InitializeAsync();
        }
        catch
        {
            await fixture.DisposeAsync();
            throw;
        }

        var hosts = new PlaneHosts(fixture);
        hosts.Customer = fixture.CreateApiFactory();
        hosts.Operator = fixture.CreateOperatorPlaneFactory();
        return hosts;
    }

    public async ValueTask DisposeAsync()
    {
        Customer.Dispose();
        Operator.Dispose();
        await Fixture.DisposeAsync();
    }
}
