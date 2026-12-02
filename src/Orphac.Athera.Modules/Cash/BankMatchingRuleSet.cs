using System.Text.Json;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Cash;

public sealed record BankMatchingRule(string Direction, string DescriptionContains, string Action)
{
    public const string Payment = "PAYMENT_REFERENCE";
    public const string Charge = "BANK_CHARGE";
    public const string Interest = "BANK_INTEREST";

    internal BankMatchingRule Validate()
    {
        var direction = BankStatementLineDirections.Normalize(Direction);
        if (Action != Payment && Action != Charge && Action != Interest ||
            (Action == Interest ? direction != BankStatementLineDirections.Credit : direction != BankStatementLineDirections.Debit))
            throw new ArgumentException("The matching action is not valid for this bank transaction direction.");
        return this with { Direction = direction, DescriptionContains = GuardValidation.RequireName(DescriptionContains, nameof(DescriptionContains), 120) };
    }
}

public sealed class BankMatchingRuleSet
{
    public Guid RuleSetId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid BankAccountId { get; private set; }
    public int Revision { get; private set; }
    public string RulesJson { get; private set; } = "[]";
    public Guid RequestedByUserId { get; private set; }
    public DateTimeOffset RequestedAtUtc { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? DecisionReason { get; private set; }
    public string Status { get; private set; } = "PENDING";

    public static BankMatchingRuleSet Propose(BankAccount bank, int revision, IReadOnlyList<BankMatchingRule> rules,
        Guid actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(rules);
        if (rules.Count > 50 || rules.Any(rule => rule is null))
            throw new ArgumentException("Provide at most 50 valid ordered matching rules.");
        var validated = rules.Select(r => r.Validate()).ToArray();
        if (validated.Select(r => (r.Direction, r.DescriptionContains.ToUpperInvariant())).Distinct().Count() != validated.Length)
            throw new ArgumentException("Duplicate matching conditions are not allowed.");
        return new BankMatchingRuleSet
        {
            RuleSetId = Guid.NewGuid(), TenantId = bank.TenantId, LegalEntityId = bank.LegalEntityId,
            BankAccountId = bank.BankAccountId, Revision = revision, RequestedByUserId = actor,
            RequestedAtUtc = now, RulesJson = JsonSerializer.Serialize(validated)
        };
    }

    public void Decide(Guid actor, bool approve, string reason, DateTimeOffset now)
    {
        if (Status != "PENDING" || actor == RequestedByUserId)
            throw new InvalidOperationException("Only a different user can decide a pending rule revision.");
        DecisionReason = GuardValidation.RequireName(reason, nameof(reason), 500);
        DecidedByUserId = actor;
        DecidedAtUtc = now;
        Status = approve ? "APPROVED" : "REJECTED";
    }

    public IReadOnlyList<BankMatchingRule> Rules() => JsonSerializer.Deserialize<BankMatchingRule[]>(RulesJson)!;

    public BankMatchingRule? Match(BankStatementLine line) =>
        Status == "APPROVED" && TenantId == line.TenantId && LegalEntityId == line.LegalEntityId && BankAccountId == line.BankAccountId
            && line.UnmatchedAmount > 0m
            ? Rules().FirstOrDefault(r => r.Direction == line.Direction && line.Description.Contains(r.DescriptionContains, StringComparison.OrdinalIgnoreCase))
            : null;
}
