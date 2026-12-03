using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Procurement;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

/// <summary>
/// S22 opening-balance cutover service. Runs inside the entity-scoped transaction like all posting paths.
/// </summary>
public static class OpeningBalanceService
{
    public const string OpeningEquityAccountCode = "3300";
    public const string OpeningEquityAccountName = "Ekuitas Saldo Awal (Opening Balance Equity)";

    public sealed record ServiceError(int Status, string Code, string Message);

    public static async Task<(OpeningRun? Run, ServiceError? Error)> CreateRunAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, string area, string? notes, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (!OpeningRunAreas.IsValid(area))
        {
            return (null, new ServiceError(400, "opening_area_invalid", $"'{area}' is not a valid opening area."));
        }

        var entity = await db.LegalEntities.SingleAsync(e => e.TenantId == tenantId && e.LegalEntityId == entityId, ct);
        if (entity.OperationalStatus != EntityOperationalStatuses.Cutover)
        {
            return (null, new ServiceError(409, "entity_already_live", "Opening runs can only be created while the entity is in cutover."));
        }

        var run = OpeningRun.Create(Guid.NewGuid(), tenantId, entityId, area.Trim().ToUpperInvariant(), notes, actorUserId, nowUtc);
        db.OpeningRuns.Add(run);
        await db.SaveChangesAsync(ct);
        return (run, null);
    }

    public static async Task<ServiceError?> ReplaceLinesAsync(
        AtheraDbContext db, OpeningRun run, IReadOnlyList<OpeningRunLineInput> inputs, Guid tenantId, Guid entityId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (run.TenantId != tenantId || run.LegalEntityId != entityId) return new ServiceError(404, "opening_run_missing", "Run not found.");
        if (run.Status != OpeningRunStatuses.Draft)
        {
            return new ServiceError(409, "opening_run_not_draft", $"Lines can only be edited while the run is DRAFT (now {run.Status}).");
        }

        if (inputs.Count == 0)
        {
            return new ServiceError(400, "opening_lines_empty", "An opening run needs at least one line.");
        }

        foreach (var (input, index) in inputs.Select((x, i) => (x, i + 1)))
        {
            var error = ValidateLine(run.Area, input, index);
            if (error is not null)
            {
                return error;
            }
        }

        var existing = await db.OpeningRunLines.Where(l => l.RunId == run.RunId).ToListAsync(ct);
        db.OpeningRunLines.RemoveRange(existing);
        var lineNumber = 0;
        foreach (var input in inputs)
        {
            lineNumber++;
            db.OpeningRunLines.Add(OpeningRunLine.Create(
                Guid.NewGuid(), tenantId, entityId, run.RunId, lineNumber,
                input.PartnerId, input.ItemId, input.WarehouseId, input.AccountId,
                input.ExternalReference, input.DocumentDate, input.DueDate,
                input.Quantity ?? 0m, input.Amount ?? 0m, input.DebitAmount, input.CreditAmount,
                input.Description, nowUtc, input.GoodsReceiptLineId, input.LotNumber));
        }

        await db.SaveChangesAsync(ct);
        return null;
    }

    public static ServiceError? ValidateLine(string area, OpeningRunLineInput input, int index)
    {
        if (new[] { input.Amount, input.DebitAmount, input.CreditAmount }.Any(v => v >= 100_000_000_000_000m || v < 0m) ||
            input.Quantity >= 1_000_000_000_000m || input.Amount is { } a && a != decimal.Round(a, 2) ||
            input.DebitAmount is { } d && d != decimal.Round(d, 2) ||
            input.CreditAmount is { } c && c != decimal.Round(c, 2) ||
            input.Quantity is { } q && q != decimal.Round(q, 4) ||
            input.LotNumber?.Trim().Length > 48 || input.Description?.Trim().Length > 300 || input.ExternalReference?.Trim().Length > 100)
            return new ServiceError(400, "opening_line_invalid", $"Line {index}: check precision and reference lengths.");

        switch (area)
        {
            case OpeningRunAreas.Gl:
                if (input.AccountId is null)
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: GL lines need an account.");
                }

                var debit = input.DebitAmount ?? 0m;
                var credit = input.CreditAmount ?? 0m;
                if (debit < 0m || credit < 0m || (debit > 0m) == (credit > 0m))
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: exactly one of debit or credit must be positive.");
                }

                break;
            case OpeningRunAreas.Ar:
            case OpeningRunAreas.Ap:
                if (input.PartnerId is null || string.IsNullOrWhiteSpace(input.ExternalReference) || input.DocumentDate is null || input.DueDate is null || input.DueDate < input.DocumentDate || input.ExternalReference.Trim().Length > (area == OpeningRunAreas.Ar ? 40 : 64) || input.Amount is null or <= 0m)
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: needs partner, external reference, document date and positive amount.");
                }

                break;
            case OpeningRunAreas.Inventory:
            case OpeningRunAreas.Grni:
                if (input.ItemId is null || input.WarehouseId is null || input.Quantity is null or <= 0m || input.Amount is null or <= 0m)
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: needs item, warehouse, positive quantity and value.");
                }

                if (area == OpeningRunAreas.Grni && (input.PartnerId is null || input.GoodsReceiptLineId is null || string.IsNullOrWhiteSpace(input.ExternalReference)))
                {
                    return new ServiceError(400, "opening_line_invalid", $"Line {index}: GRNI lines need the supplier, receipt line and delivery note.");
                }

                break;
        }

        return null;
    }

    public static async Task<ServiceError?> SubmitAsync(AtheraDbContext db, OpeningRun run, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var hasLines = await db.OpeningRunLines.AnyAsync(l => l.RunId == run.RunId, ct);
        if (!hasLines)
        {
            return new ServiceError(400, "opening_lines_empty", "Cannot submit a run without lines.");
        }

        try
        {
            run.Submit(actorUserId, nowUtc);
        }
        catch (InvalidOperationException ex)
        {
            return new ServiceError(409, "opening_run_not_submittable", ex.Message);
        }

        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>Four-eyes approval: posts every line through the kernel in this transaction. Approver must differ from the preparer.</summary>
    public static async Task<ServiceError?> ApproveAsync(AtheraDbContext db, OpeningRun run, Guid approverUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (run.Status != OpeningRunStatuses.Submitted)
        {
            return new ServiceError(409, "opening_run_not_approvable", $"Run is {run.Status}.");
        }

        if (run.CreatedByUserId == approverUserId || run.SubmittedByUserId == approverUserId)
        {
            return new ServiceError(403, "opening_self_approval_blocked", "The preparer cannot approve their own opening run.");
        }

        var lines = await db.OpeningRunLines
            .Where(l => l.RunId == run.RunId)
            .OrderBy(l => l.LineNumber)
            .ToListAsync(ct);

        var entity = await db.LegalEntities.SingleAsync(e => e.TenantId == run.TenantId && e.LegalEntityId == run.LegalEntityId, ct);
        if (entity.OperationalStatus != EntityOperationalStatuses.Cutover)
            return new ServiceError(409, "entity_already_live", "Opening postings require cutover.");
        var openingEquity = await EnsureOpeningEquityAccountAsync(db, run.TenantId, run.LegalEntityId, nowUtc, ct);
        if (openingEquity is null)
            return new ServiceError(409, "opening_equity_invalid", "Account 3300 must be an active, postable equity control account.");
        var period = await CutoverPeriodAsync(db, run.TenantId, run.LegalEntityId, ct);
        if (period is null)
        {
            return new ServiceError(409, "opening_no_open_period", "The entity has no open fiscal period to receive opening postings.");
        }

        foreach (var line in lines)
        {
            ServiceError? error = run.Area switch
            {
                OpeningRunAreas.Ar or OpeningRunAreas.Ap => await PostOpenItemAsync(db, run, line, openingEquity, period, entity, approverUserId, nowUtc, ct),
                OpeningRunAreas.Inventory or OpeningRunAreas.Grni => await PostStockLineAsync(db, run, line, openingEquity, period, entity, approverUserId, nowUtc, ct),
                OpeningRunAreas.Gl => await PostGlLineAsync(db, run, line, openingEquity, period, entity, approverUserId, nowUtc, ct),
                _ => new ServiceError(400, "opening_area_invalid", $"Unknown area {run.Area}."),
            };
            if (error is not null)
            {
                return error;
            }
        }

        run.MarkPosted(approverUserId, nowUtc);
        await db.SaveChangesAsync(ct);
        return null;
    }

    private static async Task<ServiceError?> PostOpenItemAsync(
        AtheraDbContext db, OpeningRun run, OpeningRunLine line, GlAccount equity, FinancialPeriod period,
        LegalEntity entity, Guid actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var ar = run.Area == OpeningRunAreas.Ar;
        var partner = await db.Partners.SingleOrDefaultAsync(p => p.TenantId == run.TenantId && p.PartnerId == line.PartnerId, ct);
        var profile = await db.PartnerEntityProfiles.SingleOrDefaultAsync(p => p.TenantId == run.TenantId &&
            p.LegalEntityId == run.LegalEntityId && p.PartnerId == line.PartnerId, ct);
        var eligible = partner is null ? (SupplierEligible: false, CustomerEligible: false) : PartnerEligibilityEvaluator.Evaluate(partner, profile);
        if (partner is null || !(ar ? eligible.CustomerEligible : eligible.SupplierEligible))
            return new ServiceError(404, "opening_partner_missing", $"Line {line.LineNumber}: eligible partner not found.");
        if (line.DocumentDate is null || line.DocumentDate > period.StartDate || line.DueDate is null || line.DueDate < line.DocumentDate)
            return new ServiceError(400, "opening_document_dates", $"Line {line.LineNumber}: check the original date and due date.");

        var purpose = ar ? GlMappingPurposes.ArTradeControl : GlMappingPurposes.ApTradeControl;
        var mapping = await db.AccountMappings.SingleOrDefaultAsync(m => m.TenantId == run.TenantId &&
            m.LegalEntityId == run.LegalEntityId && m.PurposeCode == purpose, ct);
        if (mapping is null || mapping.AccountId == equity.AccountId)
            return new ServiceError(409, "opening_mapping_missing", $"Configure {purpose} before approving.");

        var duplicate = ar
            ? await db.CustomerInvoices.AnyAsync(i => i.TenantId == run.TenantId && i.LegalEntityId == run.LegalEntityId &&
                i.InvoiceNumber == line.ExternalReference, ct)
            : await db.SupplierBills.AnyAsync(b => b.TenantId == run.TenantId && b.LegalEntityId == run.LegalEntityId &&
                b.SupplierPartnerId == line.PartnerId && b.SupplierInvoiceNumber == line.ExternalReference && b.Status != SupplierBillStatuses.Cancelled, ct);
        if (duplicate) return new ServiceError(409, "opening_duplicate_reference", $"Line {line.LineNumber}: invoice reference already exists.");

        var id = Guid.NewGuid();
        var error = await PostOpeningJournalAsync(db, run, line, period, entity, [
            new(mapping.AccountId, line.ExternalReference!, ar ? line.Amount : 0m, ar ? 0m : line.Amount, partner.PartnerId),
            new(equity.AccountId, OpeningEquityAccountName, ar ? 0m : line.Amount, ar ? line.Amount : 0m)
        ], actor, nowUtc, id, ct);
        if (error is not null) return error;
        var journal = await db.JournalEntries.SingleAsync(j => j.JournalId == line.JournalId, ct);
        var year = period.StartDate.Year;
        if (ar)
        {
            var invoice = CustomerInvoice.CreateOpening(id, run, line, partner, nowUtc);
            var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(db, "ar.receivable_sequences", run.TenantId, run.LegalEntityId, year, ct);
            var receivable = CustomerReceivable.Create(Guid.NewGuid(), run.TenantId, run.LegalEntityId, $"AR-{year}-{seq:D5}",
                id, invoice.InvoiceNumber, partner.PartnerId, partner.PartnerCode, partner.LegalName, invoice.InvoiceDate,
                invoice.DueDate, entity.FunctionalCurrencyCode, line.Amount, journal.JournalId, journal.JournalNumber, nowUtc);
            invoice.MarkPosted(journal.JournalId, journal.JournalNumber, receivable.ReceivableId, null, actor, nowUtc);
            db.CustomerInvoices.Add(invoice);
            db.CustomerReceivables.Add(receivable);
        }
        else
        {
            var seq = await SupplierBillCoordinator.IncrementApYearSequenceAsync(db, "ap.payable_sequences", run.TenantId, run.LegalEntityId, year, ct);
            var bill = SupplierBill.CreateOpening(id, $"OB-{year}-{seq:D5}", run, line, partner, actor, nowUtc);
            bill.MarkPosted(journal.JournalId, $"opening:{line.LineId:D}", actor, nowUtc);
            db.SupplierBills.Add(bill);
            db.PayableItems.Add(PayableItem.Create(Guid.NewGuid(), run.TenantId, run.LegalEntityId, $"AP-{year}-{seq:D5}",
                bill, journal.JournalId, period.StartDate, actor, nowUtc));
        }
        await db.SaveChangesAsync(ct);
        return null;
    }

    private static async Task<ServiceError?> PostStockLineAsync(
        AtheraDbContext db, OpeningRun run, OpeningRunLine line, GlAccount equity, FinancialPeriod period,
        LegalEntity entity, Guid actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var tid = run.TenantId;
        var eid = run.LegalEntityId;
        var item = await db.Items.SingleOrDefaultAsync(i => i.TenantId == tid && i.ItemId == line.ItemId, ct);
        var policy = await db.ItemEntityPolicies.SingleOrDefaultAsync(i => i.TenantId == tid && i.LegalEntityId == eid && i.ItemId == line.ItemId, ct);
        if (item is null || item.ItemKind != ItemKinds.StockedGood || ItemEligibilityEvaluator.Evaluate(item, policy) == (false, false))
            return new ServiceError(404, "opening_stock_item_missing", "Eligible stocked item not found.");
        var uom = await db.UnitsOfMeasure.SingleAsync(u => u.TenantId == tid && u.UomId == item.BaseUomId, ct);
        if (decimal.Round(line.Quantity, uom.QuantityPrecisionScale) != line.Quantity || line.Quantity <= 0 || line.Amount <= 0)
            return new ServiceError(400, "opening_stock_quantity", "Check the base-unit quantity and positive carrying value.");
        var location = await (from l in db.WarehouseLocations
            join w in db.Warehouses on l.WarehouseId equals w.WarehouseId
            where l.TenantId == tid && l.LegalEntityId == eid && w.TenantId == tid && w.LegalEntityId == eid &&
                w.WarehouseId == line.WarehouseId && l.Status == MasterStatuses.Active && w.Status == MasterStatuses.Active
            orderby l.ZoneType == LocationZoneTypes.Storage descending, l.LocationCode select l).ToListAsync(ct);
        var target = location.FirstOrDefault(l => InventoryAvailabilityService.IsZoneCompatibleWithStatus(l.ZoneType, StockStatuses.Unrestricted));
        if (target is null) return new ServiceError(409, "opening_location_missing", "Select an active warehouse with an unrestricted storage location.");

        if (run.Area == OpeningRunAreas.Grni)
        {
            var receipt = await (from l in db.GoodsReceiptLines join r in db.GoodsReceipts on l.GoodsReceiptId equals r.GoodsReceiptId
                where l.TenantId == tid && l.LegalEntityId == eid && l.GoodsReceiptLineId == line.GoodsReceiptLineId && l.ItemId == line.ItemId &&
                    r.TenantId == tid && r.LegalEntityId == eid && r.SupplierPartnerId == line.PartnerId &&
                    r.SupplierDeliveryNoteNumber == line.ExternalReference!.ToUpper() && r.ReceivedDate <= period.StartDate
                select r).SingleOrDefaultAsync(ct);
            if (receipt is null) return new ServiceError(409, "opening_receipt_mismatch", "Supplier, item, delivery note and historical receipt line must agree.");
            var accepted = await ReceiptAcceptanceCoordinator.AcceptReceiptAsync(db, new AcceptReceiptCommand(
                tid, eid, entity.FunctionalCurrencyCode, receipt.GoodsReceiptId, $"opening:{line.LineId:D}",
                period.StartDate, StockStatuses.Unrestricted, line.Description,
                [new(line.GoodsReceiptLineId!.Value, line.Quantity, target.LocationId, line.LotNumber)], actor, nowUtc)
                { OpeningLine = line }, ct);
            if (!accepted.Succeeded) return new ServiceError(accepted.FailureHttpStatus, accepted.ErrorCode!, accepted.ErrorDetail!);
            if (accepted.Acceptance!.TotalAcceptedAmount != line.Amount)
                return new ServiceError(409, "opening_grni_value_mismatch", "Opening value differs from the historical PO receipt valuation.");
            line.MarkPosted(accepted.GlJournal!.JournalId, accepted.Acceptance.ValuedAcceptanceId);
            return null;
        }

        var mapping = await db.AccountMappings.SingleOrDefaultAsync(m => m.TenantId == tid && m.LegalEntityId == eid && m.PurposeCode == GlMappingPurposes.InventoryAsset, ct);
        if (mapping is null || mapping.AccountId == equity.AccountId) return new ServiceError(409, "opening_mapping_missing", "Configure the inventory asset account.");
        var locked = await InventoryValuationService.EnsureAndLockItemTargetsAsync(db, tid, eid, entity.FunctionalCurrencyCode, [(item.ItemId, item.BaseUomId)], nowUtc, ct, period.StartDate);
        if (locked.PoolsByItem[item.ItemId].StandardCost is { } standard &&
            StandardAndLandedCosting.ValueReceipt(line.Quantity, line.Amount, standard.StandardUnitCost).Inventory != line.Amount)
            return new ServiceError(409, "opening_standard_cost_mismatch", "Opening value must agree with the approved standard cost.");

        var error = await PostOpeningJournalAsync(db, run, line, period, entity, [
            new(mapping.AccountId, item.ItemCode, line.Amount, 0m, ItemId: item.ItemId),
            new(equity.AccountId, OpeningEquityAccountName, 0m, line.Amount)
        ], actor, nowUtc, null, ct);
        if (error is not null) return error;
        var input = new InventoryLineValuationInput(Guid.Empty, line.LineId, 1, item.ItemId, item.ItemCode, item.Name,
            item.BaseUomId, uom.UomCode, line.Quantity, decimal.Round(line.Amount / line.Quantity, 6, MidpointRounding.AwayFromZero),
            line.Amount, target.LocationId, line.LotNumber);
        var result = await InventoryValuationService.PostAcceptedStockAndValuationAsync(db, locked, tid, eid, entity.FunctionalCurrencyCode,
            period.StartDate, StockStatuses.Unrestricted, line.LineId, $"OB-{line.LineId:N}", $"opening:{line.LineId:D}",
            line.Description, [(input, line.LineId)], line.JournalId, actor, nowUtc, ct, openingInventory: true);
        if (!result.Succeeded) return new ServiceError(result.FailureHttpStatus, result.ErrorCode!, result.ErrorDetail!);
        line.MarkPosted(line.JournalId!.Value, result.Movement!.StockMovementId);
        return null;
    }

    private static async Task<ServiceError?> PostGlLineAsync(
        AtheraDbContext db, OpeningRun run, OpeningRunLine line, GlAccount openingEquity,
        FinancialPeriod period, LegalEntity entity, Guid approverUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var account = await db.GlAccounts.SingleOrDefaultAsync(
            a => a.TenantId == run.TenantId && a.LegalEntityId == run.LegalEntityId && a.AccountId == line.AccountId, ct);
        if (account is null)
        {
            return new ServiceError(404, "foreign_or_missing_account", $"Line {line.LineNumber}: account not found in this entity.");
        }

        if (account.IsControlAccount || await db.AccountMappings.AnyAsync(m => m.TenantId == run.TenantId && m.LegalEntityId == run.LegalEntityId &&
            m.AccountId == account.AccountId && GlMappingPurposes.SubledgerControl.Contains(m.PurposeCode), ct))
        {
            return new ServiceError(409, "opening_control_account_blocked", $"Line {line.LineNumber}: control account '{account.AccountCode}' must be opened through its own area run, not the GL area.");
        }

        if (line.PartnerId is { } partnerId)
        {
            var partner = await db.Partners.SingleOrDefaultAsync(p => p.TenantId == run.TenantId && p.PartnerId == partnerId, ct);
            var profile = await db.PartnerEntityProfiles.SingleOrDefaultAsync(p => p.TenantId == run.TenantId && p.LegalEntityId == run.LegalEntityId && p.PartnerId == partnerId, ct);
            if (partner is null || PartnerEligibilityEvaluator.Evaluate(partner, profile) == (false, false))
                return new ServiceError(404, "opening_partner_missing", "Eligible partner not found.");
        }
        if (line.ItemId is { } itemId)
        {
            var item = await db.Items.SingleOrDefaultAsync(i => i.TenantId == run.TenantId && i.ItemId == itemId, ct);
            var policy = await db.ItemEntityPolicies.SingleOrDefaultAsync(p => p.TenantId == run.TenantId && p.LegalEntityId == run.LegalEntityId && p.ItemId == itemId, ct);
            if (item is null || ItemEligibilityEvaluator.Evaluate(item, policy) == (false, false))
                return new ServiceError(404, "opening_item_missing", "Eligible item not found.");
        }
        var debit = line.DebitAmount ?? 0m;
        var credit = line.CreditAmount ?? 0m;
        var lines = new List<GlJournalLineInput>
        {
            new(account.AccountId, line.Description ?? "Saldo awal / Opening balance", debit, credit, line.PartnerId, line.ItemId),
            new(openingEquity.AccountId, "Lawan saldo awal / Opening balance offset", credit, debit)
        };

        return await PostOpeningJournalAsync(db, run, line, period, entity, lines, approverUserId, nowUtc, null, ct);
    }

    internal static async Task<ServiceError?> PostOpeningJournalAsync(
        AtheraDbContext db, OpeningRun run, OpeningRunLine line, FinancialPeriod period, LegalEntity entity,
        IReadOnlyList<GlJournalLineInput> journalLines, Guid approverUserId, DateTimeOffset nowUtc, Guid? documentId, CancellationToken ct)
    {
        var outcome = await GlPostingKernel.PostJournalAsync(
            db,
            new GlPostJournalCommand(
                run.TenantId,
                run.LegalEntityId,
                entity.FunctionalCurrencyCode,
                period.StartDate,
                entity.FunctionalCurrencyCode,
                $"Saldo awal {run.Area} / Opening balance {run.Area} — {line.ExternalReference ?? line.Description ?? $"line {line.LineNumber}"}",
                GlSourceModules.OpeningBalance,
                $"OPENING_{run.Area}",
                line.LineId.ToString("D"),
                $"opening:{run.RunId:D}:{line.LineId:D}",
                journalLines,
                approverUserId,
                nowUtc),
            ct);

        if (!outcome.Succeeded || outcome.Journal is null)
        {
            return new ServiceError(outcome.FailureHttpStatus, outcome.ErrorCode ?? "opening_posting_failed", outcome.ErrorDetail ?? "Opening posting failed.");
        }

        line.MarkPosted(outcome.Journal.JournalId, documentId);
        return null;
    }

    public sealed record GoLiveEvaluation(
        bool CanGoLive,
        bool ReconciliationsTie,
        bool NoOpenRuns,
        bool TaxReviewed,
        bool MatchPolicyReviewed,
        IReadOnlyList<string> BlockingReasons,
        IReadOnlyList<ControlReconciliationRow> Reconciliations, decimal EquityResidual);

    /// <summary>OD-07 attestation: insert-only evidence plus flips the code to REVIEWED_INTERNAL. Idempotent per code.</summary>
    public static async Task<ServiceError?> AttestTaxCodeAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid taxCodeId, string note, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var code = await db.TaxCodes.SingleOrDefaultAsync(
            t => t.TenantId == tenantId && t.LegalEntityId == entityId && t.TaxCodeId == taxCodeId, ct);
        if (code is null)
        {
            return new ServiceError(404, "tax_code_not_found", "Tax code not found in this entity.");
        }

        if (code.Status != MasterStatuses.Active) return new ServiceError(409, "opening_tax_inactive", "Only active codes can be attested.");
        if (code.ReviewStatus == Orphac.Athera.Modules.Tax.TaxReviewStatuses.ReviewedInternal &&
            await db.TaxCodeAttestations.AnyAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.TaxCodeId == taxCodeId, ct))
            return null;
        db.TaxCodeAttestations.Add(TaxCodeAttestation.Create(
            Guid.NewGuid(), tenantId, entityId, taxCodeId, note, actorUserId, nowUtc));
        code.MarkReviewedInternal(nowUtc);
        await db.SaveChangesAsync(ct);
        return null;
    }

    public static async Task<GoLiveEvaluation> EvaluateGoLiveAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, DateOnly asOfDate, CancellationToken ct)
    {
        var blocking = new List<string>();

        var openRuns = await db.OpeningRuns.CountAsync(
            r => r.TenantId == tenantId && r.LegalEntityId == entityId
                && r.Status != OpeningRunStatuses.Posted && r.Status != OpeningRunStatuses.Rejected, ct);
        var noOpenRuns = openRuns == 0;
        if (!noOpenRuns)
        {
            blocking.Add($"Masih ada {openRuns} run saldo awal berstatus draft/menunggu persetujuan. / {openRuns} opening runs are still draft or awaiting approval.");
        }

        var unreviewedTax = await db.TaxCodes
            .Where(t => t.TenantId == tenantId && t.LegalEntityId == entityId
                && t.Status == MasterStatuses.Active && (t.ReviewStatus != Orphac.Athera.Modules.Tax.TaxReviewStatuses.ReviewedInternal ||
                    !db.TaxCodeAttestations.Any(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.TaxCodeId == t.TaxCodeId)))
            .Select(t => t.Code)
            .ToListAsync(ct);
        var taxReviewed = unreviewedTax.Count == 0;
        if (!taxReviewed)
        {
            blocking.Add($"Kode pajak belum diatestasi: {string.Join(", ", unreviewedTax)}. / Tax codes not attested: {string.Join(", ", unreviewedTax)}.");
        }

        var period = await CutoverPeriodAsync(db, tenantId, entityId, ct);
        if (period is null) blocking.Add("Periode cutover tidak tersedia / No eligible cutover period.");
        var matchPolicyReviewed = await db.InvoiceMatchPolicies.AnyAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId &&
            p.IsDefault && p.Status == MasterStatuses.Active && p.ReviewStatus == InvoiceMatchPolicyReviewStatuses.ReviewedInternal, ct);
        if (!matchPolicyReviewed)
            blocking.Add("Kebijakan pencocokan belum ditinjau / Active default match policy needs review.");
        if (!await db.ApprovalPolicies.AnyAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId &&
            p.IsActive && p.RequiresFourEyes && p.PolicyCode == ApPolicyDefaults.SupplierBillApprovalPolicyCode, ct))
            blocking.Add("Kebijakan persetujuan belum tersedia / Four-eyes bill approval policy required.");
        var snapshot = await AccountingReportsService.BuildSnapshotAsync(db, tenantId, entityId, period?.PeriodId, period?.EndDate ?? asOfDate, ct);
        if (!snapshot.TrialBalance.IsBalanced) blocking.Add("Neraca saldo tidak seimbang / Opening trial balance is unbalanced.");
        var untied = snapshot.Reconciliations.Where(r => r.Status != "RECONCILED").ToList();
        var reconciliationsTie = untied.Count == 0;
        if (!reconciliationsTie)
        {
            blocking.Add($"Rekonsiliasi kontrol belum tie: {string.Join(", ", untied.Select(u => u.ControlLabel))}. / Control reconciliations do not tie: {string.Join(", ", untied.Select(u => u.ControlLabel))}.");
        }

        return new GoLiveEvaluation(
            blocking.Count == 0,
            reconciliationsTie,
            noOpenRuns,
            taxReviewed, matchPolicyReviewed,
            blocking,
            snapshot.Reconciliations, snapshot.TrialBalance.Rows.Where(r => r.AccountCode == OpeningEquityAccountCode).Sum(r => r.EndingCredit - r.EndingDebit));
    }

    public static async Task<ServiceError?> GoLiveAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid actorUserId, DateOnly asOfDate, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var entity = await db.LegalEntities.SingleAsync(e => e.TenantId == tenantId && e.LegalEntityId == entityId, ct);
        if (entity.OperationalStatus != EntityOperationalStatuses.Cutover)
        {
            return new ServiceError(409, "entity_already_live", "Entity has already gone live.");
        }

        var evaluation = await EvaluateGoLiveAsync(db, tenantId, entityId, asOfDate, ct);
        if (!evaluation.CanGoLive)
        {
            return new ServiceError(409, "go_live_blocked", string.Join(" | ", evaluation.BlockingReasons));
        }

        entity.GoLive(actorUserId, nowUtc);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actorUserId, "ENTITY_GO_LIVE",
            "LEGAL_ENTITY", entityId.ToString("D"), "Opening balances approved for operational posting.",
            System.Text.Json.JsonSerializer.Serialize(new { evaluation.EquityResidual, evaluation.Reconciliations }), nowUtc));
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>First OPEN period of the entity: the cutover period. Refuses reuse once operational (non-opening) journals exist in it.</summary>
    public static async Task<FinancialPeriod?> CutoverPeriodAsync(AtheraDbContext db, Guid tenantId, Guid entityId, CancellationToken ct)
    {
        var period = await db.FinancialPeriods
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.Status == FinancialPeriodStatuses.Open && p.PeriodNumber != 13)
            .OrderBy(p => p.StartDate)
            .FirstOrDefaultAsync(ct);
        if (period is null)
        {
            return null;
        }

        var hasOperational = await db.JournalEntries.AnyAsync(
            j => j.TenantId == tenantId && j.LegalEntityId == entityId && j.PeriodId == period.PeriodId
                && j.AccountingBookId == null
                && j.SourceModule != GlSourceModules.OpeningBalance
                && !(j.SourceModule == GlSourceModules.Reversal && db.JournalEntries.Any(o => o.JournalId == j.ReversalOfJournalId && o.SourceModule == GlSourceModules.OpeningBalance)),
            ct);
        return hasOperational ? null : period;
    }

    private static async Task<GlAccount?> EnsureOpeningEquityAccountAsync(AtheraDbContext db, Guid tenantId, Guid entityId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var existing = await db.GlAccounts.SingleOrDefaultAsync(
            a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountCode == OpeningEquityAccountCode, ct);
        if (existing is not null)
        {
            if (!existing.IsControlAccount || existing.AccountType != GlAccountTypes.Equity || !existing.AllowPosting || existing.Status != MasterStatuses.Active)
            {
                return null;
            }

            return existing;
        }

        var account = GlAccount.Create(
            Guid.NewGuid(), tenantId, entityId, OpeningEquityAccountCode, OpeningEquityAccountName,
            GlAccountTypes.Equity, GlAccountCategories.EquityCapital, null, true, true, nowUtc);
        db.GlAccounts.Add(account);
        await db.SaveChangesAsync(ct);
        return account;
    }
}

public sealed record OpeningRunLineInput(
    Guid? PartnerId,
    Guid? ItemId,
    Guid? WarehouseId,
    Guid? AccountId,
    string? ExternalReference,
    DateOnly? DocumentDate,
    DateOnly? DueDate,
    decimal? Quantity,
    decimal? Amount,
    decimal? DebitAmount,
    decimal? CreditAmount,
    string? Description,
    Guid? GoodsReceiptLineId = null,
    string? LotNumber = null);
