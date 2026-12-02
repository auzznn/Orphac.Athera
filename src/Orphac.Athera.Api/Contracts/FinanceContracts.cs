using System.Text.Json.Serialization;

namespace Orphac.Athera.Api.Contracts;

public sealed record GlAccountDto(
    Guid AccountId,
    string AccountCode,
    string Name,
    string AccountType,
    string AccountCategory,
    string NormalBalance,
    Guid? ParentAccountId,
    bool AllowPosting,
    bool IsControlAccount,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    long Version);

public sealed record GlAccountListResponse(IReadOnlyList<GlAccountDto> Items);

public sealed record CreateGlAccountRequest(
    string AccountCode,
    string Name,
    string AccountType,
    string AccountCategory,
    Guid? ParentAccountId,
    bool AllowPosting,
    bool IsControlAccount);

public sealed record UpdateGlAccountRequest(
    string Name,
    string AccountCategory,
    Guid? ParentAccountId,
    bool AllowPosting,
    bool IsControlAccount,
    string? Status,
    long ExpectedVersion);

public sealed record FinancialPeriodDto(
    Guid PeriodId,
    string PeriodCode,
    int FiscalYear,
    int PeriodNumber,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    DateTimeOffset? ClosedAtUtc,
    Guid? ClosedByUserId,
    string? CloseNote,
    DateTimeOffset UpdatedAtUtc,
    long Version,
    bool ApLocked,
    bool ArLocked,
    bool AllLocked);

public sealed record SetPeriodSoftLocksRequest(bool ApLocked, bool ArLocked, bool AllLocked);

public sealed record FinancialPeriodListResponse(IReadOnlyList<FinancialPeriodDto> Items);

public sealed record CreateFinancialPeriodRequest(
    string PeriodCode,
    int FiscalYear,
    int PeriodNumber,
    DateOnly StartDate,
    DateOnly EndDate);

public sealed record FiscalYearDto(
    int FiscalYear,
    string Status,
    int PeriodCount,
    int ClosedPeriodCount,
    string? AdjustmentPeriodStatus,
    Guid? ClosingJournalId,
    string? ClosingJournalNumber,
    DateTimeOffset? ClosedAtUtc,
    string? ClosedByDisplayName,
    DateTimeOffset? ReopenedAtUtc,
    string? ReopenReason,
    IReadOnlyList<string> Blockers);

public sealed record FiscalYearListResponse(IReadOnlyList<FiscalYearDto> Items);

public sealed record CreateFiscalYearRequest(int FiscalYear);

public sealed record CloseFiscalYearRequest(string? Note);

public sealed record ReopenFiscalYearRequest(string? Reason);

public sealed record CloseFinancialPeriodRequest(
    string? Note,
    bool HardLock);

public sealed record AccountMappingDto(
    Guid MappingId,
    string PurposeCode,
    Guid AccountId,
    string AccountCode,
    string AccountName,
    string AccountType,
    string? Notes,
    DateTimeOffset UpdatedAtUtc,
    long Version);

public sealed record AccountMappingListResponse(
    IReadOnlyList<AccountMappingDto> Items,
    IReadOnlyList<string> RequiredPurposes);

public sealed record UpsertAccountMappingRequest(
    string PurposeCode,
    Guid AccountId,
    string? Notes);

public sealed record TaxCodeDto(
    Guid TaxCodeId,
    string Code,
    string Name,
    string TaxFamily,
    string Direction,
    string TreatmentClass,
    decimal NominalRatePercent,
    int TaxableBaseRatioNumerator,
    int TaxableBaseRatioDenominator,
    bool RequiresDocumentaryEvidence,
    bool RequiresCounterpartyNpwp,
    Guid? TaxAccountId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string ReviewStatus,
    string? StatutoryReferenceNote,
    string Status,
    DateTimeOffset UpdatedAtUtc,
    long Version,
    string? EvidenceDocumentType = null,
    Guid? ProposedByUserId = null,
    Guid? DecidedByUserId = null,
    DateTimeOffset? DecidedAtUtc = null,
    string? DecisionNote = null,
    DateOnly? SupersededOn = null);

public sealed record TaxCodeListResponse(
    IReadOnlyList<TaxCodeDto> Items,
    string GovernanceNotice);

public sealed record CreateTaxCodeRequest(
    string Code,
    string Name,
    string TaxFamily,
    string Direction,
    string TreatmentClass,
    decimal NominalRatePercent,
    int TaxableBaseRatioNumerator,
    int TaxableBaseRatioDenominator,
    bool RequiresDocumentaryEvidence,
    bool RequiresCounterpartyNpwp,
    Guid? TaxAccountId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string? StatutoryReferenceNote,
    string? EvidenceDocumentType = null);

public sealed record DecideTaxCodeRequest(bool Approve, string Note);

public sealed record EvaluateTaxPreviewRequest(
    Guid? TaxCodeId,
    decimal GrossAmount,
    DateOnly TransactionDate,
    bool HasCounterpartyNpwp,
    bool EvidenceProvided);

public sealed record EvaluateTaxPreviewResponse(
    Guid TaxCodeId,
    string Code,
    string TaxFamily,
    string Direction,
    string TreatmentClass,
    decimal GrossAmount,
    decimal TaxableBaseAmount,
    decimal NominalRatePercent,
    decimal EffectiveRatePercent,
    decimal TaxAmount,
    string ReviewStatus,
    string EvidenceStatus,
    bool IsBlocked,
    string? BlockedReason,
    string GovernanceDisclaimer,
    string? EvidenceDocumentType = null);

public sealed record JournalLineInputDto(
    Guid AccountId,
    string? Description,
    decimal DebitAmount,
    decimal CreditAmount,
    Guid? PartnerId,
    Guid? ItemId,
    Guid? TaxCodeId,
    Guid? DepartmentId = null,
    Guid? BranchId = null,
    Guid? ProjectId = null,
    string? TransactionCurrencyCode = null,
    decimal? ExchangeRate = null,
    decimal? TransactionDebitAmount = null,
    decimal? TransactionCreditAmount = null);

public sealed record SubmitJournalRequestRequest(
    string Reference,
    DateOnly PostingDate,
    string CurrencyCode,
    string Description,
    IReadOnlyList<JournalLineInputDto> Lines,
    DateOnly? AutoReverseOn,
    bool UseAdjustmentPeriod = false,
    Guid? AccountingBookId = null);

public sealed record CreateAccountingBookRequest(string Code, string Name);
public sealed record CloseAccountingBookPeriodRequest(string Reason);
public sealed record AccountingBookPeriodTransitionDto(Guid BookId, Guid PeriodId, string Status, long Version);

public sealed record SubmitJournalReversalRequest(
    DateOnly ReversalPostingDate,
    string Reason);

public sealed record DecideJournalRequestRequest(
    string Decision,
    string? Reason);

public sealed record JournalRequestListItemDto(
    Guid JournalRequestId,
    string Reference,
    string Kind,
    string Status,
    DateOnly PostingDate,
    string CurrencyCode,
    string Description,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal TotalDebit,
    DateOnly? AutoReverseOn,
    Guid? ReversalOfJournalId,
    Guid RequestedByUserId,
    string RequestedByDisplayName,
    DateTimeOffset RequestedAtUtc,
    Guid? DecidedByUserId,
    string? DecidedByDisplayName,
    DateTimeOffset? DecidedAtUtc,
    Guid? PostedJournalId,
    Guid? AutoReversalJournalId,
    Guid? AccountingBookId = null);

public sealed record PagedJournalRequestsResponse(
    IReadOnlyList<JournalRequestListItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record JournalRequestDetailDto(
    Guid JournalRequestId,
    Guid TenantId,
    Guid LegalEntityId,
    string Reference,
    string Kind,
    string Status,
    DateOnly PostingDate,
    string CurrencyCode,
    string Description,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal TotalDebit,
    DateOnly? AutoReverseOn,
    Guid? ReversalOfJournalId,
    string PayloadHash,
    Guid RequestedByUserId,
    string RequestedByDisplayName,
    DateTimeOffset RequestedAtUtc,
    Guid? DecidedByUserId,
    string? DecidedByDisplayName,
    DateTimeOffset? DecidedAtUtc,
    string? DecisionReason,
    Guid? PostedJournalId,
    Guid? AutoReversalJournalId,
    long Version,
    string? PostedJournalNumber,
    string? AutoReversalJournalNumber,
    string? ReversalOfJournalNumber,
    bool CanDecide,
    bool CanCancel,
    IReadOnlyList<JournalLineDto> Lines,
    bool UseAdjustmentPeriod,
    Guid? AccountingBookId = null);

public sealed record JournalListItemDto(
    Guid JournalId,
    Guid PeriodId,
    string PeriodCode,
    string JournalNumber,
    string EntryKind,
    DateOnly PostingDate,
    string CurrencyCode,
    string Description,
    string SourceModule,
    string SourceDocumentType,
    string SourceDocumentId,
    string SourceEventKey,
    Guid? ReversalOfJournalId,
    bool IsReversed,
    Guid? ReversedByJournalId,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal TotalDebit,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal TotalCredit,
    int LineCount,
    Guid PostedByUserId,
    DateTimeOffset PostedAtUtc,
    Guid? AccountingBookId = null);

public sealed record PagedJournalsResponse(
    IReadOnlyList<JournalListItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record JournalLineDto(
    Guid LineId,
    int LineNumber,
    Guid AccountId,
    string AccountCode,
    string AccountName,
    string? Description,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal DebitAmount,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal CreditAmount,
    Guid? PartnerId,
    Guid? ItemId,
    Guid? TaxCodeId,
    Guid? DepartmentId = null,
    Guid? BranchId = null,
    Guid? ProjectId = null,
    string? TransactionCurrencyCode = null,
    decimal? ExchangeRate = null,
    decimal? TransactionDebitAmount = null,
    decimal? TransactionCreditAmount = null);

public sealed record JournalDetailDto(
    Guid JournalId,
    Guid PeriodId,
    string PeriodCode,
    string JournalNumber,
    string EntryKind,
    DateOnly PostingDate,
    string CurrencyCode,
    string Description,
    string SourceModule,
    string SourceDocumentType,
    string SourceDocumentId,
    string SourceEventKey,
    string PayloadHash,
    Guid? ReversalOfJournalId,
    bool IsReversed,
    Guid? ReversedByJournalId,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal TotalDebit,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal TotalCredit,
    int LineCount,
    Guid PostedByUserId,
    DateTimeOffset PostedAtUtc,
    bool IdempotentReplay,
    IReadOnlyList<JournalLineDto> Lines,
    int? AuditNumber,
    Guid? AccountingBookId = null);
