using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Scoped owner of the separate operator PostgreSQL connection. Every use is
/// one transaction with transaction-local actor context; the role itself is
/// never trusted as proof of operator authority.
/// </summary>
public sealed class OperatorDb(IConfiguration configuration) : IAsyncDisposable
{
    private AtheraDbContext? _context;

    public async Task<T> RunAsync<T>(
        Guid actorUserId,
        Func<AtheraDbContext, CancellationToken, Task<T>> action,
        CancellationToken ct)
    {
        var db = Context();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var actor = actorUserId == Guid.Empty ? string.Empty : actorUserId.ToString("D");
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT set_config('app.actor_user_id', {actor}, true)", ct);
        var result = await action(db, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    private AtheraDbContext Context()
    {
        if (_context is not null)
        {
            return _context;
        }

        var connectionString = configuration["ConnectionStrings:Operator"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Operator is required for the operator console.");
        }

        var options = new DbContextOptionsBuilder<AtheraDbContext>()
            .UseAtheraNpgsql(connectionString)
            .Options;
        _context = new AtheraDbContext(options);
        return _context;
    }

    public async ValueTask DisposeAsync()
    {
        if (_context is not null)
        {
            await _context.DisposeAsync();
        }
    }
}
