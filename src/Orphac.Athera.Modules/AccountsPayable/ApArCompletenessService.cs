using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Sales;

namespace Orphac.Athera.Modules.AccountsPayable;

/// <summary>
/// S24 AP &amp; AR completeness coordinator (OD-03, OD-05, OD-08, OD-09):
/// non-PO expense bills with rounding up to Rp 1,000, supplier &amp; customer advances on control accounts,
/// post-payment supplier refund receivables, AR write-offs, and customer credit-limit exposure.
/// </summary>
public static class ApArCompletenessService
{
    public sealed record ServiceError(int Status, string Code, string Message);

    public sealed record CustomerCreditExposure(
        Guid PartnerId,
        decimal? CreditLimitIdr,
        decimal OpenReceivablesIdr,
        decimal OpenSalesOrdersIdr,
        decimal TotalExposureIdr,
        bool ExceedsLimit);

    private static async Task<(Guid? AccountId, ServiceError? Error)> RequireMappedAccountAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, string purpose, CancellationToken ct)
    {
        var accId = await db.AccountMappings.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LegalEntityId == entityId && m.PurposeCode == purpose)
            .Select(m => (Guid?)m.AccountId)
            .SingleOrDefaultAsync(ct);
        return accId.HasValue
            ? (accId.Value, null)
            : (null, new ServiceError(409, "gl_mapping_missing", $"GL account mapping '{purpose}' is not configured for this legal entity."));
    }

    public static async Task<(SupplierBill? Bill, ServiceError? Error)> CreateNonPoExpenseBillAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid supplierPartnerId, string supplierInvoiceNumber,
        DateOnly invoiceDate, DateOnly dueDate, Guid expenseAccountId, Guid departmentId, Guid? branchId, Guid? projectId,
        Guid evidenceDocumentId, decimal expenseSubtotal, decimal headerRoundingAmount, string? notes, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct,
        string? currencyCode = null)
    {
        var supplier = await db.Partners.AsNoTracking().SingleOrDefaultAsync(p => p.TenantId == tenantId && p.PartnerId == supplierPartnerId, ct);
        if (supplier is null) return (null, new ServiceError(404, "supplier_not_found", "Supplier not found."));

        var entityFunc = await db.LegalEntities.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId)
            .Select(e => e.FunctionalCurrencyCode)
            .SingleOrDefaultAsync(ct) ?? "IDR";
        var effectiveCcy = string.IsNullOrWhiteSpace(currencyCode) ? entityFunc : currencyCode.Trim().ToUpperInvariant();
        if (!await CurrencyService.IsCurrencyActiveAsync(db, tenantId, effectiveCcy, entityFunc, ct))
            return (null, new ServiceError(400, "currency_not_active", $"Currency '{effectiveCcy}' is not configured or inactive."));

        decimal rate = 1m;
        if (!string.Equals(effectiveCcy, entityFunc, StringComparison.Ordinal))
        {
            var (resRate, rateErr) = await CurrencyService.ResolveApprovedRateAsync(db, tenantId, effectiveCcy, entityFunc, ExchangeRateTypes.Accounting, invoiceDate, ct);
            if (rateErr is not null || resRate is null)
                return (null, new ServiceError(rateErr?.Status ?? 409, rateErr?.Code ?? "fx_rate_not_found", rateErr?.Message ?? "Approved ACCOUNTING exchange rate missing."));
            rate = resRate.Rate;
        }

        var expAcc = await db.GlAccounts.AsNoTracking().SingleOrDefaultAsync(
            a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == expenseAccountId, ct);
        if (expAcc is null || expAcc.AccountType != GlAccountTypes.Expense || !expAcc.AllowPosting || expAcc.Status != MasterStatuses.Active)
            return (null, new ServiceError(400, "invalid_expense_account", "Non-PO expense bill requires an active postable Expense GL account."));

        var docExists = await db.BusinessDocuments.AsNoTracking().AnyAsync(
            d => d.TenantId == tenantId && d.LegalEntityId == entityId && d.DocumentId == evidenceDocumentId, ct);
        if (!docExists) return (null, new ServiceError(404, "evidence_document_not_found", "Attached evidence document was not found (OD-08)."));

        var deptExists = await db.DimensionValues.AsNoTracking().AnyAsync(
            d => d.TenantId == tenantId && d.DimensionValueId == departmentId && d.DimensionType == DimensionTypes.Department && d.Status == MasterStatuses.Active, ct);
        if (!deptExists) return (null, new ServiceError(400, "invalid_department", "Active Department dimension is required on non-PO expense bills (OD-08)."));

        SupplierBill bill;
        try
        {
            var draftCode = $"EXP-{nowUtc:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            bill = SupplierBill.CreateNonPoExpense(Guid.NewGuid(), tenantId, entityId, draftCode, supplier,
                supplierInvoiceNumber, invoiceDate, dueDate, expenseAccountId, departmentId, branchId, projectId,
                evidenceDocumentId, expenseSubtotal, headerRoundingAmount, notes, actorUserId, nowUtc, effectiveCcy, rate);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            var code = ex.Message.Contains("rounding_exceeds_policy_limit", StringComparison.Ordinal) ? "rounding_exceeds_policy_limit" : "non_po_bill_invalid";
            return (null, new ServiceError(400, code, ex.Message));
        }

        db.SupplierBills.Add(bill);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actorUserId,
            "AP_NON_PO_EXPENSE_SUBMITTED", "SUPPLIER_BILL", bill.SupplierBillId.ToString("D"),
            $"Submitted non-PO expense bill {bill.DraftCode} ({bill.ComputedGrossTotal:N2} {bill.CurrencyCode})",
            JsonSerializer.Serialize(new { bill.SupplierBillId, bill.SupplierInvoiceNumber, bill.CurrencyCode, bill.ExchangeRate, bill.LinesNetSubtotal, bill.HeaderRoundingAmount, bill.EvidenceDocumentId }), nowUtc));
        await db.SaveChangesAsync(ct);
        return (bill, null);
    }

    public static async Task<(SupplierBill? Bill, PayableItem? Payable, ServiceError? Error)> ApproveAndPostNonPoExpenseBillAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid billId, DateOnly postingDate, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var bill = await db.SupplierBills.SingleOrDefaultAsync(b => b.TenantId == tenantId && b.LegalEntityId == entityId && b.SupplierBillId == billId, ct);
        if (bill is null) return (null, null, new ServiceError(404, "bill_not_found", "Supplier bill was not found."));
        if (bill.BillType != SupplierBillTypes.NonPoExpense) return (null, null, new ServiceError(409, "bill_not_non_po_expense", "Bill is not a non-PO expense bill."));
        if (bill.Status == SupplierBillStatuses.Posted)
        {
            var existingPayable = await db.PayableItems.AsNoTracking().SingleAsync(p => p.SupplierBillId == bill.SupplierBillId, ct);
            return (bill, existingPayable, null);
        }
        if (actorUserId == bill.CreatedByUserId || actorUserId == bill.SubmittedByUserId)
            return (null, null, new ServiceError(403, "four_eyes_violation", "Approver must differ from preparer (OD-02/OD-08)."));

        var (apAcc, apErr) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.ApTradeControl, ct);
        if (apErr is not null) return (null, null, apErr);

        var entityFunc = await db.LegalEntities.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId)
            .Select(e => e.FunctionalCurrencyCode)
            .SingleOrDefaultAsync(ct) ?? "IDR";
        var isFx = !string.Equals(bill.CurrencyCode, entityFunc, StringComparison.Ordinal);
        var rate = isFx ? bill.ExchangeRate : 1m;
        var expFunc = isFx ? FxConversion.ConvertToFunctional(bill.LinesNetSubtotal, rate, 2) : bill.LinesNetSubtotal;
        var roundFunc = isFx ? FxConversion.ConvertToFunctional(bill.HeaderRoundingAmount, rate, 2) : bill.HeaderRoundingAmount;
        var grossFunc = decimal.Round(expFunc + roundFunc, 2, MidpointRounding.AwayFromZero);
        bill.SetExchangeRates(rate, null, grossFunc);

        var lines = new List<GlJournalLineInput>
        {
            new(bill.ExpenseAccountId!.Value, $"Non-PO Expense {bill.SupplierInvoiceNumber}", expFunc, 0m,
                PartnerId: bill.SupplierPartnerId, DepartmentId: bill.DepartmentId, BranchId: bill.BranchId, ProjectId: bill.ProjectId,
                TransactionCurrencyCode: isFx ? bill.CurrencyCode : null, ExchangeRate: isFx ? rate : null,
                TransactionDebitAmount: isFx ? bill.LinesNetSubtotal : null, TransactionCreditAmount: isFx ? 0m : null)
        };

        if (roundFunc != 0m)
        {
            var (roundAcc, rErr) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.InvoiceRounding, ct);
            if (rErr is not null) return (null, null, rErr);
            lines.Add(roundFunc > 0m
                ? new(roundAcc!.Value, $"Header rounding {bill.SupplierInvoiceNumber}", roundFunc, 0m, PartnerId: bill.SupplierPartnerId, DepartmentId: bill.DepartmentId)
                : new(roundAcc!.Value, $"Header rounding {bill.SupplierInvoiceNumber}", 0m, -roundFunc, PartnerId: bill.SupplierPartnerId, DepartmentId: bill.DepartmentId));
        }

        lines.Add(new(apAcc!.Value, $"AP {bill.SupplierInvoiceNumber}", 0m, grossFunc, PartnerId: bill.SupplierPartnerId,
            TransactionCurrencyCode: isFx ? bill.CurrencyCode : null, ExchangeRate: isFx ? rate : null,
            TransactionDebitAmount: isFx ? 0m : null, TransactionCreditAmount: isFx ? bill.ComputedGrossTotal : null));

        var idempKey = $"ap:nonpo:{bill.SupplierBillId:D}";
        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, entityFunc, postingDate, bill.CurrencyCode, $"Non-PO Expense {bill.SupplierInvoiceNumber}",
            "ACCOUNTS_PAYABLE", "NON_PO_EXPENSE_BILL", bill.SupplierBillId.ToString("D"), idempKey, lines, actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        var billNo = $"BILL-EXP-{postingDate.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        bill.ApproveAndMarkNonPoPosted(billNo, idempKey, jrn.Journal.JournalId, actorUserId, nowUtc);
        var payable = PayableItem.Create(Guid.NewGuid(), tenantId, entityId, $"AP-EXP-{postingDate.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            bill, jrn.Journal.JournalId, postingDate, actorUserId, nowUtc);
        db.PayableItems.Add(payable);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actorUserId,
            "AP_NON_PO_EXPENSE_POSTED", "SUPPLIER_BILL", bill.SupplierBillId.ToString("D"),
            $"Approved and posted non-PO bill {billNo} -> {jrn.Journal.JournalNumber}",
            JsonSerializer.Serialize(new { bill.SupplierBillId, billNo, jrn.Journal.JournalId, payable.PayableItemId, bill.HeaderRoundingAmount }), nowUtc));
        await db.SaveChangesAsync(ct);
        return (bill, payable, null);
    }

    public static async Task<(SupplierAdvance? Advance, ServiceError? Error)> CreateSupplierAdvanceAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid supplierPartnerId, DateOnly date, string reference, decimal amount, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (!await db.Partners.AsNoTracking().AnyAsync(p => p.TenantId == tenantId && p.PartnerId == supplierPartnerId, ct))
            return (null, new ServiceError(404, "supplier_not_found", "Supplier not found."));
        try
        {
            var adv = SupplierAdvance.CreateSubmitted(Guid.NewGuid(), tenantId, entityId,
                $"SADV-{date.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}", supplierPartnerId, date, reference, amount, actorUserId, nowUtc);
            db.SupplierAdvances.Add(adv);
            await db.SaveChangesAsync(ct);
            return (adv, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "supplier_advance_invalid", ex.Message)); }
    }

    public static async Task<(SupplierAdvance? Advance, ServiceError? Error)> ApproveSupplierAdvanceAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid advanceId, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var adv = await db.SupplierAdvances.SingleOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AdvanceId == advanceId, ct);
        if (adv is null) return (null, new ServiceError(404, "supplier_advance_not_found", "Supplier advance not found."));
        if (adv.Status != AdvanceStatuses.Submitted) return (adv, null);
        if (actorUserId == adv.PreparedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Approver must differ from preparer."));

        var (advAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.SupplierAdvances, ct);
        if (e1 is not null) return (null, e1);
        var (bankAcc, e2) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.BankMainOperating, ct);
        if (e2 is not null) return (null, e2);

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", adv.AdvanceDate, "IDR", $"Supplier Advance {adv.AdvanceNumber} ({adv.Reference})",
            "ACCOUNTS_PAYABLE", "SUPPLIER_ADVANCE", adv.AdvanceId.ToString("D"), $"ap:adv:{adv.AdvanceId:D}",
            [
                new(advAcc!.Value, $"Supplier Advance {adv.AdvanceNumber}", adv.OriginalAmount, 0m, PartnerId: adv.SupplierPartnerId),
                new(bankAcc!.Value, $"Cash Out {adv.AdvanceNumber}", 0m, adv.OriginalAmount, PartnerId: adv.SupplierPartnerId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        adv.Approve(actorUserId, jrn.Journal.JournalId, nowUtc);
        await db.SaveChangesAsync(ct);
        return (adv, null);
    }

    public static async Task<(SupplierAdvance? Advance, ServiceError? Error)> ApplySupplierAdvanceAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid advanceId, Guid payableItemId, decimal amount, DateOnly postingDate, string reference, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var adv = await db.SupplierAdvances.SingleOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AdvanceId == advanceId, ct);
        if (adv is null) return (null, new ServiceError(404, "supplier_advance_not_found", "Supplier advance not found."));
        var payable = await db.PayableItems.SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PayableItemId == payableItemId, ct);
        if (payable is null) return (null, new ServiceError(404, "payable_not_found", "Payable item not found."));
        if (payable.SupplierPartnerId != adv.SupplierPartnerId) return (null, new ServiceError(400, "supplier_mismatch", "Advance and payable belong to different suppliers."));

        var (advAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.SupplierAdvances, ct);
        if (e1 is not null) return (null, e1);
        var (apAcc, e2) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.ApTradeControl, ct);
        if (e2 is not null) return (null, e2);

        var appId = Guid.NewGuid();
        try
        {
            adv.Apply(amount, nowUtc);
            payable.ApplyPaymentSettlement(amount, nowUtc);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return (null, new ServiceError(409, "advance_apply_failed", ex.Message));
        }

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", postingDate, "IDR", $"Apply Supplier Advance {adv.AdvanceNumber} to {payable.PayableNumber}",
            "ACCOUNTS_PAYABLE", "SUPPLIER_ADVANCE_APPLICATION", appId.ToString("D"), $"ap:adv-apply:{appId:D}",
            [
                new(apAcc!.Value, $"Settle AP {payable.PayableNumber}", amount, 0m, PartnerId: adv.SupplierPartnerId),
                new(advAcc!.Value, $"Apply Advance {adv.AdvanceNumber}", 0m, amount, PartnerId: adv.SupplierPartnerId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        db.SupplierAdvanceApplications.Add(SupplierAdvanceApplication.Create(appId, tenantId, entityId, adv.AdvanceId, "APPLY",
            payable.PayableItemId, amount, postingDate, reference, jrn.Journal.JournalId, actorUserId, nowUtc));
        await db.SaveChangesAsync(ct);
        return (adv, null);
    }

    public static async Task<(SupplierAdvance? Advance, ServiceError? Error)> RefundSupplierAdvanceAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid advanceId, decimal amount, DateOnly postingDate, string reference, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var adv = await db.SupplierAdvances.SingleOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AdvanceId == advanceId, ct);
        if (adv is null) return (null, new ServiceError(404, "supplier_advance_not_found", "Supplier advance not found."));
        if (actorUserId == adv.PreparedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Independent approver required for advance refund."));

        var (advAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.SupplierAdvances, ct);
        if (e1 is not null) return (null, e1);
        var (bankAcc, e2) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.BankMainOperating, ct);
        if (e2 is not null) return (null, e2);

        var appId = Guid.NewGuid();
        try { adv.Refund(amount, nowUtc); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return (null, new ServiceError(409, "advance_refund_failed", ex.Message)); }

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", postingDate, "IDR", $"Refund Supplier Advance {adv.AdvanceNumber} ({reference})",
            "ACCOUNTS_PAYABLE", "SUPPLIER_ADVANCE_REFUND", appId.ToString("D"), $"ap:adv-refund:{appId:D}",
            [
                new(bankAcc!.Value, $"Refund received {adv.AdvanceNumber}", amount, 0m, PartnerId: adv.SupplierPartnerId),
                new(advAcc!.Value, $"Clear Advance {adv.AdvanceNumber}", 0m, amount, PartnerId: adv.SupplierPartnerId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        db.SupplierAdvanceApplications.Add(SupplierAdvanceApplication.Create(appId, tenantId, entityId, adv.AdvanceId, "REFUND",
            null, amount, postingDate, reference, jrn.Journal.JournalId, actorUserId, nowUtc));
        await db.SaveChangesAsync(ct);
        return (adv, null);
    }

    public static async Task<(SupplierRefundReceivable? Refund, ServiceError? Error)> CreateSupplierRefundReceivableAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid payableItemId, Guid creditAccountId, Guid? departmentId, decimal amount, DateOnly requestDate, string reason, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var payable = await db.PayableItems.AsNoTracking().SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PayableItemId == payableItemId, ct);
        if (payable is null) return (null, new ServiceError(404, "payable_not_found", "Payable item not found."));
        if (payable.PaidAmount <= 0m) return (null, new ServiceError(409, "payable_not_paid", "Supplier refund receivable is for paid payables (OD-05)."));
        if (amount <= 0m || amount > payable.PaidAmount) return (null, new ServiceError(400, "refund_exceeds_paid", $"Refund amount must not exceed paid amount ({payable.PaidAmount:F2})."));

        try
        {
            var rec = SupplierRefundReceivable.CreateSubmitted(Guid.NewGuid(), tenantId, entityId,
                $"SRFD-{requestDate.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}", payable.PayableItemId,
                payable.SupplierPartnerId, creditAccountId, departmentId, amount, requestDate, reason, actorUserId, nowUtc);
            db.SupplierRefundReceivables.Add(rec);
            await db.SaveChangesAsync(ct);
            return (rec, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "refund_receivable_invalid", ex.Message)); }
    }

    public static async Task<(SupplierRefundReceivable? Refund, ServiceError? Error)> ApproveSupplierRefundReceivableAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid refundId, DateOnly postingDate, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var rec = await db.SupplierRefundReceivables.SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.RefundReceivableId == refundId, ct);
        if (rec is null) return (null, new ServiceError(404, "refund_receivable_not_found", "Supplier refund receivable not found."));
        if (rec.Status != RefundReceivableStatuses.Submitted) return (rec, null);
        if (actorUserId == rec.PreparedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Approver must differ from preparer."));

        var (advAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.SupplierAdvances, ct);
        if (e1 is not null) return (null, e1);

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", postingDate, "IDR", $"Supplier Refund Receivable {rec.ReferenceNumber}: {rec.Reason}",
            "ACCOUNTS_PAYABLE", "SUPPLIER_REFUND_RECEIVABLE", rec.RefundReceivableId.ToString("D"), $"ap:refund-rec:{rec.RefundReceivableId:D}",
            [
                new(advAcc!.Value, $"Refund receivable {rec.ReferenceNumber}", rec.Amount, 0m, PartnerId: rec.SupplierPartnerId),
                new(rec.CreditAccountId, $"Return/credit offset {rec.ReferenceNumber}", 0m, rec.Amount, PartnerId: rec.SupplierPartnerId, DepartmentId: rec.DepartmentId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        rec.Approve(actorUserId, jrn.Journal.JournalId, nowUtc);
        await db.SaveChangesAsync(ct);
        return (rec, null);
    }

    public static async Task<(SupplierRefundReceivable? Refund, ServiceError? Error)> SettleSupplierRefundReceivableAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid refundId, DateOnly postingDate, string bankReference, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var rec = await db.SupplierRefundReceivables.SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.RefundReceivableId == refundId, ct);
        if (rec is null) return (null, new ServiceError(404, "refund_receivable_not_found", "Supplier refund receivable not found."));
        if (rec.Status == RefundReceivableStatuses.Settled) return (rec, null);
        if (rec.Status != RefundReceivableStatuses.Open) return (null, new ServiceError(409, "refund_receivable_not_open", "Refund receivable must be OPEN to settle."));

        var (advAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.SupplierAdvances, ct);
        if (e1 is not null) return (null, e1);
        var (bankAcc, e2) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.BankMainOperating, ct);
        if (e2 is not null) return (null, e2);

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", postingDate, "IDR", $"Settle Supplier Refund {rec.ReferenceNumber} ({bankReference})",
            "ACCOUNTS_PAYABLE", "SUPPLIER_REFUND_SETTLEMENT", rec.RefundReceivableId.ToString("D"), $"ap:refund-settle:{rec.RefundReceivableId:D}",
            [
                new(bankAcc!.Value, $"Supplier refund received {bankReference}", rec.Amount, 0m, PartnerId: rec.SupplierPartnerId),
                new(advAcc!.Value, $"Clear refund receivable {rec.ReferenceNumber}", 0m, rec.Amount, PartnerId: rec.SupplierPartnerId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        rec.Settle(bankReference, jrn.Journal.JournalId, nowUtc);
        await db.SaveChangesAsync(ct);
        return (rec, null);
    }

    public static async Task<(CustomerAdvance? Advance, ServiceError? Error)> CreateCustomerAdvanceAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid customerPartnerId, DateOnly date, string reference, decimal amount, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (!await db.Partners.AsNoTracking().AnyAsync(p => p.TenantId == tenantId && p.PartnerId == customerPartnerId, ct))
            return (null, new ServiceError(404, "customer_not_found", "Customer not found."));
        try
        {
            var adv = CustomerAdvance.CreateSubmitted(Guid.NewGuid(), tenantId, entityId,
                $"CADV-{date.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}", customerPartnerId, date, reference, amount, actorUserId, nowUtc);
            db.CustomerAdvances.Add(adv);
            await db.SaveChangesAsync(ct);
            return (adv, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "customer_advance_invalid", ex.Message)); }
    }

    public static async Task<(CustomerAdvance? Advance, ServiceError? Error)> ApproveCustomerAdvanceAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid advanceId, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var adv = await db.CustomerAdvances.SingleOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AdvanceId == advanceId, ct);
        if (adv is null) return (null, new ServiceError(404, "customer_advance_not_found", "Customer advance not found."));
        if (adv.Status != AdvanceStatuses.Submitted) return (adv, null);
        if (actorUserId == adv.PreparedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Approver must differ from preparer."));

        var (advAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.CustomerAdvances, ct);
        if (e1 is not null) return (null, e1);
        var (bankAcc, e2) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.BankMainOperating, ct);
        if (e2 is not null) return (null, e2);

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", adv.AdvanceDate, "IDR", $"Customer Advance {adv.AdvanceNumber} ({adv.Reference})",
            "RECEIVABLES", "CUSTOMER_ADVANCE", adv.AdvanceId.ToString("D"), $"ar:adv:{adv.AdvanceId:D}",
            [
                new(bankAcc!.Value, $"Customer deposit {adv.AdvanceNumber}", adv.OriginalAmount, 0m, PartnerId: adv.CustomerPartnerId),
                new(advAcc!.Value, $"Customer Advances {adv.AdvanceNumber}", 0m, adv.OriginalAmount, PartnerId: adv.CustomerPartnerId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        adv.Approve(actorUserId, jrn.Journal.JournalId, nowUtc);
        await db.SaveChangesAsync(ct);
        return (adv, null);
    }

    public static async Task<(CustomerAdvance? Advance, ServiceError? Error)> ApplyCustomerAdvanceAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid advanceId, Guid receivableId, decimal amount, DateOnly postingDate, string reference, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var adv = await db.CustomerAdvances.SingleOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AdvanceId == advanceId, ct);
        if (adv is null) return (null, new ServiceError(404, "customer_advance_not_found", "Customer advance not found."));
        var rec = await db.CustomerReceivables.SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.ReceivableId == receivableId, ct);
        if (rec is null) return (null, new ServiceError(404, "receivable_not_found", "Customer receivable not found."));
        if (rec.CustomerPartnerId != adv.CustomerPartnerId) return (null, new ServiceError(400, "customer_mismatch", "Advance and receivable belong to different customers."));

        var (advAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.CustomerAdvances, ct);
        if (e1 is not null) return (null, e1);
        var (arAcc, e2) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.ArTradeControl, ct);
        if (e2 is not null) return (null, e2);

        var appId = Guid.NewGuid();
        try
        {
            adv.Apply(amount, nowUtc);
            rec.ApplyReceipt(amount, nowUtc);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return (null, new ServiceError(409, "customer_advance_apply_failed", ex.Message));
        }

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", postingDate, "IDR", $"Apply Customer Advance {adv.AdvanceNumber} to {rec.ReceivableNumber}",
            "RECEIVABLES", "CUSTOMER_ADVANCE_APPLICATION", appId.ToString("D"), $"ar:adv-apply:{appId:D}",
            [
                new(advAcc!.Value, $"Apply Customer Advance {adv.AdvanceNumber}", amount, 0m, PartnerId: adv.CustomerPartnerId),
                new(arAcc!.Value, $"Settle AR {rec.ReceivableNumber}", 0m, amount, PartnerId: adv.CustomerPartnerId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        db.CustomerAdvanceApplications.Add(CustomerAdvanceApplication.Create(appId, tenantId, entityId, adv.AdvanceId, "APPLY",
            rec.ReceivableId, amount, postingDate, reference, jrn.Journal.JournalId, actorUserId, nowUtc));
        await db.SaveChangesAsync(ct);
        return (adv, null);
    }

    public static async Task<(CustomerAdvance? Advance, ServiceError? Error)> RefundCustomerAdvanceAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid advanceId, decimal amount, DateOnly postingDate, string bankReference, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var adv = await db.CustomerAdvances.SingleOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AdvanceId == advanceId, ct);
        if (adv is null) return (null, new ServiceError(404, "customer_advance_not_found", "Customer advance not found."));
        if (actorUserId == adv.PreparedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Independent approver required for customer refund."));

        var (advAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.CustomerAdvances, ct);
        if (e1 is not null) return (null, e1);
        var (bankAcc, e2) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.BankMainOperating, ct);
        if (e2 is not null) return (null, e2);

        var appId = Guid.NewGuid();
        try { adv.Refund(amount, nowUtc); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return (null, new ServiceError(409, "customer_advance_refund_failed", ex.Message)); }

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", postingDate, "IDR", $"Refund Customer Advance {adv.AdvanceNumber} ({bankReference})",
            "RECEIVABLES", "CUSTOMER_ADVANCE_REFUND", appId.ToString("D"), $"ar:adv-refund:{appId:D}",
            [
                new(advAcc!.Value, $"Refund Customer Advance {adv.AdvanceNumber}", amount, 0m, PartnerId: adv.CustomerPartnerId),
                new(bankAcc!.Value, $"Customer refund paid {bankReference}", 0m, amount, PartnerId: adv.CustomerPartnerId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        db.CustomerAdvanceApplications.Add(CustomerAdvanceApplication.Create(appId, tenantId, entityId, adv.AdvanceId, "REFUND",
            null, amount, postingDate, bankReference, jrn.Journal.JournalId, actorUserId, nowUtc));
        await db.SaveChangesAsync(ct);
        return (adv, null);
    }

    public static async Task<(ReceivableWriteOff? WriteOff, ServiceError? Error)> CreateReceivableWriteOffAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid receivableId, Guid expenseAccountId, Guid? departmentId, decimal amount, DateOnly postingDate, string reason, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var rec = await db.CustomerReceivables.AsNoTracking().SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.ReceivableId == receivableId, ct);
        if (rec is null) return (null, new ServiceError(404, "receivable_not_found", "Customer receivable not found."));
        if (amount <= 0m || amount > rec.OpenAmount) return (null, new ServiceError(400, "writeoff_exceeds_open", $"Write-off amount must not exceed open AR ({rec.OpenAmount:F2})."));

        var expAcc = await db.GlAccounts.AsNoTracking().SingleOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == expenseAccountId, ct);
        if (expAcc is null || expAcc.AccountType != GlAccountTypes.Expense || !expAcc.AllowPosting)
            return (null, new ServiceError(400, "invalid_expense_account", "Write-off requires a postable Expense GL account."));

        try
        {
            var wo = ReceivableWriteOff.CreateSubmitted(Guid.NewGuid(), tenantId, entityId,
                $"ARWO-{postingDate.Year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}", rec.ReceivableId,
                rec.CustomerPartnerId, expenseAccountId, departmentId, amount, postingDate, reason, actorUserId, nowUtc);
            db.ReceivableWriteOffs.Add(wo);
            await db.SaveChangesAsync(ct);
            return (wo, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "writeoff_invalid", ex.Message)); }
    }

    public static async Task<(ReceivableWriteOff? WriteOff, ServiceError? Error)> ApproveReceivableWriteOffAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid writeOffId, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var wo = await db.ReceivableWriteOffs.SingleOrDefaultAsync(w => w.TenantId == tenantId && w.LegalEntityId == entityId && w.WriteOffId == writeOffId, ct);
        if (wo is null) return (null, new ServiceError(404, "writeoff_not_found", "Write-off request not found."));
        if (wo.Status == WriteOffStatuses.Posted) return (wo, null);
        if (actorUserId == wo.PreparedByUserId) return (null, new ServiceError(403, "four_eyes_violation", "Approver must differ from preparer."));

        var rec = await db.CustomerReceivables.SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.ReceivableId == wo.ReceivableId, ct);
        if (rec is null) return (null, new ServiceError(404, "receivable_not_found", "Customer receivable not found."));
        var (arAcc, e1) = await RequireMappedAccountAsync(db, tenantId, entityId, GlMappingPurposes.ArTradeControl, ct);
        if (e1 is not null) return (null, e1);

        try { rec.ApplyCredit(wo.Amount, nowUtc); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return (null, new ServiceError(409, "writeoff_apply_failed", ex.Message)); }

        var jrn = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
            tenantId, entityId, "IDR", wo.PostingDate, "IDR", $"AR Write-off {wo.WriteOffNumber}: {wo.Reason}",
            "RECEIVABLES", "RECEIVABLE_WRITE_OFF", wo.WriteOffId.ToString("D"), $"ar:writeoff:{wo.WriteOffId:D}",
            [
                new(wo.ExpenseAccountId, $"Bad debt write-off {wo.WriteOffNumber}", wo.Amount, 0m, PartnerId: wo.CustomerPartnerId, DepartmentId: wo.DepartmentId),
                new(arAcc!.Value, $"Write-off AR {rec.ReceivableNumber}", 0m, wo.Amount, PartnerId: wo.CustomerPartnerId)
            ], actorUserId, nowUtc), ct);
        if (!jrn.Succeeded || jrn.Journal is null) return (null, new ServiceError(jrn.FailureHttpStatus, jrn.ErrorCode!, jrn.ErrorDetail!));

        wo.Approve(actorUserId, jrn.Journal.JournalId, nowUtc);
        await db.SaveChangesAsync(ct);
        return (wo, null);
    }

    public static async Task<CustomerCreditExposure> ComputeCustomerCreditExposureAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid partnerId, CancellationToken ct)
    {
        var limit = await db.PartnerEntityProfiles.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PartnerId == partnerId)
            .Select(p => p.CreditLimitIdr)
            .SingleOrDefaultAsync(ct);
        var openAr = await db.CustomerReceivables.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.CustomerPartnerId == partnerId && r.OpenAmount > 0m)
            .SumAsync(r => (decimal?)r.OpenAmount, ct) ?? 0m;
        var openSo = await (
            from so in db.SalesOrders.AsNoTracking()
            join rev in db.SalesOrderRevisions.AsNoTracking()
                on new { so.TenantId, so.LegalEntityId, RevisionId = so.CurrentApprovedRevisionId }
                equals new { rev.TenantId, rev.LegalEntityId, RevisionId = (Guid?)rev.RevisionId }
            where so.TenantId == tenantId && so.LegalEntityId == entityId && so.CustomerPartnerId == partnerId
                && so.Status == SalesOrderStatuses.Approved
            select (decimal?)rev.GrandTotalAmount).SumAsync(ct) ?? 0m;
        var total = decimal.Round(openAr + openSo, 2, MidpointRounding.AwayFromZero);
        return new CustomerCreditExposure(partnerId, limit, decimal.Round(openAr, 2), decimal.Round(openSo, 2), total, limit.HasValue && total > limit.Value);
    }
}
