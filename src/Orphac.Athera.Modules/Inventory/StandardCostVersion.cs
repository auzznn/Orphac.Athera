using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Inventory;

public static class StandardCostVersionStatuses
{
    public const string Draft = "DRAFT";
    public const string Approved = "APPROVED";
}

public sealed class StandardCostVersion
{
    public Guid StandardCostVersionId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid ItemId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public decimal StandardUnitCost { get; private set; }
    public string EvidenceReference { get; private set; } = string.Empty;
    public string Status { get; private set; } = StandardCostVersionStatuses.Draft;
    public Guid PreparedByUserId { get; private set; }
    public DateTimeOffset PreparedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public Guid? RevaluationJournalId { get; private set; }
    public Guid? VarianceDepartmentId { get; private set; }

    private StandardCostVersion()
    {
    }

    internal static StandardCostVersion Prepare(
        Guid tenantId, Guid entityId, Guid itemId, DateOnly effectiveFrom, decimal cost, string evidence,
        Guid preparedBy, DateTimeOffset nowUtc)
    {
        if (effectiveFrom == default || cost <= 0m || decimal.Round(cost, 6) != cost || cost >= 1_000_000_000_000m)
            throw new ArgumentOutOfRangeException(nameof(cost), "Use valid effective dating and a positive cost at the supported scale.");

        return new StandardCostVersion
        {
            StandardCostVersionId = Guid.NewGuid(),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            ItemId = GuardValidation.RequireNonEmptyGuid(itemId, nameof(itemId)),
            EffectiveFrom = effectiveFrom,
            StandardUnitCost = cost,
            EvidenceReference = GuardValidation.RequireName(evidence, nameof(evidence), 300),
            PreparedByUserId = GuardValidation.RequireNonEmptyGuid(preparedBy, nameof(preparedBy)),
            PreparedAtUtc = nowUtc,
        };
    }

    internal void Approve(Guid approvedBy, DateTimeOffset nowUtc, Guid? revaluationJournalId, Guid? varianceDepartmentId)
    {
        if (Status != StandardCostVersionStatuses.Draft)
            throw new InvalidOperationException("standard_cost_already_approved: A cost version may be approved only once.");
        if (approvedBy == PreparedByUserId)
            throw new InvalidOperationException("four_eyes_violation: The standard cost approver must differ from the preparer.");

        ApprovedByUserId = GuardValidation.RequireNonEmptyGuid(approvedBy, nameof(approvedBy));
        ApprovedAtUtc = nowUtc;
        RevaluationJournalId = revaluationJournalId;
        VarianceDepartmentId = varianceDepartmentId;
        Status = StandardCostVersionStatuses.Approved;
    }
}
