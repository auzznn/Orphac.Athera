namespace Orphac.Athera.Modules.Inventory;

internal sealed class StandardCostTransitAdjustment(
    Guid tenantId, Guid legalEntityId, Guid versionId, Guid transferOrderId, decimal valueDelta)
{
    public Guid AdjustmentId { get; private set; } = Guid.NewGuid();
    public Guid TenantId { get; private set; } = tenantId;
    public Guid LegalEntityId { get; private set; } = legalEntityId;
    public Guid VersionId { get; private set; } = versionId;
    public Guid TransferOrderId { get; private set; } = transferOrderId;
    public decimal ValueDelta { get; private set; } = valueDelta;
}
