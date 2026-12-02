using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.FixedAssets;

public static class FixedAssetKinds
{
    public const string Capitalize = "CAPITALIZE";
    public const string Depreciate = "DEPRECIATE";
    public const string Impair = "IMPAIR";
    public const string Dispose = "DISPOSE";
    public const string Reverse = "REVERSE";
}

public static class FixedAssetStatuses
{
    public const string Draft = "DRAFT";
    public const string Posted = "POSTED";
    public const string Cancelled = "CANCELLED";
    public const string Reversed = "REVERSED";
}

public sealed record FixedAssetPolicy(
    Guid PolicyId, Guid TenantId, Guid LegalEntityId, DateOnly EffectiveFrom,
    decimal MinimumCost, int MinimumLifeMonths, string Reason, Guid CreatedByUserId, DateTimeOffset CreatedAtUtc);

public sealed record FixedAssetClass(
    Guid ClassId, Guid TenantId, Guid LegalEntityId, string Code, string Name, int DefaultLifeMonths,
    Guid CostAccountId, Guid AccumulatedDepreciationAccountId, Guid DepreciationExpenseAccountId,
    Guid AccumulatedImpairmentAccountId, Guid ImpairmentExpenseAccountId,
    Guid DisposalClearingAccountId, Guid DisposalGainAccountId, Guid DisposalLossAccountId);

public sealed class FixedAsset
{
    private FixedAsset() { }

    public Guid AssetId { get; private init; }
    public Guid TenantId { get; private init; }
    public Guid LegalEntityId { get; private init; }
    public Guid ClassId { get; private init; }
    public Guid? PolicyId { get; private init; }
    public Guid SourceJournalId { get; private init; }
    public Guid SourceLineId { get; private init; }
    public Guid? SourceBillId { get; private init; }
    public Guid? DepartmentId { get; private init; }
    public string Code { get; private init; } = "";
    public string Name { get; private init; } = "";
    public string CurrencyCode { get; private init; } = "";
    public DateOnly ReadyOn { get; private init; }
    public DateOnly PostingDate { get; private init; }
    public int LifeMonths { get; private init; }
    public decimal Cost { get; private init; }
    public string Reason { get; private init; } = "";
    public Guid PreparedByUserId { get; private init; }
    public DateTimeOffset PreparedAtUtc { get; private init; }
    public string Status { get; private set; } = FixedAssetStatuses.Draft;
    public Guid? DecisionByUserId { get; private set; }
    public DateTimeOffset? DecisionAtUtc { get; private set; }
    public Guid? CapitalizationJournalId { get; private set; }
    public Guid? ReversalJournalId { get; private set; }

    internal static FixedAsset Prepare(Guid id, Guid tenant, Guid entity, Guid assetClass, Guid? policy,
        Guid journal, Guid sourceLine, Guid? bill, Guid? department, string code, string name, string currency,
        DateOnly ready, DateOnly posting, int life, decimal cost, string reason, Guid actor, DateTimeOffset now) => new()
    {
        AssetId = id, TenantId = tenant, LegalEntityId = entity, ClassId = assetClass, PolicyId = policy,
        SourceJournalId = journal, SourceLineId = sourceLine, SourceBillId = bill, DepartmentId = department,
        Code = GuardValidation.RequireMasterCode(code, nameof(code), 1, 32),
        Name = GuardValidation.RequireName(name, nameof(name), 160),
        CurrencyCode = currency, ReadyOn = ready, PostingDate = posting, LifeMonths = life, Cost = cost,
        Reason = GuardValidation.RequireName(reason, nameof(reason), 300), PreparedByUserId = actor, PreparedAtUtc = now
    };

    internal void Decide(string status, Guid? journal, Guid actor, DateTimeOffset now)
    {
        Status = status;
        CapitalizationJournalId = journal;
        DecisionByUserId = actor;
        DecisionAtUtc = now;
    }

    internal void ReverseCapitalization(Guid journal)
    {
        Status = FixedAssetStatuses.Reversed;
        ReversalJournalId = journal;
    }
}

public sealed class FixedAssetPosting
{
    private FixedAssetPosting() { }

    public Guid PostingId { get; private init; }
    public Guid TenantId { get; private init; }
    public Guid LegalEntityId { get; private init; }
    public string Kind { get; private init; } = "";
    public Guid? AssetId { get; private init; }
    public Guid? ReversesPostingId { get; private init; }
    public Guid PeriodId { get; private init; }
    public DateOnly PostingDate { get; private init; }
    public decimal InputAmount { get; private init; }
    public decimal ImpactAmount { get; private init; }
    public int AssetCount { get; private init; }
    public string PlanHash { get; private init; } = "";
    public string Reason { get; private init; } = "";
    public Guid PreparedByUserId { get; private init; }
    public DateTimeOffset PreparedAtUtc { get; private init; }
    public string Status { get; private set; } = FixedAssetStatuses.Draft;
    public Guid? DecisionByUserId { get; private set; }
    public DateTimeOffset? DecisionAtUtc { get; private set; }
    public Guid? JournalId { get; private set; }

    internal static FixedAssetPosting Prepare(Guid id, Guid tenant, Guid entity, string kind,
        Guid? asset, Guid? reversal, Guid period, DateOnly postingDate, decimal inputAmount,
        decimal impact, int count, string planHash, string reason, Guid actor, DateTimeOffset now) => new()
    {
        PostingId = id, TenantId = tenant, LegalEntityId = entity, Kind = kind, AssetId = asset,
        ReversesPostingId = reversal, PeriodId = period, PostingDate = postingDate, InputAmount = inputAmount,
        ImpactAmount = impact, AssetCount = count, PlanHash = planHash,
        Reason = GuardValidation.RequireName(reason, nameof(reason), 300), PreparedByUserId = actor, PreparedAtUtc = now
    };

    internal void Decide(string status, Guid? journal, Guid actor, DateTimeOffset now)
    {
        Status = status;
        JournalId = journal;
        DecisionByUserId = actor;
        DecisionAtUtc = now;
    }
}

public sealed record FixedAssetMovement(
    Guid MovementId, Guid TenantId, Guid LegalEntityId, Guid AssetId, Guid PostingId,
    int Sequence, decimal DepreciationDelta, decimal ImpairmentDelta, bool DisposalDelta);

public sealed record FixedAssetFiscalRow(
    Guid FiscalRowId, Guid TenantId, Guid LegalEntityId, Guid AssetId,
    int FiscalYear, string GroupCode, decimal AnnualRatePercent, decimal Amount, string EvidenceReference,
    Guid RecordedByUserId, DateTimeOffset RecordedAtUtc);

public static class FixedAssetMath
{
    public static DateOnly Month(DateOnly date) => new(date.Year, date.Month, 1);

    public static int MonthsBetween(DateOnly first, DateOnly last) =>
        (last.Year - first.Year) * 12 + last.Month - first.Month;

    public static decimal Depreciation(decimal carryingAmount, int monthsRemaining)
    {
        if (carryingAmount <= 0 || monthsRemaining <= 0) return 0;
        return decimal.Round(carryingAmount / monthsRemaining, 4, MidpointRounding.AwayFromZero);
    }
}
