using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

internal static partial class PaymentsAndBankingEndpoints
{
    private static void MapBankPaymentSearch(IEndpointRouteBuilder app)
    {
        const int pageSize = 25;
        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/bank-statement-lines/{lineId:guid}/eligible-payments",
            (Guid tenantId, Guid entityId, Guid lineId, decimal? amount, DateOnly? paymentDate, string? reference, int? page,
                UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
                ExecuteReadScopeAsync(tenantId, entityId, ReconcilePermissions,
                    "You do not have permission to search bank reconciliation payments.", users, executor, http,
                    async (_, _, inner) =>
                    {
                        var index = page ?? 0;
                        var term = reference?.Trim().ToUpperInvariant();
                        if (index < 0 || index > int.MaxValue / pageSize || amount is <= 0m || term?.Length > 120)
                            return EndpointSupport.BadRequest(http, "invalid_bank_payment_search", "Provide a valid amount, reference and page.");
                        var line = await db.BankStatementLines.AsNoTracking().SingleOrDefaultAsync(l =>
                            l.TenantId == tenantId && l.LegalEntityId == entityId && l.BankStatementLineId == lineId, inner);
                        if (line is null)
                            return EndpointSupport.NotFound(http, "bank_statement_line_not_found", "Bank statement line was not found.");
                        if (line.Direction != BankStatementLineDirections.Debit || line.UnmatchedAmount <= 0m)
                            return Results.Ok(new EligibleBankPaymentsResponse([], false));
                        var candidates = db.SupplierPayments.AsNoTracking().Where(p =>
                            p.TenantId == tenantId && p.LegalEntityId == entityId && p.BankAccountId == line.BankAccountId &&
                            (p.Status == SupplierPaymentStatuses.Released || p.Status == SupplierPaymentStatuses.PartiallyReconciled) &&
                            p.RemainingClearingAmount > 0m);
                        if (amount.HasValue) candidates = candidates.Where(p => p.RemainingClearingAmount == amount.Value);
                        if (paymentDate.HasValue) candidates = candidates.Where(p => p.PaymentDate == paymentDate.Value);
                        if (!string.IsNullOrEmpty(term)) candidates = candidates.Where(p =>
                            (p.PaymentNumber ?? p.DraftCode).ToUpper().Contains(term) ||
                            (p.ReleaseReference != null && p.ReleaseReference.ToUpper().Contains(term)));
                        var items = await candidates.OrderByDescending(p => p.RemainingClearingAmount == line.UnmatchedAmount)
                            .ThenByDescending(p => p.PaymentDate).ThenByDescending(p => p.CreatedAtUtc).ThenBy(p => p.SupplierPaymentId)
                            .Skip(index * pageSize).Take(pageSize + 1)
                            .Select(p => new EligibleBankPaymentDto(p.SupplierPaymentId, p.PaymentNumber ?? p.DraftCode,
                                p.SupplierCodeSnapshot, p.PaymentDate, p.ReleaseReference, p.CurrencyCode, p.RemainingClearingAmount))
                            .ToListAsync(inner);
                        var more = items.Count > pageSize;
                        if (more) items.RemoveAt(pageSize);
                        return Results.Ok(new EligibleBankPaymentsResponse(items, more));
                    }, ct))
            .RequireAuthorization().WithName("SearchEligibleBankPayments").Produces<EligibleBankPaymentsResponse>()
            .ProducesProblem(400).ProducesProblem(403).ProducesProblem(404);
    }
}
