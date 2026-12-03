using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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
    private static void MapTaxRegisterRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/tax-registers/{register}")
            .RequireAuthorization();
        group.MapGet("", async (Guid tenantId, Guid entityId, string register, [AsParameters] TaxRegisterFilters filters,
            int? page, int? pageSize, UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db,
            HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId, [PermissionCodes.FinanceRead], users, executor, http,
                async (scope, _, inner) =>
                {
                    var index = page ?? 1;
                    var size = pageSize ?? 50;
                    if (index < 1 || size is < 1 or > 200 || (long)(index - 1) * size > int.MaxValue)
                        return EndpointSupport.BadRequest(http, "tax_register_invalid_page", "Use a positive page and a page size from 1 to 200.");
                    var (rows, error) = await TaxRegisterRowsAsync(db, tenantId, entityId, register, filters, http, inner);
                    if (error is not null) return error;
                    var count = await rows!.CountAsync(inner);
                    var items = await rows!.Skip((index - 1) * size).Take(size).ToListAsync(inner);
                    var root = $"/api/workspaces/{tenantId:D}/entities/{entityId:D}";
                    return Results.Ok(new TaxRegisterPage(items.Select(r => ToTaxRegisterItem(r, scope.EffectivePermissions, root)).ToList(),
                        index, size, count));
                }, ct)).WithName("ListTaxRegister").Produces<TaxRegisterPage>().ProducesProblem(400).ProducesProblem(403).ProducesProblem(404);

        group.MapGet("/export.csv", async (Guid tenantId, Guid entityId, string register, [AsParameters] TaxRegisterFilters filters,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId, [PermissionCodes.FinanceRead], users, executor, http,
                async (_, _, inner) =>
                {
                    var (rows, error) = await TaxRegisterRowsAsync(db, tenantId, entityId, register, filters, http, inner);
                    if (error is not null) return error;
                    var csv = new StringBuilder().AppendLine(TaxRegister.CsvHeader);
                    await foreach (var row in rows!.AsAsyncEnumerable().WithCancellation(inner))
                        csv.AppendLine(TaxRegister.ToCsv(row));
                    return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", $"tax-{register.ToLowerInvariant()}.csv");
                }, ct)).WithName("ExportTaxRegister").Produces(200, contentType: "text/csv")
            .ProducesProblem(400).ProducesProblem(403).ProducesProblem(404);
    }

    private sealed record TaxRegisterFilters(Guid? PeriodId, DateOnly? From, DateOnly? To, string? EvidenceStatus);

    private static async Task<(IQueryable<TaxRegisterRow>? Rows, IResult? Error)> TaxRegisterRowsAsync(AtheraDbContext db,
        Guid tenant, Guid entity, string register, TaxRegisterFilters filters, HttpContext http, CancellationToken ct)
    {
        if (register is not (TaxRegister.PpnInput or TaxRegister.PpnOutput or TaxRegister.PphWithholding or TaxRegister.Evidence))
            return (null, EndpointSupport.NotFound(http, "tax_register_not_found", "Unknown tax register."));
        if (filters.EvidenceStatus is not (null or TaxRegister.RequiredMissing or TaxRegister.NotRequired or TaxRegister.Supplied))
            return (null, EndpointSupport.BadRequest(http, "tax_register_invalid_evidence_status", "Unknown evidence status."));
        DateOnly start, end;
        if (filters.PeriodId is Guid periodId)
        {
            if (filters.From is not null || filters.To is not null)
                return (null, EndpointSupport.BadRequest(http, "tax_register_invalid_dates", "Select a tax period or a date range, not both."));
            var period = await db.TaxPeriods.AsNoTracking().SingleOrDefaultAsync(p => p.TenantId == tenant && p.LegalEntityId == entity
                && p.TaxPeriodId == periodId && (p.Status == TaxPeriod.Open || p.Status == TaxPeriod.Locked), ct);
            if (period is null) return (null, EndpointSupport.NotFound(http, "tax_period_not_found", "Published tax period was not found."));
            (start, end) = (period.StartDate, period.EndDate);
        }
        else
        {
            if (filters.From is not DateOnly from || filters.To is not DateOnly to || from > to)
                return (null, EndpointSupport.BadRequest(http, "tax_register_invalid_dates", "Select a tax period or supply valid inclusive dates."));
            (start, end) = (from, to);
        }
        IQueryable<TaxRegisterRow> rows = TaxRegister.Query(db, tenant, entity, register, start, end);
        if (filters.EvidenceStatus is string status)
            rows = rows.Where(r => r.EvidenceStatus == status);
        return (rows, null);
    }

    private static TaxRegisterItemDto ToTaxRegisterItem(TaxRegisterRow row, IReadOnlyList<string> permissions, string root)
    {
        var source = row.SourceType switch
        {
            "SUPPLIER_BILL" when permissions.Any(p => p is PermissionCodes.ApRead or PermissionCodes.ApManage
                or PermissionCodes.ApApprove or PermissionCodes.ApPost) => $"{root}/payables/bills/{row.SourceId:D}",
            "SUPPLIER_CREDIT" when row.ReturnId is Guid returnId && permissions.Any(p => p is PermissionCodes.ProcurementRead
                or PermissionCodes.ProcurementManage or PermissionCodes.ProcurementApprove or PermissionCodes.ReceivingRead
                or PermissionCodes.ReceivingManage or PermissionCodes.ReceivingAccept or PermissionCodes.InventoryRead
                or PermissionCodes.InventoryManage or PermissionCodes.QualityInspect or PermissionCodes.ApRead
                or PermissionCodes.ApManage or PermissionCodes.ApApprove or PermissionCodes.ApPost) => $"{root}/returns/{returnId:D}",
            "INVOICE" or "CREDIT_NOTE" => $"{root}/billing/invoices/{row.SourceId:D}",
            _ => null
        };
        return new(row.RowId, row.Register, row.TaxDate, row.SourceType, row.SourceId, row.SourceNumber, row.SourceLineId,
            row.OriginalSourceId, row.JournalId, row.TaxVersionId, row.TaxCode, row.Treatment, row.Currency,
            TaxRegister.Exact(row.BaseAmount), TaxRegister.Exact(row.TaxAmount), row.EvidenceStatus,
            row.EvidenceDocumentType, row.EvidenceReference, source,
            row.JournalId is Guid journal ? $"{root}/finance/journals/{journal:D}" : null);
    }
}
