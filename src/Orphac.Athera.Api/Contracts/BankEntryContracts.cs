namespace Orphac.Athera.Api.Contracts;

public sealed record ProposeBankEntryRequest(Guid OffsetAccountId, Guid? DepartmentId, Guid? BranchId, Guid? ProjectId);

public sealed record BankEntryProposalDto(Guid ProposalId, Guid RuleSetId, string Action, Guid BankGlAccountId,
    Guid OffsetAccountId, Guid? DepartmentId, Guid? BranchId, Guid? ProjectId, Guid RequestedByUserId,
    string Status, Guid? DecidedByUserId, string? DecisionReason, Guid? JournalId);

public sealed record BankEntryReviewDto(string Amount, string CurrencyCode, string? SuggestedAction,
    IReadOnlyList<PaymentsGlAccountOptionDto> Accounts, IReadOnlyList<BankEntryProposalDto> Proposals);
