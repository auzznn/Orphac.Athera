using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;

namespace Orphac.Athera.Api.Security;

public sealed class LoginAttemptLimiter : IDisposable
{
    private static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(1);
    private readonly PartitionedRateLimiter<LoginAttempt> _limiter;

    public LoginAttemptLimiter()
        : this(
            accountConcurrencyLimit: 1,
            sourcePermitLimit: 60,
            concurrencyPermitLimit: 8,
            concurrencyQueueLimit: 64,
            window: DefaultWindow)
    {
    }

    internal LoginAttemptLimiter(
        int accountConcurrencyLimit,
        int sourcePermitLimit,
        int concurrencyPermitLimit,
        int concurrencyQueueLimit,
        TimeSpan window)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(accountConcurrencyLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourcePermitLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(concurrencyPermitLimit);
        ArgumentOutOfRangeException.ThrowIfNegative(concurrencyQueueLimit);
        if (window <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(window));
        }

        _limiter = PartitionedRateLimiter.CreateChained<LoginAttempt>(
            PartitionedRateLimiter.Create<LoginAttempt, string>(attempt =>
                RateLimitPartition.GetConcurrencyLimiter(
                    partitionKey: attempt.Account,
                    _ => new ConcurrencyLimiterOptions
                    {
                        PermitLimit = accountConcurrencyLimit,
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    })),
            PartitionedRateLimiter.Create<LoginAttempt, string>(attempt =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: attempt.Source,
                    _ => FixedWindow(sourcePermitLimit, window))),
            PartitionedRateLimiter.Create<LoginAttempt, int>(_ =>
                RateLimitPartition.GetConcurrencyLimiter(
                    partitionKey: 0,
                    _ => new ConcurrencyLimiterOptions
                    {
                        PermitLimit = concurrencyPermitLimit,
                        QueueLimit = concurrencyQueueLimit,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    })));
    }

    public ValueTask<RateLimitLease> AcquireAsync(
        string normalizedEmail,
        IPAddress? remoteIpAddress,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedEmail);

        var account = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail)));
        var sourceAddress = remoteIpAddress?.IsIPv4MappedToIPv6 == true
            ? remoteIpAddress.MapToIPv4()
            : remoteIpAddress;
        var source = sourceAddress?.ToString() ?? "unknown";

        return _limiter.AcquireAsync(
            new LoginAttempt(account, source),
            permitCount: 1,
            cancellationToken: cancellationToken);
    }

    public void Dispose() => _limiter.Dispose();

    private static FixedWindowRateLimiterOptions FixedWindow(int permitLimit, TimeSpan window)
        => new()
        {
            AutoReplenishment = true,
            PermitLimit = permitLimit,
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            Window = window
        };

    private readonly record struct LoginAttempt(string Account, string Source);
}
