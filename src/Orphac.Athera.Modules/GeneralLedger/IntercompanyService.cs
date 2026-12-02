using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Procurement;
using Orphac.Athera.Modules.Sales;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed class IntercompanyException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

public sealed record IntercompanyJournalInput(
    Guid RequestId, Guid ReceivableEntityId, Guid PayableEntityId,
    Guid ReceivableOffsetAccountId, Guid PayableOffsetAccountId,
    DateOnly PostingDate, string TransactionCurrency, decimal TransactionAmount, string Reason,
    Guid? ReceivableDepartmentId, Guid? PayableDepartmentId);

public sealed record IntercompanyOrderInput(Guid PairId, Guid BuyerEntityId, Guid SellerEntityId,
    Guid PurchaseOrderId, Guid PurchaseRevisionId, Guid SalesOrderId, Guid SalesRevisionId);

public sealed record IntercompanyOrderRegisterRow(Guid PairId, Guid BuyerEntityId, Guid SellerEntityId,
    Guid PurchaseOrderId, string? PurchaseOrderNumber, Guid PurchaseRevisionId, int? PurchaseRevisionNumber,
    Guid SalesOrderId, string? SalesOrderNumber, Guid SalesRevisionId, int? SalesRevisionNumber,
    Guid CreatedByUserId, DateTimeOffset CreatedAtUtc, Guid TenantId);

public sealed record IntercompanyRegister(EntityHierarchyLink[] Hierarchy, IntercompanyJournalRequest[] Journals, IntercompanyOrderRegisterRow[] Orders,
    int Page, int PageSize, int JournalCount, Guid[] CorrectedRequestIds);

public sealed class IntercompanyService(AtheraDbContext db, TenantScopeExecutor executor, TenantScopeContext scope)
{
    private Guid TenantId => scope.Tenant.TenantId;
    private Guid Actor => scope.ActorUserId;
    private DateTimeOffset Now => scope.EvaluatedAtUtc;
    private IQueryable<IntercompanyJournalRequest> Requests => db.Set<IntercompanyJournalRequest>().Where(x => x.TenantId == TenantId);

    public async Task<IntercompanyRegister> ReadAsync(Guid entityId, int? page, int? pageSize, CancellationToken ct)
    {
        await EntityAsync(entityId, PermissionCodes.FinanceRead, ct);
        var grants = db.EntityAccessGrants.AsNoTracking().Where(g => g.TenantId == TenantId && g.UserId == Actor
            && g.Status == GrantStatuses.Active && g.ValidFromUtc <= Now && (g.ValidUntilUtc == null || g.ValidUntilUtc > Now));
        var activeVisible = from entity in db.LegalEntities.AsNoTracking()
            where entity.TenantId == TenantId && entity.Status == LegalEntityStatuses.Active
                && grants.Any(g => g.LegalEntityId == entity.LegalEntityId && g.PermissionCode == PermissionCodes.FinanceRead)
            select entity.LegalEntityId;
        var hierarchy = await db.Set<EntityHierarchyLink>().AsNoTracking()
            .Where(x => x.TenantId == TenantId && (x.ParentEntityId == entityId || x.ChildEntityId == entityId)
                && activeVisible.Contains(x.ParentEntityId) && activeVisible.Contains(x.ChildEntityId))
            .OrderBy(x => x.ChildEntityId).ToArrayAsync(ct);
        var journalQuery = Requests.AsNoTracking()
            .Where(x => (x.ReceivableEntityId == entityId || x.PayableEntityId == entityId)
                && activeVisible.Contains(x.ReceivableEntityId) && activeVisible.Contains(x.PayableEntityId));
        var size = pageSize is >= 1 and <= 100 ? pageSize.Value : 25;
        var journalCount = await journalQuery.CountAsync(ct);
        var last = journalCount == 0 ? 1 : (journalCount - 1) / size + 1;
        var currentPage = Math.Clamp(page ?? 1, 1, last);
        var journals = await journalQuery.OrderByDescending(x => x.PreparedAtUtc).ThenBy(x => x.RequestId)
            .Skip((currentPage - 1) * size).Take(size).ToArrayAsync(ct);
        var ids = journals.Select(x => x.RequestId).ToArray();
        var corrected = await journalQuery.Where(x => x.ReversesRequestId.HasValue
                && ids.Contains(x.ReversesRequestId.Value) && x.WithdrawnAtUtc == null)
            .Select(x => x.ReversesRequestId!.Value).ToArrayAsync(ct);
        var pairs = db.Set<IntercompanyOrderPair>().AsNoTracking()
            .Where(x => x.TenantId == TenantId && (x.BuyerEntityId == entityId || x.SellerEntityId == entityId)
                && activeVisible.Contains(x.BuyerEntityId) && activeVisible.Contains(x.SellerEntityId))
            .OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.PairId).Take(100);
        var orders = await (from pair in pairs
            join po in db.PurchaseOrders.AsNoTracking()
                on new { pair.TenantId, EntityId = pair.BuyerEntityId, pair.PurchaseOrderId }
                equals new { po.TenantId, EntityId = po.LegalEntityId, po.PurchaseOrderId }
            join poRev in db.PurchaseOrderRevisions.AsNoTracking()
                on new { pair.TenantId, EntityId = pair.BuyerEntityId, pair.PurchaseOrderId, RevisionId = pair.PurchaseRevisionId }
                equals new { poRev.TenantId, EntityId = poRev.LegalEntityId, poRev.PurchaseOrderId, poRev.RevisionId }
            join so in db.SalesOrders.AsNoTracking()
                on new { pair.TenantId, EntityId = pair.SellerEntityId, pair.SalesOrderId }
                equals new { so.TenantId, EntityId = so.LegalEntityId, so.SalesOrderId }
            join soRev in db.SalesOrderRevisions.AsNoTracking()
                on new { pair.TenantId, EntityId = pair.SellerEntityId, pair.SalesOrderId, RevisionId = pair.SalesRevisionId }
                equals new { soRev.TenantId, EntityId = soRev.LegalEntityId, soRev.SalesOrderId, soRev.RevisionId }
            let canReadPurchase = grants.Any(g => g.LegalEntityId == pair.BuyerEntityId && g.PermissionCode == PermissionCodes.ProcurementRead)
            let canReadSales = grants.Any(g => g.LegalEntityId == pair.SellerEntityId && g.PermissionCode == PermissionCodes.SalesRead)
            orderby pair.CreatedAtUtc descending, pair.PairId
            select new IntercompanyOrderRegisterRow(pair.PairId, pair.BuyerEntityId, pair.SellerEntityId,
                pair.PurchaseOrderId, canReadPurchase ? po.PoNumber ?? po.DraftCode : null,
                pair.PurchaseRevisionId, canReadPurchase ? poRev.RevisionNumber : null,
                pair.SalesOrderId, canReadSales ? so.SoNumber ?? so.DraftCode : null,
                pair.SalesRevisionId, canReadSales ? soRev.RevisionNumber : null,
                pair.CreatedByUserId, pair.CreatedAtUtc, pair.TenantId)).ToArrayAsync(ct);
        return new(hierarchy, journals, orders, currentPage, size, journalCount, corrected);
    }

    public async Task<EntityHierarchyLink> LinkHierarchyAsync(Guid childId, Guid parentId, CancellationToken ct)
    {
        await PairScopesAsync(childId, parentId, PermissionCodes.FinanceConfigManage, ct);
        await LockAsync("hierarchy", TenantId, ct);
        var links = await db.Set<EntityHierarchyLink>().AsNoTracking().Where(x => x.TenantId == TenantId)
            .ToDictionaryAsync(x => x.ChildEntityId, ct);
        if (links.TryGetValue(childId, out var existing))
        {
            Require(existing.ParentEntityId == parentId, 409, "intercompany_parent_exists", "The entity already has a parent.");
            return existing;
        }
        var visited = new HashSet<Guid> { childId };
        for (var id = parentId; ; id = links[id].ParentEntityId)
        {
            Require(visited.Add(id), 409, "intercompany_hierarchy_cycle", "The relationship would create a hierarchy cycle.");
            if (!links.ContainsKey(id)) break;
        }
        var link = new EntityHierarchyLink
        {
            TenantId = TenantId, ChildEntityId = childId, ParentEntityId = parentId,
            CreatedByUserId = Actor, CreatedAtUtc = Now
        };
        db.Add(link);
        RecordPair(childId, parentId, childId, "hierarchy_linked");
        await db.SaveChangesAsync(ct);
        return link;
    }

    public async Task<IntercompanyOrderPair> LinkOrdersAsync(IntercompanyOrderInput input, CancellationToken ct)
    {
        var (buyer, seller) = await PairScopesAsync(input.BuyerEntityId, input.SellerEntityId, PermissionCodes.FinanceConfigManage, ct);
        Require(buyer.EffectivePermissions.Contains(PermissionCodes.ProcurementRead)
            && seller.EffectivePermissions.Contains(PermissionCodes.SalesRead), 403,
            "insufficient_entity_permission", "Grants to read both commercial documents are required.");
        Require(input.PairId != Guid.Empty, 400, "intercompany_request_id_required", "Supply an order pair ID.");
        await LockAsync("orders", TenantId, ct);
        var pairs = db.Set<IntercompanyOrderPair>().AsNoTracking().Where(x => x.TenantId == TenantId);
        var existing = await pairs.SingleOrDefaultAsync(x => x.PairId == input.PairId, ct);
        if (existing is not null)
        {
            Require(existing.BuyerEntityId == input.BuyerEntityId && existing.SellerEntityId == input.SellerEntityId
                && existing.PurchaseOrderId == input.PurchaseOrderId && existing.SalesOrderId == input.SalesOrderId
                && existing.PurchaseRevisionId == input.PurchaseRevisionId && existing.SalesRevisionId == input.SalesRevisionId,
                409, "intercompany_id_conflict", "Order pair ID has already been used.");
            return existing;
        }
        Require(!await pairs.AnyAsync(x => (x.BuyerEntityId == input.BuyerEntityId && x.PurchaseOrderId == input.PurchaseOrderId)
            || (x.SellerEntityId == input.SellerEntityId && x.SalesOrderId == input.SalesOrderId), ct),
            409, "intercompany_order_already_paired", "One of the orders is already linked.");

        var po = await db.PurchaseOrderRevisions.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == TenantId
            && x.LegalEntityId == input.BuyerEntityId && x.PurchaseOrderId == input.PurchaseOrderId
            && x.RevisionId == input.PurchaseRevisionId && x.IsFrozen && x.Status == PurchaseOrderRevisionStatuses.Approved, ct);
        var so = await db.SalesOrderRevisions.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == TenantId
            && x.LegalEntityId == input.SellerEntityId && x.SalesOrderId == input.SalesOrderId
            && x.RevisionId == input.SalesRevisionId && x.IsFrozen && x.Status == SalesOrderRevisionStatuses.Approved, ct);
        Require(po is not null && so is not null, 404, "intercompany_revision_not_found", "Both revisions must be approved in their respective entities.");
        Require(SameRegistration(po!.SupplierNpwpSnapshot, seller.Entity.TaxRegistrationNpwp)
            && SameRegistration(so!.CustomerNpwpSnapshot, buyer.Entity.TaxRegistrationNpwp),
            409, "intercompany_counterparty_mismatch", "The approved documents must identify each other's registered legal entity.");
        Require(po.CurrencyCode == so!.CurrencyCode && po.SubtotalAmount == so.SubtotalAmount,
            409, "intercompany_order_mismatch", "Order currency and net consideration must agree.");
        var bought = await db.PurchaseOrderLines.AsNoTracking().Where(l => l.TenantId == TenantId
            && l.LegalEntityId == input.BuyerEntityId && l.RevisionId == po.RevisionId)
            .Select(l => new { l.ItemCodeSnapshot, l.BaseUomCodeSnapshot, l.OrderedBaseQuantity, Amount = l.LineSubtotalAmount }).ToListAsync(ct);
        var sold = await db.SalesOrderLines.AsNoTracking().Where(l => l.TenantId == TenantId
            && l.LegalEntityId == input.SellerEntityId && l.RevisionId == so.RevisionId)
            .Select(l => new { l.ItemCodeSnapshot, l.BaseUomCodeSnapshot, l.OrderedBaseQuantity, Amount = l.LineSubtotalAmount }).ToListAsync(ct);
        Require(bought.Count > 0 && bought.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count())
            .All(x => sold.Count(s => s.Equals(x.Key)) == x.Value) && bought.Count == sold.Count,
            409, "intercompany_order_mismatch", "Approved item codes, base units, quantities and line consideration must agree.");
        var pair = new IntercompanyOrderPair
        {
            TenantId = TenantId, PairId = input.PairId, BuyerEntityId = input.BuyerEntityId, SellerEntityId = input.SellerEntityId,
            PurchaseOrderId = input.PurchaseOrderId, PurchaseRevisionId = input.PurchaseRevisionId,
            SalesOrderId = input.SalesOrderId, SalesRevisionId = input.SalesRevisionId, CreatedByUserId = Actor, CreatedAtUtc = Now
        };
        db.Add(pair);
        RecordPair(input.BuyerEntityId, input.SellerEntityId, pair.PairId, "orders_linked");
        await db.SaveChangesAsync(ct);
        return pair;
    }

    public async Task<IntercompanyJournalRequest> PrepareAsync(IntercompanyJournalInput input, CancellationToken ct)
    {
        var (receivable, payable) = await PairScopesAsync(input.ReceivableEntityId, input.PayableEntityId, PermissionCodes.FinanceJournalPost, ct);
        var reason = ValidateRequest(input.RequestId, input.PostingDate, input.Reason);
        var currency = GuardValidation.RequireExactIsoCode(input.TransactionCurrency, string.Empty, 3, nameof(input.TransactionCurrency));
        Require(input.TransactionAmount > 0m && input.TransactionAmount < 100_000_000_000_000m
            && decimal.Round(input.TransactionAmount, 4) == input.TransactionAmount,
            400, "intercompany_invalid_amount", "Supply a positive amount with at most four decimal places.");
        await LockAsync("journal", input.RequestId, ct);
        var existing = await Requests.AsNoTracking().SingleOrDefaultAsync(x => x.RequestId == input.RequestId, ct);
        if (existing is not null)
        {
            Require(existing.ReversesRequestId is null && existing.ReceivableEntityId == input.ReceivableEntityId
                && existing.PayableEntityId == input.PayableEntityId && existing.PostingDate == input.PostingDate
                && existing.ReceivableOffsetAccountId == input.ReceivableOffsetAccountId && existing.PayableOffsetAccountId == input.PayableOffsetAccountId
                && existing.ReceivableDepartmentId == input.ReceivableDepartmentId && existing.PayableDepartmentId == input.PayableDepartmentId
                && existing.TransactionCurrency == currency && existing.TransactionAmount == input.TransactionAmount && existing.Reason == reason,
                409, "intercompany_id_conflict", "Journal request ID has already been used.");
            return existing;
        }
        var (dueFrom, receivableOffset) = await ResolveAccountsAsync(input.ReceivableEntityId, input.ReceivableOffsetAccountId, GlMappingPurposes.IntercompanyDueFrom, ct);
        var (dueTo, payableOffset) = await ResolveAccountsAsync(input.PayableEntityId, input.PayableOffsetAccountId, GlMappingPurposes.IntercompanyDueTo, ct);
        ValidateDepartment(receivable.Entity, receivableOffset, input.ReceivableDepartmentId);
        ValidateDepartment(payable.Entity, payableOffset, input.PayableDepartmentId);
        var fromRate = await RateAsync(currency, receivable, input.PostingDate, ct);
        var toRate = await RateAsync(currency, payable, input.PostingDate, ct);
        var request = new IntercompanyJournalRequest
        {
            TenantId = TenantId, RequestId = input.RequestId, ReceivableEntityId = input.ReceivableEntityId, PayableEntityId = input.PayableEntityId,
            ReceivableOffsetAccountId = input.ReceivableOffsetAccountId, PayableOffsetAccountId = input.PayableOffsetAccountId,
            DueFromAccountId = dueFrom, DueToAccountId = dueTo,
            PostingDate = input.PostingDate, TransactionCurrency = currency, TransactionAmount = input.TransactionAmount,
            ReceivableFunctionalCurrency = receivable.Entity.FunctionalCurrencyCode, PayableFunctionalCurrency = payable.Entity.FunctionalCurrencyCode,
            ReceivableRate = fromRate.Rate, PayableRate = toRate.Rate, ReceivableRateId = fromRate.ExchangeRateId, PayableRateId = toRate.ExchangeRateId,
            ReceivableDepartmentId = input.ReceivableDepartmentId, PayableDepartmentId = input.PayableDepartmentId,
            Reason = reason, PreparedByUserId = Actor, PreparedAtUtc = Now
        };
        await SaveRequestAsync(request, ct);
        return request;
    }

    public async Task<IntercompanyJournalRequest> PrepareCorrectionAsync(
        Guid entityId, Guid originalId, Guid requestId, DateOnly postingDate, string evidence, CancellationToken ct)
    {
        var original = await FindRequestAsync(entityId, originalId, PermissionCodes.FinanceJournalPost, ct);
        await PairScopesAsync(original.ReceivableEntityId, original.PayableEntityId, PermissionCodes.FinanceJournalPost, ct);
        var reason = ValidateRequest(requestId, postingDate, evidence);
        Require(original.ApprovedByUserId.HasValue && original.ReversesRequestId is null && postingDate >= original.PostingDate,
            409, "intercompany_correction_not_allowed", "Correct an original posted pair on or after its posting date.");
        foreach (var id in new[] { originalId, requestId }.Distinct().Order())
            await LockAsync("journal", id, ct);
        var prior = await Requests.AsNoTracking().SingleOrDefaultAsync(x => x.ReversesRequestId == originalId && x.WithdrawnAtUtc == null, ct);
        if (prior is not null)
        {
            Require(prior.RequestId == requestId && prior.PostingDate == postingDate && prior.Reason == reason,
                409, "intercompany_correction_exists", "A correction already exists for this pair.");
            return prior;
        }
        Require(!await Requests.AnyAsync(x => x.RequestId == requestId, ct), 409, "intercompany_id_conflict", "Journal request ID has already been used.");
        var correction = new IntercompanyJournalRequest
        {
            TenantId = TenantId, RequestId = requestId, ReversesRequestId = originalId,
            ReceivableEntityId = original.ReceivableEntityId, PayableEntityId = original.PayableEntityId,
            ReceivableOffsetAccountId = original.ReceivableOffsetAccountId, PayableOffsetAccountId = original.PayableOffsetAccountId,
            DueFromAccountId = original.DueFromAccountId, DueToAccountId = original.DueToAccountId, PostingDate = postingDate,
            TransactionCurrency = original.TransactionCurrency, TransactionAmount = original.TransactionAmount,
            ReceivableFunctionalCurrency = original.ReceivableFunctionalCurrency, PayableFunctionalCurrency = original.PayableFunctionalCurrency,
            ReceivableRate = original.ReceivableRate, PayableRate = original.PayableRate,
            ReceivableRateId = original.ReceivableRateId, PayableRateId = original.PayableRateId,
            ReceivableDepartmentId = original.ReceivableDepartmentId, PayableDepartmentId = original.PayableDepartmentId,
            Reason = reason, PreparedByUserId = Actor, PreparedAtUtc = Now
        };
        await SaveRequestAsync(correction, ct);
        return correction;
    }

    public async Task<IntercompanyJournalRequest> ApproveAsync(Guid entityId, Guid requestId, CancellationToken ct)
    {
        await LockAsync("journal", requestId, ct);
        var request = await FindRequestAsync(entityId, requestId, PermissionCodes.FinanceJournalApprove, ct);
        var (receivable, payable) = await PairScopesAsync(request.ReceivableEntityId, request.PayableEntityId, PermissionCodes.FinanceJournalApprove, ct);
        Require(request.PreparedByUserId != Actor, 403, "intercompany_independent_approver_required", "The preparer cannot approve their own request.");
        Require(request.WithdrawnAtUtc == null, 409, "intercompany_request_withdrawn", "A withdrawn request cannot be posted.");
        if (request.ApprovedByUserId.HasValue) return request;
        Require(receivable.Entity.FunctionalCurrencyCode == request.ReceivableFunctionalCurrency
            && payable.Entity.FunctionalCurrencyCode == request.PayableFunctionalCurrency,
            409, "intercompany_basis_changed", "An entity's functional currency no longer matches the request.");

        IntercompanyJournalRequest? original = null;
        if (request.ReversesRequestId is { } originalId)
            original = await Requests.AsNoTracking().SingleAsync(x => x.RequestId == originalId, ct);
        else
        {
            var (dueFrom, _) = await ResolveAccountsAsync(request.ReceivableEntityId, request.ReceivableOffsetAccountId, GlMappingPurposes.IntercompanyDueFrom, ct);
            var (dueTo, _) = await ResolveAccountsAsync(request.PayableEntityId, request.PayableOffsetAccountId, GlMappingPurposes.IntercompanyDueTo, ct);
            var fromRate = await RateAsync(request.TransactionCurrency, receivable, request.PostingDate, ct);
            var toRate = await RateAsync(request.TransactionCurrency, payable, request.PostingDate, ct);
            Require(dueFrom == request.DueFromAccountId && dueTo == request.DueToAccountId
                && fromRate.ExchangeRateId == request.ReceivableRateId && toRate.ExchangeRateId == request.PayableRateId,
                409, "intercompany_basis_changed", "The configured accounts or approved exchange rates have changed; prepare a new request.");
        }

        var from = Command(request, receivable, true, original?.ReceivableJournalId);
        var to = Command(request, payable, false, original?.PayableJournalId);
        var sides = new[] { (Scope: receivable, Command: from), (Scope: payable, Command: to) }.OrderBy(x => x.Command.LegalEntityId).ToArray();
        var posted = new Dictionary<Guid, Guid>();
        foreach (var side in sides)
        {
            var previous = db.ActiveEntityScope;
            db.ActiveEntityScope = side.Scope;
            try
            {
                var result = await GlPostingKernel.PostJournalAsync(db, side.Command, ct);
                Require(result.Succeeded, result.FailureHttpStatus, result.ErrorCode ?? "intercompany_posting_failed",
                    result.ErrorDetail ?? "The paired journal could not be posted.");
                posted.Add(side.Command.LegalEntityId, result.Journal!.JournalId);
            }
            finally { db.ActiveEntityScope = previous; }
        }
        request.RecordApproval(Actor, Now, posted[request.ReceivableEntityId], posted[request.PayableEntityId]);
        RecordPair(request.ReceivableEntityId, request.PayableEntityId, request.RequestId, "journal_posted");
        await db.SaveChangesAsync(ct);
        return request;
    }

    public async Task<IntercompanyJournalRequest> WithdrawAsync(Guid entityId, Guid requestId, CancellationToken ct)
    {
        await LockAsync("journal", requestId, ct);
        var request = await FindRequestAsync(entityId, requestId, PermissionCodes.FinanceJournalPost, ct);
        await PairScopesAsync(request.ReceivableEntityId, request.PayableEntityId, PermissionCodes.FinanceJournalPost, ct);
        Require(request.PreparedByUserId == Actor, 403, "intercompany_preparer_required", "Only the preparer may withdraw this request.");
        Require(!request.ApprovedByUserId.HasValue, 409, "intercompany_request_posted", "Use a linked correction for a posted pair.");
        if (request.WithdrawnAtUtc.HasValue) return request;
        request.Withdraw(Now);
        RecordPair(request.ReceivableEntityId, request.PayableEntityId, request.RequestId, "journal_withdrawn");
        await db.SaveChangesAsync(ct);
        return request;
    }

    private GlPostJournalCommand Command(IntercompanyJournalRequest r, AuthorizedEntityScope entity, bool receivable, Guid? originalJournal)
    {
        var functional = entity.Entity.FunctionalCurrencyCode;
        var rate = receivable ? r.ReceivableRate : r.PayableRate;
        var foreign = r.TransactionCurrency != functional;
        var amount = FxConversion.ConvertToFunctional(r.TransactionAmount, rate, 4);
        Require(amount > 0m && amount < 100_000_000_000_000m, 409, "intercompany_functional_amount_invalid",
            "Converted amount is outside supported posting precision.");
        var control = receivable ? r.DueFromAccountId : r.DueToAccountId;
        var offset = receivable ? r.ReceivableOffsetAccountId : r.PayableOffsetAccountId;
        var department = receivable ? r.ReceivableDepartmentId : r.PayableDepartmentId;
        var debitControl = receivable != originalJournal.HasValue;
        GlJournalLineInput Line(Guid account, bool debit, Guid? dept) => new(account, null, debit ? amount : 0m, debit ? 0m : amount,
            DepartmentId: dept, TransactionCurrencyCode: foreign ? r.TransactionCurrency : null, ExchangeRate: foreign ? rate : null,
            TransactionDebitAmount: foreign ? debit ? r.TransactionAmount : 0m : null,
            TransactionCreditAmount: foreign ? debit ? 0m : r.TransactionAmount : null);
        return new(TenantId, entity.Entity.LegalEntityId, functional, r.PostingDate, r.TransactionCurrency, r.Reason,
            GlSourceModules.Intercompany, "INTERCOMPANY_PAIR", r.RequestId.ToString("D"), $"intercompany:{r.RequestId:D}",
            [Line(control, debitControl, null), Line(offset, !debitControl, department)], Actor, Now,
            originalJournal.HasValue ? JournalEntryKinds.Reversal : JournalEntryKinds.Standard, originalJournal);
    }

    private static void ValidateDepartment(LegalEntity entity, GlAccount offset, Guid? departmentId)
    {
        Require(!entity.RequireDepartmentOnPnl || offset.AccountType is not (GlAccountTypes.Revenue or GlAccountTypes.Expense)
            || departmentId.HasValue, 400, "department_required_on_pnl",
            $"Department dimension is required on revenue/expense account '{offset.AccountCode}'.");
    }

    private async Task<(Guid ControlAccountId, GlAccount Offset)> ResolveAccountsAsync(Guid entity, Guid offsetId, string purpose, CancellationToken ct)
    {
        var mapped = await (from mapping in db.AccountMappings.AsNoTracking()
                            join account in db.GlAccounts.AsNoTracking()
                                on new { mapping.TenantId, mapping.LegalEntityId, mapping.AccountId } equals new { account.TenantId, account.LegalEntityId, account.AccountId }
                            where mapping.TenantId == TenantId && mapping.LegalEntityId == entity && mapping.PurposeCode == purpose
                            select account).SingleOrDefaultAsync(ct);
        Require(mapped is not null, 409, "intercompany_mapping_missing", $"Configure {purpose} in each relevant entity.");
        try
        {
            AccountMappingValidator.ValidateAccountForPurpose(purpose, mapped!, entity);
        }
        catch (InvalidOperationException ex)
        {
            throw new IntercompanyException(409, "intercompany_mapping_invalid", $"{purpose}: {ex.Message}");
        }
        var offset = await db.GlAccounts.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == TenantId && x.LegalEntityId == entity && x.AccountId == offsetId, ct);
        Require(offset is not null && offset.AllowPosting && offset.Status == MasterStatuses.Active && !offset.IsControlAccount
            && offset.AccountCategory is GlAccountCategories.General or GlAccountCategories.OperatingExpense or GlAccountCategories.SalesRevenue
            && !await db.AccountMappings.AnyAsync(x => x.TenantId == TenantId && x.LegalEntityId == entity
                && x.AccountId == offsetId && GlMappingPurposes.SubledgerControl.Contains(x.PurposeCode), ct),
            409, "intercompany_offset_not_eligible", "Each offset must be an active ordinary posting account, not a control account.");
        return (mapped!.AccountId, offset!);
    }

    private async Task<ResolvedExchangeRate> RateAsync(string currency, AuthorizedEntityScope entity, DateOnly date, CancellationToken ct)
    {
        var (rate, error) = await CurrencyService.ResolveApprovedRateAsync(db, TenantId, currency, entity.Entity.FunctionalCurrencyCode,
            ExchangeRateTypes.Accounting, date, ct);
        if (error is not null)
            throw new IntercompanyException(error.Status, error.Code, error.Message);
        return rate!;
    }

    private async Task<IntercompanyJournalRequest> FindRequestAsync(Guid entity, Guid requestId, string permission, CancellationToken ct)
    {
        await EntityAsync(entity, permission, ct);
        return await Requests.SingleOrDefaultAsync(x => x.RequestId == requestId
            && (x.ReceivableEntityId == entity || x.PayableEntityId == entity), ct)
            ?? throw new IntercompanyException(404, "intercompany_request_not_found", "Journal request was not found.");
    }

    private async Task<(AuthorizedEntityScope First, AuthorizedEntityScope Second)> PairScopesAsync(Guid first, Guid second, string permission, CancellationToken ct)
    {
        Require(first != second && first != Guid.Empty && second != Guid.Empty, 400, "intercompany_distinct_entities_required", "Select two distinct entities.");
        return (await EntityAsync(first, permission, ct), await EntityAsync(second, permission, ct));
    }

    private async Task<AuthorizedEntityScope> EntityAsync(Guid id, string permission, CancellationToken ct)
    {
        var result = await executor.ResolveEntityAsync(scope, id, permission, ct);
        if (!result.IsAllowed)
            throw new IntercompanyException(result.DenialReason == ScopeDenialReason.InsufficientPermission ? 403 : 404,
                result.ErrorCode!, "A selected entity is unavailable or your active grants do not allow this operation.");
        return result.Value!;
    }

    private Task LockAsync(string operation, Guid id, CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync(
        $"SELECT pg_advisory_xact_lock(hashtext({$"intercompany:{TenantId:D}:{operation}"}), hashtext({id.ToString("D")}))", ct);

    private async Task SaveRequestAsync(IntercompanyJournalRequest row, CancellationToken ct)
    {
        db.Add(row);
        RecordPair(row.ReceivableEntityId, row.PayableEntityId, row.RequestId, "journal_prepared");
        await db.SaveChangesAsync(ct);
    }

    private void RecordPair(Guid first, Guid second, Guid sourceId, string action)
    {
        foreach (var entity in new[] { first, second })
        {
            var payload = JsonSerializer.Serialize(new { PairId = sourceId, EntityId = entity });
            db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), TenantId, entity, Actor, $"INTERCOMPANY_{action.ToUpperInvariant()}",
                "INTERCOMPANY_PAIR", sourceId.ToString("D"), $"Recorded intercompany {action.Replace('_', ' ')}.", payload, Now));
            db.OutboxMessages.Add(OutboxMessage.Create(Guid.NewGuid(), TenantId, entity, $"finance.intercompany.{action}.v1",
                $"intercompany:{action}:{sourceId:D}:{entity:D}", payload, Now));
        }
    }

    private static string ValidateRequest(Guid id, DateOnly date, string reason)
    {
        Require(id != Guid.Empty && date.Year is >= 2000 and <= 2100 && !string.IsNullOrWhiteSpace(reason) && reason.Trim().Length <= 300,
            400, "intercompany_request_invalid", "Supply a request ID, a valid posting date and a reason of up to 300 characters.");
        return reason.Trim();
    }

    private static bool SameRegistration(string? left, string? right)
    {
        var a = new string((left ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        var b = new string((right ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        return a.Length is 15 or 16 && a == b;
    }

    private static void Require(bool condition, int status, string code, string message)
    {
        if (!condition) throw new IntercompanyException(status, code, message);
    }
}
