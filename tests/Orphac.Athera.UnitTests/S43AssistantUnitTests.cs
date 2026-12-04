using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Orphac.Athera.Api.Security;

namespace Orphac.Athera.UnitTests;

public sealed class S43AssistantUnitTests
{
    [Fact]
    public void S43_UNIT_01_RunTokenRoundTripTamperAndExpiry()
    {
        using var provider = new ServiceCollection()
            .AddDataProtection()
            .SetApplicationName(AtheraDataProtection.ApplicationName)
            .UseEphemeralDataProtectionProvider()
            .Services
            .BuildServiceProvider();
        var tokens = new AssistantRunToken(provider.GetRequiredService<IDataProtectionProvider>());
        var payload = new AssistantRunTokenPayload(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var protectedToken = tokens.Protect(payload, TimeSpan.FromMinutes(1));
        Assert.True(tokens.TryUnprotect(protectedToken, out var roundTripped));
        Assert.Equal(payload, roundTripped);

        var middle = protectedToken.Length / 2;
        var replacement = protectedToken[middle] == 'A' ? 'B' : 'A';
        var tampered = protectedToken[..middle] + replacement + protectedToken[(middle + 1)..];
        Assert.False(tokens.TryUnprotect(tampered, out _));

        var expired = tokens.Protect(payload, TimeSpan.FromMilliseconds(5));
        Thread.Sleep(40);
        Assert.False(tokens.TryUnprotect(expired, out _));
    }
}
