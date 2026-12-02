using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Tax;

public static class TaxVersionResolver
{
    public static Task LockEntityAsync(AtheraDbContext db, Guid entityId, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext('tax-version-entity'), hashtext({entityId.ToString("D")}))", ct);

    public static async Task<TaxCode?> ResolveAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid selector, DateOnly date, CancellationToken ct)
    {
        var versions = await ResolveAsync(db, tenantId, entityId, [selector], date, ct);
        return versions.GetValueOrDefault(selector);
    }

    public static async Task<IReadOnlyDictionary<Guid, TaxCode>> ResolveAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, IReadOnlyCollection<Guid> selectors, DateOnly date, CancellationToken ct)
    {
        if (selectors.Count == 0)
            return new Dictionary<Guid, TaxCode>();

        var scoped = db.TaxCodes.AsNoTracking().Where(t => t.TenantId == tenantId && t.LegalEntityId == entityId);
        var active = scoped.Where(t => t.Status == MasterStatuses.Active);
        var rows = await (
            from selected in scoped.Where(t => selectors.Contains(t.TaxCodeId))
            join version in active.Where(t => t.EffectiveFrom <= date &&
                (t.EffectiveTo == null || date <= t.EffectiveTo) &&
                (t.SupersededOn == null || date < t.SupersededOn))
                on selected.Code equals version.Code into effective
            from version in effective.DefaultIfEmpty()
            select new { Selected = selected, Effective = version }).ToListAsync(ct);
        return rows.ToDictionary(t => t.Selected.TaxCodeId, t =>
            t.Selected.Status == MasterStatuses.Active ? t.Effective ?? t.Selected : t.Selected);
    }
}
