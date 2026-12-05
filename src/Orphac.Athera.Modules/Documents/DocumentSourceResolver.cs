using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Documents;

public sealed record DocumentSourceRecord(
    string Module,
    string DocumentType,
    string DocumentId,
    string DocumentNumber);

public sealed record DocumentSourceResolution(
    DocumentSourceRecord? Source,
    int StatusCode,
    string? ErrorCode,
    string? Title,
    string? Detail)
{
    public bool Succeeded => Source is not null;

    public static DocumentSourceResolution Ok(DocumentSourceRecord source) =>
        new(source, 200, null, null, null);

    public static DocumentSourceResolution Fail(
        int statusCode,
        string errorCode,
        string title,
        string detail) =>
        new(null, statusCode, errorCode, title, detail);
}

/// <summary>
/// Resolves document-link selectors against module-owned records and returns only canonical source identity.
/// </summary>
public static class DocumentSourceResolver
{
    private sealed record SourceDefinition(string Module, string DocumentType, string RequiredPermission);
    private sealed record ResolvedSourceRow(Guid Id, string Number);

    private static readonly SourceDefinition[] SupportedSources =
    [
        new("PROCUREMENT", "PURCHASE_ORDER", PermissionCodes.ProcurementManage),
        new("AP", "SUPPLIER_INVOICE", PermissionCodes.ApManage),
        new("CASH", "SUPPLIER_PAYMENT", PermissionCodes.ApManage),
        new("BILLING", "CUSTOMER_INVOICE", PermissionCodes.SalesManage),
        new("SALES", "SALES_ORDER", PermissionCodes.SalesManage),
        new("FULFILLMENT", "SALES_SHIPMENT", PermissionCodes.SalesManage),
        new("MANUAL_GL", "MANUAL_JOURNAL", PermissionCodes.FinanceJournalPost)
    ];

    public static string? GetRequiredPermission(string? sourceModule, string? sourceDocumentType) =>
        TryGetDefinition(sourceModule, sourceDocumentType, out var definition)
            ? definition.RequiredPermission
            : null;

    public static bool CanUpload(IEnumerable<string> effectivePermissions)
    {
        var granted = new HashSet<string>(effectivePermissions, StringComparer.Ordinal);
        return SupportedSources.Any(source => granted.Contains(source.RequiredPermission));
    }

    public static async Task<DocumentSourceResolution> ResolveAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        string? sourceModule,
        string? sourceDocumentType,
        string? sourceDocumentId,
        string? sourceDocumentNumber,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(sourceModule) ||
            string.IsNullOrWhiteSpace(sourceDocumentType) ||
            string.IsNullOrWhiteSpace(sourceDocumentId) ||
            string.IsNullOrWhiteSpace(sourceDocumentNumber))
        {
            return DocumentSourceResolution.Fail(
                400,
                "source_link_required",
                "Source business record required",
                "Every uploaded business document must identify a supported source record and its number.");
        }

        if (!TryGetDefinition(sourceModule, sourceDocumentType, out var definition))
        {
            return DocumentSourceResolution.Fail(
                400,
                "unsupported_document_source",
                "Unsupported document source",
                "The selected source module and document type are not a supported evidence target.");
        }

        var selector = sourceDocumentId.Trim();
        var suppliedNumber = sourceDocumentNumber.Trim();
        if (selector.Length > 80 || suppliedNumber.Length > 80)
        {
            return DocumentSourceResolution.Fail(
                400,
                "invalid_source_selector",
                "Invalid source selector",
                "Source record selectors must not exceed 80 characters.");
        }

        var selectorId = Guid.TryParse(selector, out var parsedId) && parsedId != Guid.Empty
            ? parsedId
            : (Guid?)null;
        var numberSelector = selector.ToUpperInvariant();

        var row = definition.DocumentType switch
        {
            "PURCHASE_ORDER" => await ResolvePurchaseOrderAsync(db, tenantId, legalEntityId, selectorId, numberSelector, ct),
            "SUPPLIER_INVOICE" => await ResolveSupplierInvoiceAsync(db, tenantId, legalEntityId, selectorId, numberSelector, ct),
            "SUPPLIER_PAYMENT" => await ResolveSupplierPaymentAsync(db, tenantId, legalEntityId, selectorId, numberSelector, ct),
            "CUSTOMER_INVOICE" => await ResolveCustomerInvoiceAsync(db, tenantId, legalEntityId, selectorId, numberSelector, ct),
            "SALES_ORDER" => await ResolveSalesOrderAsync(db, tenantId, legalEntityId, selectorId, numberSelector, ct),
            "SALES_SHIPMENT" => await ResolveSalesShipmentAsync(db, tenantId, legalEntityId, selectorId, numberSelector, ct),
            "MANUAL_JOURNAL" => await ResolveManualJournalAsync(db, tenantId, legalEntityId, selectorId, numberSelector, ct),
            _ => null
        };

        if (row is null)
        {
            return DocumentSourceResolution.Fail(
                404,
                "source_record_not_found",
                "Source record not found",
                "The selected source record does not exist in this legal entity.");
        }

        if (!string.Equals(suppliedNumber, row.Number, StringComparison.OrdinalIgnoreCase))
        {
            return DocumentSourceResolution.Fail(
                400,
                "source_record_number_mismatch",
                "Source record number mismatch",
                "The supplied source number does not match the authoritative record.");
        }

        return DocumentSourceResolution.Ok(new DocumentSourceRecord(
            definition.Module,
            definition.DocumentType,
            row.Id.ToString("D"),
            row.Number));
    }

    private static bool TryGetDefinition(
        string? sourceModule,
        string? sourceDocumentType,
        out SourceDefinition definition)
    {
        var module = sourceModule?.Trim().ToUpperInvariant();
        var documentType = sourceDocumentType?.Trim().ToUpperInvariant();

        foreach (var candidate in SupportedSources)
        {
            if (string.Equals(candidate.Module, module, StringComparison.Ordinal) &&
                string.Equals(candidate.DocumentType, documentType, StringComparison.Ordinal))
            {
                definition = candidate;
                return true;
            }
        }

        definition = null!;
        return false;
    }

    private static async Task<ResolvedSourceRow?> ResolvePurchaseOrderAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid? selectorId,
        string numberSelector,
        CancellationToken ct)
    {
        var query = db.PurchaseOrders.AsNoTracking()
            .Where(row => row.TenantId == tenantId && row.LegalEntityId == legalEntityId);
        query = selectorId.HasValue
            ? query.Where(row => row.PurchaseOrderId == selectorId.Value)
            : query.Where(row => row.PoNumber == numberSelector || (row.PoNumber == null && row.DraftCode == numberSelector));

        return await query
            .Select(row => new ResolvedSourceRow(row.PurchaseOrderId, row.PoNumber ?? row.DraftCode))
            .SingleOrDefaultAsync(ct);
    }

    private static async Task<ResolvedSourceRow?> ResolveSalesOrderAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid? selectorId,
        string numberSelector,
        CancellationToken ct)
    {
        var query = db.SalesOrders.AsNoTracking()
            .Where(row => row.TenantId == tenantId && row.LegalEntityId == legalEntityId);
        query = selectorId.HasValue
            ? query.Where(row => row.SalesOrderId == selectorId.Value)
            : query.Where(row => row.SoNumber == numberSelector || (row.SoNumber == null && row.DraftCode == numberSelector));

        return await query
            .Select(row => new ResolvedSourceRow(row.SalesOrderId, row.SoNumber ?? row.DraftCode))
            .SingleOrDefaultAsync(ct);
    }

    private static async Task<ResolvedSourceRow?> ResolveSupplierInvoiceAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid? selectorId,
        string numberSelector,
        CancellationToken ct)
    {
        var query = db.SupplierBills.AsNoTracking()
            .Where(row => row.TenantId == tenantId && row.LegalEntityId == legalEntityId);
        query = selectorId.HasValue
            ? query.Where(row => row.SupplierBillId == selectorId.Value)
            : query.Where(row => row.BillNumber == numberSelector || (row.BillNumber == null && row.DraftCode == numberSelector));

        return await query
            .Select(row => new ResolvedSourceRow(row.SupplierBillId, row.BillNumber ?? row.DraftCode))
            .SingleOrDefaultAsync(ct);
    }

    private static async Task<ResolvedSourceRow?> ResolveSupplierPaymentAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid? selectorId,
        string numberSelector,
        CancellationToken ct)
    {
        var query = db.SupplierPayments.AsNoTracking()
            .Where(row => row.TenantId == tenantId && row.LegalEntityId == legalEntityId);
        query = selectorId.HasValue
            ? query.Where(row => row.SupplierPaymentId == selectorId.Value)
            : query.Where(row => row.PaymentNumber == numberSelector || (row.PaymentNumber == null && row.DraftCode == numberSelector));

        return await query
            .Select(row => new ResolvedSourceRow(row.SupplierPaymentId, row.PaymentNumber ?? row.DraftCode))
            .SingleOrDefaultAsync(ct);
    }

    private static async Task<ResolvedSourceRow?> ResolveCustomerInvoiceAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid? selectorId,
        string numberSelector,
        CancellationToken ct)
    {
        var query = db.CustomerInvoices.AsNoTracking()
            .Where(row => row.TenantId == tenantId && row.LegalEntityId == legalEntityId);
        query = selectorId.HasValue
            ? query.Where(row => row.InvoiceId == selectorId.Value)
            : query.Where(row => row.InvoiceNumber == numberSelector);

        return await query
            .Select(row => new ResolvedSourceRow(row.InvoiceId, row.InvoiceNumber))
            .SingleOrDefaultAsync(ct);
    }

    private static async Task<ResolvedSourceRow?> ResolveSalesShipmentAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid? selectorId,
        string numberSelector,
        CancellationToken ct)
    {
        var query = db.SalesShipments.AsNoTracking()
            .Where(row => row.TenantId == tenantId && row.LegalEntityId == legalEntityId);
        query = selectorId.HasValue
            ? query.Where(row => row.ShipmentId == selectorId.Value)
            : query.Where(row => row.ShipmentNumber == numberSelector);

        return await query
            .Select(row => new ResolvedSourceRow(row.ShipmentId, row.ShipmentNumber))
            .SingleOrDefaultAsync(ct);
    }

    private static async Task<ResolvedSourceRow?> ResolveManualJournalAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid? selectorId,
        string numberSelector,
        CancellationToken ct)
    {
        var query = db.JournalEntries.AsNoTracking()
            .Where(row => row.TenantId == tenantId &&
                          row.LegalEntityId == legalEntityId &&
                          row.SourceDocumentType == "MANUAL_JOURNAL");
        query = selectorId.HasValue
            ? query.Where(row => row.JournalId == selectorId.Value)
            : query.Where(row => row.JournalNumber == numberSelector);

        return await query
            .Select(row => new ResolvedSourceRow(row.JournalId, row.JournalNumber))
            .SingleOrDefaultAsync(ct);
    }
}
