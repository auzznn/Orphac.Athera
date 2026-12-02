using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Cash;

public sealed class BankEntryProposal
{
    public Guid ProposalId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid BankStatementLineId { get; private set; }
    public Guid RuleSetId { get; private set; }
    public string Action { get; private set; } = "";
    public Guid BankGlAccountId { get; private set; }
    public Guid OffsetAccountId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public DateTimeOffset RequestedAtUtc { get; private set; }
    public string Status { get; private set; } = "PENDING";
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? DecisionReason { get; private set; }
    public Guid? JournalId { get; private set; }

    private BankEntryProposal() { }

    public static BankEntryProposal Propose(BankStatementLine line, BankAccount bank, BankMatchingRuleSet rules,
        Guid offset, Guid? department, Guid? branch, Guid? project, Guid actor, DateTimeOffset now)
    {
        var action = rules.Match(line)?.Action;
        if (line.Status != BankStatementLineStatuses.Unmatched || action is not (BankMatchingRule.Charge or BankMatchingRule.Interest))
            throw new InvalidOperationException("An unmatched line must be classified as charge or interest by an approved rule.");

        return new BankEntryProposal
        {
            ProposalId = Guid.NewGuid(), TenantId = line.TenantId, LegalEntityId = line.LegalEntityId,
            BankStatementLineId = line.BankStatementLineId, RuleSetId = rules.RuleSetId, Action = action,
            BankGlAccountId = bank.GlAccountId, OffsetAccountId = offset, DepartmentId = department, BranchId = branch,
            ProjectId = project, RequestedByUserId = actor, RequestedAtUtc = now
        };
    }

    public void Decide(Guid actor, string reason, DateTimeOffset now, Guid? journal)
    {
        if (Status != "PENDING" || actor == RequestedByUserId)
            throw new InvalidOperationException("Only a different user can decide a pending bank entry.");
        DecisionReason = GuardValidation.RequireName(reason, nameof(reason), 500);
        DecidedByUserId = actor;
        DecidedAtUtc = now;
        JournalId = journal;
        Status = journal.HasValue ? "APPROVED" : "REJECTED";
    }
}
