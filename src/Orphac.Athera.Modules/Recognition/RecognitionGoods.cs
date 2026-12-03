using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Persistence;
using System.Globalization;

namespace Orphac.Athera.Modules.Recognition;

public sealed partial class RecognitionService
{
    private sealed record GoodsCandidate(Guid ShipmentLineId, Guid CustomerId, DateOnly DispatchDate, string Currency,
        decimal OpenQuantity, decimal TransactionAmount);
    private sealed record InvoiceLineRow(CustomerInvoice Invoice, CustomerInvoiceLine Line);

    public static Task<bool> HasPendingAsync(AtheraDbContext db, FinancialPeriod period, CancellationToken ct) =>
        new RecognitionService(db, period.TenantId, period.LegalEntityId, Guid.Empty, default).HasPendingAsync(period, ct);

    private async Task<bool> HasPendingAsync(FinancialPeriod period, CancellationToken ct) =>
        period.PeriodNumber <= 12 && ((await GoodsCandidatesAsync(period.EndDate, ct)).Count != 0 ||
            (await SchedulePlansAsync(period, false, ct)).Count != 0);

    private async Task<List<GoodsCandidate>> GoodsCandidatesAsync(DateOnly through, CancellationToken ct)
    {
        var open = await PeriodCloseChecklistService.DispatchedUninvoicedAsync(db, tenant, entity, through, ct);
        if (open.Count == 0) return [];
        var ids = open.Select(x => x.ShipmentLineId).ToArray();
        var openById = open.ToDictionary(x => x.ShipmentLineId, x => x.UninvoicedQuantity);
        var goods = await (
            from line in db.SalesShipmentLines.AsNoTracking()
            join shipment in db.SalesShipments.AsNoTracking()
                on new { line.TenantId, line.LegalEntityId, line.ShipmentId } equals new { shipment.TenantId, shipment.LegalEntityId, shipment.ShipmentId }
            join orderLine in db.SalesOrderLines.AsNoTracking()
                on new { line.TenantId, line.LegalEntityId, line.SoLineId } equals new { orderLine.TenantId, orderLine.LegalEntityId, orderLine.SoLineId }
            join order in db.SalesOrders.AsNoTracking()
                on new { shipment.TenantId, shipment.LegalEntityId, shipment.SalesOrderId } equals new { order.TenantId, order.LegalEntityId, order.SalesOrderId }
            where line.TenantId == tenant && line.LegalEntityId == entity && ids.Contains(line.ShipmentLineId) &&
                !Accruals.Any(a => a.ShipmentLineId == line.ShipmentLineId &&
                    Requests.Any(r => r.RequestId == a.RequestId && r.Status == RecognitionStatuses.Posted && r.PostingDate <= through))
            select new { line.ShipmentLineId, shipment.CustomerPartnerId, shipment.DispatchDate, order.CurrencyCode,
                orderLine.UnitPrice, orderLine.UomFactorToBaseSnapshot }).ToListAsync(ct);
        return goods.Select(row =>
        {
            var price = row.UomFactorToBaseSnapshot > 0m
                ? decimal.Round(row.UnitPrice / row.UomFactorToBaseSnapshot, 6, MidpointRounding.AwayFromZero)
                : row.UnitPrice;
            var quantity = openById[row.ShipmentLineId];
            return new GoodsCandidate(row.ShipmentLineId, row.CustomerPartnerId, row.DispatchDate, row.CurrencyCode,
                quantity, RecognitionMath.Round(price * quantity));
        }).Where(x => x.TransactionAmount > 0).OrderBy(x => x.ShipmentLineId).ToList();
    }

    private async Task<RunPlan> BuildRunAsync(FinancialPeriod period, Guid requestId, CancellationToken ct)
    {
        var candidates = await GoodsCandidatesAsync(period.EndDate, ct);
        var releases = await SchedulePlansAsync(period, true, ct);
        var accruals = new List<DispatchAccrual>(candidates.Count);
        if (candidates.Count != 0)
        {
            var priorPeriods = await db.FinancialPeriods.AsNoTracking().Where(x => x.TenantId == tenant && x.LegalEntityId == entity &&
                x.PeriodNumber <= 12 && x.EndDate < period.StartDate && x.Status == FinancialPeriodStatuses.Open)
                .OrderByDescending(x => x.EndDate).Select(x => x.EndDate).ToListAsync(ct);
            var earliestDispatch = candidates.Min(x => x.DispatchDate);
            foreach (var earlier in priorPeriods.Where(x => x >= earliestDispatch))
            {
                if ((await GoodsCandidatesAsync(earlier, ct)).Count != 0)
                    throw Conflict("recognition_dispatch_period_out_of_order", "Complete recognition for the earlier dispatch period first.");
            }

            var unbilled = await MapAsync(GlMappingPurposes.UnbilledReceivable, ct);
            var revenue = await MapAsync(GlMappingPurposes.SalesRevenueDefault, ct);
            var functional = await db.LegalEntities.AsNoTracking().Where(x => x.TenantId == tenant && x.LegalEntityId == entity)
                .Select(x => x.FunctionalCurrencyCode).SingleAsync(ct);
            var rates = new Dictionary<(string Currency, DateOnly Date), decimal>();
            foreach (var candidate in candidates)
            {
                var rate = 1m;
                if (candidate.Currency != functional && !rates.TryGetValue((candidate.Currency, candidate.DispatchDate), out rate))
                {
                    var (quote, error) = await CurrencyService.ResolveApprovedRateAsync(db, tenant, candidate.Currency, functional,
                        ExchangeRateTypes.Accounting, candidate.DispatchDate, ct);
                    rate = quote?.Rate ?? throw Conflict(error?.Code ?? "fx_rate_not_found",
                        error?.Message ?? "An approved accounting rate is required for the dispatch date.");
                    rates.Add((candidate.Currency, candidate.DispatchDate), rate);
                }
                var historical = FxConversion.ConvertToFunctional(candidate.TransactionAmount, rate, 2);
                if (historical == 0m)
                    throw Conflict("recognition_below_functional_precision", "The foreign dispatch amount is below functional currency precision.");
                accruals.Add(new(tenant, entity, Guid.NewGuid(), requestId, candidate.ShipmentLineId, unbilled, revenue,
                    candidate.CustomerId, null, candidate.Currency, rate, candidate.OpenQuantity, candidate.TransactionAmount, historical));
            }
        }
        var hash = Hash(new
        {
            period.PeriodId,
            Goods = accruals.Select(x => new { x.ShipmentLineId, x.UnbilledAccountId, x.RevenueAccountId, x.CustomerId, x.Currency,
                Rate = x.Rate.ToString("F8", CultureInfo.InvariantCulture), Quantity = x.Quantity.ToString("F6", CultureInfo.InvariantCulture),
                Amount = x.FunctionalAmount.ToString("F4", CultureInfo.InvariantCulture),
                Transaction = x.TransactionAmount.ToString("F4", CultureInfo.InvariantCulture) }),
            Schedules = releases.OrderBy(x => x.Schedule.RequestId).Select(x => new
            {
                x.Schedule.RequestId, Amount = x.Amount.ToString("F4", CultureInfo.InvariantCulture)
            })
        });
        return new(accruals, releases, hash);
    }

    private async Task<Guid> PostRunAsync(RecognitionRequest request, RunPlan plan, string functional, CancellationToken ct)
    {
        var lines = plan.Goods.SelectMany(x => AccrualLines(x, functional))
            .Concat(plan.Releases.SelectMany(x => ScheduleLines(x.Source, x.Schedule.ControlAccountId!.Value, x.Schedule.Kind, x.Amount, true)))
            .ToList();
        var journalId = await PostAsync(functional, request.PostingDate, request.Kind, request.RequestId.ToString("D"), lines, ct);
        db.Set<DispatchAccrual>().AddRange(plan.Goods);
        db.Set<ScheduleRelease>().AddRange(plan.Releases.Select(x => new ScheduleRelease(tenant, entity, request.RequestId, x.Schedule.RequestId, x.Amount)));

        if (plan.Goods.Count == 0) return journalId;

        // A later-dated invoice can already be posted while its dispatch period is open.
        var ids = plan.Goods.Select(x => x.ShipmentLineId).ToArray();
        var laterInvoices = await (from line in db.CustomerInvoiceLines.AsNoTracking()
            join invoice in db.CustomerInvoices.AsNoTracking()
                on new { line.TenantId, line.LegalEntityId, line.InvoiceId } equals new { invoice.TenantId, invoice.LegalEntityId, invoice.InvoiceId }
            where line.TenantId == tenant && line.LegalEntityId == entity && ids.Contains(line.ShipmentLineId) &&
                invoice.DocumentType == InvoiceDocumentTypes.Invoice && invoice.Status == CustomerInvoiceStatuses.Posted &&
                invoice.InvoiceDate > request.PostingDate
            orderby invoice.InvoiceDate, invoice.PostedAtUtc, invoice.InvoiceId, line.LineNumber
            select new InvoiceLineRow(invoice, line)).ToListAsync(ct);
        var balances = plan.Goods.ToDictionary(x => x.ShipmentLineId, x => new Outstanding(x, request.PostingDate, x.Quantity, x.TransactionAmount, x.FunctionalAmount));
        foreach (var group in laterInvoices.GroupBy(x => x.Invoice.InvoiceId))
        {
            var invoice = group.First().Invoice;
            var actualRevenue = await InvoiceRevenueAccountAsync(invoice, ct);
            await ClearAsync(invoice, group.Select(x => x.Line).ToArray(), balances, actualRevenue, functional,
                invoice.GlJournalId!.Value, $"catchup:{request.RequestId:N}:{invoice.InvoiceId:N}", ct);
        }
        return journalId;
    }

    private static IReadOnlyList<GlJournalLineInput> AccrualLines(DispatchAccrual accrual, string functional) =>
    [
        CurrencyLine(accrual.UnbilledAccountId, "Dispatched and unbilled", accrual.FunctionalAmount, accrual.TransactionAmount,
            accrual.Currency, accrual.Rate, functional, accrual.CustomerId),
        CurrencyLine(accrual.RevenueAccountId, "Dispatched goods revenue", -accrual.FunctionalAmount, -accrual.TransactionAmount,
            accrual.Currency, accrual.Rate, functional, accrual.CustomerId, accrual.DepartmentId)
    ];

    public static Task ClearPostedInvoiceAsync(AtheraDbContext db, CustomerInvoice invoice, IReadOnlyList<CustomerInvoiceLine> lines,
        Guid revenueAccount, string functional, Guid journalId, Guid actor, DateTimeOffset now, CancellationToken ct) =>
        new RecognitionService(db, invoice.TenantId, invoice.LegalEntityId, actor, now)
            .ClearPostedInvoiceAsync(invoice, lines, revenueAccount, functional, journalId, ct);

    private sealed class Outstanding(DispatchAccrual accrual, DateOnly postingDate, decimal quantity, decimal transaction, decimal functional)
    {
        internal DispatchAccrual Accrual { get; } = accrual;
        internal DateOnly PostingDate { get; } = postingDate;
        internal decimal Quantity { get; set; } = quantity;
        internal decimal Transaction { get; set; } = transaction;
        internal decimal Functional { get; set; } = functional;
    }

    private async Task ClearPostedInvoiceAsync(CustomerInvoice invoice, IReadOnlyList<CustomerInvoiceLine> lines,
        Guid revenueAccount, string functional, Guid journalId, CancellationToken ct)
    {
        var shipped = lines.Select(x => x.ShipmentLineId).Distinct().ToArray();
        var rows = await (from a in Accruals
            join run in Requests.AsNoTracking() on a.RequestId equals run.RequestId
            where shipped.Contains(a.ShipmentLineId) && run.Status == RecognitionStatuses.Posted
            select new { Accrual = a, run.PostingDate }).ToListAsync(ct);
        if (rows.Count == 0) return;

        var ids = rows.Select(x => x.Accrual.AccrualId).ToArray();
        var posted = await (from row in Clearances
            where ids.Contains(row.AccrualId)
            group row by row.AccrualId into g
            select new { Id = g.Key, Qty = g.Sum(x => x.Quantity), Tx = g.Sum(x => x.TransactionAmount), Func = g.Sum(x => x.FunctionalAmount) })
            .ToDictionaryAsync(x => x.Id, ct);
        var balances = rows.ToDictionary(x => x.Accrual.ShipmentLineId, x =>
        {
            var a = x.Accrual;
            var prior = posted.GetValueOrDefault(a.AccrualId);
            return new Outstanding(a, x.PostingDate, a.Quantity - (prior?.Qty ?? 0),
                a.TransactionAmount - (prior?.Tx ?? 0), a.FunctionalAmount - (prior?.Func ?? 0));
        });
        await ClearAsync(invoice, lines, balances, revenueAccount, functional, journalId, $"invoice:{invoice.InvoiceId:N}", ct);
    }

    private async Task ClearAsync(CustomerInvoice invoice, IReadOnlyList<CustomerInvoiceLine> invoiceLines,
        Dictionary<Guid, Outstanding> balances, Guid revenueAccount, string functional, Guid invoiceJournalId, string sourceId, CancellationToken ct)
    {
        var allocations = new List<InvoiceAccrualClearance>();
        var journalLines = new List<GlJournalLineInput>();
        var postingDate = invoice.InvoiceDate;
        foreach (var line in invoiceLines)
        {
            if (!balances.TryGetValue(line.ShipmentLineId, out var remaining) || remaining.Quantity <= 0m) continue;
            var accrued = remaining.Accrual;
            var quantity = Math.Min(line.BilledBaseQuantity, remaining.Quantity);
            var txnAmount = RecognitionMath.Allocate(remaining.Transaction, remaining.Quantity, quantity);
            var functionalAmount = RecognitionMath.Allocate(remaining.Functional, remaining.Quantity, quantity);
            if (accrued.Currency != functional && (txnAmount == 0m || functionalAmount == 0m))
                txnAmount = functionalAmount = 0m;
            remaining.Quantity -= quantity;
            remaining.Transaction -= txnAmount;
            remaining.Functional -= functionalAmount;

            postingDate = postingDate > remaining.PostingDate ? postingDate : remaining.PostingDate;
            if (accrued.Currency != invoice.CurrencyCode)
                throw Conflict("recognition_invoice_currency_changed", "The invoice and dispatch accrual currencies differ.");
            var current = accrued.Currency == functional ? functionalAmount
                : FxConversion.ConvertToFunctional(txnAmount, invoice.ExchangeRate, 2);
            if (functionalAmount > 0m)
                journalLines.Add(CurrencyLine(accrued.UnbilledAccountId, "Clear unbilled receivable", -functionalAmount, -txnAmount,
                    accrued.Currency, functionalAmount / txnAmount, functional, accrued.CustomerId));
            if (current > 0m)
                journalLines.Add(new(revenueAccount, "Revenue previously recognized at dispatch", current, 0m,
                    accrued.CustomerId, DepartmentId: accrued.DepartmentId));
            var difference = current - functionalAmount;
            if (difference != 0m)
            {
                var purpose = difference > 0m ? GlMappingPurposes.FxRealizedGain : GlMappingPurposes.FxRealizedLoss;
                journalLines.Add(new(await MapAsync(purpose, ct), "FX on unbilled receivable cleared", Math.Max(0m, -difference),
                    Math.Max(0m, difference), accrued.CustomerId, DepartmentId: accrued.DepartmentId));
            }
            allocations.Add(new(tenant, entity, accrued.AccrualId, line.InvoiceLineId, invoiceJournalId,
                quantity, txnAmount, functionalAmount));
        }
        if (allocations.Count == 0) return;
        var journalId = journalLines.Count == 0 ? invoiceJournalId :
            await PostAsync(functional, postingDate, InvoiceClearing, sourceId, journalLines, ct);
        db.Set<InvoiceAccrualClearance>().AddRange(allocations.Select(x => x with { JournalId = journalId }));
    }

    private async Task<Guid> InvoiceRevenueAccountAsync(CustomerInvoice invoice, CancellationToken ct)
    {
        var source = await (from line in JournalLines
            join account in db.GlAccounts.AsNoTracking().Where(x => x.TenantId == tenant && x.LegalEntityId == entity)
                on line.AccountId equals account.AccountId
            where line.JournalId == invoice.GlJournalId && line.CreditAmount > 0m && account.AccountType == GlAccountTypes.Revenue &&
                line.TaxCodeId == null
            orderby line.LineNumber
            select (Guid?)line.AccountId).FirstOrDefaultAsync(ct);
        return source ?? throw Conflict("recognition_invoice_backing_missing", "The posted invoice revenue line cannot be resolved.");
    }

    private static GlJournalLineInput CurrencyLine(Guid account, string detail, decimal functionalAmount, decimal foreignAmount,
        string currency, decimal rate, string functional, Guid partner, Guid? department = null) =>
        new(account, detail, Math.Max(0m, functionalAmount), Math.Max(0m, -functionalAmount), partner,
            TransactionCurrencyCode: currency != functional ? currency : null,
            ExchangeRate: currency != functional ? rate : null,
            TransactionDebitAmount: currency != functional ? Math.Max(0m, foreignAmount) : null,
            TransactionCreditAmount: currency != functional ? Math.Max(0m, -foreignAmount) : null, DepartmentId: department);
}
