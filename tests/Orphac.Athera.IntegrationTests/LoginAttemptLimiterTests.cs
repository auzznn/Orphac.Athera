using System.Net;
using Orphac.Athera.Api.Security;

namespace Orphac.Athera.IntegrationTests;

public sealed class LoginAttemptLimiterTests
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    [Fact]
    public void AccountConcurrencyReleasesAfterAttempt()
    {
        using var limiter = CreateLimiter(accountConcurrency: 1);
        var held = limiter.AttemptAcquire("USER@EXAMPLE.COM", IPAddress.Parse("192.0.2.1"));
        try
        {
            using var rejected = limiter.AttemptAcquire("USER@EXAMPLE.COM", IPAddress.Parse("192.0.2.2"));
            Assert.True(held.IsAcquired);
            Assert.False(rejected.IsAcquired);
        }
        finally
        {
            held.Dispose();
        }

        using var resumed = limiter.AttemptAcquire("USER@EXAMPLE.COM", IPAddress.Parse("192.0.2.2"));
        Assert.True(resumed.IsAcquired);
    }

    [Fact]
    public void SourcePartitionNormalizesMappedAddress()
    {
        using var limiter = CreateLimiter(source: 1);
        using var first = limiter.AttemptAcquire("FIRST@EXAMPLE.COM", IPAddress.Parse("192.0.2.1"));
        using var rejected = limiter.AttemptAcquire("SECOND@EXAMPLE.COM", IPAddress.Parse("::ffff:192.0.2.1"));

        Assert.True(first.IsAcquired);
        Assert.False(rejected.IsAcquired);
    }

    [Fact]
    public void GlobalPartitionBoundsDistinctSources()
    {
        using var limiter = CreateLimiter(globalLimit: 1);
        using var first = limiter.AttemptAcquire("FIRST@EXAMPLE.COM", IPAddress.Parse("192.0.2.1"));
        using var rejected = limiter.AttemptAcquire("SECOND@EXAMPLE.COM", IPAddress.Parse("198.51.100.1"));

        Assert.True(first.IsAcquired);
        Assert.False(rejected.IsAcquired);
    }

    [Fact]
    public void ConcurrencyPermitSpansVerificationWork()
    {
        using var limiter = CreateLimiter(concurrency: 1);
        var held = limiter.AttemptAcquire("FIRST@EXAMPLE.COM", IPAddress.Parse("192.0.2.1"));
        try
        {
            using var rejected = limiter.AttemptAcquire("SECOND@EXAMPLE.COM", IPAddress.Parse("198.51.100.1"));
            Assert.True(held.IsAcquired);
            Assert.False(rejected.IsAcquired);
        }
        finally
        {
            held.Dispose();
        }

        using var resumed = limiter.AttemptAcquire("THIRD@EXAMPLE.COM", IPAddress.Parse("203.0.113.1"));
        Assert.True(resumed.IsAcquired);
    }

    private static LoginAttemptLimiter CreateLimiter(
        int accountConcurrency = 10,
        int source = 10,
        int globalLimit = 10,
        int concurrency = 10)
        => new(accountConcurrency, source, globalLimit, concurrency, Window);
}
