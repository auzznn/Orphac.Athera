using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Bounds password-verification work by account identifier, trusted client
/// address, application instance, and concurrent Argon2 work. The account
/// partition is hashed so arbitrary submitted identifiers are not retained.
/// </summary>
public sealed class LoginAttemptLimiter : IDisposable
{
    private static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(1);
    private readonly PartitionedRateLimiter<LoginAttempt> _limiter;

    public LoginAttemptLimiter()
        : this(
            accountConcurrencyLimit: 1,
            sourcePermitLimit: 60,
            globalPermitLimit: 300,
            concurrencyPermitLimit: 8,
            window: DefaultWindow)
    {
    }

    internal LoginAttemptLimiter(
        int accountConcurrencyLimit,
        int sourcePermitLimit,
        int globalPermitLimit,
        int concurrencyPermitLimit,
        TimeSpan window)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(accountConcurrencyLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourcePermitLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(globalPermitLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(concurrencyPermitLimit);
        if (window <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(window));
        }

        _limiter = PartitionedRateLimiter.CreateChained<LoginAttempt>(
            PartitionedRateLimiter.Create<LoginAttempt, int>(_ =>
                RateLimitPartition.GetConcurrencyLimiter(
                    partitionKey: 0,
                    _ => new ConcurrencyLimiterOptions
                    {
                        PermitLimit = concurrencyPermitLimit,
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    })),
            PartitionedRateLimiter.Create<LoginAttempt, int>(_ =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: 0,
                    _ => FixedWindow(globalPermitLimit, window))),
            PartitionedRateLimiter.Create<LoginAttempt, string>(attempt =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: attempt.Source,
                    _ => FixedWindow(sourcePermitLimit, window))),
            PartitionedRateLimiter.Create<LoginAttempt, string>(attempt =>
                RateLimitPartition.GetConcurrencyLimiter(
                    partitionKey: attempt.Account,
                    _ => new ConcurrencyLimiterOptions
                    {
                        PermitLimit = accountConcurrencyLimit,
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    })));
    }

    public RateLimitLease AttemptAcquire(string normalizedEmail, IPAddress? remoteIpAddress)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedEmail);

        var account = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail)));
        var sourceAddress = remoteIpAddress?.IsIPv4MappedToIPv6 == true
            ? remoteIpAddress.MapToIPv4()
            : remoteIpAddress;
        var source = sourceAddress?.ToString() ?? "unknown";

        return _limiter.AttemptAcquire(new LoginAttempt(account, source), permitCount: 1);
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
