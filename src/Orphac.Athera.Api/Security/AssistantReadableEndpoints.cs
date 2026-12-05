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
        "GetSalesOrdersReferenceData",
        "GetPayablesOverview",
        "GetSupplierBillDetail",
        "GetPaymentsOverview",
        "GetSupplierPaymentDetail",
        "GetReturnsOverview",
        "GetSupplierReturnDetail",
        "GetBillingOverview",
        "GetCustomerInvoice",
        "GetReceivablesOverview",
        "GetCustomerCreditExposure",
        "ListFinancialPeriods",
        "ListGlAccounts",
        "GetAccountLedgerDrilldown",
        "ListJournals",
        "GetJournalDetail",
        "GetAccountingReportsOverview",
        "GetPeriodCloseChecklist",
        "ListBudgetVersions",
        "GetBudgetVsActualReport",
        "GetDocumentsOverview"
    ];

    private static readonly HashSet<string> Names = new(All, StringComparer.Ordinal);

    public static bool Contains(string? endpointName) =>
        endpointName is not null && Names.Contains(endpointName);
}
