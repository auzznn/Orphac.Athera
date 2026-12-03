using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Inventory;

public sealed class LandedCostVoucher
{
    public Guid VoucherId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid SourceBillId { get; private set; }
    public Guid? CorrectsVoucherId { get; private set; }
    public DateOnly PostingDate { get; private set; }
    public string Basis { get; private set; } = string.Empty;
    public string Evidence { get; private set; } = string.Empty;
    public string Status { get; private set; } = "DRAFT";
    public decimal Amount { get; private set; }
    public Guid PreparedByUserId { get; private set; }
    public DateTimeOffset PreparedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public Guid? JournalId { get; private set; }

    private LandedCostVoucher() { }

    internal static LandedCostVoucher Prepare(Guid tenantId, Guid entityId, Guid sourceBillId, DateOnly postingDate,
        string basis, string evidence, decimal amount, Guid actor, DateTimeOffset nowUtc, Guid? corrects = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(basis);
        var normalizedBasis = basis.Trim().ToUpperInvariant();
        if (normalizedBasis is not ("QUANTITY" or "VALUE" or "WEIGHT") || (corrects is null ? amount <= 0m : amount >= 0m))
            throw new ArgumentException("Select quantity, value or weight and a valid posted charge or correction.");

        return new LandedCostVoucher
        {
            VoucherId = Guid.NewGuid(),
            TenantId = tenantId,
            LegalEntityId = entityId,
            SourceBillId = sourceBillId,
            CorrectsVoucherId = corrects,
            PostingDate = postingDate,
            Basis = normalizedBasis,
            Evidence = GuardValidation.RequireName(evidence, nameof(evidence), 300),
            Amount = amount,
            PreparedByUserId = actor,
            PreparedAtUtc = nowUtc,
        };
    }

    internal void MarkPosted(Guid journalId, Guid actor, DateTimeOffset nowUtc)
    {
        if (Status != "DRAFT" || actor == PreparedByUserId)
            throw new InvalidOperationException("four_eyes_violation: Only an independent approver may post a draft landed cost voucher.");

        JournalId = GuardValidation.RequireNonEmptyGuid(journalId, nameof(journalId));
        ApprovedByUserId = GuardValidation.RequireNonEmptyGuid(actor, nameof(actor));
        ApprovedAtUtc = nowUtc;
        Status = "POSTED";
    }
}

public sealed class LandedCostVoucherLine(
    Guid tenantId, Guid legalEntityId, Guid voucherId, Guid receiptLineId, decimal? verifiedWeight)
{
    public Guid LineId { get; private set; } = Guid.NewGuid();
    public Guid TenantId { get; private set; } = tenantId;
    public Guid LegalEntityId { get; private set; } = legalEntityId;
    public Guid VoucherId { get; private set; } = voucherId;
    public Guid ReceiptLineId { get; private set; } = receiptLineId;
    public decimal? VerifiedWeight { get; private set; } = verifiedWeight;
    public decimal? OnHandAmount { get; private set; }
    public decimal? InTransitAmount { get; private set; }
    public decimal? ExpenseAmount { get; private set; }
    public decimal? StandardVarianceAmount { get; private set; }

    internal void Allocate(LandedCostAllocation allocation, bool standard)
    {
        if (OnHandAmount.HasValue || allocation.ReceiptLineId != ReceiptLineId)
            throw new InvalidOperationException("landed_cost_line_already_allocated: The allocated receipt cannot be changed.");

        OnHandAmount = standard ? 0m : allocation.OnHand;
        InTransitAmount = standard ? 0m : allocation.InTransit;
        ExpenseAmount = standard ? 0m : allocation.Expense;
        StandardVarianceAmount = standard ? allocation.Total : 0m;
    }
}

internal sealed class LandedCostTransitFragment(
    Guid tenantId, Guid legalEntityId, Guid voucherLineId, Guid transferOrderId, Guid dispatchActivityId, decimal valueDelta)
{
    public Guid FragmentId { get; private set; } = Guid.NewGuid();
    public Guid TenantId { get; private set; } = tenantId;
    public Guid LegalEntityId { get; private set; } = legalEntityId;
    public Guid VoucherLineId { get; private set; } = voucherLineId;
    public Guid TransferOrderId { get; private set; } = transferOrderId;
    public Guid DispatchActivityId { get; private set; } = dispatchActivityId;
    public decimal ValueDelta { get; private set; } = valueDelta;
}
