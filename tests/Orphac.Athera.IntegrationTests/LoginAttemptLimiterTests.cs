using System.Net;
using Orphac.Athera.Api.Security;

namespace Orphac.Athera.IntegrationTests;

public sealed class LoginAttemptLimiterTests
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    [Fact]
    public async Task AccountConcurrencyReleasesAfterAttempt()
    {
        using var limiter = CreateLimiter(accountConcurrency: 1);
        var held = await limiter.AcquireAsync(
            "USER@EXAMPLE.COM", IPAddress.Parse("192.0.2.1"), CancellationToken.None);
        using var rejected = await limiter.AcquireAsync(
            "USER@EXAMPLE.COM", IPAddress.Parse("192.0.2.2"), CancellationToken.None);

        Assert.True(held.IsAcquired);
        Assert.False(rejected.IsAcquired);

        held.Dispose();
        using var resumed = await limiter.AcquireAsync(
            "USER@EXAMPLE.COM", IPAddress.Parse("192.0.2.2"), CancellationToken.None);
        Assert.True(resumed.IsAcquired);
    }

    [Fact]
    public async Task SourcePartitionNormalizesMappedAddress()
    {
        using var limiter = CreateLimiter(source: 1);
        using var first = await limiter.AcquireAsync(
            "FIRST@EXAMPLE.COM", IPAddress.Parse("192.0.2.1"), CancellationToken.None);
        using var rejected = await limiter.AcquireAsync(
            "SECOND@EXAMPLE.COM", IPAddress.Parse("::ffff:192.0.2.1"), CancellationToken.None);

        Assert.True(first.IsAcquired);
        Assert.False(rejected.IsAcquired);
    }

    [Fact]
    public async Task ArgonConcurrencyQueuesOldestAttemptWithinBound()
    {
        using var limiter = CreateLimiter(concurrency: 1, concurrencyQueue: 1);
        var held = await limiter.AcquireAsync(
            "FIRST@EXAMPLE.COM", IPAddress.Parse("192.0.2.1"), CancellationToken.None);
        var queuedTask = limiter.AcquireAsync(
            "SECOND@EXAMPLE.COM", IPAddress.Parse("198.51.100.1"), CancellationToken.None).AsTask();
        Assert.False(queuedTask.IsCompleted);

        using var rejected = await limiter.AcquireAsync(
            "THIRD@EXAMPLE.COM", IPAddress.Parse("203.0.113.1"), CancellationToken.None);
        Assert.False(rejected.IsAcquired);

        held.Dispose();
        using var queued = await queuedTask.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.True(queued.IsAcquired);
    }

    private static LoginAttemptLimiter CreateLimiter(
        int accountConcurrency = 10,
        int source = 10,
        int concurrency = 10,
        int concurrencyQueue = 0)
        => new(accountConcurrency, source, concurrency, concurrencyQueue, Window);
}
