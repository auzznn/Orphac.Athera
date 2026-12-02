using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Tax;

public sealed record TaxRegisterRow
{
    public Guid RowId { get; init; }
    public string Register { get; init; } = "";
    public DateOnly TaxDate { get; init; }
    public string SourceType { get; init; } = "";
    public Guid SourceId { get; init; }
    public string SourceNumber { get; init; } = "";
    public Guid? SourceLineId { get; init; }
    public Guid? OriginalSourceId { get; init; }
    public Guid? ReturnId { get; init; }
    public Guid? JournalId { get; init; }
    public Guid? TaxVersionId { get; init; }
    public string TaxCode { get; init; } = "";
    public string Treatment { get; init; } = "";
    public string Currency { get; init; } = "";
    public decimal BaseAmount { get; init; }
    public decimal TaxAmount { get; init; }
    public string EvidenceStatus { get; init; } = "";
    public string? EvidenceDocumentType { get; init; }
    public string? EvidenceReference { get; init; }
}

public static class TaxRegister
{
    public const string PpnInput = "PPN_INPUT";
    public const string PpnOutput = "PPN_OUTPUT";
    public const string PphWithholding = "PPH_WITHHOLDING";
    public const string Evidence = "EVIDENCE";
    public const string RequiredMissing = "REQUIRED_MISSING";
    public const string Supplied = "SUPPLIED";
    public const string NotRequired = "NOT_REQUIRED";

    internal sealed class OutputTaxDocument
    {
        public required CustomerInvoice Invoice { get; init; }
        public decimal TaxableBase { get; init; }
    }

    internal static IQueryable<OutputTaxDocument> PostedOutputDocuments(AtheraDbContext db, Guid tenant, Guid entity) =>
        from i in db.CustomerInvoices.AsNoTracking()
        join version in db.TaxCodes.AsNoTracking()
            on new { i.TenantId, i.LegalEntityId, i.TaxCodeId }
            equals new { version.TenantId, version.LegalEntityId, TaxCodeId = (Guid?)version.TaxCodeId }
        where i.TenantId == tenant && i.LegalEntityId == entity && i.Status == CustomerInvoiceStatuses.Posted
            && (i.DocumentType == InvoiceDocumentTypes.Invoice || i.DocumentType == InvoiceDocumentTypes.CreditNote)
        select new OutputTaxDocument
        {
            Invoice = i,
            TaxableBase = i.TaxableBaseAmountSnapshot ?? (version.NominalRatePercent == 0m ? i.SubtotalAmount : db.CustomerInvoiceLines
                .Where(l => l.TenantId == i.TenantId && l.LegalEntityId == i.LegalEntityId && l.InvoiceId == i.InvoiceId)
                .Sum(l => Math.Round(l.LineSubtotalAmount * version.TaxableBaseRatioNumerator / version.TaxableBaseRatioDenominator, 2)))
        };

    public static IOrderedQueryable<TaxRegisterRow> Query(AtheraDbContext db, Guid tenant, Guid entity, string register,
        DateOnly start, DateOnly end)
    {
        var determinations = db.TaxDeterminations.AsNoTracking().Where(d => d.TenantId == tenant && d.LegalEntityId == entity
            && d.SourceModule == "ACCOUNTS_PAYABLE" && d.TransactionDate >= start && d.TransactionDate <= end);
        var bills = from d in determinations
            join b in db.SupplierBills.AsNoTracking()
                on new { d.TenantId, d.LegalEntityId, Id = d.SourceDocumentId }
                equals new { b.TenantId, b.LegalEntityId, Id = b.SupplierBillId }
            where d.SourceDocumentType == "SUPPLIER_BILL" && b.Status == SupplierBillStatuses.Posted
                && ((d.TaxRole == PpnInput && register != PphWithholding)
                    || (d.TaxRole == PphWithholding && register != PpnInput))
            select new TaxRegisterRow
            {
                RowId = d.DeterminationId, Register = d.TaxRole, TaxDate = d.TransactionDate, SourceType = d.SourceDocumentType,
                SourceId = b.SupplierBillId, SourceNumber = b.BillNumber ?? b.DraftCode, SourceLineId = d.SourceDocumentLineId,
                OriginalSourceId = null, ReturnId = null, JournalId = b.PostedJournalId, TaxVersionId = d.TaxCodeId,
                TaxCode = d.TaxCodeSnapshot, Treatment = d.TreatmentClass, Currency = b.CurrencyCode,
                BaseAmount = d.TaxableBaseAmount, TaxAmount = d.TaxAmount,
                EvidenceStatus = d.EvidenceStatus == TaxEvidenceStatuses.NotRequired ? NotRequired
                    : d.DocumentaryEvidenceRef == null || d.DocumentaryEvidenceRef == "" ? RequiredMissing : Supplied,
                EvidenceDocumentType = d.EvidenceDocumentType, EvidenceReference = d.DocumentaryEvidenceRef
            };
        var credits = from d in determinations
            join c in db.SupplierCredits.AsNoTracking()
                on new { d.TenantId, d.LegalEntityId, Id = d.SourceDocumentId }
                equals new { c.TenantId, c.LegalEntityId, Id = c.SupplierCreditId }
            where d.SourceDocumentType == "SUPPLIER_CREDIT" && d.TaxRole == TaxDeterminationRoles.PpnInputReversal
            select new TaxRegisterRow
            {
                RowId = d.DeterminationId, Register = PpnInput, TaxDate = d.TransactionDate, SourceType = d.SourceDocumentType,
                SourceId = c.SupplierCreditId, SourceNumber = c.CreditNumber, SourceLineId = d.SourceDocumentLineId,
                OriginalSourceId = c.SupplierBillId, ReturnId = c.SupplierReturnId, JournalId = c.GlJournalId,
                TaxVersionId = d.TaxCodeId, TaxCode = d.TaxCodeSnapshot, Treatment = d.TreatmentClass, Currency = c.CurrencyCode,
                BaseAmount = -d.TaxableBaseAmount, TaxAmount = -d.TaxAmount,
                EvidenceStatus = d.EvidenceStatus == TaxEvidenceStatuses.NotRequired ? NotRequired
                    : d.DocumentaryEvidenceRef == null || d.DocumentaryEvidenceRef == "" ? RequiredMissing : Supplied,
                EvidenceDocumentType = d.EvidenceDocumentType, EvidenceReference = d.DocumentaryEvidenceRef
            };
        var output = from entry in PostedOutputDocuments(db, tenant, entity)
            let i = entry.Invoice
            where i.InvoiceDate >= start && i.InvoiceDate <= end
            let requiresEvidence = i.RequiresTaxEvidenceSnapshot || (i.DocumentType == InvoiceDocumentTypes.CreditNote
                && db.CustomerInvoices.Any(original => original.TenantId == i.TenantId
                    && original.LegalEntityId == i.LegalEntityId && original.InvoiceId == i.OriginalInvoiceId
                    && original.TaxAmount > 0m))
            select new TaxRegisterRow
            {
                RowId = i.InvoiceId, Register = PpnOutput, TaxDate = i.InvoiceDate, SourceType = i.DocumentType,
                SourceId = i.InvoiceId, SourceNumber = i.InvoiceNumber, SourceLineId = null, OriginalSourceId = i.OriginalInvoiceId,
                ReturnId = null, JournalId = i.GlJournalId, TaxVersionId = i.TaxCodeId, TaxCode = i.TaxCodeSnapshot,
                Treatment = i.TaxTreatmentClassSnapshot, Currency = i.CurrencyCode,
                BaseAmount = i.DocumentType == InvoiceDocumentTypes.CreditNote ? -entry.TaxableBase : entry.TaxableBase,
                TaxAmount = i.DocumentType == InvoiceDocumentTypes.CreditNote ? -i.TaxAmount : i.TaxAmount,
                EvidenceStatus = !requiresEvidence ? NotRequired
                    : i.TaxEvidenceReference == null || i.TaxEvidenceReference == "" ? RequiredMissing : Supplied,
                EvidenceDocumentType = i.TaxEvidenceDocumentTypeSnapshot, EvidenceReference = i.TaxEvidenceReference
            };

        var rows = register switch
        {
            PpnInput => bills.Concat(credits),
            PpnOutput => output,
            PphWithholding => bills,
            _ => bills.Concat(credits).Concat(output)
        };
        return rows.OrderBy(r => r.TaxDate).ThenBy(r => r.Register).ThenBy(r => r.SourceType).ThenBy(r => r.RowId);
    }

    public static string Exact(decimal amount) => amount.ToString(CultureInfo.InvariantCulture);

    public const string CsvHeader = "Register,TaxDate,SourceType,SourceId,SourceNumber,SourceLineId,OriginalSourceId,ReturnId,JournalId,TaxVersionId,TaxCode,Treatment,Currency,BaseAmount,TaxAmount,EvidenceStatus,EvidenceDocumentType,EvidenceReference";

    public static string ToCsv(TaxRegisterRow row) => string.Join(',',
        Cell(row.Register), row.TaxDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Cell(row.SourceType),
        row.SourceId.ToString("D"), Cell(row.SourceNumber), row.SourceLineId?.ToString("D"), row.OriginalSourceId?.ToString("D"),
        row.ReturnId?.ToString("D"), row.JournalId?.ToString("D"), row.TaxVersionId?.ToString("D"), Cell(row.TaxCode),
        Cell(row.Treatment), Cell(row.Currency), Exact(row.BaseAmount), Exact(row.TaxAmount),
        Cell(row.EvidenceStatus), Cell(row.EvidenceDocumentType), Cell(row.EvidenceReference));

    private static string Cell(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";
        var clean = value.AsSpan().TrimStart();
        var unsafePrefix = value[0] is '\t' or '\r' or '\n' || (!clean.IsEmpty && clean[0] is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠');
        return "\"" + (unsafePrefix ? "'" : "") + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
}
