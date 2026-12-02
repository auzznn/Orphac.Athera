namespace Orphac.Athera.Modules.GeneralLedger;

public sealed class ConsolidationRun
{
    public Guid TenantId { get; init; }
    public Guid RootEntityId { get; init; }
    public Guid RunId { get; init; }
    public DateOnly Month { get; init; }
    public Guid? ReplacesRunId { get; init; }
    public Guid PreparedByUserId { get; init; }
    public DateTimeOffset PreparedAtUtc { get; init; }
    public string InputJson { get; init; } = string.Empty;
    public string ReportJson { get; init; } = string.Empty;
    public Guid? PublishedByUserId { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public void Publish(Guid actor, DateTimeOffset now)
    {
        ConsolidationCalculation.Require(actor != PreparedByUserId, 409, "consolidation_self_approval", "An independent approver must publish the package.");
        PublishedByUserId = actor;
        PublishedAtUtc = now;
    }
}
