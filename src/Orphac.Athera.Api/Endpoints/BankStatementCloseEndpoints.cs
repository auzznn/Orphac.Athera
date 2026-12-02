using System.Globalization;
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
    private static void MapBankStatementClose(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/bank-statements/{statementId:guid}/reconcile",
            (Guid tenantId, Guid entityId, Guid statementId, ReconcileBankStatementRequest request, UserManager<ApplicationUser> users,
                TenantScopeExecutor executor, ITenantOutboxSignal signal, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
                ExecuteMutatingScopeAsync(tenantId, entityId, [PermissionCodes.FinancePeriodApprove],
                    "You do not have permission to finalize bank statement reconciliation.", users, executor, signal, http,
                    async (scope, actor, inner) =>
                    {
                        var statement = await db.BankStatements.AsNoTracking().SingleOrDefaultAsync(s => s.TenantId == tenantId
                            && s.LegalEntityId == entityId && s.BankStatementId == statementId, inner);
                        if (statement is null)
                            return (EndpointSupport.NotFound(http, "bank_statement_not_found", "Bank statement was not found."), false);
                        await BankReconciliationCoordinator.LockStatementAccountAsync(db, statement.BankAccountId, inner);
                        await BankStatementClose.LockAsync(db, statementId, inner);
                        var closed = await db.BankStatementCloses.AsNoTracking().SingleOrDefaultAsync(s => s.TenantId == tenantId
                            && s.LegalEntityId == entityId && s.BankStatementId == statementId, inner);
                        if (closed is not null)
                            return (Results.Ok(ToBankStatementClose(closed)), false);

                        var reason = request.Reason?.Trim();
                        if (string.IsNullOrEmpty(reason) || reason.Length > 500)
                            return (EndpointSupport.BadRequest(http, "bank_statement_reason_invalid", "Provide a reconciliation reason of at most 500 characters."), false);
                        var bank = await FindBankAsync(db, tenantId, entityId, statement.BankAccountId, inner);
                        if (bank is null || await db.BankAccounts.AnyAsync(b => b.TenantId == tenantId && b.LegalEntityId == entityId
                            && b.BankAccountId != statement.BankAccountId && b.GlAccountId == bank.GlAccountId, inner))
                            return (EndpointSupport.Conflict(http, "bank_statement_ledger_ambiguous", "Use an operating GL account dedicated to this bank account."), false);
                        var lines = db.BankStatementLines.Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.BankStatementId == statementId);
                        if (await lines.CountAsync(inner) != statement.LineCount || await lines.AnyAsync(l => l.ValueDate > statement.StatementDate
                            || l.Status != BankStatementLineStatuses.Matched || l.UnmatchedAmount != 0m || l.MatchedAmount != l.Amount, inner))
                            return (EndpointSupport.Conflict(http, "bank_statement_lines_unresolved", "Every statement line must be fully matched on or before the statement date."), false);
                        var balance = await BankStatementClose.LedgerBalanceAsync(db, statement, bank, scope.Entity.FunctionalCurrencyCode, inner);
                        if (balance != statement.ClosingBalance)
                            return (EndpointSupport.Conflict(http, "bank_statement_closing_balance_mismatch", FormattableString.Invariant(
                                $"Posted bank ledger balance {balance:0.0000} does not equal statement closing balance {statement.ClosingBalance:0.0000} {statement.CurrencyCode}.")), false);
                        var now = DateTimeOffset.UtcNow;
                        var close = BankStatementClose.Record(statement, bank, balance, actor, now, reason);
                        db.BankStatementCloses.Add(close);
                        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actor, "CASH_BANK_STATEMENT_RECONCILED",
                            "BANK_STATEMENT", statementId.ToString("D"), $"Reconciled and froze statement {statement.StatementNumber}.",
                            JsonSerializer.Serialize(ToBankStatementClose(close)), now));
                        await db.SaveChangesAsync(inner);
                        return (Results.Ok(ToBankStatementClose(close)), false);
                    }, ct))
            .RequireAuthorization().RequireRecentAuth().WithName("ReconcileBankStatement").Produces<BankStatementCloseDto>();
    }

    private static BankStatementCloseDto ToBankStatementClose(BankStatementClose close) =>
        new(close.GlAccountId, close.LedgerBalance.ToString("0.0000", CultureInfo.InvariantCulture), close.ReconciledByUserId,
            close.ReconciledAtUtc, close.Reason);
}
