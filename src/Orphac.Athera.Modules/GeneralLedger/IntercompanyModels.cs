using System.Globalization;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record TenantCalendarMonth(DateOnly StartDate, DateOnly EndDate)
{
    public string PeriodCode => StartDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public static TenantCalendarMonth ForDate(DateOnly date)
    {
        var start = new DateOnly(date.Year, date.Month, 1);
        return new(start, new DateOnly(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month)));
    }

    public bool Matches(FinancialPeriod period) =>
        period.PeriodNumber == StartDate.Month && period.FiscalYear == StartDate.Year
        && period.StartDate == StartDate && period.EndDate == EndDate;
}

public sealed class EntityHierarchyLink
{
    public Guid TenantId { get; init; }
    public Guid ChildEntityId { get; init; }
    public Guid ParentEntityId { get; init; }
    public Guid CreatedByUserId { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
}

public sealed class IntercompanyOrderPair
{
    public Guid TenantId { get; init; }
    public Guid PairId { get; init; }
    public Guid BuyerEntityId { get; init; }
    public Guid SellerEntityId { get; init; }
    public Guid PurchaseOrderId { get; init; }
    public Guid PurchaseRevisionId { get; init; }
    public Guid SalesOrderId { get; init; }
    public Guid SalesRevisionId { get; init; }
    public Guid CreatedByUserId { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
}

public sealed class IntercompanyJournalRequest
{
    public Guid TenantId { get; init; }
    public Guid RequestId { get; init; }
    public Guid ReceivableEntityId { get; init; }
    public Guid PayableEntityId { get; init; }
    public Guid ReceivableOffsetAccountId { get; init; }
    public Guid PayableOffsetAccountId { get; init; }
    public Guid DueFromAccountId { get; init; }
    public Guid DueToAccountId { get; init; }
    public Guid? ReversesRequestId { get; init; }
    public DateOnly PostingDate { get; init; }
    public string TransactionCurrency { get; init; } = string.Empty;
    public decimal TransactionAmount { get; init; }
    public string ReceivableFunctionalCurrency { get; init; } = string.Empty;
    public string PayableFunctionalCurrency { get; init; } = string.Empty;
    public decimal ReceivableRate { get; init; }
    public decimal PayableRate { get; init; }
    public Guid? ReceivableRateId { get; init; }
    public Guid? PayableRateId { get; init; }
    public Guid? ReceivableDepartmentId { get; init; }
    public Guid? PayableDepartmentId { get; init; }
    public string Reason { get; init; } = string.Empty;
    public Guid PreparedByUserId { get; init; }
    public DateTimeOffset PreparedAtUtc { get; init; }
    public Guid? ReceivableJournalId { get; private set; }
    public Guid? PayableJournalId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public DateTimeOffset? WithdrawnAtUtc { get; private set; }

    internal void Withdraw(DateTimeOffset now) => WithdrawnAtUtc ??= now;

    internal void RecordApproval(Guid actor, DateTimeOffset now, Guid receivableJournal, Guid payableJournal)
    {
        if (actor == PreparedByUserId || ApprovedByUserId.HasValue || WithdrawnAtUtc.HasValue)
            throw new InvalidOperationException("Only an independent approver may post a pending intercompany request.");
        ApprovedByUserId = actor;
        ApprovedAtUtc = now;
        ReceivableJournalId = receivableJournal;
        PayableJournalId = payableJournal;
    }
}
