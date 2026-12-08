using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// S51 plane membership rules. Operators sign in only on the operator plane,
/// customers only on the customer plane. Every wrong-plane failure must surface
/// as the uniform invalid_credentials / setup_link_invalid response so nothing
/// leaks about which accounts exist.
/// </summary>
public static class PlaneSignInRules
{
    /// <summary>
    /// True when the account must not authenticate on this plane: any operator
    /// row (any status) bars the customer plane; the operator plane requires an
    /// ACTIVE operator row. Reads through the caller's ambient actor transaction.
    /// </summary>
    public static async Task<bool> IsWrongPlaneAsync(AtheraDbContext db, Guid userId, AtheraPlaneKind plane, CancellationToken ct)
    {
        var status = await db.Database
            .SqlQuery<string?>($"""
                SELECT status AS "Value"
                FROM operator.operators
                WHERE user_id = {userId}
                """)
            .SingleOrDefaultAsync(ct);
        return plane.IsOperator()
            ? !string.Equals(status, "ACTIVE", StringComparison.Ordinal)
            : status is not null;
    }

    public static async Task<bool> IsOperatorSubjectAsync(AtheraDbContext db, Guid userId, CancellationToken ct)
    {
        var status = await db.Database
            .SqlQuery<string?>($"""
                SELECT status AS "Value"
                FROM operator.operators
                WHERE user_id = {userId}
                """)
            .SingleOrDefaultAsync(ct);
        return status is not null;
    }
}
