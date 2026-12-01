using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record CurrencyDto(
        string CurrencyCode,
        string Name,
        string Symbol,
        int DecimalPlaces,
        string Status,
        DateTimeOffset UpdatedAtUtc);

    public sealed record ExchangeRateDto(
        Guid ExchangeRateId,
        string FromCurrencyCode,
        string ToCurrencyCode,
        string RateType,
        DateOnly EffectiveDate,
        decimal Rate,
        string SourceReference,
        string Status,
        Guid CreatedByUserId,
        Guid? ApprovedByUserId,
        DateTimeOffset? ApprovedAtUtc,
        string? RejectionReason,
        DateTimeOffset CreatedAtUtc);

    public sealed record CurrenciesOverviewResponse(
        string FunctionalCurrencyCode,
        bool FunctionalCurrencyLocked,
        bool CanManage,
        bool CanApproveRates,
        IReadOnlyList<CurrencyDto> Currencies,
        IReadOnlyList<ExchangeRateDto> ExchangeRates);

    public sealed record UpsertCurrencyRequest(
        string CurrencyCode,
        string Name,
        string Symbol,
        int DecimalPlaces = 2,
        string? Status = null);

    public sealed record CreateExchangeRateRequest(
        string FromCurrencyCode,
        string ToCurrencyCode,
        string RateType,
        DateOnly EffectiveDate,
        decimal Rate,
        string SourceReference);

    public sealed record DecideExchangeRateRequest(
        string Decision,
        string? Reason);

    public sealed record UpdateFunctionalCurrencyRequest(
        string FunctionalCurrencyCode);

    public sealed record ResolvedExchangeRateDto(
        Guid? ExchangeRateId,
        string FromCurrencyCode,
        string ToCurrencyCode,
        string RateType,
        DateOnly EffectiveDate,
        decimal Rate,
        string SourceReference);

    private static void MapCurrencyEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance").RequireAuthorization();
        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage, PermissionCodes.ApRead, PermissionCodes.ProcurementRead, PermissionCodes.SalesRead];
        string[] manage = [PermissionCodes.FinanceConfigManage];
        string[] submitRate = [PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost];
        string[] approveRate = [PermissionCodes.FinanceJournalApprove, PermissionCodes.FinancePeriodApprove];

        group.MapGet("/currencies", (
            Guid tenantId,
            Guid entityId,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (scope, _, innerCt) =>
            {
                var entity = await db.LegalEntities.AsNoTracking()
                    .Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId)
                    .Select(e => new { e.FunctionalCurrencyCode })
                    .SingleAsync(innerCt);
                var hasPostings = await db.JournalEntries.AsNoTracking()
                    .AnyAsync(j => j.TenantId == tenantId && j.LegalEntityId == entityId, innerCt);
                var currencies = await db.Currencies.AsNoTracking()
                    .Where(c => c.TenantId == tenantId)
                    .OrderBy(c => c.CurrencyCode)
                    .ToListAsync(innerCt);
                var rates = await db.ExchangeRates.AsNoTracking()
                    .Where(r => r.TenantId == tenantId)
                    .OrderByDescending(r => r.EffectiveDate)
                    .ThenByDescending(r => r.CreatedAtUtc)
                    .Take(200)
                    .ToListAsync(innerCt);

                var currencyDtos = currencies.Select(c => new CurrencyDto(
                    c.CurrencyCode, c.Name, c.Symbol, c.DecimalPlaces, c.Status, c.UpdatedAtUtc)).ToList();
                if (!currencyDtos.Any(c => string.Equals(c.CurrencyCode, entity.FunctionalCurrencyCode, StringComparison.Ordinal)))
                {
                    currencyDtos.Insert(0, new CurrencyDto(
                        entity.FunctionalCurrencyCode,
                        entity.FunctionalCurrencyCode == "IDR" ? "Indonesian Rupiah" : entity.FunctionalCurrencyCode,
                        entity.FunctionalCurrencyCode == "IDR" ? "Rp" : entity.FunctionalCurrencyCode,
                        2,
                        MasterStatuses.Active,
                        scope.EvaluatedAtUtc));
                }

                return Results.Ok(new CurrenciesOverviewResponse(
                    entity.FunctionalCurrencyCode,
                    hasPostings,
                    scope.EffectivePermissions.Contains(PermissionCodes.FinanceConfigManage, StringComparer.Ordinal),
                    scope.EffectivePermissions.Any(p => approveRate.Contains(p, StringComparer.Ordinal)),
                    currencyDtos,
                    rates.Select(ToDto).ToList()));
            }, ct))
            .WithName("GetCurrenciesOverview")
            .Produces<CurrenciesOverviewResponse>();

        group.MapPost("/currencies", (
            Guid tenantId,
            Guid entityId,
            [FromBody] UpsertCurrencyRequest body,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (currency, err) = await CurrencyService.UpsertCurrencyAsync(
                    db, tenantId, entityId, body.CurrencyCode, body.Name, body.Symbol, body.DecimalPlaces, body.Status, actor, scope.EvaluatedAtUtc, innerCt);
                if (err is not null) throw new ReportsProblemException(err.Status, err.Code, err.Message);
                return Results.Ok(new CurrencyDto(
                    currency!.CurrencyCode, currency.Name, currency.Symbol, currency.DecimalPlaces, currency.Status, currency.UpdatedAtUtc));
            }, ct))
            .WithName("UpsertCurrency")
            .Produces<CurrencyDto>();

        group.MapPost("/exchange-rates", (
            Guid tenantId,
            Guid entityId,
            [FromBody] CreateExchangeRateRequest body,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, submitRate, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (rate, err) = await CurrencyService.CreateDraftRateAsync(
                    db, tenantId, entityId, scope.Entity.FunctionalCurrencyCode,
                    body.FromCurrencyCode, body.ToCurrencyCode, body.RateType, body.EffectiveDate, body.Rate, body.SourceReference,
                    actor, scope.EvaluatedAtUtc, innerCt);
                if (err is not null) throw new ReportsProblemException(err.Status, err.Code, err.Message);
                return Results.Created(string.Empty, ToDto(rate!));
            }, ct))
            .WithName("CreateExchangeRate")
            .Produces<ExchangeRateDto>(StatusCodes.Status201Created);

        group.MapPost("/exchange-rates/{rateId:guid}/decide", (
            Guid tenantId,
            Guid entityId,
            Guid rateId,
            [FromBody] DecideExchangeRateRequest body,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, approveRate, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (rate, err) = await CurrencyService.DecideRateAsync(
                    db, tenantId, entityId, rateId, body.Decision, body.Reason, actor, scope.EvaluatedAtUtc, innerCt);
                if (err is not null) throw new ReportsProblemException(err.Status, err.Code, err.Message);
                return Results.Ok(ToDto(rate!));
            }, ct))
            .WithName("DecideExchangeRate")
            .Produces<ExchangeRateDto>();

        group.MapGet("/exchange-rates/resolve", (
            Guid tenantId,
            Guid entityId,
            [FromQuery] string fromCurrencyCode,
            [FromQuery] string? toCurrencyCode,
            [FromQuery] string? rateType,
            [FromQuery] DateOnly asOfDate,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, read, users, executor, http, async (scope, _, innerCt) =>
            {
                var target = string.IsNullOrWhiteSpace(toCurrencyCode) ? scope.Entity.FunctionalCurrencyCode : toCurrencyCode;
                var (resolved, err) = await CurrencyService.ResolveApprovedRateAsync(
                    db, tenantId, fromCurrencyCode, target, rateType ?? ExchangeRateTypes.Accounting, asOfDate, innerCt);
                if (err is not null) throw new ReportsProblemException(err.Status, err.Code, err.Message);
                return Results.Ok(new ResolvedExchangeRateDto(
                    resolved!.ExchangeRateId, resolved.FromCurrencyCode, resolved.ToCurrencyCode, resolved.RateType,
                    resolved.EffectiveDate, resolved.Rate, resolved.SourceReference));
            }, ct))
            .WithName("ResolveExchangeRate")
            .Produces<ResolvedExchangeRateDto>();

        group.MapPut("/functional-currency", (
            Guid tenantId,
            Guid entityId,
            [FromBody] UpdateFunctionalCurrencyRequest body,
            [FromServices] UserManager<ApplicationUser> users,
            [FromServices] TenantScopeExecutor executor,
            [FromServices] AtheraDbContext db,
            HttpContext http,
            CancellationToken ct) =>
            ExecuteAsync(tenantId, entityId, manage, users, executor, http, async (scope, actor, innerCt) =>
            {
                var (entity, err) = await CurrencyService.SetEntityFunctionalCurrencyAsync(
                    db, tenantId, entityId, body.FunctionalCurrencyCode, actor, scope.EvaluatedAtUtc, innerCt);
                if (err is not null) throw new ReportsProblemException(err.Status, err.Code, err.Message);
                return Results.Ok(new { entity!.LegalEntityId, entity.FunctionalCurrencyCode });
            }, ct))
            .WithName("UpdateFunctionalCurrency");
    }

    private static ExchangeRateDto ToDto(ExchangeRate r) => new(
        r.ExchangeRateId,
        r.FromCurrencyCode,
        r.ToCurrencyCode,
        r.RateType,
        r.EffectiveDate,
        r.Rate,
        r.SourceReference,
        r.Status,
        r.CreatedByUserId,
        r.ApprovedByUserId,
        r.ApprovedAtUtc,
        r.RejectionReason,
        r.CreatedAtUtc);
}
