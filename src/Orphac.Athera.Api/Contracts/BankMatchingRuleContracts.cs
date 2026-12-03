using Orphac.Athera.Modules.Cash;

namespace Orphac.Athera.Api.Contracts;

public sealed record BankMatchingRuleProposal(IReadOnlyList<BankMatchingRule> Rules);
public sealed record BankMatchingRuleDecision(bool Approve, string Reason);
public sealed record BankMatchingRuleRevision(Guid RuleSetId, int Revision, string Status, Guid RequestedByUserId,
    Guid? DecidedByUserId, string? DecisionReason, IReadOnlyList<BankMatchingRule> Rules);
public sealed record BankMatchingRuleState(BankMatchingRuleRevision? Active, BankMatchingRuleRevision? Pending);
public sealed record BankMatchingRuleSuggestion(int? Revision, string? Action);
