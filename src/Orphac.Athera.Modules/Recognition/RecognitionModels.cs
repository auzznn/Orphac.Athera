namespace Orphac.Athera.Modules.Recognition;

public static class RecognitionKinds
{
    public const string DeferredRevenue = "DEFERRED_REVENUE";
    public const string PrepaidExpense = "PREPAID_EXPENSE";
    public const string PeriodRun = "PERIOD_RUN";
    public const string Reversal = "REVERSAL";

    public static bool IsSchedule(string kind) => kind is DeferredRevenue or PrepaidExpense;
}

public static class RecognitionStatuses
{
    public const string Draft = "DRAFT";
    public const string Posted = "POSTED";
    public const string Cancelled = "CANCELLED";
    public const string Reversed = "REVERSED";
}

public sealed class RecognitionRequest
{
    public Guid TenantId { get; init; }
    public Guid LegalEntityId { get; init; }
    public Guid RequestId { get; init; }
    public string Kind { get; init; } = "";
    public string Status { get; private set; } = RecognitionStatuses.Draft;
    public Guid PeriodId { get; init; }
    public DateOnly PostingDate { get; init; }
    public Guid? SourceJournalId { get; init; }
    public Guid? SourceLineId { get; init; }
    public Guid? SourceBillId { get; init; }
    public Guid? ControlAccountId { get; init; }
    public Guid? ReversesRequestId { get; init; }
    public DateOnly? BeginsOn { get; init; }
    public DateOnly? EndsOn { get; init; }
    public decimal Amount { get; init; }
    public string PlanHash { get; init; } = "";
    public string Evidence { get; init; } = "";
    public Guid PreparedByUserId { get; init; }
    public DateTimeOffset PreparedAtUtc { get; init; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public Guid? JournalId { get; private set; }
    public Guid? ReversalJournalId { get; private set; }

    internal void Decide(bool approve, Guid? journalId, Guid actor, DateTimeOffset now)
    {
        Status = approve ? RecognitionStatuses.Posted : RecognitionStatuses.Cancelled;
        JournalId = journalId;
        DecidedByUserId = actor;
        DecidedAtUtc = now;
    }

    internal void MarkReversed(Guid journalId)
    {
        Status = RecognitionStatuses.Reversed;
        ReversalJournalId = journalId;
    }
}

public sealed record DispatchAccrual(
    Guid TenantId, Guid LegalEntityId, Guid AccrualId, Guid RequestId, Guid ShipmentLineId,
    Guid UnbilledAccountId, Guid RevenueAccountId, Guid CustomerId, Guid? DepartmentId,
    string Currency, decimal Rate, decimal Quantity, decimal TransactionAmount, decimal FunctionalAmount);

public sealed record InvoiceAccrualClearance(
    Guid TenantId, Guid LegalEntityId, Guid AccrualId, Guid InvoiceLineId, Guid JournalId,
    decimal Quantity, decimal TransactionAmount, decimal FunctionalAmount);

public sealed record ScheduleRelease(
    Guid TenantId, Guid LegalEntityId, Guid RequestId, Guid ScheduleId, decimal Amount);

public static class RecognitionMath
{
    public static decimal Round(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static decimal EarnedThrough(decimal total, DateOnly first, DateOnly last, DateOnly through)
    {
        if (through < first) return 0m;
        if (through >= last) return total;
        return Math.Min(total, Round(total * (through.DayNumber - first.DayNumber + 1) / (last.DayNumber - first.DayNumber + 1)));
    }

    public static decimal Allocate(decimal remainingAmount, decimal remainingQuantity, decimal quantity) =>
        quantity == remainingQuantity ? remainingAmount : Math.Min(remainingAmount, Round(remainingAmount * quantity / remainingQuantity));
}
