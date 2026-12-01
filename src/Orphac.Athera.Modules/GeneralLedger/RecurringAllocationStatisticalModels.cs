using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class RecurringCadences
{
    public const string Monthly = "MONTHLY";
    public const string Quarterly = "QUARTERLY";
    public static readonly IReadOnlyList<string> All = [Monthly, Quarterly];

    public static string Normalize(string? raw)
    {
        var v = raw?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!All.Contains(v, StringComparer.Ordinal)) throw new ArgumentException($"Unsupported cadence '{raw}'.", nameof(raw));
        return v;
    }
}

public static class AllocationWeightModes
{
    public const string FixedPercent = "FIXED_PERCENT";
    public const string Statistical = "STATISTICAL";
    public static readonly IReadOnlyList<string> All = [FixedPercent, Statistical];

    public static string Normalize(string? raw)
    {
        var v = raw?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!All.Contains(v, StringComparer.Ordinal)) throw new ArgumentException($"Unsupported allocation weight mode '{raw}'.", nameof(raw));
        return v;
    }
}

/// <summary>S26: Non-monetary statistical account (excluded from Trial Balance, P&amp;L, and Balance Sheet).</summary>
public sealed class StatisticalAccount
{
    public Guid StatisticalAccountId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string UnitLabel { get; private set; } = string.Empty;
    public string Status { get; private set; } = MasterStatuses.Active;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private StatisticalAccount() { }

    public static StatisticalAccount Create(Guid id, Guid tenantId, Guid entityId, string code, string name, string unitLabel, DateTimeOffset nowUtc) =>
        new()
        {
            StatisticalAccountId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            Code = GuardValidation.RequireMasterCode(code, nameof(code), 1, 32),
            Name = GuardValidation.RequireName(name, nameof(name), 120),
            UnitLabel = GuardValidation.RequireName(unitLabel, nameof(unitLabel), 32),
            Status = MasterStatuses.Active,
            CreatedAtUtc = nowUtc,
            Version = 1L
        };
}

/// <summary>S26: Append-only non-monetary statistical measurement entry per period and optional dimension.</summary>
public sealed class StatisticalEntry
{
    public Guid StatisticalEntryId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid StatisticalAccountId { get; private set; }
    public Guid PeriodId { get; private set; }
    public DateOnly EntryDate { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public decimal Quantity { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private StatisticalEntry() { }

    public static StatisticalEntry Create(
        Guid id, Guid tenantId, Guid entityId, Guid statAccountId, Guid periodId, DateOnly entryDate,
        Guid? departmentId, Guid? branchId, Guid? projectId, decimal quantity, string description, Guid actorUserId, DateTimeOffset nowUtc)
    {
        var qty = decimal.Round(quantity, 4, MidpointRounding.AwayFromZero);
        if (qty == 0m) throw new ArgumentOutOfRangeException(nameof(quantity), "Statistical entry quantity must be non-zero.");
        return new StatisticalEntry
        {
            StatisticalEntryId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            StatisticalAccountId = GuardValidation.RequireNonEmptyGuid(statAccountId, nameof(statAccountId)),
            PeriodId = GuardValidation.RequireNonEmptyGuid(periodId, nameof(periodId)),
            EntryDate = entryDate,
            DepartmentId = departmentId,
            BranchId = branchId,
            ProjectId = projectId,
            Quantity = qty,
            Description = GuardValidation.RequireName(description, nameof(description), 240),
            CreatedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc
        };
    }
}

public sealed class RecurringJournalTemplate
{
    public Guid TemplateId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Cadence { get; private set; } = RecurringCadences.Monthly;
    public DateOnly NextRunDate { get; private set; }
    public string Status { get; private set; } = MasterStatuses.Active;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private RecurringJournalTemplate() { }

    public static RecurringJournalTemplate Create(
        Guid id, Guid tenantId, Guid entityId, string code, string name, string description,
        string cadence, DateOnly nextRunDate, Guid actorUserId, DateTimeOffset nowUtc) =>
        new()
        {
            TemplateId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            Code = GuardValidation.RequireMasterCode(code, nameof(code), 1, 32),
            Name = GuardValidation.RequireName(name, nameof(name), 120),
            Description = GuardValidation.RequireName(description, nameof(description), 300),
            Cadence = RecurringCadences.Normalize(cadence),
            NextRunDate = nextRunDate,
            Status = MasterStatuses.Active,
            CreatedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };

    public void AdvanceNextRunDate(DateOnly fromDate, DateTimeOffset nowUtc)
    {
        NextRunDate = Cadence == RecurringCadences.Quarterly ? fromDate.AddMonths(3) : fromDate.AddMonths(1);
        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

public sealed class RecurringJournalTemplateLine
{
    public Guid TemplateLineId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid TemplateId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid AccountId { get; private set; }
    public string? Description { get; private set; }
    public decimal DebitAmount { get; private set; }
    public decimal CreditAmount { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? ProjectId { get; private set; }

    private RecurringJournalTemplateLine() { }

    public static RecurringJournalTemplateLine Create(
        Guid id, Guid tenantId, Guid entityId, Guid templateId, int lineNumber, Guid accountId,
        string? description, decimal debitAmount, decimal creditAmount, Guid? departmentId, Guid? branchId, Guid? projectId)
    {
        if (!((debitAmount > 0m && creditAmount == 0m) || (creditAmount > 0m && debitAmount == 0m)))
            throw new ArgumentException("Template line must be strictly single-sided positive.");
        return new RecurringJournalTemplateLine
        {
            TemplateLineId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            TemplateId = GuardValidation.RequireNonEmptyGuid(templateId, nameof(templateId)),
            LineNumber = lineNumber,
            AccountId = GuardValidation.RequireNonEmptyGuid(accountId, nameof(accountId)),
            Description = GuardValidation.NormalizeOptional(description, 240, nameof(description)),
            DebitAmount = decimal.Round(debitAmount, 4, MidpointRounding.AwayFromZero),
            CreditAmount = decimal.Round(creditAmount, 4, MidpointRounding.AwayFromZero),
            DepartmentId = departmentId,
            BranchId = branchId,
            ProjectId = projectId
        };
    }
}

public sealed class RecurringJournalRun
{
    public Guid RunId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid TemplateId { get; private set; }
    public Guid PeriodId { get; private set; }
    public Guid JournalRequestId { get; private set; }
    public DateOnly PostingDate { get; private set; }
    public Guid TriggeredByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private RecurringJournalRun() { }

    public static RecurringJournalRun Create(Guid id, Guid tenantId, Guid entityId, Guid templateId, Guid periodId, Guid journalRequestId, DateOnly postingDate, Guid actorUserId, DateTimeOffset nowUtc) =>
        new()
        {
            RunId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            TemplateId = GuardValidation.RequireNonEmptyGuid(templateId, nameof(templateId)),
            PeriodId = GuardValidation.RequireNonEmptyGuid(periodId, nameof(periodId)),
            JournalRequestId = GuardValidation.RequireNonEmptyGuid(journalRequestId, nameof(journalRequestId)),
            PostingDate = postingDate,
            TriggeredByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc
        };
}

public sealed class AllocationSchedule
{
    public Guid ScheduleId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid SourceAccountId { get; private set; }
    public Guid? SourceDepartmentId { get; private set; }
    public string WeightMode { get; private set; } = AllocationWeightModes.FixedPercent;
    public Guid? StatisticalAccountId { get; private set; }
    public string Status { get; private set; } = MasterStatuses.Active;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private AllocationSchedule() { }

    public static AllocationSchedule Create(
        Guid id, Guid tenantId, Guid entityId, string code, string name, Guid sourceAccountId,
        Guid? sourceDepartmentId, string weightMode, Guid? statisticalAccountId, Guid actorUserId, DateTimeOffset nowUtc)
    {
        var mode = AllocationWeightModes.Normalize(weightMode);
        if (mode == AllocationWeightModes.Statistical && !statisticalAccountId.HasValue)
            throw new ArgumentException("STATISTICAL allocation requires statisticalAccountId.");
        return new AllocationSchedule
        {
            ScheduleId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            Code = GuardValidation.RequireMasterCode(code, nameof(code), 1, 32),
            Name = GuardValidation.RequireName(name, nameof(name), 120),
            SourceAccountId = GuardValidation.RequireNonEmptyGuid(sourceAccountId, nameof(sourceAccountId)),
            SourceDepartmentId = sourceDepartmentId,
            WeightMode = mode,
            StatisticalAccountId = statisticalAccountId,
            Status = MasterStatuses.Active,
            CreatedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            Version = 1L
        };
    }
}

public sealed class AllocationScheduleTarget
{
    public Guid TargetId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid ScheduleId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid TargetAccountId { get; private set; }
    public Guid? TargetDepartmentId { get; private set; }
    public decimal FixedWeightPercent { get; private set; }

    private AllocationScheduleTarget() { }

    public static AllocationScheduleTarget Create(
        Guid id, Guid tenantId, Guid entityId, Guid scheduleId, int lineNumber, Guid targetAccountId, Guid? targetDepartmentId, decimal fixedWeightPercent)
    {
        if (fixedWeightPercent < 0m || fixedWeightPercent > 100m)
            throw new ArgumentOutOfRangeException(nameof(fixedWeightPercent), "Weight percent must be 0..100.");
        return new AllocationScheduleTarget
        {
            TargetId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            ScheduleId = GuardValidation.RequireNonEmptyGuid(scheduleId, nameof(scheduleId)),
            LineNumber = lineNumber,
            TargetAccountId = GuardValidation.RequireNonEmptyGuid(targetAccountId, nameof(targetAccountId)),
            TargetDepartmentId = targetDepartmentId,
            FixedWeightPercent = decimal.Round(fixedWeightPercent, 4, MidpointRounding.AwayFromZero)
        };
    }
}

public sealed class AllocationRun
{
    public Guid RunId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid ScheduleId { get; private set; }
    public Guid PeriodId { get; private set; }
    public decimal AllocatedAmount { get; private set; }
    public Guid JournalRequestId { get; private set; }
    public Guid TriggeredByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private AllocationRun() { }

    public static AllocationRun Create(Guid id, Guid tenantId, Guid entityId, Guid scheduleId, Guid periodId, decimal allocatedAmount, Guid journalRequestId, Guid actorUserId, DateTimeOffset nowUtc) =>
        new()
        {
            RunId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            ScheduleId = GuardValidation.RequireNonEmptyGuid(scheduleId, nameof(scheduleId)),
            PeriodId = GuardValidation.RequireNonEmptyGuid(periodId, nameof(periodId)),
            AllocatedAmount = decimal.Round(allocatedAmount, 2, MidpointRounding.AwayFromZero),
            JournalRequestId = GuardValidation.RequireNonEmptyGuid(journalRequestId, nameof(journalRequestId)),
            TriggeredByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc
        };
}
