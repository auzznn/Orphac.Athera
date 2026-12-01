using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class FxRevaluationRunStatuses
{
    public const string Posted = "POSTED";
    public const string Superseded = "SUPERSEDED";

    public static readonly IReadOnlyList<string> All = [Posted, Superseded];
}

public static class FxRevaluationItemCategories
{
    public const string ArReceivable = "AR_RECEIVABLE";
    public const string ApPayable = "AP_PAYABLE";
    public const string MonetaryAccount = "MONETARY_ACCOUNT";

    public static readonly IReadOnlyList<string> All = [ArReceivable, ApPayable, MonetaryAccount];
}

/// <summary>
/// Period-end unrealized FX revaluation run record (`gl.fx_revaluation_runs`, OD-18).
/// Idempotent per (period_id, close_cycle) while POSTED; superseded cleanly on period reopen.
/// </summary>
public sealed class FxRevaluationRun
{
    public Guid RunId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid PeriodId { get; private set; }
    public int CloseCycle { get; private set; }
    public DateOnly RevaluationDate { get; private set; }
    public DateOnly ReversalDate { get; private set; }
    public string Status { get; private set; } = FxRevaluationRunStatuses.Posted;
    public string SnapshotHash { get; private set; } = string.Empty;
    public Guid? RevaluationJournalId { get; private set; }
    public Guid? ReversalJournalId { get; private set; }
    public Guid? UndoRevaluationJournalId { get; private set; }
    public Guid? UndoReversalJournalId { get; private set; }
    public decimal TotalUnrealizedGain { get; private set; }
    public decimal TotalUnrealizedLoss { get; private set; }
    public decimal NetUnrealizedAmount { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Guid? SupersededByUserId { get; private set; }
    public DateTimeOffset? SupersededAtUtc { get; private set; }
    public string? SupersededReason { get; private set; }

    private FxRevaluationRun() { }

    public static FxRevaluationRun CreatePosted(
        Guid runId,
        Guid tenantId,
        Guid legalEntityId,
        Guid periodId,
        int closeCycle,
        DateOnly revaluationDate,
        DateOnly reversalDate,
        string snapshotHash,
        Guid? revaluationJournalId,
        Guid? reversalJournalId,
        decimal totalUnrealizedGain,
        decimal totalUnrealizedLoss,
        string idempotencyKey,
        Guid createdByUserId,
        DateTimeOffset nowUtc)
    {
        GuardValidation.RequireNonEmptyGuid(runId, nameof(runId));
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId));
        GuardValidation.RequireNonEmptyGuid(periodId, nameof(periodId));
        GuardValidation.RequireNonEmptyGuid(createdByUserId, nameof(createdByUserId));
        if (closeCycle < 0) throw new ArgumentOutOfRangeException(nameof(closeCycle));
        if (reversalDate <= revaluationDate) throw new ArgumentException("ReversalDate must be after RevaluationDate.", nameof(reversalDate));

        var gain = decimal.Round(totalUnrealizedGain, 4, MidpointRounding.AwayFromZero);
        var loss = decimal.Round(totalUnrealizedLoss, 4, MidpointRounding.AwayFromZero);
        if (gain < 0m || loss < 0m) throw new ArgumentOutOfRangeException(nameof(totalUnrealizedGain), "Gain and loss totals must be non-negative.");

        return new FxRevaluationRun
        {
            RunId = runId,
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            PeriodId = periodId,
            CloseCycle = closeCycle,
            RevaluationDate = revaluationDate,
            ReversalDate = reversalDate,
            Status = FxRevaluationRunStatuses.Posted,
            SnapshotHash = GuardValidation.RequireName(snapshotHash, nameof(snapshotHash), 64),
            RevaluationJournalId = revaluationJournalId,
            ReversalJournalId = reversalJournalId,
            TotalUnrealizedGain = gain,
            TotalUnrealizedLoss = loss,
            NetUnrealizedAmount = decimal.Round(gain - loss, 4, MidpointRounding.AwayFromZero),
            IdempotencyKey = GuardValidation.RequireName(idempotencyKey, nameof(idempotencyKey), 120),
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = nowUtc
        };
    }

    public void MarkSuperseded(Guid? undoRevaluationJournalId, Guid? undoReversalJournalId, string reason, Guid actorUserId, DateTimeOffset nowUtc)
    {
        if (Status == FxRevaluationRunStatuses.Superseded) return;
        Status = FxRevaluationRunStatuses.Superseded;
        UndoRevaluationJournalId = undoRevaluationJournalId;
        UndoReversalJournalId = undoReversalJournalId;
        SupersededReason = GuardValidation.RequireName(reason, nameof(reason), 300);
        SupersededByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId));
        SupersededAtUtc = nowUtc;
    }
}

public sealed class FxRevaluationLine
{
    public Guid LineId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid RunId { get; private set; }
    public string ItemCategory { get; private set; } = string.Empty;
    public Guid AccountId { get; private set; }
    public Guid? SourceDocumentId { get; private set; }
    public Guid? PartnerId { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public decimal ForeignOpenAmount { get; private set; }
    public decimal HistoricalFunctionalAmount { get; private set; }
    public decimal ClosingRate { get; private set; }
    public decimal RevaluedFunctionalAmount { get; private set; }
    /// <summary>Positive = unrealized FX gain; negative = unrealized FX loss.</summary>
    public decimal UnrealizedDeltaAmount { get; private set; }

    private FxRevaluationLine() { }

    public static FxRevaluationLine Create(
        Guid lineId,
        Guid tenantId,
        Guid legalEntityId,
        Guid runId,
        string itemCategory,
        Guid accountId,
        Guid? sourceDocumentId,
        Guid? partnerId,
        string currencyCode,
        decimal foreignOpenAmount,
        decimal historicalFunctionalAmount,
        decimal closingRate,
        decimal revaluedFunctionalAmount,
        decimal unrealizedDeltaAmount)
    {
        GuardValidation.RequireNonEmptyGuid(lineId, nameof(lineId));
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId));
        GuardValidation.RequireNonEmptyGuid(runId, nameof(runId));
        GuardValidation.RequireNonEmptyGuid(accountId, nameof(accountId));
        if (!FxRevaluationItemCategories.All.Contains(itemCategory, StringComparer.Ordinal))
            throw new ArgumentException($"Unsupported revaluation item category '{itemCategory}'.", nameof(itemCategory));
        if (closingRate <= 0m) throw new ArgumentOutOfRangeException(nameof(closingRate));

        return new FxRevaluationLine
        {
            LineId = lineId,
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            RunId = runId,
            ItemCategory = itemCategory,
            AccountId = accountId,
            SourceDocumentId = sourceDocumentId,
            PartnerId = partnerId,
            CurrencyCode = GuardValidation.RequireExactIsoCode(currencyCode, string.Empty, 3, nameof(currencyCode)),
            ForeignOpenAmount = decimal.Round(foreignOpenAmount, 4, MidpointRounding.AwayFromZero),
            HistoricalFunctionalAmount = decimal.Round(historicalFunctionalAmount, 4, MidpointRounding.AwayFromZero),
            ClosingRate = decimal.Round(closingRate, 8, MidpointRounding.AwayFromZero),
            RevaluedFunctionalAmount = decimal.Round(revaluedFunctionalAmount, 4, MidpointRounding.AwayFromZero),
            UnrealizedDeltaAmount = decimal.Round(unrealizedDeltaAmount, 4, MidpointRounding.AwayFromZero)
        };
    }
}
