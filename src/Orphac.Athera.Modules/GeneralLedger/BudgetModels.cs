using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class BudgetCategories
{
    public const string Original = "ORIGINAL";
    public const string Revised = "REVISED";
    public const string Forecast = "FORECAST";
    public static readonly IReadOnlyList<string> All = [Original, Revised, Forecast];

    public static string Normalize(string? raw)
    {
        var v = string.IsNullOrWhiteSpace(raw) ? Original : raw.Trim().ToUpperInvariant();
        if (!All.Contains(v, StringComparer.Ordinal)) throw new ArgumentException($"Unsupported budget category '{raw}'.", nameof(raw));
        return v;
    }
}

public static class BudgetVersionStatuses
{
    public const string Draft = "DRAFT";
    public const string Locked = "LOCKED";
    public static readonly IReadOnlyList<string> All = [Draft, Locked];
}

/// <summary>S27: Versioned non-posting fiscal-year budget header.</summary>
public sealed class BudgetVersion
{
    public Guid BudgetVersionId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public int FiscalYear { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = BudgetCategories.Original;
    public string Status { get; private set; } = BudgetVersionStatuses.Draft;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private BudgetVersion() { }

    public static BudgetVersion Create(
        Guid id, Guid tenantId, Guid entityId, int fiscalYear, string code, string name, string? category, Guid actorUserId, DateTimeOffset nowUtc)
    {
        if (fiscalYear < 2000 || fiscalYear > 2100) throw new ArgumentOutOfRangeException(nameof(fiscalYear), "FiscalYear must be between 2000 and 2100.");
        return new BudgetVersion
        {
            BudgetVersionId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            FiscalYear = fiscalYear,
            Code = GuardValidation.RequireMasterCode(code, nameof(code), 1, 32),
            Name = GuardValidation.RequireName(name, nameof(name), 120),
            Category = BudgetCategories.Normalize(category),
            Status = BudgetVersionStatuses.Draft,
            CreatedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void EnsureDraft()
    {
        if (Status != BudgetVersionStatuses.Draft)
            throw new InvalidOperationException($"budget_version_locked: Budget version '{Code}' is LOCKED and cannot be edited.");
    }

    public void Lock(DateTimeOffset nowUtc)
    {
        if (Status == BudgetVersionStatuses.Locked) return;
        Status = BudgetVersionStatuses.Locked;
        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

public sealed class BudgetLine
{
    public Guid BudgetLineId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid BudgetVersionId { get; private set; }
    public Guid AccountId { get; private set; }
    public int PeriodNumber { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public decimal Amount { get; private set; }
    public string? Notes { get; private set; }

    private BudgetLine() { }

    public static BudgetLine Create(
        Guid id, Guid tenantId, Guid entityId, Guid budgetVersionId, Guid accountId, int periodNumber,
        Guid? departmentId, Guid? branchId, Guid? projectId, decimal amount, string? notes)
    {
        if (periodNumber < 1 || periodNumber > 12) throw new ArgumentOutOfRangeException(nameof(periodNumber), "PeriodNumber must be 1..12.");
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt < 0m) throw new ArgumentOutOfRangeException(nameof(amount), "Budget line amount cannot be negative.");
        return new BudgetLine
        {
            BudgetLineId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            BudgetVersionId = GuardValidation.RequireNonEmptyGuid(budgetVersionId, nameof(budgetVersionId)),
            AccountId = GuardValidation.RequireNonEmptyGuid(accountId, nameof(accountId)),
            PeriodNumber = periodNumber,
            DepartmentId = departmentId,
            BranchId = branchId,
            ProjectId = projectId,
            Amount = amt,
            Notes = GuardValidation.NormalizeOptional(notes, 240, nameof(notes))
        };
    }
}
