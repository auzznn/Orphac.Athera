using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class FiscalYearStatuses
{
    public const string Open = "OPEN";
    public const string Closed = "CLOSED";
}

public sealed class FiscalYear
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public int Year { get; private set; }
    public string Status { get; private set; } = FiscalYearStatuses.Open;
    public int CloseSequence { get; private set; }
    public Guid? ClosingJournalId { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public Guid? ClosedByUserId { get; private set; }
    public DateTimeOffset? ReopenedAtUtc { get; private set; }
    public Guid? ReopenedByUserId { get; private set; }
    public string? ReopenReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private FiscalYear() { }

    public static FiscalYear Create(Guid tenantId, Guid legalEntityId, int year, DateTimeOffset nowUtc)
    {
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId));
        if (year is < 2000 or > 2100) throw new ArgumentOutOfRangeException(nameof(year));
        return new FiscalYear
        {
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            Year = year,
            Status = FiscalYearStatuses.Open,
            CloseSequence = 0,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1
        };
    }

    public int NextCloseSequence() => CloseSequence + 1;

    public void MarkClosed(Guid? closingJournalId, Guid actorUserId, DateTimeOffset nowUtc)
    {
        if (Status == FiscalYearStatuses.Closed) throw new InvalidOperationException("fiscal_year_already_closed");
        CloseSequence++;
        ClosingJournalId = closingJournalId;
        Status = FiscalYearStatuses.Closed;
        ClosedAtUtc = nowUtc;
        ClosedByUserId = actorUserId;
        ReopenedAtUtc = null;
        ReopenedByUserId = null;
        ReopenReason = null;
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void MarkReopened(Guid actorUserId, string reason, DateTimeOffset nowUtc)
    {
        if (Status != FiscalYearStatuses.Closed) throw new InvalidOperationException("fiscal_year_not_closed");
        ReopenReason = GuardValidation.RequireName(reason, nameof(reason), 300);
        Status = FiscalYearStatuses.Open;
        ReopenedAtUtc = nowUtc;
        ReopenedByUserId = actorUserId;
        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

public sealed class PeriodAccountBalance
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid PeriodId { get; private set; }
    public Guid AccountId { get; private set; }
    public bool IsYearEnd { get; private set; }
    public decimal DebitTotal { get; private set; }
    public decimal CreditTotal { get; private set; }
}
