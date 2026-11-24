using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Runs a control-plane operation on the request-scoped DbContext inside a
/// transaction with transaction-local app.actor_user_id set, so actor-scoped
/// RLS (sessions, tokens, passkeys, challenges, account audit) sees the owner.
/// Guid.Empty sets an empty actor (anonymous write paths such as login
/// failure audit may only insert user_id NULL rows).
/// When an HttpContext is supplied the open actor transaction is published as
/// the ambient actor scope so the ticket store joins it instead of opening a
/// second connection that could outlive the endpoint transaction.
/// </summary>
public static class ActorScope
{
    public static async Task InActorScopeAsync(
        AtheraDbContext db,
        Guid actorUserId,
        Func<CancellationToken, Task> action,
        CancellationToken ct,
        HttpContext? httpContext = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var actor = actorUserId == Guid.Empty ? string.Empty : actorUserId.ToString("D");
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT set_config('app.actor_user_id', {actor}, true)", ct);
        if (httpContext is not null)
        {
            AmbientActorScope.Set(httpContext, db, actorUserId);
        }

        try
        {
            await action(ct);
            await tx.CommitAsync(ct);
            // Deferred commit-time work (e.g. appending a rotated session
            // cookie) runs only after a successful commit; a rollback never
            // reaches it.
            if (httpContext is not null
                && AmbientActorScope.TryGet(httpContext, out var ambient))
            {
                ambient.AfterCommit?.Invoke();
            }
        }
        finally
        {
            if (httpContext is not null)
            {
                AmbientActorScope.Clear(httpContext);
            }
        }
    }

    public static async Task<T> InActorScopeAsync<T>(
        AtheraDbContext db,
        Guid actorUserId,
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct,
        HttpContext? httpContext = null)
    {
        var result = default(T);
        await InActorScopeAsync(db, actorUserId, async innerCt =>
        {
            result = await action(innerCt);
        }, ct, httpContext);
        return result!;
    }
}

/// <summary>
/// The pending actor transaction owned by the current request. Set only while
/// ActorScope.InActorScopeAsync is executing; the ticket store joins this
/// DbContext so session writes commit or roll back with the endpoint's
/// password/factor/audit work.
/// </summary>
public static class AmbientActorScope
{
    private const string ItemKey = "athera.ambient-actor-scope";

    public static void Set(HttpContext httpContext, AtheraDbContext db, Guid actorUserId)
        => httpContext.Items[ItemKey] = new AmbientActorTransaction(db, actorUserId);

    public static bool TryGet(HttpContext httpContext, out AmbientActorTransaction ambient)
    {
        if (httpContext.Items.TryGetValue(ItemKey, out var value)
            && value is AmbientActorTransaction found)
        {
            ambient = found;
            return true;
        }

        ambient = null!;
        return false;
    }

    public static void Clear(HttpContext httpContext)
        => httpContext.Items.Remove(ItemKey);
}

public sealed record AmbientActorTransaction(AtheraDbContext Db, Guid ActorUserId)
{
    /// <summary>
    /// Single deferred action invoked once by ActorScope immediately after the
    /// ambient transaction commits. Only one producer may queue work.
    /// </summary>
    internal Action? AfterCommit { get; set; }
}
