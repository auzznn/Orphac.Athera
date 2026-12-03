using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class PeriodCloseTaskCodes
{
    public const string DispatchedUninvoicedReviewed = "DISPATCHED_UNINVOICED_REVIEWED";
    public const string StandardCostVarianceReviewed = "STANDARD_COST_VARIANCE_REVIEWED";
}

/// <summary>Insert-only evidence that a manual close-checklist task was done for one close cycle of a period.</summary>
public sealed class PeriodCloseTask
{
    public Guid TaskId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid PeriodId { get; private set; }
    public int CloseCycle { get; private set; }
    public string TaskCode { get; private set; } = string.Empty;
    public string EvidenceHash { get; private set; } = string.Empty;
    public string EvidenceJson { get; private set; } = string.Empty;
    public string Note { get; private set; } = string.Empty;
    public Guid CompletedByUserId { get; private set; }
    public DateTimeOffset CompletedAtUtc { get; private set; }

    private PeriodCloseTask() { }

    public static PeriodCloseTask Create(
        Guid tenantId, Guid legalEntityId, Guid periodId, int closeCycle, string taskCode,
        string evidenceHash, string evidenceJson, string note, Guid completedByUserId, DateTimeOffset nowUtc)
    {
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId));
        GuardValidation.RequireNonEmptyGuid(periodId, nameof(periodId));
        GuardValidation.RequireNonEmptyGuid(completedByUserId, nameof(completedByUserId));
        return new PeriodCloseTask
        {
            TaskId = Guid.NewGuid(),
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            PeriodId = periodId,
            CloseCycle = closeCycle,
            TaskCode = taskCode,
            EvidenceHash = GuardValidation.RequireName(evidenceHash, nameof(evidenceHash), 64),
            EvidenceJson = evidenceJson,
            Note = GuardValidation.RequireName(note, nameof(note), 300),
            CompletedByUserId = completedByUserId,
            CompletedAtUtc = nowUtc
        };
    }
}

/// <summary>Gapless per entity and fiscal year (OD-13); assigned once, at period close, insert-only.</summary>
public sealed class JournalAuditNumber
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid JournalId { get; private set; }
    public int FiscalYear { get; private set; }
    public int AuditNumber { get; private set; }
    public Guid PeriodId { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }

    private JournalAuditNumber() { }

    public static JournalAuditNumber Create(Guid tenantId, Guid legalEntityId, Guid journalId, int fiscalYear, int auditNumber, Guid periodId, DateTimeOffset nowUtc)
    {
        if (auditNumber < 1) throw new ArgumentOutOfRangeException(nameof(auditNumber));
        return new JournalAuditNumber
        {
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            JournalId = journalId,
            FiscalYear = fiscalYear,
            AuditNumber = auditNumber,
            PeriodId = periodId,
            AssignedAtUtc = nowUtc
        };
    }
}
