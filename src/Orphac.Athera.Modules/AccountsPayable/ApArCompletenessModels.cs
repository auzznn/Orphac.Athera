using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.AccountsPayable;

public static class AdvanceStatuses
{
    public const string Submitted = "SUBMITTED";
    public const string Open = "OPEN";
    public const string PartiallyApplied = "PARTIALLY_APPLIED";
    public const string Applied = "APPLIED";
    public const string Refunded = "REFUNDED";

    public static readonly IReadOnlyList<string> All = [Submitted, Open, PartiallyApplied, Applied, Refunded];
}

public static class RefundReceivableStatuses
{
    public const string Submitted = "SUBMITTED";
    public const string Open = "OPEN";
    public const string Settled = "SETTLED";

    public static readonly IReadOnlyList<string> All = [Submitted, Open, Settled];
}

public static class WriteOffStatuses
{
    public const string Submitted = "SUBMITTED";
    public const string Posted = "POSTED";

    public static readonly IReadOnlyList<string> All = [Submitted, Posted];
}

/// <summary>OD-08: Explicit supplier advance on SUPPLIER_ADVANCES asset control account.</summary>
public sealed class SupplierAdvance
{
    public Guid AdvanceId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string AdvanceNumber { get; private set; } = string.Empty;
    public Guid SupplierPartnerId { get; private set; }
    public DateOnly AdvanceDate { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public decimal OriginalAmount { get; private set; }
    public decimal AppliedAmount { get; private set; }
    public decimal RefundedAmount { get; private set; }
    public decimal RemainingAmount { get; private set; }
    public string Status { get; private set; } = AdvanceStatuses.Submitted;
    public Guid? PostingJournalId { get; private set; }
    public Guid PreparedByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private SupplierAdvance() { }

    public static SupplierAdvance CreateSubmitted(
        Guid id, Guid tenantId, Guid entityId, string number, Guid supplierPartnerId,
        DateOnly advanceDate, string reference, decimal amount, Guid actorUserId, DateTimeOffset nowUtc)
    {
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt <= 0m) throw new ArgumentOutOfRangeException(nameof(amount), "Advance amount must be positive.");
        return new SupplierAdvance
        {
            AdvanceId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            AdvanceNumber = GuardValidation.RequireCode(number, nameof(number), 40),
            SupplierPartnerId = GuardValidation.RequireNonEmptyGuid(supplierPartnerId, nameof(supplierPartnerId)),
            AdvanceDate = advanceDate,
            Reference = GuardValidation.RequireName(reference, nameof(reference), 100),
            OriginalAmount = amt,
            AppliedAmount = 0m,
            RefundedAmount = 0m,
            RemainingAmount = amt,
            Status = AdvanceStatuses.Submitted,
            PreparedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void Approve(Guid approverUserId, Guid journalId, DateTimeOffset nowUtc)
    {
        if (Status != AdvanceStatuses.Submitted) throw new InvalidOperationException($"advance_not_submitted: Advance is '{Status}'.");
        if (approverUserId == PreparedByUserId) throw new InvalidOperationException("four_eyes_violation: Approver must differ from preparer.");
        Status = AdvanceStatuses.Open;
        ApprovedByUserId = approverUserId;
        ApprovedAtUtc = nowUtc;
        PostingJournalId = GuardValidation.RequireNonEmptyGuid(journalId, nameof(journalId));
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void Apply(decimal amount, DateTimeOffset nowUtc)
    {
        if (Status is not (AdvanceStatuses.Open or AdvanceStatuses.PartiallyApplied))
            throw new InvalidOperationException($"advance_not_open: Advance is '{Status}'.");
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt <= 0m || amt > RemainingAmount)
            throw new InvalidOperationException($"advance_apply_invalid: Amount ({amt:F2}) must be between 0.01 and {RemainingAmount:F2}.");
        AppliedAmount = decimal.Round(AppliedAmount + amt, 2, MidpointRounding.AwayFromZero);
        RemainingAmount = decimal.Round(OriginalAmount - AppliedAmount - RefundedAmount, 2, MidpointRounding.AwayFromZero);
        Status = RemainingAmount == 0m ? AdvanceStatuses.Applied : AdvanceStatuses.PartiallyApplied;
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void Refund(decimal amount, DateTimeOffset nowUtc)
    {
        if (Status is not (AdvanceStatuses.Open or AdvanceStatuses.PartiallyApplied))
            throw new InvalidOperationException($"advance_not_open: Advance is '{Status}'.");
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt <= 0m || amt > RemainingAmount)
            throw new InvalidOperationException($"advance_refund_invalid: Refund ({amt:F2}) must be between 0.01 and {RemainingAmount:F2}.");
        RefundedAmount = decimal.Round(RefundedAmount + amt, 2, MidpointRounding.AwayFromZero);
        RemainingAmount = decimal.Round(OriginalAmount - AppliedAmount - RefundedAmount, 2, MidpointRounding.AwayFromZero);
        Status = RemainingAmount == 0m ? AdvanceStatuses.Refunded : AdvanceStatuses.PartiallyApplied;
        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

public sealed class SupplierAdvanceApplication
{
    public Guid ApplicationId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid AdvanceId { get; private set; }
    public string ApplicationKind { get; private set; } = "APPLY"; // APPLY | REFUND
    public Guid? PayableItemId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly PostingDate { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public Guid GlJournalId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private SupplierAdvanceApplication() { }

    public static SupplierAdvanceApplication Create(
        Guid id, Guid tenantId, Guid entityId, Guid advanceId, string kind, Guid? payableItemId,
        decimal amount, DateOnly postingDate, string reference, Guid journalId, Guid actorUserId, DateTimeOffset nowUtc) =>
        new()
        {
            ApplicationId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            AdvanceId = GuardValidation.RequireNonEmptyGuid(advanceId, nameof(advanceId)),
            ApplicationKind = kind,
            PayableItemId = payableItemId,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            PostingDate = postingDate,
            Reference = GuardValidation.RequireName(reference, nameof(reference), 120),
            GlJournalId = GuardValidation.RequireNonEmptyGuid(journalId, nameof(journalId)),
            ActorUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc
        };
}

/// <summary>OD-05: Post-payment supplier return/credit creating a supplier-refund receivable.</summary>
public sealed class SupplierRefundReceivable
{
    public Guid RefundReceivableId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string ReferenceNumber { get; private set; } = string.Empty;
    public Guid PayableItemId { get; private set; }
    public Guid SupplierPartnerId { get; private set; }
    public Guid CreditAccountId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly RequestDate { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Status { get; private set; } = RefundReceivableStatuses.Submitted;
    public Guid? ApprovalJournalId { get; private set; }
    public Guid? SettlementJournalId { get; private set; }
    public string? SettlementBankReference { get; private set; }
    public Guid PreparedByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private SupplierRefundReceivable() { }

    public static SupplierRefundReceivable CreateSubmitted(
        Guid id, Guid tenantId, Guid entityId, string refNum, Guid payableItemId, Guid supplierPartnerId,
        Guid creditAccountId, Guid? departmentId, decimal amount, DateOnly requestDate, string reason, Guid actorUserId, DateTimeOffset nowUtc)
    {
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt <= 0m) throw new ArgumentOutOfRangeException(nameof(amount), "Refund receivable amount must be positive.");
        return new SupplierRefundReceivable
        {
            RefundReceivableId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            ReferenceNumber = GuardValidation.RequireCode(refNum, nameof(refNum), 40),
            PayableItemId = GuardValidation.RequireNonEmptyGuid(payableItemId, nameof(payableItemId)),
            SupplierPartnerId = GuardValidation.RequireNonEmptyGuid(supplierPartnerId, nameof(supplierPartnerId)),
            CreditAccountId = GuardValidation.RequireNonEmptyGuid(creditAccountId, nameof(creditAccountId)),
            DepartmentId = departmentId,
            Amount = amt,
            RequestDate = requestDate,
            Reason = GuardValidation.RequireName(reason, nameof(reason), 300),
            Status = RefundReceivableStatuses.Submitted,
            PreparedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void Approve(Guid approverUserId, Guid journalId, DateTimeOffset nowUtc)
    {
        if (Status != RefundReceivableStatuses.Submitted) throw new InvalidOperationException($"refund_receivable_not_submitted: Status is '{Status}'.");
        if (approverUserId == PreparedByUserId) throw new InvalidOperationException("four_eyes_violation: Approver must differ from preparer.");
        Status = RefundReceivableStatuses.Open;
        ApprovedByUserId = approverUserId;
        ApprovalJournalId = GuardValidation.RequireNonEmptyGuid(journalId, nameof(journalId));
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void Settle(string bankReference, Guid journalId, DateTimeOffset nowUtc)
    {
        if (Status != RefundReceivableStatuses.Open) throw new InvalidOperationException($"refund_receivable_not_open: Status is '{Status}'.");
        Status = RefundReceivableStatuses.Settled;
        SettlementBankReference = GuardValidation.RequireName(bankReference, nameof(bankReference), 120);
        SettlementJournalId = GuardValidation.RequireNonEmptyGuid(journalId, nameof(journalId));
        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

/// <summary>OD-09: Explicit customer deposit/advance on CUSTOMER_ADVANCES liability control account.</summary>
public sealed class CustomerAdvance
{
    public Guid AdvanceId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string AdvanceNumber { get; private set; } = string.Empty;
    public Guid CustomerPartnerId { get; private set; }
    public DateOnly AdvanceDate { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public decimal OriginalAmount { get; private set; }
    public decimal AppliedAmount { get; private set; }
    public decimal RefundedAmount { get; private set; }
    public decimal RemainingAmount { get; private set; }
    public string Status { get; private set; } = AdvanceStatuses.Submitted;
    public Guid? PostingJournalId { get; private set; }
    public Guid PreparedByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private CustomerAdvance() { }

    public static CustomerAdvance CreateSubmitted(
        Guid id, Guid tenantId, Guid entityId, string number, Guid customerPartnerId,
        DateOnly advanceDate, string reference, decimal amount, Guid actorUserId, DateTimeOffset nowUtc)
    {
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt <= 0m) throw new ArgumentOutOfRangeException(nameof(amount), "Customer advance amount must be positive.");
        return new CustomerAdvance
        {
            AdvanceId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            AdvanceNumber = GuardValidation.RequireCode(number, nameof(number), 40),
            CustomerPartnerId = GuardValidation.RequireNonEmptyGuid(customerPartnerId, nameof(customerPartnerId)),
            AdvanceDate = advanceDate,
            Reference = GuardValidation.RequireName(reference, nameof(reference), 100),
            OriginalAmount = amt,
            AppliedAmount = 0m,
            RefundedAmount = 0m,
            RemainingAmount = amt,
            Status = AdvanceStatuses.Submitted,
            PreparedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void Approve(Guid approverUserId, Guid journalId, DateTimeOffset nowUtc)
    {
        if (Status != AdvanceStatuses.Submitted) throw new InvalidOperationException($"customer_advance_not_submitted: Status is '{Status}'.");
        if (approverUserId == PreparedByUserId) throw new InvalidOperationException("four_eyes_violation: Approver must differ from preparer.");
        Status = AdvanceStatuses.Open;
        ApprovedByUserId = approverUserId;
        ApprovedAtUtc = nowUtc;
        PostingJournalId = GuardValidation.RequireNonEmptyGuid(journalId, nameof(journalId));
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void Apply(decimal amount, DateTimeOffset nowUtc)
    {
        if (Status is not (AdvanceStatuses.Open or AdvanceStatuses.PartiallyApplied))
            throw new InvalidOperationException($"customer_advance_not_open: Status is '{Status}'.");
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt <= 0m || amt > RemainingAmount)
            throw new InvalidOperationException($"customer_advance_apply_invalid: Amount ({amt:F2}) must be between 0.01 and {RemainingAmount:F2}.");
        AppliedAmount = decimal.Round(AppliedAmount + amt, 2, MidpointRounding.AwayFromZero);
        RemainingAmount = decimal.Round(OriginalAmount - AppliedAmount - RefundedAmount, 2, MidpointRounding.AwayFromZero);
        Status = RemainingAmount == 0m ? AdvanceStatuses.Applied : AdvanceStatuses.PartiallyApplied;
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void Refund(decimal amount, DateTimeOffset nowUtc)
    {
        if (Status is not (AdvanceStatuses.Open or AdvanceStatuses.PartiallyApplied))
            throw new InvalidOperationException($"customer_advance_not_open: Status is '{Status}'.");
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt <= 0m || amt > RemainingAmount)
            throw new InvalidOperationException($"customer_advance_refund_invalid: Refund ({amt:F2}) must be between 0.01 and {RemainingAmount:F2}.");
        RefundedAmount = decimal.Round(RefundedAmount + amt, 2, MidpointRounding.AwayFromZero);
        RemainingAmount = decimal.Round(OriginalAmount - AppliedAmount - RefundedAmount, 2, MidpointRounding.AwayFromZero);
        Status = RemainingAmount == 0m ? AdvanceStatuses.Refunded : AdvanceStatuses.PartiallyApplied;
        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

public sealed class CustomerAdvanceApplication
{
    public Guid ApplicationId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid AdvanceId { get; private set; }
    public string ApplicationKind { get; private set; } = "APPLY"; // APPLY | REFUND
    public Guid? ReceivableId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly PostingDate { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public Guid GlJournalId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private CustomerAdvanceApplication() { }

    public static CustomerAdvanceApplication Create(
        Guid id, Guid tenantId, Guid entityId, Guid advanceId, string kind, Guid? receivableId,
        decimal amount, DateOnly postingDate, string reference, Guid journalId, Guid actorUserId, DateTimeOffset nowUtc) =>
        new()
        {
            ApplicationId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            AdvanceId = GuardValidation.RequireNonEmptyGuid(advanceId, nameof(advanceId)),
            ApplicationKind = kind,
            ReceivableId = receivableId,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            PostingDate = postingDate,
            Reference = GuardValidation.RequireName(reference, nameof(reference), 120),
            GlJournalId = GuardValidation.RequireNonEmptyGuid(journalId, nameof(journalId)),
            ActorUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc
        };
}

/// <summary>OD-09: Four-eyes approved write-off of an open CustomerReceivable to expense/allowance.</summary>
public sealed class ReceivableWriteOff
{
    public Guid WriteOffId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string WriteOffNumber { get; private set; } = string.Empty;
    public Guid ReceivableId { get; private set; }
    public Guid CustomerPartnerId { get; private set; }
    public Guid ExpenseAccountId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly PostingDate { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string Status { get; private set; } = WriteOffStatuses.Submitted;
    public Guid? PostingJournalId { get; private set; }
    public Guid PreparedByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public long Version { get; private set; }

    private ReceivableWriteOff() { }

    public static ReceivableWriteOff CreateSubmitted(
        Guid id, Guid tenantId, Guid entityId, string number, Guid receivableId, Guid customerPartnerId,
        Guid expenseAccountId, Guid? departmentId, decimal amount, DateOnly postingDate, string reason, Guid actorUserId, DateTimeOffset nowUtc)
    {
        var amt = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amt <= 0m) throw new ArgumentOutOfRangeException(nameof(amount), "Write-off amount must be positive.");
        return new ReceivableWriteOff
        {
            WriteOffId = GuardValidation.RequireNonEmptyGuid(id, nameof(id)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(entityId, nameof(entityId)),
            WriteOffNumber = GuardValidation.RequireCode(number, nameof(number), 40),
            ReceivableId = GuardValidation.RequireNonEmptyGuid(receivableId, nameof(receivableId)),
            CustomerPartnerId = GuardValidation.RequireNonEmptyGuid(customerPartnerId, nameof(customerPartnerId)),
            ExpenseAccountId = GuardValidation.RequireNonEmptyGuid(expenseAccountId, nameof(expenseAccountId)),
            DepartmentId = departmentId,
            Amount = amt,
            PostingDate = postingDate,
            Reason = GuardValidation.RequireName(reason, nameof(reason), 300),
            Status = WriteOffStatuses.Submitted,
            PreparedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void Approve(Guid approverUserId, Guid journalId, DateTimeOffset nowUtc)
    {
        if (Status != WriteOffStatuses.Submitted) throw new InvalidOperationException($"writeoff_not_submitted: Status is '{Status}'.");
        if (approverUserId == PreparedByUserId) throw new InvalidOperationException("four_eyes_violation: Approver must differ from preparer.");
        Status = WriteOffStatuses.Posted;
        ApprovedByUserId = approverUserId;
        ApprovedAtUtc = nowUtc;
        PostingJournalId = GuardValidation.RequireNonEmptyGuid(journalId, nameof(journalId));
        Version++;
    }
}
