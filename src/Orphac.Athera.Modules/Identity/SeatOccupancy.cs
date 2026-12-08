using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Identity;

/// <summary>
/// S48 seat occupancy: one shared definition of how many seats a tenant uses.
/// Occupancy = ACTIVE memberships plus PENDING, unexpired invitations whose email
/// does not already belong to an ACTIVE member of the same tenant. All callers
/// serialize seat-consuming mutations on the same tenant advisory lock.
/// </summary>
public static class SeatOccupancy
{
    /// <summary>Serializes every seat-consuming mutation for the tenant in the current transaction.</summary>
    public static async Task TakeSeatLockAsync(AtheraDbContext db, Guid tenantId, CancellationToken ct)
    {
        var lockKey = "seats:" + tenantId.ToString("D");
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
            ct);
    }

    public static async Task<int> CountActiveMembershipsAsync(AtheraDbContext db, Guid tenantId, CancellationToken ct)
        => await db.TenantMemberships.AsNoTracking()
            .CountAsync(m => m.TenantId == tenantId && m.Status == MembershipStatuses.Active, ct);

    public static async Task<bool> IsActiveMemberEmailAsync(AtheraDbContext db, Guid tenantId, string email, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return await (
            from m in db.TenantMemberships.AsNoTracking()
            join u in db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.TenantId == tenantId
                && m.Status == MembershipStatuses.Active
                && u.Email != null
                && u.Email.ToLower() == normalized
            select m.MembershipId).AnyAsync(ct);
    }

    /// <summary>Active memberships plus pending, unexpired invitations for non-members.</summary>
    public static async Task<int> CountOccupancyAsync(AtheraDbContext db, Guid tenantId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var activeMemberships = await CountActiveMembershipsAsync(db, tenantId, ct);
        var memberEmails = await (
            from m in db.TenantMemberships.AsNoTracking()
            join u in db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.TenantId == tenantId && m.Status == MembershipStatuses.Active
            select u.Email != null ? u.Email.ToLower() : string.Empty).ToListAsync(ct);
        var memberSet = memberEmails.ToHashSet(StringComparer.Ordinal);
        var pendingInvitations = await db.UserInvitations.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.Status == InvitationStatuses.Pending && i.ExpiresAtUtc > nowUtc)
            .Select(i => i.InvitedEmail)
            .Distinct()
            .ToListAsync(ct);
        var pendingSeats = pendingInvitations.Count(email => !memberSet.Contains(email.Trim().ToLowerInvariant()));
        return activeMemberships + pendingSeats;
    }
}
