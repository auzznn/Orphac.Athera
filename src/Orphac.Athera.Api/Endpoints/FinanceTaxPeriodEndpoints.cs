using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Tax;

namespace Orphac.Athera.Api.Endpoints;

public static partial class FinanceEndpoints
{
    private static void MapTaxPeriodRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/tax-periods").RequireAuthorization();
        group.MapGet("", async (Guid tenantId, Guid entityId, UserManager<ApplicationUser> users, TenantScopeExecutor executor,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinancePeriodApprove],
                users, executor, http, async (_, _, inner) =>
                {
                    var rows = await db.TaxPeriods.AsNoTracking().Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId)
                        .OrderByDescending(p => p.StartDate).ThenBy(p => p.TaxPeriodId).ToListAsync(inner);
                    return Results.Ok(new TaxPeriodListResponse(rows.Select(ToTaxPeriodDto).ToList()));
                }, ct)).WithName("ListTaxPeriods").Produces<TaxPeriodListResponse>();

        group.MapPost("", async (Guid tenantId, Guid entityId, PrepareTaxPeriodRequest input, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId, [PermissionCodes.FinanceConfigManage],
                users, executor, http, async (scope, actor, inner) =>
                {
                    TaxPeriod period;
                    try { period = TaxPeriod.Propose(tenantId, entityId, input.Code, input.StartDate, input.EndDate, actor, input.Note); }
                    catch (ArgumentException ex) { return MapDomainError(http, ex, "tax_period_validation_failed"); }
                    db.TaxPeriods.Add(period);
                    RecordTaxPeriodEvent(db, period, actor, "REQUESTED", scope.EvaluatedAtUtc, period.RequestedStatus);
                    await db.SaveChangesAsync(inner);
                    return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/tax-periods", ToTaxPeriodDto(period));
                }, ct)).WithName("PrepareTaxPeriod").Produces<TaxPeriodDto>(StatusCodes.Status201Created);

        group.MapPost("/{taxPeriodId:guid}/request", async (Guid tenantId, Guid entityId, Guid taxPeriodId,
            RequestTaxPeriodStatus input, UserManager<ApplicationUser> users, TenantScopeExecutor executor,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId, [PermissionCodes.FinanceConfigManage],
                users, executor, http, async (scope, actor, inner) =>
                {
                    await TaxPeriod.LockCalendarAsync(db, entityId, inner);
                    var period = await db.TaxPeriods.SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.TaxPeriodId == taxPeriodId, inner);
                    if (period is null) return EndpointSupport.NotFound(http, "tax_period_not_found", "Tax period was not found.");
                    try { period.Request(input.Status, actor, input.Note); }
                    catch (InvalidOperationException ex) { return MapDomainError(http, ex, "tax_period_transition_invalid", StatusCodes.Status409Conflict); }
                    catch (ArgumentException ex) { return MapDomainError(http, ex, "tax_period_validation_failed"); }
                    RecordTaxPeriodEvent(db, period, actor, "REQUESTED", scope.EvaluatedAtUtc, period.RequestedStatus);
                    await db.SaveChangesAsync(inner);
                    return Results.Ok(ToTaxPeriodDto(period));
                }, ct)).WithName("RequestTaxPeriodStatus").Produces<TaxPeriodDto>();

        group.MapPost("/{taxPeriodId:guid}/decision", async (Guid tenantId, Guid entityId, Guid taxPeriodId,
            DecideTaxPeriodRequest input, UserManager<ApplicationUser> users, TenantScopeExecutor executor,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId, [PermissionCodes.FinancePeriodApprove],
                users, executor, http, async (scope, actor, inner) =>
                {
                    await TaxPeriod.LockCalendarAsync(db, entityId, inner);
                    var period = await db.TaxPeriods.SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.TaxPeriodId == taxPeriodId, inner);
                    if (period is null) return EndpointSupport.NotFound(http, "tax_period_not_found", "Tax period was not found.");
                    if (period.RequestedStatus is null || period.Version != input.Version)
                        return EndpointSupport.Conflict(http, "tax_period_request_changed", "The pending request changed. Reload before deciding.");
                    if (period.RequestedBy == actor)
                        return EndpointSupport.Forbidden(http, "four_eyes_violation", "The maker cannot decide their own tax period request.");
                    if (input.Approve && period.Status == TaxPeriod.Draft && await db.TaxPeriods.AnyAsync(p => p.TenantId == tenantId &&
                        p.LegalEntityId == entityId && (p.Status == TaxPeriod.Open || p.Status == TaxPeriod.Locked) &&
                        (p.Code == period.Code || (p.StartDate <= period.EndDate && p.EndDate >= period.StartDate)), inner))
                        return EndpointSupport.Conflict(http, "tax_period_overlap", "Tax periods may not overlap or reuse a published code.");
                    var requested = period.RequestedStatus;
                    try { period.Decide(actor, input.Approve, input.Note); }
                    catch (ArgumentException ex) { return MapDomainError(http, ex, "tax_period_validation_failed"); }
                    RecordTaxPeriodEvent(db, period, actor, input.Approve ? "APPROVED" : "REJECTED", scope.EvaluatedAtUtc, requested);
                    await db.SaveChangesAsync(inner);
                    return Results.Ok(ToTaxPeriodDto(period));
                }, ct)).RequireRecentAuth().WithName("DecideTaxPeriod").Produces<TaxPeriodDto>();
    }

    private static TaxPeriodDto ToTaxPeriodDto(TaxPeriod p) => new(p.TaxPeriodId, p.Code, p.StartDate, p.EndDate, p.Status,
        p.RequestedStatus, p.RequestedBy, p.RequestNote, p.DecidedBy, p.DecisionNote, p.Version);

    private static void RecordTaxPeriodEvent(AtheraDbContext db, TaxPeriod p, Guid actor, string action, DateTimeOffset now, string? requested) =>
        EndpointSupport.RecordAuditAndOutbox(db, p.TenantId, p.LegalEntityId, actor, $"TAX_PERIOD_{action}", "TAX_PERIOD",
            p.TaxPeriodId.ToString("D"), $"Tax period {p.Code}: {action} {requested}.", "finance.tax_period.changed.v1",
            $"tax:period:{p.TaxPeriodId:D}:{p.Version}", new { Period = ToTaxPeriodDto(p), RequestedStatus = requested }, now);
}
