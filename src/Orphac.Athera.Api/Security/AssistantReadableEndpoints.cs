namespace Orphac.Athera.Api.Security;

public static class AssistantReadableEndpoints
{
    public static readonly IReadOnlyList<string> All =
    [
        "GetEntityWorkspaceDetail",
        "ListPartners",
        "GetPartnerDetail",
        "ListCatalogItems",
        "GetCatalogItemDetail",
        "ListPurchaseOrders",
        "GetPurchaseOrderDetail",
        "ListGoodsReceipts",
        "GetGoodsReceiptDetail",
        "ListValuedAcceptances",
        "GetValuedAcceptanceDetail",
        "GetInventoryOverview",
        "GetItemStockDetail",
        "GetItemValuationLedger",
        "ListSalesOrders",
        "GetSalesOrderDetail",
        "GetFulfillmentOverview",
        "ListApprovalCases",
        "GetAssistantAttachmentContent",
        "GetSalesOrdersReferenceData"
    ];

    private static readonly HashSet<string> Names = new(All, StringComparer.Ordinal);

    public static bool Contains(string? endpointName) =>
        endpointName is not null && Names.Contains(endpointName);
}
