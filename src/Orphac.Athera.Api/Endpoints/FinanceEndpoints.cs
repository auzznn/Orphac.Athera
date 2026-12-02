using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Tax;

namespace Orphac.Athera.Api.Endpoints;

public static partial class FinanceEndpoints
{
    public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        MapAccountRoutes(app);
        MapPeriodRoutes(app);
        MapFiscalYearRoutes(app);
        MapAccountMappingRoutes(app);
        MapTaxRoutes(app);
        MapAccountingBookRoutes(app);
        MapTaxPeriodRoutes(app);
        MapTaxRegisterRoutes(app);
        MapJournalRoutes(app);
        return app;
    }

    private static void MapAccountRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/accounts", async (
            Guid tenantId,
            Guid entityId,
            [FromQuery] string? type,
            [FromQuery] string? status,
            [FromQuery] bool? postableOnly,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var query = db.GlAccounts
                        .AsNoTracking()
                        .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId);

                    if (!string.IsNullOrWhiteSpace(type))
                    {
                        var normType = type.Trim().ToUpperInvariant();
                        query = query.Where(a => a.AccountType == normType);
                    }

                    if (!string.IsNullOrWhiteSpace(status))
                    {
                        var normStatus = status.Trim().ToUpperInvariant();
                        query = query.Where(a => a.Status == normStatus);
                    }

                    if (postableOnly == true)
                    {
                        query = query.Where(a => a.AllowPosting);
                    }

                    var rows = await query
                        .OrderBy(a => a.AccountCode)
                        .ToListAsync(innerCt);

                    return Results.Ok(new GlAccountListResponse(rows.Select(ToAccountDto).ToList()));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ListGlAccounts")
        .Produces<GlAccountListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/accounts", async (
            Guid tenantId,
            Guid entityId,
            CreateGlAccountRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            try
            {
                return await ExecuteFinanceScopeAsync(
                    tenantId,
                    entityId,
                    [PermissionCodes.FinanceConfigManage],
                    userManager,
                    scopeExecutor,
                    httpContext,
                    async (scope, actorUserId, innerCt) =>
                    {
                        if (request.ParentAccountId is { } parentId)
                        {
                            var parentExists = await db.GlAccounts
                                .AsNoTracking()
                                .AnyAsync(
                                    a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == parentId,
                                    innerCt);
                            if (!parentExists)
                            {
                                return EndpointSupport.BadRequest(httpContext, "parent_account_not_found", "Parent GL account was not found in this legal entity.");
                            }
                        }

                        GlAccount account;
                        try
                        {
                            account = GlAccount.Create(
                                Guid.NewGuid(),
                                tenantId,
                                entityId,
                                request.AccountCode,
                                request.Name,
                                request.AccountType,
                                request.AccountCategory,
                                request.ParentAccountId,
                                request.AllowPosting,
                                request.IsControlAccount,
                                scope.EvaluatedAtUtc);
                        }
                        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                        {
                            return MapDomainError(httpContext, ex, "invalid_gl_account");
                        }

                        db.GlAccounts.Add(account);
                        EndpointSupport.RecordAuditAndOutbox(
                            db,
                            tenantId,
                            entityId,
                            actorUserId,
                            "GL_ACCOUNT_CREATED",
                            "GL_ACCOUNT",
                            account.AccountId.ToString("D"),
                            $"Created GL account {account.AccountCode} ({account.Name})",
                            "finance.account.created.v1",
                            $"gl:account:create:{account.AccountId:D}",
                            new { account.AccountId, account.AccountCode, account.AccountType, account.AccountCategory, account.AllowPosting },
                            scope.EvaluatedAtUtc);

                        await db.SaveChangesAsync(innerCt);
                        return Results.Created(
                            $"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/accounts/{account.AccountId:D}",
                            ToAccountDto(account));
                    },
                    ct);
            }
            catch (Exception ex)
            {
                var mapped = EndpointSupport.MapPersistenceConflict(
                    httpContext,
                    ex,
                    "gl_account_code_conflict",
                    "A GL account with this code already exists in this legal entity.");
                if (mapped is not null)
                {
                    return mapped;
                }

                throw;
            }
        })
        .RequireAuthorization()
        .WithName("CreateGlAccount")
        .Produces<GlAccountDto>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPut("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/accounts/{accountId:guid}", async (
            Guid tenantId,
            Guid entityId,
            Guid accountId,
            UpdateGlAccountRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            try
            {
                return await ExecuteFinanceScopeAsync(
                    tenantId,
                    entityId,
                    [PermissionCodes.FinanceConfigManage],
                    userManager,
                    scopeExecutor,
                    httpContext,
                    async (scope, actorUserId, innerCt) =>
                    {
                        var account = await db.GlAccounts
                            .SingleOrDefaultAsync(
                                a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == accountId,
                                innerCt);
                        if (account is null)
                        {
                            return EndpointSupport.NotFound(httpContext, "gl_account_not_found", "GL account not found in this legal entity.");
                        }

                        if (account.Version != request.ExpectedVersion)
                        {
                            return EndpointSupport.Conflict(httpContext, "concurrency_conflict", "The GL account was modified concurrently; reload and retry.");
                        }

                        if (request.ParentAccountId is { } parentId)
                        {
                            var parentExists = await db.GlAccounts
                                .AsNoTracking()
                                .AnyAsync(
                                    a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == parentId,
                                    innerCt);
                            if (!parentExists)
                            {
                                return EndpointSupport.BadRequest(httpContext, "parent_account_not_found", "Parent GL account was not found in this legal entity.");
                            }
                        }

                        try
                        {
                            account.UpdateDetails(
                                request.Name,
                                request.AccountCategory,
                                request.ParentAccountId,
                                request.AllowPosting,
                                request.IsControlAccount,
                                scope.EvaluatedAtUtc);

                            if (!string.IsNullOrWhiteSpace(request.Status))
                            {
                                var targetStatus = request.Status.Trim().ToUpperInvariant();
                                if (targetStatus == MasterStatuses.Inactive)
                                {
                                    account.Deactivate(scope.EvaluatedAtUtc);
                                }
                                else if (targetStatus == MasterStatuses.Active)
                                {
                                    account.Activate(scope.EvaluatedAtUtc);
                                }
                                else
                                {
                                    return EndpointSupport.BadRequest(httpContext, "invalid_gl_account", $"Unsupported status '{request.Status}'.");
                                }
                            }
                        }
                        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                        {
                            return MapDomainError(httpContext, ex, "invalid_gl_account");
                        }

                        EndpointSupport.RecordAuditAndOutbox(
                            db,
                            tenantId,
                            entityId,
                            actorUserId,
                            "GL_ACCOUNT_UPDATED",
                            "GL_ACCOUNT",
                            account.AccountId.ToString("D"),
                            $"Updated GL account {account.AccountCode} ({account.Status})",
                            "finance.account.updated.v1",
                            $"gl:account:update:{account.AccountId:D}:{account.Version}",
                            new { account.AccountId, account.AccountCode, account.Status, account.AllowPosting, account.Version },
                            scope.EvaluatedAtUtc);

                        await db.SaveChangesAsync(innerCt);
                        return Results.Ok(ToAccountDto(account));
                    },
                    ct);
            }
            catch (Exception ex)
            {
                var mapped = EndpointSupport.MapPersistenceConflict(
                    httpContext,
                    ex,
                    "gl_account_code_conflict",
                    "Concurrent GL account modification detected.");
                if (mapped is not null)
                {
                    return mapped;
                }

                throw;
            }
        })
        .RequireAuthorization()
        .WithName("UpdateGlAccount")
        .Produces<GlAccountDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);
    }

    private static void MapPeriodRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/periods", async (
            Guid tenantId,
            Guid entityId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var periods = await db.FinancialPeriods
                        .AsNoTracking()
                        .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId)
                        .OrderByDescending(p => p.FiscalYear)
                        .ThenByDescending(p => p.PeriodNumber)
                        .ToListAsync(innerCt);

                    return Results.Ok(new FinancialPeriodListResponse(periods.Select(ToPeriodDto).ToList()));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ListFinancialPeriods")
        .Produces<FinancialPeriodListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/periods", async (
            Guid tenantId,
            Guid entityId,
            CreateFinancialPeriodRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            try
            {
                return await ExecuteFinanceScopeAsync(
                    tenantId,
                    entityId,
                    [PermissionCodes.FinanceConfigManage],
                    userManager,
                    scopeExecutor,
                    httpContext,
                    async (scope, actorUserId, innerCt) =>
                    {
                        var overlapping = await db.FinancialPeriods
                            .AsNoTracking()
                            .AnyAsync(
                                p => p.TenantId == tenantId
                                    && p.LegalEntityId == entityId
                                    && p.StartDate <= request.EndDate
                                    && p.EndDate >= request.StartDate
                                    && (p.PeriodNumber == 13) == (request.PeriodNumber == 13),
                                innerCt);
                        if (overlapping)
                        {
                            return EndpointSupport.Conflict(
                                httpContext,
                                "overlapping_period_dates",
                                "Fiscal period date range overlaps with an existing period in this legal entity.");
                        }

                        FinancialPeriod period;
                        try
                        {
                            period = FinancialPeriod.Create(
                                Guid.NewGuid(),
                                tenantId,
                                entityId,
                                request.PeriodCode,
                                request.FiscalYear,
                                request.PeriodNumber,
                                request.StartDate,
                                request.EndDate,
                                FinancialPeriodStatuses.Open,
                                scope.EvaluatedAtUtc);
                        }
                        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                        {
                            return MapDomainError(httpContext, ex, "invalid_financial_period");
                        }

                        db.FinancialPeriods.Add(period);
                        EndpointSupport.RecordAuditAndOutbox(
                            db,
                            tenantId,
                            entityId,
                            actorUserId,
                            "FINANCIAL_PERIOD_CREATED",
                            "FINANCIAL_PERIOD",
                            period.PeriodId.ToString("D"),
                            $"Opened fiscal period {period.PeriodCode} ({period.StartDate:yyyy-MM-dd}..{period.EndDate:yyyy-MM-dd})",
                            "finance.period.created.v1",
                            $"gl:period:create:{period.PeriodId:D}",
                            new { period.PeriodId, period.PeriodCode, period.FiscalYear, period.PeriodNumber, period.Status },
                            scope.EvaluatedAtUtc);

                        await db.SaveChangesAsync(innerCt);
                        return Results.Created(
                            $"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/periods/{period.PeriodId:D}",
                            ToPeriodDto(period));
                    },
                    ct);
            }
            catch (Exception ex)
            {
                var mapped = EndpointSupport.MapPersistenceConflict(
                    httpContext,
                    ex,
                    "financial_period_conflict",
                    "A fiscal period with this code or year/number already exists in this legal entity.");
                if (mapped is not null)
                {
                    return mapped;
                }

                throw;
            }
        })
        .RequireAuthorization()
        .WithName("CreateFinancialPeriod")
        .Produces<FinancialPeriodDto>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/periods/{periodId:guid}/soft-locks", async (
            Guid tenantId,
            Guid entityId,
            Guid periodId,
            SetPeriodSoftLocksRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceConfigManage],
                "Your active grants for this legal entity do not permit changing period soft locks.",
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    var period = await db.FinancialPeriods
                        .FromSqlInterpolated($"SELECT * FROM gl.financial_periods WHERE tenant_id = {tenantId} AND legal_entity_id = {entityId} AND period_id = {periodId} FOR UPDATE")
                        .SingleOrDefaultAsync(innerCt)
                        ?? throw new AbortedFinanceException(StatusCodes.Status404NotFound, "period_not_found", "Fiscal period was not found in this legal entity.");
                    try
                    {
                        period.SetSoftLocks(request.ApLocked, request.ArLocked, request.AllLocked, scope.EvaluatedAtUtc);
                    }
                    catch (InvalidOperationException ex)
                    {
                        throw new AbortedFinanceException(StatusCodes.Status409Conflict, "period_not_open", ex.Message);
                    }

                    EndpointSupport.RecordAuditAndOutbox(
                        db,
                        tenantId,
                        entityId,
                        actorUserId,
                        "GL_PERIOD_SOFT_LOCKS_CHANGED",
                        "FINANCIAL_PERIOD",
                        period.PeriodId.ToString("D"),
                        $"Soft locks for {period.PeriodCode}: AP={period.ApLocked}, AR={period.ArLocked}, ALL={period.AllLocked}",
                        "finance.period.soft_locks.v1",
                        $"gl:period:soft-locks:{period.PeriodId:D}:{period.Version}",
                        new { period.PeriodId, period.PeriodCode, period.ApLocked, period.ArLocked, period.AllLocked },
                        scope.EvaluatedAtUtc);
                    await db.SaveChangesAsync(innerCt);
                    return Results.Ok(ToPeriodDto(period));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("SetPeriodSoftLocks")
        .Produces<FinancialPeriodDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/periods/{periodId:guid}/close", async (
            Guid tenantId,
            Guid entityId,
            Guid periodId,
            CloseFinancialPeriodRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceConfigManage],
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    // One close gate for every close path (S21): same checks as /reports/periods/{id}/close.
                    var outcome = request.HardLock
                        ? await AccountingReportsService.LockPeriodPermanentlyAsync(db, tenantId, entityId, periodId, request.Note, actorUserId, scope.EvaluatedAtUtc, innerCt)
                        : await AccountingReportsService.ClosePeriodAsync(db, tenantId, entityId, periodId, request.Note, actorUserId, scope.EvaluatedAtUtc, innerCt);
                    if (!outcome.Succeeded)
                    {
                        return ProblemResults.Create(httpContext, outcome.StatusCode, outcome.ErrorCode!, outcome.Title!, outcome.Detail!);
                    }

                    return Results.Ok(ToPeriodDto(outcome.Period!));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("CloseFinancialPeriod")
        .Produces<FinancialPeriodDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);
    }

    private static void MapFiscalYearRoutes(IEndpointRouteBuilder app)
    {
        const string basePath = "/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/fiscal-years";

        app.MapGet(basePath, async (
            Guid tenantId,
            Guid entityId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var items = await FiscalYearService.ListAsync(db, tenantId, entityId, innerCt);
                    return Results.Ok(new FiscalYearListResponse(await ToFiscalYearDtosAsync(db, tenantId, entityId, items, innerCt)));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ListFiscalYears")
        .Produces<FiscalYearListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost(basePath, async (
            Guid tenantId,
            Guid entityId,
            CreateFiscalYearRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceConfigManage],
                "Your active grants for this legal entity do not permit creating fiscal years.",
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    var outcome = await FiscalYearService.CreateAsync(db, tenantId, entityId, request.FiscalYear, actorUserId, scope.EvaluatedAtUtc, innerCt);
                    return await FiscalYearResultAsync(db, tenantId, entityId, request.FiscalYear, outcome, innerCt);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("CreateFiscalYear")
        .Produces<FiscalYearDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost(basePath + "/{fiscalYear:int}/close", async (
            Guid tenantId,
            Guid entityId,
            int fiscalYear,
            [FromBody] CloseFiscalYearRequest? request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceConfigManage],
                "Your active grants for this legal entity do not permit closing fiscal years.",
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    var outcome = await FiscalYearService.CloseAsync(db, tenantId, entityId, scope.Entity.FunctionalCurrencyCode, fiscalYear, request?.Note, actorUserId, scope.EvaluatedAtUtc, innerCt);
                    return await FiscalYearResultAsync(db, tenantId, entityId, fiscalYear, outcome, innerCt);
                },
                ct);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("CloseFiscalYear")
        .Produces<FiscalYearDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost(basePath + "/{fiscalYear:int}/reopen", async (
            Guid tenantId,
            Guid entityId,
            int fiscalYear,
            ReopenFiscalYearRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost],
                "Your active grants for this legal entity do not permit requesting a fiscal-year reopen.",
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    // Reopen is a four-eyes request (OD-16); approval runs FiscalYearService.ReopenAsync.
                    var outcome = await PeriodReopenService.SubmitFiscalYearAsync(db, tenantId, entityId, fiscalYear, request.Reason, actorUserId, scope.EvaluatedAtUtc, innerCt);
                    if (!outcome.Succeeded)
                    {
                        throw new AbortedFinanceException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var dto = (await ReportsEndpoints.BuildReopenDtosAsync(db, tenantId, entityId, [outcome.Request!], actorUserId, scope.EffectivePermissions, innerCt)).Single();
                    return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/reports/reopen-requests/{dto.RequestId:D}", dto);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ReopenFiscalYear")
        .Produces<ReopenRequestDto>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> FiscalYearResultAsync(AtheraDbContext db, Guid tenantId, Guid entityId, int fiscalYear, FiscalYearOutcome outcome, CancellationToken ct)
    {
        if (!outcome.Succeeded)
        {
            throw new AbortedFinanceException(outcome.FailureHttpStatus, outcome.ErrorCode ?? "fiscal_year_operation_failed", outcome.ErrorDetail ?? "Fiscal year operation failed.");
        }

        var items = await FiscalYearService.ListAsync(db, tenantId, entityId, ct);
        var dtos = await ToFiscalYearDtosAsync(db, tenantId, entityId, items.Where(i => i.FiscalYear == fiscalYear).ToList(), ct);
        return Results.Ok(dtos.Single());
    }

    private static async Task<IReadOnlyList<FiscalYearDto>> ToFiscalYearDtosAsync(AtheraDbContext db, Guid tenantId, Guid entityId, IReadOnlyList<FiscalYearSummary> items, CancellationToken ct)
    {
        var journalIds = items.Where(i => i.ClosingJournalId.HasValue).Select(i => i.ClosingJournalId!.Value).ToList();
        var numbers = await db.JournalEntries.AsNoTracking()
            .Where(j => j.TenantId == tenantId && j.LegalEntityId == entityId && journalIds.Contains(j.JournalId))
            .ToDictionaryAsync(j => j.JournalId, j => j.JournalNumber, ct);
        var userIds = items.Where(i => i.ClosedByUserId.HasValue).Select(i => i.ClosedByUserId!.Value).Distinct().ToList();
        var names = await db.UserAccounts.AsNoTracking()
            .Where(u => userIds.Contains(u.UserId))
            .ToDictionaryAsync(u => u.UserId, u => u.DisplayName, ct);
        return items.Select(i => new FiscalYearDto(
            i.FiscalYear,
            i.Status,
            i.PeriodCount,
            i.ClosedPeriodCount,
            i.AdjustmentPeriodStatus,
            i.ClosingJournalId,
            i.ClosingJournalId is { } jid ? numbers.GetValueOrDefault(jid) : null,
            i.ClosedAtUtc,
            i.ClosedByUserId is { } uid ? names.GetValueOrDefault(uid) : null,
            i.ReopenedAtUtc,
            i.ReopenReason,
            i.Blockers)).ToList();
    }

    private static void MapAccountMappingRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/account-mappings", async (
            Guid tenantId,
            Guid entityId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var items = await (
                        from m in db.AccountMappings.AsNoTracking()
                        join a in db.GlAccounts.AsNoTracking()
                            on new { m.TenantId, m.LegalEntityId, m.AccountId }
                            equals new { a.TenantId, a.LegalEntityId, a.AccountId }
                        where m.TenantId == tenantId && m.LegalEntityId == entityId
                        orderby m.PurposeCode
                        select new AccountMappingDto(
                            m.MappingId,
                            m.PurposeCode,
                            m.AccountId,
                            a.AccountCode,
                            a.Name,
                            a.AccountType,
                            m.Notes,
                            m.UpdatedAtUtc,
                            m.Version))
                        .ToListAsync(innerCt);

                    return Results.Ok(new AccountMappingListResponse(items, GlMappingPurposes.All));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ListAccountMappings")
        .Produces<AccountMappingListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPut("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/account-mappings", async (
            Guid tenantId,
            Guid entityId,
            UpsertAccountMappingRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceConfigManage],
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    string purposeCode;
                    try
                    {
                        purposeCode = GlMappingPurposes.Normalize(request.PurposeCode);
                    }
                    catch (ArgumentException ex)
                    {
                        return EndpointSupport.BadRequest(httpContext, "invalid_mapping_purpose", ex.Message);
                    }

                    var account = await db.GlAccounts
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == request.AccountId,
                            innerCt);
                    if (account is null)
                    {
                        return EndpointSupport.NotFound(httpContext, "foreign_or_missing_account", "Target GL account was not found in this legal entity.");
                    }

                    var existing = await db.AccountMappings
                        .SingleOrDefaultAsync(
                            m => m.TenantId == tenantId && m.LegalEntityId == entityId && m.PurposeCode == purposeCode,
                            innerCt);

                    AccountMapping saved;
                    try
                    {
                        if (existing is null)
                        {
                            saved = AccountMapping.Create(
                                Guid.NewGuid(),
                                tenantId,
                                entityId,
                                purposeCode,
                                account,
                                request.Notes,
                                actorUserId,
                                scope.EvaluatedAtUtc);
                            db.AccountMappings.Add(saved);
                        }
                        else
                        {
                            existing.UpdateAccount(account, request.Notes, actorUserId, scope.EvaluatedAtUtc);
                            saved = existing;
                        }
                    }
                    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                    {
                        return MapDomainError(httpContext, ex, "invalid_account_mapping");
                    }

                    EndpointSupport.RecordAuditAndOutbox(
                        db,
                        tenantId,
                        entityId,
                        actorUserId,
                        "GL_ACCOUNT_MAPPING_SAVED",
                        "ACCOUNT_MAPPING",
                        saved.MappingId.ToString("D"),
                        $"Mapped {saved.PurposeCode} -> {account.AccountCode} ({account.Name})",
                        "finance.account_mapping.saved.v1",
                        $"gl:mapping:{saved.MappingId:D}:{saved.Version}",
                        new { saved.MappingId, saved.PurposeCode, saved.AccountId, account.AccountCode },
                        scope.EvaluatedAtUtc);

                    await db.SaveChangesAsync(innerCt);
                    return Results.Ok(new AccountMappingDto(
                        saved.MappingId,
                        saved.PurposeCode,
                        saved.AccountId,
                        account.AccountCode,
                        account.Name,
                        account.AccountType,
                        saved.Notes,
                        saved.UpdatedAtUtc,
                        saved.Version));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("UpsertAccountMapping")
        .Produces<AccountMappingDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
    }

    private static void MapTaxRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/tax-codes", async (
            Guid tenantId,
            Guid entityId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost, PermissionCodes.FinancePeriodApprove],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var items = await db.TaxCodes
                        .AsNoTracking()
                        .Where(t => t.TenantId == tenantId && t.LegalEntityId == entityId)
                        .OrderBy(t => t.Code)
                        .ThenByDescending(t => t.EffectiveFrom)
                        .ToListAsync(innerCt);

                    return Results.Ok(new TaxCodeListResponse(items.Select(ToTaxCodeDto).ToList(), TaxDeterminationEvaluator.Od07Disclaimer));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ListTaxCodes")
        .Produces<TaxCodeListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/tax-codes", async (
            Guid tenantId,
            Guid entityId,
            CreateTaxCodeRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            try
            {
                return await ExecuteFinanceScopeAsync(
                    tenantId,
                    entityId,
                    [PermissionCodes.FinanceConfigManage],
                    userManager,
                    scopeExecutor,
                    httpContext,
                    async (scope, actorUserId, innerCt) =>
                    {
                        if (request.TaxAccountId is { } accId)
                        {
                            var acc = await db.GlAccounts
                                .AsNoTracking()
                                .SingleOrDefaultAsync(
                                    a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == accId,
                                    innerCt);
                            if (acc is null || !acc.AllowPosting || acc.Status != MasterStatuses.Active)
                            {
                                return EndpointSupport.BadRequest(httpContext, "invalid_tax_account", "Tax account must be an active postable account in this legal entity.");
                            }
                        }

                        TaxCode taxCode;
                        try
                        {
                            taxCode = TaxCode.Create(
                                Guid.NewGuid(),
                                tenantId,
                                entityId,
                                request.Code,
                                request.Name,
                                request.TaxFamily,
                                request.Direction,
                                request.TreatmentClass,
                                request.NominalRatePercent,
                                request.TaxableBaseRatioNumerator,
                                request.TaxableBaseRatioDenominator,
                                request.RequiresDocumentaryEvidence,
                                request.RequiresCounterpartyNpwp,
                                request.TaxAccountId,
                                request.EffectiveFrom,
                                request.EffectiveTo,
                                TaxReviewStatuses.UnreviewedConfigurable,
                                request.StatutoryReferenceNote,
                                scope.EvaluatedAtUtc);
                            taxCode.Propose(actorUserId, request.EvidenceDocumentType);
                        }
                        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                        {
                            return MapDomainError(httpContext, ex, "invalid_tax_code");
                        }

                        db.TaxCodes.Add(taxCode);
                        EndpointSupport.RecordAuditAndOutbox(
                            db,
                            tenantId,
                            entityId,
                            actorUserId,
                            "TAX_CODE_PROPOSED",
                            "TAX_CODE",
                            taxCode.TaxCodeId.ToString("D"),
                            $"Proposed tax code version {taxCode.Code}.",
                            "finance.tax_code.proposed.v1",
                            $"tax:code:propose:{taxCode.TaxCodeId:D}",
                            ToTaxCodeDto(taxCode),
                            scope.EvaluatedAtUtc);

                        await db.SaveChangesAsync(innerCt);
                        return Results.Created(
                            $"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/tax-codes/{taxCode.TaxCodeId:D}",
                            ToTaxCodeDto(taxCode));
                    },
                    ct);
            }
            catch (Exception ex)
            {
                var mapped = EndpointSupport.MapPersistenceConflict(
                    httpContext,
                    ex,
                    "tax_code_conflict",
                    "A tax code with the same code and effective date already exists in this legal entity.");
                if (mapped is not null)
                {
                    return mapped;
                }

                throw;
            }
        })
        .RequireAuthorization()
        .WithName("CreateTaxCode")
        .Produces<TaxCodeDto>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/tax-codes/{taxCodeId:guid}/decision", async (
            Guid tenantId, Guid entityId, Guid taxCodeId, DecideTaxCodeRequest request,
            UserManager<ApplicationUser> userManager, TenantScopeExecutor scopeExecutor,
            AtheraDbContext db, HttpContext httpContext, CancellationToken ct) =>
        {
            try
            {
                return await ExecuteFinanceScopeAsync(tenantId, entityId, [PermissionCodes.FinancePeriodApprove],
                    userManager, scopeExecutor, httpContext, async (scope, actor, innerCt) =>
                    {
                        await TaxVersionResolver.LockEntityAsync(db, entityId, innerCt);
                        var code = await db.TaxCodes.SingleOrDefaultAsync(t => t.TenantId == tenantId &&
                            t.LegalEntityId == entityId && t.TaxCodeId == taxCodeId, innerCt);
                        if (code is null)
                            return EndpointSupport.NotFound(httpContext, "tax_code_not_found", "Tax code not found in this entity.");
                        if (code.Status != TaxCode.PendingApproval)
                            return EndpointSupport.Conflict(httpContext, "tax_code_not_pending", "Only a pending version can be decided.");
                        if (code.ProposedByUserId == actor)
                            return EndpointSupport.Forbidden(httpContext, "four_eyes_violation", "The maker cannot decide their own tax code.");
                        if (string.IsNullOrWhiteSpace(request.Note) || request.Note.Trim().Length > 300)
                            return EndpointSupport.BadRequest(httpContext, "tax_code_decision_note_required", "Supply a decision reason of up to 300 characters.");
                        if (request.Approve && code.TaxAccountId is { } accountId && !await db.GlAccounts.AnyAsync(a =>
                            a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == accountId &&
                            a.AllowPosting && a.Status == MasterStatuses.Active, innerCt))
                            return EndpointSupport.Conflict(httpContext, "invalid_tax_account", "Tax account must still be active and postable.");

                        var predecessor = request.Approve ? await db.TaxCodes.AsNoTracking()
                            .Where(t => t.TenantId == tenantId && t.LegalEntityId == entityId && t.Code == code.Code
                                && t.Status == MasterStatuses.Active && t.EffectiveTo == null && t.SupersededOn == null
                                && t.EffectiveFrom < code.EffectiveFrom)
                            .Select(t => (Guid?)t.TaxCodeId).SingleOrDefaultAsync(innerCt) : null;
                        code.Decide(actor, request.Approve, request.Note, scope.EvaluatedAtUtc);
                        var dto = ToTaxCodeDto(code);
                        EndpointSupport.RecordAuditAndOutbox(db, tenantId, entityId, actor,
                            request.Approve ? "TAX_CODE_APPROVED" : "TAX_CODE_REJECTED", "TAX_CODE", taxCodeId.ToString("D"),
                            $"Decided tax code version {code.Code}: {code.Status}.", "finance.tax_code.decided.v1",
                            $"tax:code:decision:{taxCodeId:D}", new { Version = dto, SupersededTaxCodeId = predecessor,
                                SupersededOn = predecessor.HasValue ? code.EffectiveFrom : (DateOnly?)null }, scope.EvaluatedAtUtc);
                        await db.SaveChangesAsync(innerCt);
                        return Results.Ok(dto);
                    }, ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.ExclusionViolation, ConstraintName: "ex_tax_code_active_dates" })
            {
                return EndpointSupport.Conflict(httpContext, "tax_code_overlap", "The effective dates overlap another active version of this code.");
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg &&
                pg.MessageText.StartsWith("tax_code_rollover_posted_conflict:", StringComparison.Ordinal))
            {
                return EndpointSupport.Conflict(httpContext, "tax_code_rollover_posted_conflict",
                    "A posted transaction already uses the open version on or after the proposed start.");
            }
            catch (Exception ex)
            {
                var mapped = EndpointSupport.MapPersistenceConflict(httpContext, ex, "tax_code_overlap",
                    "The effective dates overlap another active version of this code.");
                if (mapped is null)
                    throw;
                return mapped;
            }
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("DecideTaxCode")
        .Produces<TaxCodeDto>()
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/tax-codes/evaluate-preview", async (
            Guid tenantId,
            Guid entityId,
            EvaluateTaxPreviewRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    TaxCode? taxCode = null;
                    if (request.TaxCodeId is { } tid && tid != Guid.Empty)
                    {
                        taxCode = await TaxVersionResolver.ResolveAsync(db, tenantId, entityId, tid, request.TransactionDate, innerCt);
                        if (taxCode is null)
                        {
                            return EndpointSupport.NotFound(httpContext, "foreign_or_missing_tax_code", "Tax code not found in this legal entity.");
                        }
                    }

                    try
                    {
                        var env = TaxDeterminationEvaluator.Evaluate(
                            taxCode,
                            request.GrossAmount,
                            request.TransactionDate,
                            request.HasCounterpartyNpwp,
                            request.EvidenceProvided,
                            currencyScale: 0);

                        return Results.Ok(new EvaluateTaxPreviewResponse(
                            env.TaxCodeId,
                            env.Code,
                            env.TaxFamily,
                            env.Direction,
                            env.TreatmentClass,
                            env.GrossAmount,
                            env.TaxableBaseAmount,
                            env.NominalRatePercent,
                            env.EffectiveRatePercent,
                            env.TaxAmount,
                            env.ReviewStatus,
                            env.EvidenceStatus,
                            env.IsBlocked,
                            env.BlockedReason,
                            env.GovernanceDisclaimer,
                            env.EvidenceDocumentType));
                    }
                    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                    {
                        return MapDomainError(httpContext, ex, "invalid_tax_evaluation");
                    }
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("EvaluateTaxPreview")
        .Produces<EvaluateTaxPreviewResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
    }

    private static void MapJournalRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/journals", async (
            Guid tenantId,
            Guid entityId,
            [FromQuery] Guid? periodId,
            [FromQuery] Guid? bookId,
            [FromQuery] string? entryKind,
            [FromQuery] string? q,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var normalizedPage = page is null or < 1 ? 1 : page.Value;
                    var normalizedSize = pageSize is null or < 1 or > 100 ? 25 : pageSize.Value;
                    var search = q?.Trim().ToUpperInvariant();
                    var kindFilter = entryKind?.Trim().ToUpperInvariant();

                    var query = db.JournalEntries
                        .AsNoTracking()
                        .Where(j => j.TenantId == tenantId && j.LegalEntityId == entityId && j.AccountingBookId == bookId);

                    if (periodId is { } pid && pid != Guid.Empty)
                    {
                        query = query.Where(j => j.PeriodId == pid);
                    }

                    if (!string.IsNullOrEmpty(kindFilter))
                    {
                        query = query.Where(j => j.EntryKind == kindFilter);
                    }

                    if (!string.IsNullOrEmpty(search))
                    {
                        query = query.Where(j =>
                            j.JournalNumber.ToUpper().Contains(search)
                            || j.Description.ToUpper().Contains(search)
                            || j.SourceEventKey.ToUpper().Contains(search));
                    }

                    var totalCount = await query.CountAsync(innerCt);
                    var rows = await query
                        .OrderByDescending(j => j.PostedAtUtc)
                        .ThenByDescending(j => j.JournalNumber)
                        .Skip((normalizedPage - 1) * normalizedSize)
                        .Take(normalizedSize)
                        .ToListAsync(innerCt);

                    var periodIds = rows.Select(r => r.PeriodId).Distinct().ToList();
                    var periodMap = await db.FinancialPeriods
                        .AsNoTracking()
                        .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId && periodIds.Contains(p.PeriodId))
                        .ToDictionaryAsync(p => p.PeriodId, p => p.PeriodCode, innerCt);

                    var rowIds = rows.Select(r => r.JournalId).ToList();
                    var reversals = await db.JournalEntries
                        .AsNoTracking()
                        .Where(r => r.TenantId == tenantId
                            && r.LegalEntityId == entityId
                            && r.ReversalOfJournalId != null
                            && rowIds.Contains(r.ReversalOfJournalId.Value))
                        .ToDictionaryAsync(r => r.ReversalOfJournalId!.Value, r => r.JournalId, innerCt);

                    var dtos = rows.Select(j => new JournalListItemDto(
                        j.JournalId,
                        j.PeriodId,
                        periodMap.GetValueOrDefault(j.PeriodId, string.Empty),
                        j.JournalNumber,
                        j.EntryKind,
                        j.PostingDate,
                        j.CurrencyCode,
                        j.Description,
                        j.SourceModule,
                        j.SourceDocumentType,
                        j.SourceDocumentId,
                        j.SourceEventKey,
                        j.ReversalOfJournalId,
                        reversals.ContainsKey(j.JournalId),
                        reversals.TryGetValue(j.JournalId, out var revId) ? revId : null,
                        j.TotalDebit,
                        j.TotalCredit,
                        j.LineCount,
                        j.PostedByUserId,
                        j.PostedAtUtc,
                        j.AccountingBookId)).ToList();

                    return Results.Ok(new PagedJournalsResponse(dtos, totalCount, normalizedPage, normalizedSize));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ListJournals")
        .Produces<PagedJournalsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/journals/{journalId:guid}", async (
            Guid tenantId,
            Guid entityId,
            Guid journalId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var dto = await LoadJournalDetailDtoAsync(db, tenantId, entityId, journalId, idempotentReplay: false, innerCt);
                    return dto is null
                        ? EndpointSupport.NotFound(httpContext, "journal_not_found", "Journal entry was not found in this legal entity.")
                        : Results.Ok(dto);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("GetJournalDetail")
        .Produces<JournalDetailDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/journal-requests", async (
            Guid tenantId,
            Guid entityId,
            SubmitJournalRequestRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceJournalPost],
                "Your active grants for this legal entity do not permit preparing manual journal requests.",
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    var outcome = await JournalRequestCoordinator.SubmitStandardAsync(
                        db,
                        new SubmitJournalRequestCommand(
                            tenantId,
                            entityId,
                            scope.Entity.FunctionalCurrencyCode,
                            request.Reference,
                            request.PostingDate,
                            request.CurrencyCode,
                            request.Description,
                            request.AutoReverseOn,
                            (request.Lines ?? Array.Empty<JournalLineInputDto>())
                                .Select(l => new GlJournalLineInput(l.AccountId, l.Description, l.DebitAmount, l.CreditAmount, l.PartnerId, l.ItemId, l.TaxCodeId,
                                    l.DepartmentId, l.BranchId, l.ProjectId, l.TransactionCurrencyCode, l.ExchangeRate, l.TransactionDebitAmount, l.TransactionCreditAmount))
                                .ToList(),
                            actorUserId,
                            scope.EvaluatedAtUtc,
                            request.UseAdjustmentPeriod,
                            request.AccountingBookId),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Request is null)
                    {
                        throw new AbortedFinanceException(outcome.FailureHttpStatus, outcome.ErrorCode ?? "journal_request_submit_failed", outcome.ErrorDetail ?? "Failed submitting journal request.");
                    }

                    var dto = await BuildJournalRequestDetailDtoAsync(db, outcome.Request, outcome.Lines, actorUserId, scope.EffectivePermissions, innerCt);
                    var location = $"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/journal-requests/{outcome.Request.JournalRequestId:D}";
                    return outcome.IdempotentReplay ? Results.Ok(dto) : Results.Created(location, dto);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("SubmitJournalRequest")
        .Produces<JournalRequestDetailDto>(StatusCodes.Status201Created)
        .Produces<JournalRequestDetailDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/journals/{journalId:guid}/reversal-requests", async (
            Guid tenantId,
            Guid entityId,
            Guid journalId,
            SubmitJournalReversalRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceJournalPost],
                "Your active grants for this legal entity do not permit preparing journal reversal requests.",
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    var outcome = await JournalRequestCoordinator.SubmitReversalAsync(
                        db,
                        new SubmitJournalReversalCommand(
                            tenantId,
                            entityId,
                            scope.Entity.FunctionalCurrencyCode,
                            journalId,
                            request.ReversalPostingDate,
                            request.Reason,
                            actorUserId,
                            scope.EvaluatedAtUtc),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Request is null)
                    {
                        throw new AbortedFinanceException(outcome.FailureHttpStatus, outcome.ErrorCode ?? "journal_reversal_request_submit_failed", outcome.ErrorDetail ?? "Failed submitting journal reversal request.");
                    }

                    var dto = await BuildJournalRequestDetailDtoAsync(db, outcome.Request, outcome.Lines, actorUserId, scope.EffectivePermissions, innerCt);
                    return Results.Created(
                        $"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/journal-requests/{outcome.Request.JournalRequestId:D}",
                        dto);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("SubmitJournalReversalRequest")
        .Produces<JournalRequestDetailDto>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/journal-requests", async (
            Guid tenantId,
            Guid entityId,
            [FromQuery] string? status,
            [FromQuery] Guid? bookId,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceJournalApprove],
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var normalizedPage = page is null or < 1 ? 1 : page.Value;
                    var normalizedSize = pageSize is null or < 1 or > 100 ? 25 : pageSize.Value;
                    var statusFilter = status?.Trim().ToUpperInvariant();

                    var query = from r in db.JournalRequests.AsNoTracking()
                                join reqUser in db.UserAccounts.AsNoTracking()
                                    on r.RequestedByUserId equals reqUser.UserId
                                join decUser in db.UserAccounts.AsNoTracking()
                                    on r.DecidedByUserId equals decUser.UserId
                                    into decUserJoin
                                from decUser in decUserJoin.DefaultIfEmpty()
                                where r.TenantId == tenantId && r.LegalEntityId == entityId && r.AccountingBookId == bookId
                                select new { r, reqUser, decUser };

                    if (!string.IsNullOrWhiteSpace(statusFilter))
                    {
                        query = query.Where(x => x.r.Status == statusFilter);
                    }

                    var totalCount = await query.CountAsync(innerCt);
                    var rows = await query
                        .OrderByDescending(x => x.r.RequestedAtUtc)
                        .ThenByDescending(x => x.r.Reference)
                        .Skip((normalizedPage - 1) * normalizedSize)
                        .Take(normalizedSize)
                        .ToListAsync(innerCt);

                    var items = rows.Select(x => new JournalRequestListItemDto(
                        x.r.JournalRequestId,
                        x.r.Reference,
                        x.r.Kind,
                        x.r.Status,
                        x.r.PostingDate,
                        x.r.CurrencyCode,
                        x.r.Description,
                        x.r.TotalDebit,
                        x.r.AutoReverseOn,
                        x.r.ReversalOfJournalId,
                        x.r.RequestedByUserId,
                        x.reqUser.DisplayName,
                        x.r.RequestedAtUtc,
                        x.r.DecidedByUserId,
                        x.decUser != null ? x.decUser.DisplayName : null,
                        x.r.DecidedAtUtc,
                        x.r.PostedJournalId,
                        x.r.AutoReversalJournalId,
                        x.r.AccountingBookId)).ToList();

                    return Results.Ok(new PagedJournalRequestsResponse(items, totalCount, normalizedPage, normalizedSize));
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ListJournalRequests")
        .Produces<PagedJournalRequestsResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/journal-requests/{journalRequestId:guid}", async (
            Guid tenantId,
            Guid entityId,
            Guid journalRequestId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceJournalApprove],
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    var request = await db.JournalRequests
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.JournalRequestId == journalRequestId,
                            innerCt);
                    if (request is null)
                    {
                        return EndpointSupport.NotFound(httpContext, "journal_request_not_found", "Journal request was not found in this legal entity.");
                    }

                    var lines = await db.JournalRequestLines
                        .AsNoTracking()
                        .Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.JournalRequestId == journalRequestId)
                        .OrderBy(l => l.LineNumber)
                        .ToListAsync(innerCt);
                    var dto = await BuildJournalRequestDetailDtoAsync(db, request, lines, actorUserId, scope.EffectivePermissions, innerCt);
                    return Results.Ok(dto);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("GetJournalRequestDetail")
        .Produces<JournalRequestDetailDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/journal-requests/{journalRequestId:guid}/decision", async (
            Guid tenantId,
            Guid entityId,
            Guid journalRequestId,
            DecideJournalRequestRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceJournalApprove],
                "Your active grants for this legal entity do not permit approving or rejecting manual journal requests.",
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    var outcome = await JournalRequestCoordinator.DecideAsync(
                        db,
                        new DecideJournalRequestCommand(
                            tenantId,
                            entityId,
                            scope.Entity.FunctionalCurrencyCode,
                            journalRequestId,
                            request.Decision,
                            request.Reason,
                            actorUserId,
                            scope.EvaluatedAtUtc),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Request is null)
                    {
                        throw new AbortedFinanceException(outcome.FailureHttpStatus, outcome.ErrorCode ?? "journal_request_decision_failed", outcome.ErrorDetail ?? "Failed deciding journal request.");
                    }

                    var dto = await BuildJournalRequestDetailDtoAsync(db, outcome.Request, outcome.Lines, actorUserId, scope.EffectivePermissions, innerCt);
                    return Results.Ok(dto);
                },
                ct);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("DecideJournalRequest")
        .Produces<JournalRequestDetailDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/journal-requests/{journalRequestId:guid}/cancel", async (
            Guid tenantId,
            Guid entityId,
            Guid journalRequestId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingFinanceScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceJournalPost],
                "Your active grants for this legal entity do not permit cancelling manual journal requests.",
                userManager,
                scopeExecutor,
                httpContext,
                async (scope, actorUserId, innerCt) =>
                {
                    var outcome = await JournalRequestCoordinator.CancelAsync(
                        db,
                        new CancelJournalRequestCommand(tenantId, entityId, journalRequestId, actorUserId, scope.EvaluatedAtUtc),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Request is null)
                    {
                        throw new AbortedFinanceException(outcome.FailureHttpStatus, outcome.ErrorCode ?? "journal_request_cancel_failed", outcome.ErrorDetail ?? "Failed cancelling journal request.");
                    }

                    var dto = await BuildJournalRequestDetailDtoAsync(db, outcome.Request, outcome.Lines, actorUserId, scope.EffectivePermissions, innerCt);
                    return Results.Ok(dto);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("CancelJournalRequest")
        .Produces<JournalRequestDetailDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);
    }

    private static void MapAccountingBookRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/books", async (
            Guid tenantId, Guid entityId, UserManager<ApplicationUser> users, TenantScopeExecutor executor,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost,
                    PermissionCodes.FinanceJournalApprove, PermissionCodes.FinancePeriodApprove],
                users, executor, http, async (_, _, inner) =>
                {
                    var books = await db.AccountingBooks.AsNoTracking()
                        .Where(b => b.TenantId == tenantId && b.LegalEntityId == entityId)
                        .OrderBy(b => b.Code).ToListAsync(inner);
                    return Results.Ok(new AccountingBookListResponse(books.Select(b =>
                        new AccountingBookDto(b.BookId, b.LegalEntityId, b.Code, b.Name, b.Kind, b.Status)).ToList()));
                }, ct)).RequireAuthorization().WithName("ListAccountingBooks")
            .Produces<AccountingBookListResponse>();

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/books", async (
            Guid tenantId, Guid entityId, CreateAccountingBookRequest input, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId, [PermissionCodes.FinanceConfigManage],
                users, executor, http, async (_, actor, inner) =>
                {
                    try
                    {
                        var book = AccountingBook.Create(Guid.NewGuid(), tenantId, entityId, input.Code, input.Name, actor, DateTimeOffset.UtcNow);
                        if (await db.AccountingBooks.AnyAsync(b => b.TenantId == tenantId && b.LegalEntityId == entityId && b.Code == book.Code, inner))
                            return EndpointSupport.Conflict(http, "accounting_book_code_conflict", "An accounting book with this code already exists.");
                        db.AccountingBooks.Add(book);
                        await db.SaveChangesAsync(inner);
                        return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/finance/books/{book.BookId:D}",
                            new AccountingBookDto(book.BookId, entityId, book.Code, book.Name, book.Kind, book.Status));
                    }
                    catch (ArgumentException ex) { return MapDomainError(http, ex, "accounting_book_validation_failed"); }
                }, ct)).RequireAuthorization().WithName("CreateAccountingBook")
            .Produces<AccountingBookDto>(StatusCodes.Status201Created);

        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/books/{bookId:guid}/periods", async (
            Guid tenantId, Guid entityId, Guid bookId, UserManager<ApplicationUser> users, TenantScopeExecutor executor,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            await ExecuteFinanceScopeAsync(tenantId, entityId,
                [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost,
                    PermissionCodes.FinanceJournalApprove, PermissionCodes.FinancePeriodApprove],
                users, executor, http, async (_, _, inner) =>
                {
                    var rows = await (from bp in db.AccountingBookPeriods.AsNoTracking()
                                      join p in db.FinancialPeriods.AsNoTracking() on new { bp.TenantId, bp.LegalEntityId, bp.PeriodId } equals new { p.TenantId, p.LegalEntityId, p.PeriodId }
                                      where bp.TenantId == tenantId && bp.LegalEntityId == entityId && bp.BookId == bookId
                                      orderby p.FiscalYear, p.PeriodNumber
                                      select new AccountingBookPeriodDto(p.PeriodId, p.PeriodCode, p.FiscalYear, p.PeriodNumber, bp.Status, bp.ClosedByUserId, bp.ClosedAtUtc, bp.CloseNote, bp.Version)).ToListAsync(inner);
                    return Results.Ok(new AccountingBookPeriodListResponse(rows));
                }, ct)).RequireAuthorization().WithName("ListAccountingBookPeriods")
            .Produces<AccountingBookPeriodListResponse>();

        foreach (var action in new[] { "close", "reopen" })
        {
            app.MapPost($"/api/workspaces/{{tenantId:guid}}/entities/{{entityId:guid}}/finance/books/{{bookId:guid}}/periods/{{periodId:guid}}/{action}", async (
                Guid tenantId, Guid entityId, Guid bookId, Guid periodId, CloseAccountingBookPeriodRequest input,
                UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
                await ExecuteFinanceScopeAsync(tenantId, entityId, [PermissionCodes.FinancePeriodApprove],
                    users, executor, http, async (scope, actor, inner) =>
                    {
                        try
                        {
                            var row = await AccountingBookPeriod.LockAsync(db, tenantId, entityId, bookId, periodId, inner);
                            if (row is null) return EndpointSupport.NotFound(http, "accounting_book_period_not_found", "Book period was not found.");
                            if (action == "close") row.Close(actor, input.Reason, scope.EvaluatedAtUtc);
                            else row.Reopen(input.Reason);
                            var eventAction = action == "close" ? "CLOSED" : "REOPENED";
                            EndpointSupport.RecordAuditAndOutbox(db, tenantId, entityId, actor,
                                $"ACCOUNTING_BOOK_PERIOD_{eventAction}", "ACCOUNTING_BOOK_PERIOD", $"{bookId:D}/{periodId:D}",
                                $"Adjustment-book period {eventAction.ToLowerInvariant()}: {row.CloseNote}",
                                $"finance.accounting_book_period.{eventAction.ToLowerInvariant()}.v1",
                                $"gl:book-period:{bookId:D}:{periodId:D}:{row.Version}",
                                new { row.BookId, row.PeriodId, row.Status, row.Version, Reason = row.CloseNote }, scope.EvaluatedAtUtc);
                            await db.SaveChangesAsync(inner);
                            return Results.Ok(new AccountingBookPeriodTransitionDto(row.BookId, row.PeriodId, row.Status, row.Version));
                        }
                        catch (InvalidOperationException ex) { return MapDomainError(http, ex, "accounting_book_period_invalid", StatusCodes.Status409Conflict); }
                        catch (ArgumentException ex) { return MapDomainError(http, ex, "accounting_book_period_validation_failed"); }
                    }, ct)).RequireAuthorization().RequireRecentAuth().WithName($"AccountingBookPeriod{action}")
                .Produces<AccountingBookPeriodTransitionDto>();
        }
    }

    private static async Task<JournalRequestDetailDto> BuildJournalRequestDetailDtoAsync(
        AtheraDbContext db,
        JournalRequest request,
        IReadOnlyList<JournalRequestLine> lines,
        Guid actorUserId,
        IReadOnlyList<string> effectivePermissions,
        CancellationToken ct)
    {
        var accountIds = lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await db.GlAccounts
            .AsNoTracking()
            .Where(a => a.TenantId == request.TenantId && a.LegalEntityId == request.LegalEntityId && accountIds.Contains(a.AccountId))
            .ToDictionaryAsync(a => a.AccountId, a => new { a.AccountCode, a.Name }, ct);

        var journalIds = new[] { request.PostedJournalId, request.AutoReversalJournalId, request.ReversalOfJournalId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();
        var journalNumbers = await db.JournalEntries
            .AsNoTracking()
            .Where(j => j.TenantId == request.TenantId && j.LegalEntityId == request.LegalEntityId && journalIds.Contains(j.JournalId))
            .ToDictionaryAsync(j => j.JournalId, j => j.JournalNumber, ct);

        var userNames = await (from r in db.JournalRequests.AsNoTracking()
                               join reqUser in db.UserAccounts.AsNoTracking()
                                   on r.RequestedByUserId equals reqUser.UserId
                               join decUser in db.UserAccounts.AsNoTracking()
                                   on r.DecidedByUserId equals decUser.UserId
                                   into decUserJoin
                               from decUser in decUserJoin.DefaultIfEmpty()
                               where r.TenantId == request.TenantId
                                   && r.LegalEntityId == request.LegalEntityId
                                   && r.JournalRequestId == request.JournalRequestId
                               select new
                               {
                                   RequestedByDisplayName = reqUser.DisplayName,
                                   DecidedByDisplayName = decUser != null ? decUser.DisplayName : null
                               }).SingleAsync(ct);

        var lineDtos = lines
            .OrderBy(l => l.LineNumber)
            .Select(l =>
            {
                var account = accounts.GetValueOrDefault(l.AccountId);
                return new JournalLineDto(
                    l.LineId,
                    l.LineNumber,
                    l.AccountId,
                    account?.AccountCode ?? string.Empty,
                    account?.Name ?? string.Empty,
                    l.Description,
                    l.DebitAmount,
                    l.CreditAmount,
                    l.PartnerId,
                    l.ItemId,
                    l.TaxCodeId,
                    l.DepartmentId,
                    l.BranchId,
                    l.ProjectId,
                    l.TransactionCurrencyCode,
                    l.ExchangeRate,
                    l.TransactionDebitAmount,
                    l.TransactionCreditAmount);
            })
            .ToList();

        return new JournalRequestDetailDto(
            request.JournalRequestId,
            request.TenantId,
            request.LegalEntityId,
            request.Reference,
            request.Kind,
            request.Status,
            request.PostingDate,
            request.CurrencyCode,
            request.Description,
            request.TotalDebit,
            request.AutoReverseOn,
            request.ReversalOfJournalId,
            request.PayloadHash,
            request.RequestedByUserId,
            userNames.RequestedByDisplayName,
            request.RequestedAtUtc,
            request.DecidedByUserId,
            userNames.DecidedByDisplayName,
            request.DecidedAtUtc,
            request.DecisionReason,
            request.PostedJournalId,
            request.AutoReversalJournalId,
            request.Version,
            request.PostedJournalId is { } postedId ? journalNumbers.GetValueOrDefault(postedId) : null,
            request.AutoReversalJournalId is { } autoReversalId ? journalNumbers.GetValueOrDefault(autoReversalId) : null,
            request.ReversalOfJournalId is { } reversalOfId ? journalNumbers.GetValueOrDefault(reversalOfId) : null,
            request.Status == JournalRequestStatuses.Pending
                && actorUserId != request.RequestedByUserId
                && effectivePermissions.Contains(PermissionCodes.FinanceJournalApprove, StringComparer.Ordinal),
            request.Status == JournalRequestStatuses.Pending && actorUserId == request.RequestedByUserId,
            lineDtos,
            request.UseAdjustmentPeriod,
            request.AccountingBookId);
    }

    private static async Task<IResult> ExecuteMutatingFinanceScopeAsync(
        Guid tenantId,
        Guid entityId,
        string[] allowedPermissions,
        string deniedDetail,
        UserManager<ApplicationUser> userManager,
        TenantScopeExecutor scopeExecutor,
        HttpContext httpContext,
        Func<AuthorizedEntityScope, Guid, CancellationToken, Task<IResult>> action,
        CancellationToken ct)
    {
        HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
        if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
        {
            return EndpointSupport.Unauthenticated(httpContext);
        }

        try
        {
            var result = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                requiredPermission: null,
                async (scope, innerCt) =>
                {
                    if (!EndpointSupport.HasAnyPermission(scope.EffectivePermissions, allowedPermissions))
                    {
                        throw new AbortedFinanceException(StatusCodes.Status403Forbidden, "insufficient_entity_permission", deniedDetail);
                    }

                    return await action(scope, actorUserId, innerCt);
                },
                ct);

            return result.IsAllowed
                ? result.Value!
                : EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
        }
        catch (AbortedFinanceException abEx)
        {
            return MapFinanceFailure(httpContext, abEx.StatusCode, abEx.ErrorCode, abEx.ErrorDetail);
        }
        catch (Exception ex) when (IsUniqueConstraintViolation(ex))
        {
            var pgEx = (PostgresException)((DbUpdateException)ex).InnerException!;
            return pgEx.ConstraintName == "ux_journal_requests_live_reference"
                ? EndpointSupport.Conflict(httpContext, "journal_request_reference_conflict", "A live journal request with the same reference already exists.")
                : EndpointSupport.Conflict(httpContext, "journal_request_persistence_conflict", "Journal request persistence conflict occurred.");
        }
    }

    private static IResult MapFinanceFailure(HttpContext httpContext, int statusCode, string code, string detail) =>
        statusCode switch
        {
            StatusCodes.Status403Forbidden => EndpointSupport.Forbidden(httpContext, code, detail),
            StatusCodes.Status404NotFound => EndpointSupport.NotFound(httpContext, code, detail),
            StatusCodes.Status409Conflict => EndpointSupport.Conflict(httpContext, code, detail),
            _ => EndpointSupport.BadRequest(httpContext, code, detail)
        };

    private sealed class AbortedFinanceException(int statusCode, string errorCode, string errorDetail) : Exception(errorDetail)
    {
        public int StatusCode { get; } = statusCode;
        public string ErrorCode { get; } = errorCode;
        public string ErrorDetail { get; } = errorDetail;
    }

    private static async Task<IResult> ExecuteFinanceScopeAsync(
        Guid tenantId,
        Guid entityId,
        string[] allowedPermissions,
        UserManager<ApplicationUser> userManager,
        TenantScopeExecutor scopeExecutor,
        HttpContext httpContext,
        Func<AuthorizedEntityScope, Guid, CancellationToken, Task<IResult>> action,
        CancellationToken ct)
    {
        HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
        if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
        {
            return EndpointSupport.Unauthenticated(httpContext);
        }

        var result = await scopeExecutor.ExecuteInEntityAsync(
            actorUserId,
            tenantId,
            entityId,
            requiredPermission: null,
            async (scope, innerCt) =>
            {
                if (!EndpointSupport.HasAnyPermission(scope.EffectivePermissions, allowedPermissions))
                {
                    return EndpointSupport.Forbidden(
                        httpContext,
                        "insufficient_entity_permission",
                        "Your active grants for this legal entity do not permit this finance operation.");
                }

                return await action(scope, actorUserId, innerCt);
            },
            ct);

        return result.IsAllowed
            ? result.Value!
            : EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
    }

    private static bool IsUniqueConstraintViolation(Exception ex) =>
        ex is DbUpdateException dbEx && dbEx.InnerException is PostgresException pgEx && pgEx.SqlState == PostgresErrorCodes.UniqueViolation;

    private static IResult MapKernelFailure(HttpContext httpContext, GlPostingOutcome outcome)
    {
        var code = outcome.ErrorCode ?? "gl_posting_error";
        var detail = outcome.ErrorDetail ?? "GL posting failed.";
        return outcome.FailureHttpStatus switch
        {
            StatusCodes.Status404NotFound => EndpointSupport.NotFound(httpContext, code, detail),
            StatusCodes.Status409Conflict => EndpointSupport.Conflict(httpContext, code, detail),
            _ => EndpointSupport.BadRequest(httpContext, code, detail)
        };
    }

    private static IResult MapDomainError(HttpContext httpContext, Exception ex, string fallbackCode, int statusCode = StatusCodes.Status400BadRequest)
    {
        var msg = ex.Message ?? string.Empty;
        var sepIdx = msg.IndexOf(": ", StringComparison.Ordinal);
        var code = sepIdx > 0 && sepIdx <= 48 && msg[..sepIdx].All(c => char.IsLower(c) || char.IsDigit(c) || c == '_')
            ? msg[..sepIdx]
            : fallbackCode;
        var detail = sepIdx > 0 && code != fallbackCode ? msg[(sepIdx + 2)..] : msg;

        return statusCode switch
        {
            StatusCodes.Status409Conflict => EndpointSupport.Conflict(httpContext, code, detail),
            StatusCodes.Status404NotFound => EndpointSupport.NotFound(httpContext, code, detail),
            _ => EndpointSupport.BadRequest(httpContext, code, detail)
        };
    }

    private static async Task<JournalDetailDto?> LoadJournalDetailDtoAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid entityId,
        Guid journalId,
        bool idempotentReplay,
        CancellationToken ct)
    {
        var entry = await db.JournalEntries
            .AsNoTracking()
            .SingleOrDefaultAsync(
                j => j.TenantId == tenantId && j.LegalEntityId == entityId && j.JournalId == journalId,
                ct);
        if (entry is null)
        {
            return null;
        }

        var lines = await db.JournalLines
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.JournalId == entry.JournalId)
            .OrderBy(l => l.LineNumber)
            .ToListAsync(ct);

        var periodCode = await db.FinancialPeriods
            .AsNoTracking()
            .Where(p => p.PeriodId == entry.PeriodId)
            .Select(p => p.PeriodCode)
            .SingleOrDefaultAsync(ct);

        return await BuildJournalDetailDtoAsync(db, tenantId, entityId, entry, lines, periodCode, idempotentReplay, ct);
    }

    private static async Task<JournalDetailDto> BuildJournalDetailDtoAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid entityId,
        JournalEntry entry,
        IReadOnlyList<JournalLine> lines,
        string? periodCode,
        bool idempotentReplay,
        CancellationToken ct)
    {
        var accountIds = lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await db.GlAccounts
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId && accountIds.Contains(a.AccountId))
            .ToDictionaryAsync(a => a.AccountId, a => (a.AccountCode, a.Name), ct);

        var reversalId = await db.JournalEntries
            .AsNoTracking()
            .Where(j => j.TenantId == tenantId && j.LegalEntityId == entityId && j.ReversalOfJournalId == entry.JournalId)
            .Select(j => (Guid?)j.JournalId)
            .SingleOrDefaultAsync(ct);

        var lineDtos = lines
            .OrderBy(l => l.LineNumber)
            .Select(l =>
            {
                var acc = accounts.TryGetValue(l.AccountId, out var pair) ? pair : (AccountCode: string.Empty, Name: string.Empty);
                return new JournalLineDto(
                    l.LineId,
                    l.LineNumber,
                    l.AccountId,
                    acc.AccountCode,
                    acc.Name,
                    l.Description,
                    l.DebitAmount,
                    l.CreditAmount,
                    l.PartnerId,
                    l.ItemId,
                    l.TaxCodeId,
                    l.DepartmentId,
                    l.BranchId,
                    l.ProjectId,
                    l.TransactionCurrencyCode,
                    l.ExchangeRate,
                    l.TransactionDebitAmount,
                    l.TransactionCreditAmount);
            })
            .ToList();

        return new JournalDetailDto(
            entry.JournalId,
            entry.PeriodId,
            periodCode ?? string.Empty,
            entry.JournalNumber,
            entry.EntryKind,
            entry.PostingDate,
            entry.CurrencyCode,
            entry.Description,
            entry.SourceModule,
            entry.SourceDocumentType,
            entry.SourceDocumentId,
            entry.SourceEventKey,
            entry.PayloadHash,
            entry.ReversalOfJournalId,
            reversalId is not null,
            reversalId,
            entry.TotalDebit,
            entry.TotalCredit,
            entry.LineCount,
            entry.PostedByUserId,
            entry.PostedAtUtc,
            idempotentReplay,
            lineDtos,
            await db.JournalAuditNumbers.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.JournalId == entry.JournalId)
                .Select(a => (int?)a.AuditNumber)
                .SingleOrDefaultAsync(ct),
            entry.AccountingBookId);
    }

    private static GlAccountDto ToAccountDto(GlAccount a) =>
        new(
            a.AccountId,
            a.AccountCode,
            a.Name,
            a.AccountType,
            a.AccountCategory,
            a.NormalBalance,
            a.ParentAccountId,
            a.AllowPosting,
            a.IsControlAccount,
            a.Status,
            a.CreatedAtUtc,
            a.UpdatedAtUtc,
            a.Version);

    private static FinancialPeriodDto ToPeriodDto(FinancialPeriod p) =>
        new(
            p.PeriodId,
            p.PeriodCode,
            p.FiscalYear,
            p.PeriodNumber,
            p.StartDate,
            p.EndDate,
            p.Status,
            p.ClosedAtUtc,
            p.ClosedByUserId,
            p.CloseNote,
            p.UpdatedAtUtc,
            p.Version,
            p.ApLocked,
            p.ArLocked,
            p.AllLocked);

    private static TaxCodeDto ToTaxCodeDto(TaxCode t) =>
        new(
            t.TaxCodeId,
            t.Code,
            t.Name,
            t.TaxFamily,
            t.Direction,
            t.TreatmentClass,
            t.NominalRatePercent,
            t.TaxableBaseRatioNumerator,
            t.TaxableBaseRatioDenominator,
            t.RequiresDocumentaryEvidence,
            t.RequiresCounterpartyNpwp,
            t.TaxAccountId,
            t.EffectiveFrom,
            t.EffectiveTo,
            t.ReviewStatus,
            t.StatutoryReferenceNote,
            t.Status,
            t.UpdatedAtUtc,
            t.Version,
            t.EvidenceDocumentType,
            t.ProposedByUserId,
            t.DecidedByUserId,
            t.DecidedAtUtc,
            t.DecisionNote,
            t.SupersededOn);
}
