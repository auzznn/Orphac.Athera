using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

internal static partial class PaymentsAndBankingEndpoints
{
    private static void MapBankEntries(IEndpointRouteBuilder app)
    {
        const string path = "/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/bank-statement-lines/{lineId:guid}/entries";
        app.MapGet(path, (Guid tenantId, Guid entityId, Guid lineId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteReadScopeAsync(tenantId, entityId, [.. ReadPermissions, PermissionCodes.FinancePeriodApprove],
                "You do not have permission to read bank entry proposals.", users, executor, http, async (_, _, inner) =>
                {
                    var line = await db.BankStatementLines.AsNoTracking().SingleOrDefaultAsync(l => l.TenantId == tenantId
                        && l.LegalEntityId == entityId && l.BankStatementLineId == lineId, inner);
                    var bank = line is null ? null : await FindBankAsync(db, tenantId, entityId, line.BankAccountId, inner);
                    if (line is null || bank is null)
                        return EndpointSupport.NotFound(http, "statement_line_not_found", "Bank statement line was not found.");
                    var proposals = await BankEntries(db, tenantId, entityId, lineId).AsNoTracking()
                        .OrderByDescending(p => p.RequestedAtUtc).ToListAsync(inner);
                    var rules = await RuleRevisions(db, tenantId, entityId, line.BankAccountId).AsNoTracking()
                        .Where(r => r.Status == "APPROVED").OrderByDescending(r => r.Revision).FirstOrDefaultAsync(inner);
                    var action = line.Status == BankStatementLineStatuses.Unmatched ? rules?.Match(line)?.Action : null;
                    var type = action == BankMatchingRule.Charge ? GlAccountTypes.Expense : GlAccountTypes.Revenue;
                    var usedAccounts = proposals.Select(p => p.OffsetAccountId).ToArray();
                    var accounts = await db.GlAccounts.AsNoTracking()
                        .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId && (usedAccounts.Contains(a.AccountId)
                            || (action == BankMatchingRule.Charge || action == BankMatchingRule.Interest)
                            && a.AccountType == type && a.AllowPosting && !a.IsControlAccount && a.Status == MasterStatuses.Active))
                        .OrderBy(a => a.AccountCode)
                        .Select(a => new PaymentsGlAccountOptionDto(a.AccountId, a.AccountCode, a.Name, a.AccountCategory))
                        .ToListAsync(inner);
                    return Results.Ok(new BankEntryReviewDto(line.Amount.ToString("0.0000", CultureInfo.InvariantCulture),
                        bank.CurrencyCode, action, accounts, proposals.Select(ToBankEntry).ToArray()));
                }, ct)).RequireAuthorization().WithName("GetBankEntryProposals").Produces<BankEntryReviewDto>();

        app.MapPost(path, (Guid tenantId, Guid entityId, Guid lineId, ProposeBankEntryRequest request,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, ITenantOutboxSignal signal,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteMutatingScopeAsync(tenantId, entityId, [PermissionCodes.FinanceJournalPost],
                "You do not have permission to propose bank entries.", users, executor, signal, http, async (scope, actor, inner) =>
                {
                    var line = await BankEntryPosting.LockLineAsync(db, tenantId, entityId, lineId, inner);
                    if (line is null)
                        return (EndpointSupport.NotFound(http, "statement_line_not_found", "Bank statement line was not found."), false);
                    if (await BankStatementClose.IsFrozenAsync(db, line, inner))
                        return (EndpointSupport.Conflict(http, "bank_statement_frozen", "A reconciled statement cannot be changed."), false);
                    var bank = await FindBankAsync(db, tenantId, entityId, line.BankAccountId, inner);
                    var rule = await RuleRevisions(db, tenantId, entityId, line.BankAccountId).AsNoTracking()
                        .Where(r => r.Status == "APPROVED").OrderByDescending(r => r.Revision).FirstOrDefaultAsync(inner);
                    if (bank is null || rule is null)
                        return (EndpointSupport.Conflict(http, "bank_entry_rule_required", "An approved charge or interest rule is required."), false);
                    if (await BankEntries(db, tenantId, entityId, lineId).AnyAsync(p => p.Status != "REJECTED", inner))
                        return (EndpointSupport.Conflict(http, "bank_entry_already_proposed", "The statement line already has a pending or approved entry."), false);
                    var now = DateTimeOffset.UtcNow;
                    BankEntryProposal proposal;
                    try
                    {
                        proposal = BankEntryProposal.Propose(line, bank, rule, request.OffsetAccountId,
                            request.DepartmentId, request.BranchId, request.ProjectId, actor, now);
                    }
                    catch (InvalidOperationException ex)
                    {
                        return (EndpointSupport.Conflict(http, "bank_entry_rule_required", ex.Message), false);
                    }
                    var validation = await BankEntryPosting.PostAsync(db, proposal, line, bank, scope.Entity.FunctionalCurrencyCode,
                        actor, now, inner, validateOnly: true);
                    if (!validation.Succeeded)
                        throw new AbortedPaymentEndpointException(validation.FailureHttpStatus, validation.ErrorCode!, validation.ErrorDetail!);
                    db.BankEntryProposals.Add(proposal);
                    AuditBankEntry(db, proposal, actor, now, "CASH_BANK_ENTRY_PROPOSED");
                    await db.SaveChangesAsync(inner);
                    return (Results.Ok(ToBankEntry(proposal)), false);
                }, ct)).RequireAuthorization().WithName("ProposeBankEntry").Produces<BankEntryProposalDto>();

        app.MapPost(path + "/{proposalId:guid}/decision", (Guid tenantId, Guid entityId, Guid lineId, Guid proposalId,
            BankMatchingRuleDecision request, UserManager<ApplicationUser> users, TenantScopeExecutor executor,
            ITenantOutboxSignal signal, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteMutatingScopeAsync(tenantId, entityId, [PermissionCodes.FinancePeriodApprove],
                "You do not have permission to decide bank entries.", users, executor, signal, http, async (scope, actor, inner) =>
                {
                    var line = await BankEntryPosting.LockLineAsync(db, tenantId, entityId, lineId, inner);
                    var proposal = line is null ? null : await BankEntries(db, tenantId, entityId, lineId)
                        .SingleOrDefaultAsync(p => p.ProposalId == proposalId, inner);
                    if (line is null || proposal is null)
                        return (EndpointSupport.NotFound(http, "bank_entry_not_found", "Bank entry proposal was not found."), false);
                    if (proposal.DecidedByUserId == actor && (proposal.Status == "APPROVED") == request.Approve
                        && proposal.DecisionReason == request.Reason?.Trim())
                        return (Results.Ok(ToBankEntry(proposal)), false);
                    if (proposal.Status != "PENDING" || proposal.RequestedByUserId == actor)
                        return (EndpointSupport.Conflict(http, "bank_entry_decision_not_allowed", "Only a different user can decide a pending entry."), false);
                    var reason = request.Reason?.Trim();
                    if (string.IsNullOrEmpty(reason) || reason.Length > 500)
                        return (EndpointSupport.BadRequest(http, "bank_entry_reason_invalid", "Provide a decision reason of at most 500 characters."), false);

                    var now = DateTimeOffset.UtcNow;
                    Guid? journalId = null;
                    if (request.Approve)
                    {
                        if (await BankStatementClose.IsFrozenAsync(db, line, inner))
                            return (EndpointSupport.Conflict(http, "bank_statement_frozen", "A reconciled statement cannot be changed."), false);
                        var bank = await FindBankAsync(db, tenantId, entityId, line.BankAccountId, inner);
                        if (bank is null)
                            return (EndpointSupport.Conflict(http, "bank_entry_source_changed", "The bank account could not be resolved."), false);
                        var posting = await BankEntryPosting.PostAsync(db, proposal, line, bank, scope.Entity.FunctionalCurrencyCode, actor, now, inner);
                        if (!posting.Succeeded)
                            throw new AbortedPaymentEndpointException(posting.FailureHttpStatus, posting.ErrorCode!, posting.ErrorDetail!);
                        journalId = posting.Journal!.JournalId;
                        if (line.Direction == BankStatementLineDirections.Debit)
                            line.ApplyMatch(line.UnmatchedAmount, now);
                        else
                            line.ApplyInboundReceiptMatch(line.UnmatchedAmount, now);
                    }
                    proposal.Decide(actor, reason, now, journalId);
                    AuditBankEntry(db, proposal, actor, now, "CASH_BANK_ENTRY_DECIDED");
                    await db.SaveChangesAsync(inner);
                    return (Results.Ok(ToBankEntry(proposal)), request.Approve);
                }, ct)).RequireAuthorization().RequireRecentAuth().WithName("DecideBankEntry").Produces<BankEntryProposalDto>();
    }

    private static IQueryable<BankEntryProposal> BankEntries(AtheraDbContext db, Guid tenant, Guid entity, Guid line) =>
        db.BankEntryProposals.Where(p => p.TenantId == tenant && p.LegalEntityId == entity && p.BankStatementLineId == line);

    private static BankEntryProposalDto ToBankEntry(BankEntryProposal p) =>
        new(p.ProposalId, p.RuleSetId, p.Action, p.BankGlAccountId, p.OffsetAccountId, p.DepartmentId, p.BranchId, p.ProjectId,
            p.RequestedByUserId, p.Status, p.DecidedByUserId, p.DecisionReason, p.JournalId);

    private static void AuditBankEntry(AtheraDbContext db, BankEntryProposal p, Guid actor, DateTimeOffset now, string eventType) =>
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), p.TenantId, p.LegalEntityId, actor, eventType, "BANK_STATEMENT_ENTRY",
            p.ProposalId.ToString("D"), $"{p.Action}: {p.Status}", JsonSerializer.Serialize(new { p.BankStatementLineId, Entry = ToBankEntry(p) }), now));
}
