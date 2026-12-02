using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

internal static partial class PaymentsAndBankingEndpoints
{
    private static void MapBankMatchingRules(IEndpointRouteBuilder app)
    {
        const string path = "/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/bank-accounts/{bankAccountId:guid}/matching-rules";
        string[] read = [.. ReadPermissions, PermissionCodes.FinancePeriodApprove];
        app.MapGet(path, (Guid tenantId, Guid entityId, Guid bankAccountId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteReadScopeAsync(tenantId, entityId, read, "You do not have permission to read bank matching rules.",
                users, executor, http, async (_, _, inner) =>
                {
                    if (await FindBankAsync(db, tenantId, entityId, bankAccountId, inner) is null)
                        return EndpointSupport.NotFound(http, "bank_account_not_found", "Bank account was not found.");
                    var revisions = RuleRevisions(db, tenantId, entityId, bankAccountId);
                    var active = await revisions.Where(r => r.Status == "APPROVED").OrderByDescending(r => r.Revision).FirstOrDefaultAsync(inner);
                    var pending = await revisions.SingleOrDefaultAsync(r => r.Status == "PENDING", inner);
                    return Results.Ok(new BankMatchingRuleState(active is null ? null : ToRuleRevision(active),
                        pending is null ? null : ToRuleRevision(pending)));
                }, ct)).RequireAuthorization().WithName("GetBankMatchingRules").Produces<BankMatchingRuleState>();

        app.MapPost(path, (Guid tenantId, Guid entityId, Guid bankAccountId, BankMatchingRuleProposal request,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, ITenantOutboxSignal signal,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteMutatingScopeAsync(tenantId, entityId, [PermissionCodes.FinanceConfigManage],
                "You do not have permission to propose bank matching rules.", users, executor, signal, http, async (_, actor, inner) =>
                {
                    await BankReconciliationCoordinator.LockStatementAccountAsync(db, bankAccountId, inner);
                    var bank = await FindBankAsync(db, tenantId, entityId, bankAccountId, inner);
                    if (bank is null)
                        return (EndpointSupport.NotFound(http, "bank_account_not_found", "Bank account was not found."), false);
                    var revisions = RuleRevisions(db, tenantId, entityId, bankAccountId);
                    if (await revisions.AnyAsync(r => r.Status == "PENDING", inner))
                        return (EndpointSupport.Conflict(http, "bank_rule_revision_pending", "Decide the existing proposal before creating another revision."), false);
                    var last = await revisions.Select(r => (int?)r.Revision).MaxAsync(inner) ?? 0;
                    var now = DateTimeOffset.UtcNow;
                    BankMatchingRuleSet revision;
                    try { revision = BankMatchingRuleSet.Propose(bank, last + 1, request.Rules, actor, now); }
                    catch (ArgumentException ex) { return (EndpointSupport.BadRequest(http, "invalid_bank_matching_rules", ex.Message), false); }
                    db.BankMatchingRuleSets.Add(revision);
                    AuditRuleRevision(db, revision, actor, now, "CASH_BANK_MATCHING_RULES_PROPOSED");
                    await db.SaveChangesAsync(inner);
                    return (Results.Ok(ToRuleRevision(revision)), false);
                }, ct)).RequireAuthorization().WithName("ProposeBankMatchingRules").Produces<BankMatchingRuleRevision>()
            .ProducesProblem(400).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);

        app.MapPost(path + "/{ruleSetId:guid}/decision", (Guid tenantId, Guid entityId, Guid bankAccountId, Guid ruleSetId,
            BankMatchingRuleDecision request, UserManager<ApplicationUser> users, TenantScopeExecutor executor, ITenantOutboxSignal signal,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteMutatingScopeAsync(tenantId, entityId, [PermissionCodes.FinancePeriodApprove],
                "You do not have permission to decide bank matching rules.", users, executor, signal, http, async (_, actor, inner) =>
                {
                    await BankReconciliationCoordinator.LockStatementAccountAsync(db, bankAccountId, inner);
                    var revision = await RuleRevisions(db, tenantId, entityId, bankAccountId).SingleOrDefaultAsync(r => r.RuleSetId == ruleSetId, inner);
                    if (revision is null)
                        return (EndpointSupport.NotFound(http, "bank_rule_revision_not_found", "Bank matching rule revision was not found."), false);
                    var now = DateTimeOffset.UtcNow;
                    try { revision.Decide(actor, request.Approve, request.Reason, now); }
                    catch (InvalidOperationException ex) { return (EndpointSupport.Conflict(http, "bank_rule_decision_not_allowed", ex.Message), false); }
                    catch (ArgumentException ex) { return (EndpointSupport.BadRequest(http, "invalid_bank_rule_decision", ex.Message), false); }
                    AuditRuleRevision(db, revision, actor, now, "CASH_BANK_MATCHING_RULES_DECIDED");
                    await db.SaveChangesAsync(inner);
                    return (Results.Ok(ToRuleRevision(revision)), false);
                }, ct)).RequireAuthorization().RequireRecentAuth().WithName("DecideBankMatchingRules").Produces<BankMatchingRuleRevision>()
            .ProducesProblem(400).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);

        const string suggestion = "/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/bank-statement-lines/{lineId:guid}/matching-rule";
        app.MapGet(suggestion, (Guid tenantId, Guid entityId, Guid lineId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteReadScopeAsync(tenantId, entityId, read, "You do not have permission to read bank matching suggestions.",
                users, executor, http, async (_, _, inner) =>
                {
                    var line = await db.BankStatementLines.AsNoTracking().SingleOrDefaultAsync(l => l.TenantId == tenantId
                        && l.LegalEntityId == entityId && l.BankStatementLineId == lineId, inner);
                    if (line is null)
                        return EndpointSupport.NotFound(http, "statement_line_not_found", "Bank statement line was not found.");
                    var active = await RuleRevisions(db, tenantId, entityId, line.BankAccountId).AsNoTracking()
                        .Where(r => r.Status == "APPROVED").OrderByDescending(r => r.Revision).FirstOrDefaultAsync(inner);
                    var rule = active?.Match(line);
                    return Results.Ok(new BankMatchingRuleSuggestion(rule is null ? null : active!.Revision, rule?.Action));
                }, ct)).RequireAuthorization().WithName("GetBankMatchingRuleSuggestion").Produces<BankMatchingRuleSuggestion>();
    }

    private static IQueryable<BankMatchingRuleSet> RuleRevisions(AtheraDbContext db, Guid tenantId, Guid entityId, Guid bankAccountId) =>
        db.BankMatchingRuleSets.Where(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.BankAccountId == bankAccountId);

    private static BankMatchingRuleRevision ToRuleRevision(BankMatchingRuleSet revision) =>
        new(revision.RuleSetId, revision.Revision, revision.Status, revision.RequestedByUserId, revision.DecidedByUserId,
            revision.DecisionReason, revision.Rules());

    private static void AuditRuleRevision(AtheraDbContext db, BankMatchingRuleSet revision, Guid actor, DateTimeOffset now, string eventType) =>
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), revision.TenantId, revision.LegalEntityId, actor, eventType,
            "BANK_MATCHING_RULE_SET", revision.RuleSetId.ToString("D"), $"Bank matching rules revision {revision.Revision}: {revision.Status}",
            JsonSerializer.Serialize(new { revision.BankAccountId, Revision = ToRuleRevision(revision) }), now));
}
