namespace Orphac.Athera.Api.Security;

/// <summary>
/// Per-request validated session identity produced by PostgresTicketStore.
/// Keyed by immutable (user_id, sid); set only after the stored session row
/// passed revocation/expiry/ownership checks. Guarded endpoints read
/// this instead of trusting any client-supplied session identifier.
/// </summary>
public static class AtheraSession
{
    private const string ItemKey = "athera.validated-session";

    internal static void Set(HttpContext context, Guid userId, Guid sessionId)
    {
        context.Items[ItemKey] = new AtheraSessionIdentity(userId, sessionId);
    }

    public static bool TryGet(HttpContext context, out Guid userId, out Guid sessionId)
    {
        if (context.Items.TryGetValue(ItemKey, out var value)
            && value is AtheraSessionIdentity identity)
        {
            userId = identity.UserId;
            sessionId = identity.SessionId;
            return true;
        }

        userId = Guid.Empty;
        sessionId = Guid.Empty;
        return false;
    }

    private sealed record AtheraSessionIdentity(Guid UserId, Guid SessionId);
}
