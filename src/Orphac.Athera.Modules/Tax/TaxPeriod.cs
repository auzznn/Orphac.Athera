using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Tax;

public sealed class TaxPeriod
{
    public const string Draft = "DRAFT";
    public const string Open = "OPEN";
    public const string Locked = "LOCKED";
    public const string Rejected = "REJECTED";

    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid TaxPeriodId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public string Status { get; private set; } = Draft;
    public string? RequestedStatus { get; private set; }
    public Guid RequestedBy { get; private set; }
    public string RequestNote { get; private set; } = string.Empty;
    public Guid? DecidedBy { get; private set; }
    public string? DecisionNote { get; private set; }
    public int Version { get; private set; }

    private TaxPeriod() { }

    public static TaxPeriod Propose(Guid tenantId, Guid entityId, string code, DateOnly start, DateOnly end, Guid actor, string note)
    {
        if (start == default || end < start)
            throw new ArgumentException("Specify a valid inclusive date range.");
        return new TaxPeriod
        {
            TenantId = tenantId, LegalEntityId = entityId, TaxPeriodId = Guid.NewGuid(),
            Code = GuardValidation.RequireMasterCode(code, nameof(code), 1, 32), StartDate = start, EndDate = end,
            RequestedStatus = Open, RequestedBy = actor, RequestNote = GuardValidation.RequireName(note, nameof(note), 300), Version = 1
        };
    }

    public void Request(string status, Guid actor, string note)
    {
        if (RequestedStatus is not null || (Status, status) is not ((Open, Locked) or (Locked, Open)))
            throw new InvalidOperationException("tax_period_transition_invalid: Request a lock for an open period or reopen a locked period with no pending request.");
        RequestNote = GuardValidation.RequireName(note, nameof(note), 300);
        RequestedStatus = status;
        RequestedBy = actor;
        DecidedBy = null;
        DecisionNote = null;
        Version++;
    }

    public void Decide(Guid actor, bool approve, string note)
    {
        if (RequestedStatus is null)
            throw new InvalidOperationException("tax_period_no_request: There is no pending request to decide.");
        if (actor == RequestedBy)
            throw new InvalidOperationException("four_eyes_violation: The maker cannot decide their own tax period request.");
        DecisionNote = GuardValidation.RequireName(note, nameof(note), 300);
        Status = approve ? RequestedStatus : Status == Draft ? Rejected : Status;
        RequestedStatus = null;
        DecidedBy = actor;
        Version++;
    }

    public static Task LockCalendarAsync(AtheraDbContext db, Guid entityId, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext('tax-period-calendar'), hashtext({entityId.ToString("D")}))", ct);

    public static async Task<string?> PostingBlockAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        DateOnly date, DateOnly? originalDate, DateTimeOffset now, CancellationToken ct)
    {
        await LockCalendarAsync(db, entityId, ct);
        var periods = db.TaxPeriods.AsNoTracking().Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId);
        var destination = await periods.Where(p => p.StartDate <= date && p.EndDate >= date && (p.Status == Open || p.Status == Locked))
            .SingleOrDefaultAsync(ct);
        if (destination?.Status == Locked)
            return "tax_period_locked";
        if (originalDate is not { } sourceDate || !await periods.AnyAsync(p => p.Status == Locked && p.StartDate <= sourceDate && p.EndDate >= sourceDate, ct))
            return null;

        var zone = await db.LegalEntities.Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId)
            .Select(e => e.TimeZoneId).SingleAsync(ct);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(zone)).DateTime);
        return destination?.Status == Open && destination.StartDate <= today && today <= destination.EndDate
            ? null : "tax_correction_requires_current_open_period";
    }

    public static string BlockDetail(string code) => code == "tax_period_locked"
        ? "The transaction date is in a locked tax period."
        : "A linked correction of a locked tax period must be dated in the current open tax period.";
}
