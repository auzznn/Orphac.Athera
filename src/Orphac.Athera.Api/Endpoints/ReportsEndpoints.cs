using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    private static readonly string[] ReadPermissions =
    [
        PermissionCodes.FinanceRead,
        PermissionCodes.FinanceJournalPost,
        PermissionCodes.FinanceConfigManage
    ];

    private static readonly string[] ClosePermissions =
    [
        PermissionCodes.FinanceJournalPost,
        PermissionCodes.FinanceConfigManage
    ];

    public static void MapReportsEndpoints(this IEndpointRouteBuilder app)
    {
        MapOpeningEndpoints(app);
        MapDimensionsEndpoints(app);
        MapApArCompletenessEndpoints(app);
        MapInventoryOperationsEndpoints(app);
        MapRecurringAllocationEndpoints(app);
        MapBudgetEndpoints(app);
        MapCurrencyEndpoints(app);
        MapFxRevaluationEndpoints(app);
        MapFixedAssetEndpoints(app);
        MapRecognitionEndpoints(app);
        MapIntercompanyEndpoints(app);
        MapConsolidationEndpoints(app);
        var group = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/reports")
            .RequireAuthorization();

        group.MapGet("/overview", async (
            Guid tenantId,
            Guid entityId,
            [FromQuery] Guid? periodId,
            [FromQuery] Guid? fromPeriodId,
            [FromQuery] Guid? toPeriodId,
            [FromQuery] DateOnly? asOfDate,
            [FromQuery] Guid? departmentId,
            [FromQuery] Guid? branchId,
            [FromQuery] Guid? projectId,
            [FromQuery] string? groupByDimension,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            var scoped = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                requiredPermission: null,
                async (scope, innerCt) =>
                {
                    if (!scope.EffectivePermissions.Any(p => ReadPermissions.Contains(p, StringComparer.Ordinal)))
                    {
                        return (Allowed: false, Payload: (AccountingReportsOverviewResponse?)null);
                    }

                    var canClose = scope.EffectivePermissions.Any(p => ClosePermissions.Contains(p, StringComparer.Ordinal));
                    var canLock = scope.EffectivePermissions.Contains(PermissionCodes.FinanceConfigManage, StringComparer.Ordinal);
                    var effectiveAsOf = asOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));

                    AccountingReportsSnapshot snap;
                    try
                    {
                        snap = await AccountingReportsService.BuildSnapshotAsync(db, tenantId, entityId, periodId, effectiveAsOf, innerCt,
                            fromPeriodId, toPeriodId, departmentId, branchId, projectId, groupByDimension);
                    }
                    catch (InvalidOperationException ex) when (ex.Message.StartsWith("invalid_report_range", StringComparison.Ordinal))
                    {
                        return (Allowed: true, Payload: (AccountingReportsOverviewResponse?)null);
                    }

                    var dto = new AccountingReportsOverviewResponse(
                        canClose,
                        canLock,
                        new TrialBalanceReportDto(
                            snap.TrialBalance.PeriodId,
                            snap.TrialBalance.PeriodCode,
                            snap.TrialBalance.StartDate,
                            snap.TrialBalance.EndDate,
                            snap.TrialBalance.TotalOpeningDebit,
                            snap.TrialBalance.TotalOpeningCredit,
                            snap.TrialBalance.TotalPeriodDebit,
                            snap.TrialBalance.TotalPeriodCredit,
                            snap.TrialBalance.TotalEndingDebit,
                            snap.TrialBalance.TotalEndingCredit,
                            snap.TrialBalance.IsBalanced,
                            snap.TrialBalance.Rows.Select(r => new TrialBalanceRowDto(
                                r.AccountId, r.AccountCode, r.AccountName, r.AccountType, r.NormalBalance,
                                r.OpeningDebit, r.OpeningCredit, r.PeriodDebit, r.PeriodCredit, r.EndingDebit, r.EndingCredit)).ToList()),
                        new ProfitAndLossReportDto(
                            snap.ProfitAndLoss.TotalRevenue,
                            snap.ProfitAndLoss.TotalExpense,
                            snap.ProfitAndLoss.NetIncome,
                            snap.ProfitAndLoss.RevenueLines.Select(l => new StatementAccountLineDto(l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Amount)).ToList(),
                            snap.ProfitAndLoss.ExpenseLines.Select(l => new StatementAccountLineDto(l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Amount)).ToList()),
                        new BalanceSheetReportDto(
                            snap.BalanceSheet.TotalAssets,
                            snap.BalanceSheet.TotalLiabilities,
                            snap.BalanceSheet.TotalEquity,
                            snap.BalanceSheet.CurrentEarnings,
                            snap.BalanceSheet.PriorYearsUnclosedEarnings,
                            snap.BalanceSheet.TotalLiabilitiesAndEquity,
                            snap.BalanceSheet.IsBalanced,
                            snap.BalanceSheet.AssetLines.Select(l => new StatementAccountLineDto(l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Amount)).ToList(),
                            snap.BalanceSheet.LiabilityLines.Select(l => new StatementAccountLineDto(l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Amount)).ToList(),
                            snap.BalanceSheet.EquityLines.Select(l => new StatementAccountLineDto(l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Amount)).ToList()),
                        new CashFlowReportDto(
                            snap.CashFlow.NetIncome,
                            snap.CashFlow.OperatingActivities,
                            snap.CashFlow.InvestingActivities,
                            snap.CashFlow.FinancingActivities,
                            snap.CashFlow.NetChangeInCash,
                            snap.CashFlow.OpeningCash,
                            snap.CashFlow.ClosingCash,
                            snap.CashFlow.IsReconciled,
                            snap.CashFlow.OperatingLines.Select(l => new StatementAccountLineDto(l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Amount)).ToList(),
                            snap.CashFlow.FinancingLines.Select(l => new StatementAccountLineDto(l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Amount)).ToList()),
                        snap.FromPeriodId,
                        snap.ToPeriodId,
                        snap.Reconciliations.Select(r => new ControlReconciliationRowDto(
                            r.PurposeCode, r.ControlLabel, r.AccountCode, r.AccountName, r.AccountId,
                            r.GlBalance, r.SubledgerBalance, r.VarianceAmount, r.Status, r.OpenItemCount, r.Explanation)).ToList(),
                        new AgingBucketTotalsDto(
                            snap.ApAging.CurrentAmount, snap.ApAging.Days1To30Amount, snap.ApAging.Days31To60Amount,
                            snap.ApAging.Days61To90Amount, snap.ApAging.Over90Amount, snap.ApAging.TotalOpenAmount, snap.ApAging.OpenItemCount),
                        new AgingBucketTotalsDto(
                            snap.ArAging.CurrentAmount, snap.ArAging.Days1To30Amount, snap.ArAging.Days31To60Amount,
                            snap.ArAging.Days61To90Amount, snap.ArAging.Over90Amount, snap.ArAging.TotalOpenAmount, snap.ArAging.OpenItemCount),
                        snap.Periods.Select(p => new ReportPeriodDto(p.PeriodId, p.PeriodCode, p.FiscalYear, p.PeriodNumber, p.StartDate, p.EndDate, p.Status, p.CloseNote, p.ClosedAtUtc)).ToList(),
                        snap.CloseReviews.Select(r => new PeriodCloseReviewDto(
                            r.CloseReviewId, r.PeriodId, r.PeriodCodeSnapshot, r.ActionType,
                            r.TrialBalanceDebits, r.TrialBalanceCredits, r.IsTrialBalanceBalanced,
                            r.ReconciliationVarianceCount, r.TotalVarianceAmount, r.UnbilledGrniAmount, r.Reason, r.CreatedAtUtc)).ToList(),
                        snap.GroupByDimension,
                        snap.DimensionBreakdown?.Select(b => new DimensionPnlRowDto(
                            b.DimensionValueId, b.Code, b.Name, b.TotalRevenue, b.TotalExpense, b.NetIncome)).ToList());

                    return (Allowed: true, Payload: (AccountingReportsOverviewResponse?)dto);
                },
                ct);

            if (!scoped.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, scoped.DenialReason, scoped.ErrorCode);
            }

            if (!scoped.Value.Allowed)
            {
                return ProblemResults.Create(httpContext, 403, "reports_read_denied", "Reports access denied", "Requires finance.read permission on this legal entity.");
            }

            return scoped.Value.Payload is null
                ? ProblemResults.Create(httpContext, 400, "invalid_report_range", "Invalid report range", "Report range must stay inside one fiscal year and the from-period must not follow the to-period.")
                : Results.Ok(scoped.Value.Payload);
        })
        .WithName("GetAccountingReportsOverview")
        .Produces<AccountingReportsOverviewResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        group.MapGet("/accounts/{accountId:guid}/ledger", async (
            Guid tenantId,
            Guid entityId,
            Guid accountId,
            [FromQuery] DateOnly? fromDate,
            [FromQuery] DateOnly? toDate,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            var scoped = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                requiredPermission: null,
                async (scope, innerCt) =>
                {
                    if (!scope.EffectivePermissions.Any(p => ReadPermissions.Contains(p, StringComparer.Ordinal)))
                    {
                        return (Status: 403, Payload: (AccountLedgerDrilldownResponse?)null);
                    }

                    var acct = await db.GlAccounts.AsNoTracking()
                        .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.AccountId == accountId, innerCt);
                    if (acct is null) return (Status: 404, Payload: null);

                    var entries = await AccountingReportsService.GetAccountLedgerAsync(db, tenantId, entityId, accountId, fromDate, toDate, innerCt);
                    var dto = new AccountLedgerDrilldownResponse(
                        acct.AccountId,
                        acct.AccountCode,
                        acct.Name,
                        acct.NormalBalance,
                        entries.Select(e => new AccountLedgerEntryDto(
                            e.JournalId, e.JournalNumber, e.PostingDate, e.EntryKind,
                            e.SourceModule, e.SourceDocumentType, e.SourceDocumentId, e.Description,
                            e.DebitAmount, e.CreditAmount, e.RunningBalance)).ToList());
                    return (Status: 200, Payload: dto);
                },
                ct);

            if (!scoped.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, scoped.DenialReason, scoped.ErrorCode);
            }

            return scoped.Value.Status switch
            {
                200 => Results.Ok(scoped.Value.Payload),
                404 => ProblemResults.Create(httpContext, 404, "account_not_found", "Account not found", "GL account not found in this entity."),
                _ => ProblemResults.Create(httpContext, 403, "reports_read_denied", "Reports access denied", "Requires finance.read permission.")
            };
        })
        .WithName("GetAccountLedgerDrilldown")
        .Produces<AccountLedgerDrilldownResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        group.MapGet("/trial-balance/export.csv", async (
            Guid tenantId,
            Guid entityId,
            [FromQuery] Guid? periodId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            var scoped = await scopeExecutor.ExecuteInEntityAsync(
                actorUserId,
                tenantId,
                entityId,
                requiredPermission: null,
                async (scope, innerCt) =>
                {
                    if (!scope.EffectivePermissions.Any(p => ReadPermissions.Contains(p, StringComparer.Ordinal)))
                    {
                        return (Allowed: false, PeriodCode: "", Csv: "");
                    }

                    var asOf = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
                    var snap = await AccountingReportsService.BuildSnapshotAsync(db, tenantId, entityId, periodId, asOf, innerCt);
                    return (Allowed: true, PeriodCode: snap.TrialBalance.PeriodCode, Csv: AccountingReportsService.BuildTrialBalanceCsv(snap.TrialBalance));
                },
                ct);

            if (!scoped.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, scoped.DenialReason, scoped.ErrorCode);
            }

            if (!scoped.Value.Allowed)
            {
                return ProblemResults.Create(httpContext, 403, "reports_read_denied", "Reports access denied", "Requires finance.read permission.");
            }

            return Results.File(
                Encoding.UTF8.GetBytes(scoped.Value.Csv),
                "text/csv; charset=utf-8",
                $"trial-balance-{scoped.Value.PeriodCode}.csv");
        })
        .WithName("ExportTrialBalanceCsv")
        .Produces(StatusCodes.Status200OK, contentType: "text/csv")
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        group.MapPost("/periods/{periodId:guid}/close", async (
            Guid tenantId,
            Guid entityId,
            Guid periodId,
            [FromBody] ClosePeriodRequest? request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            ITenantOutboxSignal outboxSignal,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            PeriodCloseOutcome? capturedFailure = null;
            try
            {
                var scoped = await scopeExecutor.ExecuteInEntityAsync(
                    actorUserId,
                    tenantId,
                    entityId,
                    requiredPermission: null,
                    async (scope, innerCt) =>
                    {
                        if (!scope.EffectivePermissions.Any(p => ClosePermissions.Contains(p, StringComparer.Ordinal)))
                        {
                            capturedFailure = PeriodCloseOutcome.Fail(403, "period_close_denied", "Period close denied", "Requires finance.journal.post or finance.config.manage.");
                            throw new ReportsAbortException();
                        }

                        var res = await AccountingReportsService.ClosePeriodAsync(
                            db, tenantId, entityId, periodId, request?.Note, actorUserId, DateTimeOffset.UtcNow, innerCt);
                        if (!res.Succeeded)
                        {
                            capturedFailure = res;
                            throw new ReportsAbortException();
                        }

                        return res;
                    },
                    ct);

                if (!scoped.IsAllowed)
                {
                    return EndpointSupport.MapScopeDenial(httpContext, scoped.DenialReason, scoped.ErrorCode);
                }

                outboxSignal.NotifyTenant(tenantId);
                var r = scoped.Value!.Review!;
                return Results.Ok(new PeriodCloseReviewDto(
                    r.CloseReviewId, r.PeriodId, r.PeriodCodeSnapshot, r.ActionType,
                    r.TrialBalanceDebits, r.TrialBalanceCredits, r.IsTrialBalanceBalanced,
                    r.ReconciliationVarianceCount, r.TotalVarianceAmount, r.UnbilledGrniAmount, r.Reason, r.CreatedAtUtc));
            }
            catch (ReportsAbortException) when (capturedFailure is not null)
            {
                return ProblemResults.Create(httpContext, capturedFailure.StatusCode, capturedFailure.ErrorCode!, capturedFailure.Title!, capturedFailure.Detail!);
            }
        })
        .WithName("CloseReportPeriod")
        .Produces<PeriodCloseReviewDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        group.MapPost("/periods/{periodId:guid}/lock", async (
            Guid tenantId,
            Guid entityId,
            Guid periodId,
            [FromBody] LockPeriodRequest? request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
            if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
            {
                return EndpointSupport.Unauthenticated(httpContext);
            }

            PeriodCloseOutcome? capturedFailure = null;
            try
            {
                var scoped = await scopeExecutor.ExecuteInEntityAsync(
                    actorUserId,
                    tenantId,
                    entityId,
                    requiredPermission: PermissionCodes.FinanceConfigManage,
                    async (_, innerCt) =>
                    {
                        var res = await AccountingReportsService.LockPeriodPermanentlyAsync(
                            db, tenantId, entityId, periodId, request?.Note, actorUserId, DateTimeOffset.UtcNow, innerCt);
                        if (!res.Succeeded)
                        {
                            capturedFailure = res;
                            throw new ReportsAbortException();
                        }

                        return res;
                    },
                    ct);

                if (!scoped.IsAllowed)
                {
                    return EndpointSupport.MapScopeDenial(httpContext, scoped.DenialReason, scoped.ErrorCode);
                }

                var r = scoped.Value!.Review!;
                return Results.Ok(new PeriodCloseReviewDto(
                    r.CloseReviewId, r.PeriodId, r.PeriodCodeSnapshot, r.ActionType,
                    r.TrialBalanceDebits, r.TrialBalanceCredits, r.IsTrialBalanceBalanced,
                    r.ReconciliationVarianceCount, r.TotalVarianceAmount, r.UnbilledGrniAmount, r.Reason, r.CreatedAtUtc));
            }
            catch (ReportsAbortException) when (capturedFailure is not null)
            {
                return ProblemResults.Create(httpContext, capturedFailure.StatusCode, capturedFailure.ErrorCode!, capturedFailure.Title!, capturedFailure.Detail!);
            }
        })
        .WithName("LockReportPeriod")
        .Produces<PeriodCloseReviewDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        group.MapPost("/periods/{periodId:guid}/reopen", async (
            Guid tenantId,
            Guid entityId,
            Guid periodId,
            [FromBody] ReopenPeriodRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
            await ExecuteAsync(tenantId, entityId, ClosePermissions, userManager, scopeExecutor, httpContext, async (scope, actorUserId, innerCt) =>
            {
                var res = await PeriodReopenService.SubmitPeriodAsync(db, tenantId, entityId, periodId, request.Reason, actorUserId, scope.EvaluatedAtUtc, innerCt);
                Abort(res.Succeeded, res.FailureHttpStatus, res.ErrorCode, res.ErrorDetail);
                var dto = (await BuildReopenDtosAsync(db, tenantId, entityId, [res.Request!], actorUserId, scope.EffectivePermissions, innerCt)).Single();
                return Results.Created($"/api/workspaces/{tenantId:D}/entities/{entityId:D}/reports/reopen-requests/{dto.RequestId:D}", dto);
            }, ct))
        .WithName("ReopenReportPeriod")
        .Produces<ReopenRequestDto>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        group.MapGet("/reopen-requests", async (
            Guid tenantId,
            Guid entityId,
            [FromQuery] string? status,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
            await ExecuteAsync(tenantId, entityId, ReadPermissions, userManager, scopeExecutor, httpContext, async (scope, actorUserId, innerCt) =>
            {
                var query = PeriodReopenService.Query(db, tenantId, entityId);
                if (!string.IsNullOrWhiteSpace(status))
                {
                    var wanted = status.Trim().ToUpperInvariant();
                    query = query.Where(a => a.Status == wanted);
                }

                var items = await query.OrderByDescending(a => a.RequestedAtUtc).Take(50).ToListAsync(innerCt);
                return Results.Ok(new ReopenRequestListResponse(await BuildReopenDtosAsync(db, tenantId, entityId, items, actorUserId, scope.EffectivePermissions, innerCt)));
            }, ct))
        .WithName("ListReopenRequests")
        .Produces<ReopenRequestListResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden);

        group.MapPost("/reopen-requests/{requestId:guid}/decision", async (
            Guid tenantId,
            Guid entityId,
            Guid requestId,
            DecideReopenRequestRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            ITenantOutboxSignal outboxSignal,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var result = await ExecuteAsync(tenantId, entityId, [PermissionCodes.FinancePeriodApprove], userManager, scopeExecutor, httpContext, async (scope, actorUserId, innerCt) =>
            {
                var res = await PeriodReopenService.DecideAsync(db, tenantId, entityId, scope.Entity.FunctionalCurrencyCode, requestId,
                    request.Decision, request.Reason, actorUserId, scope.EvaluatedAtUtc, innerCt);
                Abort(res.Succeeded, res.FailureHttpStatus, res.ErrorCode, res.ErrorDetail);
                var dto = (await BuildReopenDtosAsync(db, tenantId, entityId, [res.Request!], actorUserId, scope.EffectivePermissions, innerCt)).Single();
                return Results.Ok(dto with { AffectedPeriodCodes = res.ReopenedPeriodCodes });
            }, ct);
            outboxSignal.NotifyTenant(tenantId);
            return result;
        })
        .RequireRecentAuth()
        .WithName("DecideReopenRequest")
        .Produces<ReopenRequestDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        group.MapPost("/reopen-requests/{requestId:guid}/cancel", async (
            Guid tenantId,
            Guid entityId,
            Guid requestId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
            await ExecuteAsync(tenantId, entityId, ClosePermissions, userManager, scopeExecutor, httpContext, async (scope, actorUserId, innerCt) =>
            {
                var res = await PeriodReopenService.CancelAsync(db, tenantId, entityId, requestId, actorUserId, scope.EvaluatedAtUtc, innerCt);
                Abort(res.Succeeded, res.FailureHttpStatus, res.ErrorCode, res.ErrorDetail);
                return Results.Ok((await BuildReopenDtosAsync(db, tenantId, entityId, [res.Request!], actorUserId, scope.EffectivePermissions, innerCt)).Single());
            }, ct))
        .WithName("CancelReopenRequest")
        .Produces<ReopenRequestDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        group.MapGet("/periods/{periodId:guid}/checklist", async (
            Guid tenantId,
            Guid entityId,
            Guid periodId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
            await ExecuteAsync(tenantId, entityId, ReadPermissions, userManager, scopeExecutor, httpContext, async (_, _, innerCt) =>
            {
                var checklist = await PeriodCloseChecklistService.BuildAsync(db, tenantId, entityId, periodId, innerCt);
                Abort(checklist is not null, 404, "period_not_found", "The requested financial period does not exist in this entity.");
                var userIds = checklist!.Items.Where(i => i.CompletedByUserId.HasValue).Select(i => i.CompletedByUserId!.Value).ToList();
                var names = await db.UserAccounts.AsNoTracking().Where(u => userIds.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.DisplayName, innerCt);
                var p = checklist.Period;
                return Results.Ok(new CloseChecklistDto(
                    p.PeriodId, p.PeriodCode, p.Status, p.ReopenCount, p.ApLocked, p.ArLocked, p.AllLocked, checklist.CanClose,
                    checklist.Items.Select(i => new CloseChecklistItemDto(i.Code, i.Required, i.Status, i.Detail,
                        i.CompletedByUserId is { } uid ? names.GetValueOrDefault(uid) : null, i.CompletedAtUtc)).ToList(),
                    checklist.DispatchedUninvoicedLines.Select(l => new DispatchedUninvoicedLineDto(
                        l.ShipmentLineId, l.ShipmentNumber, l.DispatchDate, l.CustomerName, l.ItemCode, l.ItemName,
                        l.DispatchedQuantity, l.InvoicedQuantity, l.UninvoicedQuantity, l.UninvoicedCogsAmount)).ToList(),
                    await StandardCostCloseReview.ListAsync(db, p, innerCt)));
            }, ct))
        .WithName("GetPeriodCloseChecklist")
        .Produces<CloseChecklistDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        group.MapPost("/periods/{periodId:guid}/checklist/dispatched-uninvoiced", async (
            Guid tenantId,
            Guid entityId,
            Guid periodId,
            AcknowledgeCloseTaskRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
            await ExecuteAsync(tenantId, entityId, ClosePermissions, userManager, scopeExecutor, httpContext, async (_, _, innerCt) =>
            {
                var exists = await db.FinancialPeriods.AsNoTracking().AnyAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PeriodId == periodId, innerCt);
                Abort(exists, 404, "period_not_found", "The requested financial period does not exist in this entity.");
                throw new ReportsProblemException(409, "recognition_required", "Prepare and approve the period recognition run in Finance.");
            }, ct))
        .WithName("AcknowledgeDispatchedUninvoiced")
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        group.MapPost("/periods/{periodId:guid}/checklist/standard-cost-variance", async (
            Guid tenantId,
            Guid entityId,
            Guid periodId,
            AcknowledgeCloseTaskRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
            await ExecuteAsync(tenantId, entityId, ClosePermissions, userManager, scopeExecutor, httpContext, async (scope, actorUserId, innerCt) =>
            {
                var res = await StandardCostCloseReview.AcknowledgeAsync(db, tenantId, entityId, periodId, request.Note, actorUserId, scope.EvaluatedAtUtc, innerCt);
                Abort(res.Ok, res.Status, res.Code, res.Detail);
                return Results.NoContent();
            }, ct))
        .RequireRecentAuth().WithName("AcknowledgeStandardCostVariance")
        .Produces(StatusCodes.Status204NoContent)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);
    }

    internal static async Task<IReadOnlyList<ReopenRequestDto>> BuildReopenDtosAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, IReadOnlyList<DocumentApproval> requests, Guid actorUserId,
        IReadOnlyList<string> permissions, CancellationToken ct)
    {
        var periods = await db.FinancialPeriods.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId)
            .ToListAsync(ct);
        var userIds = requests.Select(r => r.RequestedByUserId).Concat(requests.Where(r => r.DecidedByUserId.HasValue).Select(r => r.DecidedByUserId!.Value)).Distinct().ToList();
        var names = await db.UserAccounts.AsNoTracking().Where(u => userIds.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.DisplayName, ct);
        var canApprove = permissions.Contains(PermissionCodes.FinancePeriodApprove, StringComparer.Ordinal);
        return requests.Select(r =>
        {
            var target = periods.Single(p => p.PeriodId == r.SourceDocumentId);
            var pending = r.Status == DocumentApprovalStatuses.Pending;
            var affected = pending
                ? periods.Where(p => p.OrderKey > target.OrderKey && p.Status == FinancialPeriodStatuses.Closed).OrderBy(p => p.OrderKey).Select(p => p.PeriodCode).Prepend(target.PeriodCode).ToList()
                : [];
            return new ReopenRequestDto(
                r.ApprovalId, r.SourceDocumentType, r.Status, target.PeriodId, target.PeriodCode, target.FiscalYear, r.RequestSummary,
                r.RequestedByUserId, names.GetValueOrDefault(r.RequestedByUserId) ?? string.Empty, r.RequestedAtUtc,
                r.DecidedByUserId is { } d ? names.GetValueOrDefault(d) : null, r.DecidedAtUtc, r.DecisionReason,
                pending && canApprove && r.RequestedByUserId != actorUserId,
                pending && r.RequestedByUserId == actorUserId,
                affected);
        }).ToList();
    }

    private static void Abort(bool ok, int status, string? code, string? detail)
    {
        if (!ok) throw new ReportsProblemException(status, code ?? "reports_operation_failed", detail ?? "Operation failed.");
    }

    /// <summary>Runs inside the entity scope transaction; a ReportsProblemException rolls the transaction back and becomes a problem response.</summary>
    private static async Task<IResult> ExecuteAsync(
        Guid tenantId, Guid entityId, string[] allowedPermissions, UserManager<ApplicationUser> userManager, TenantScopeExecutor scopeExecutor,
        HttpContext httpContext, Func<AuthorizedEntityScope, Guid, CancellationToken, Task<IResult>> action, CancellationToken ct)
    {
        HealthAndAuthEndpoints.SetNoStoreHeaders(httpContext);
        if (!EndpointSupport.TryGetActorUserId(userManager, httpContext, out var actorUserId))
        {
            return EndpointSupport.Unauthenticated(httpContext);
        }

        try
        {
            var scoped = await scopeExecutor.ExecuteInEntityAsync(actorUserId, tenantId, entityId, requiredPermission: null, async (scope, innerCt) =>
            {
                Abort(scope.EffectivePermissions.Any(p => allowedPermissions.Contains(p, StringComparer.Ordinal)), 403,
                    "insufficient_entity_permission", "Your active grants for this legal entity do not permit this operation.");
                return await action(scope, actorUserId, innerCt);
            }, ct);
            return scoped.IsAllowed ? scoped.Value! : EndpointSupport.MapScopeDenial(httpContext, scoped.DenialReason, scoped.ErrorCode);
        }
        catch (ReportsProblemException ex)
        {
            return ProblemResults.Create(httpContext, ex.Status, ex.Code, ex.Code, ex.Message);
        }
    }

    private sealed class ReportsProblemException(int status, string code, string detail) : Exception(detail)
    {
        public int Status { get; } = status;
        public string Code { get; } = code;
    }

    private sealed class ReportsAbortException : Exception { }
}
