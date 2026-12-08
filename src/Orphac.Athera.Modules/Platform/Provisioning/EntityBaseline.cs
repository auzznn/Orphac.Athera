using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Procurement;

namespace Orphac.Athera.Modules.Platform.Provisioning;

/// <summary>
/// The non-tax baseline every brand-new legal entity receives: the five approval
/// policies, the exact-quantity tolerance policy, the safe-default match policy
/// and the default warehouse layout. Shared by the demo seeder (which checks
/// existence first) and operator-plane provisioning (which adds without queries
/// because the operator role cannot SELECT business tables). Chart of accounts,
/// periods, account mappings, finance configuration and tax codes are
/// deliberately absent — they are never seeded (invariant 11).
/// </summary>
public static class EntityBaseline
{
    public const string SensitiveAccessChangePolicyCode = "SENSITIVE_ACCESS_CHANGE";
    public const string SensitiveAccessChangePolicyName = "Sensitive Entity Access Change";
    public const string HighRiskPrivilegeEscalationPolicyName = "High-Risk Privilege Escalation (MFA)";
    public const string PoApprovalPolicyName = "Purchase Order Commitment Four-Eyes Approval";
    public const string SupplierBillApprovalPolicyName = "Supplier Bill Variance & Posting Four-Eyes Approval";
    public const string SupplierReturnApprovalPolicyName = "Supplier Return & Financial Correction Four-Eyes Authorization";
    public const string ExactQtyToleranceCode = "EXACT_QTY_OD01_SAFE";
    public const string ExactQtyToleranceName = "Exact Approved Quantity Only (OD-01 Safe Default)";
    public const string MatchPolicyName = "Exact Three-Way Match Only (OD-03 Safe Default)";
    public const string DefaultWarehouseName = "Gudang Distribusi Utama";
    public const string MainLocationName = "Rak Penyimpanan Utama";
    public const string QuarantineLocationName = "Zona Karantina Inspeksi Mutu";
    public const string BlockedLocationName = "Area Barang Diblokir";
    public const string DispatchLocationName = "Area Persiapan Pengiriman";

    public static readonly IReadOnlyList<(string Code, string Name, bool RequiresFourEyes, bool RequiresApproverMfa)> ApprovalPolicies =
    [
        (SensitiveAccessChangePolicyCode, SensitiveAccessChangePolicyName, true, false),
        (ApprovalPolicyCodes.HighRiskPrivilegeEscalation, HighRiskPrivilegeEscalationPolicyName, true, true),
        (PurchaseOrderWorkflowService.PoApprovalPolicyCode, PoApprovalPolicyName, true, false),
        (ApPolicyDefaults.SupplierBillApprovalPolicyCode, SupplierBillApprovalPolicyName, true, false),
        (ReturnPolicyDefaults.SupplierReturnApprovalPolicyCode, SupplierReturnApprovalPolicyName, true, false)
    ];

    public static readonly IReadOnlyList<(string Code, string Name, string Zone, bool IsDefaultReceiving)> DefaultLocations =
    [
        (InventoryAvailabilityDefaults.DefaultMainLocationCode, MainLocationName, LocationZoneTypes.Storage, true),
        (InventoryAvailabilityDefaults.DefaultQuarantineLocationCode, QuarantineLocationName, LocationZoneTypes.Quarantine, false),
        (InventoryAvailabilityDefaults.DefaultBlockedLocationCode, BlockedLocationName, LocationZoneTypes.BlockedHold, false),
        (InventoryAvailabilityDefaults.DefaultDispatchLocationCode, DispatchLocationName, LocationZoneTypes.Dispatch, false)
    ];

    /// <summary>
    /// Adds every baseline row to the change tracker without any query. The
    /// caller owns the transaction and SaveChanges. Ids are generated up front
    /// so provisioning roles that cannot read the rows never need a read-back.
    /// </summary>
    public static void AddRows(AtheraDbContext db, Guid tenantId, Guid entityId, DateTimeOffset nowUtc)
    {
        foreach (var (code, name, fourEyes, approverMfa) in ApprovalPolicies)
        {
            db.ApprovalPolicies.Add(ApprovalPolicy.Create(
                Guid.NewGuid(), tenantId, entityId, code, name, fourEyes, approverMfa, nowUtc));
        }

        db.DeliveryTolerancePolicies.Add(DeliveryTolerancePolicy.CreateSafeDefault(
            Guid.NewGuid(), tenantId, entityId, ExactQtyToleranceCode, ExactQtyToleranceName,
            0m, 0m, allowUnlimitedOverdelivery: false, isDefault: true, nowUtc));

        db.InvoiceMatchPolicies.Add(InvoiceMatchPolicy.CreateSafeDefault(
            Guid.NewGuid(), tenantId, entityId, ApPolicyDefaults.DefaultMatchPolicyCode, MatchPolicyName,
            isDefault: true, nowUtc));

        var warehouse = Warehouse.Create(
            Guid.NewGuid(), tenantId, entityId, InventoryAvailabilityDefaults.DefaultWarehouseCode,
            DefaultWarehouseName, isDefault: true, nowUtc);
        db.Warehouses.Add(warehouse);

        foreach (var (code, name, zone, isDefaultReceiving) in DefaultLocations)
        {
            db.WarehouseLocations.Add(WarehouseLocation.Create(
                Guid.NewGuid(), tenantId, entityId, warehouse.WarehouseId, code, name, zone, isDefaultReceiving, nowUtc));
        }
    }
}
