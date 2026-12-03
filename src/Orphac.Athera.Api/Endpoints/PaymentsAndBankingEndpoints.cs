using Microsoft.AspNetCore.Identity;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.AccountsPayable;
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
    private const string Od06DefaultNotice =
        "OD-06 safe defaults active (ATH-CR-008): generating simulated payment files never transfers funds or clears AP/Bank; four-eyes release with explicit reference posts Dr 2100 / Cr 1120, and exact bank statement matching posts Dr 1120 / Cr 1110.";

    private static readonly string[] ReadPermissions =
    [
        PermissionCodes.ApRead,
        PermissionCodes.ApManage,
        PermissionCodes.ApApprove,
        PermissionCodes.ApPost,
        PermissionCodes.FinanceRead,
        PermissionCodes.FinanceConfigManage,
        PermissionCodes.FinanceJournalPost
    ];

    private static readonly string[] PreparePermissions =
    [
        PermissionCodes.ApManage,
        PermissionCodes.ApPost,
        PermissionCodes.FinanceJournalPost
    ];

    private static readonly string[] ReleasePermissions =
    [
        PermissionCodes.ApApprove,
        PermissionCodes.ApPost,
        PermissionCodes.FinanceJournalPost
    ];

    private static readonly string[] ReconcilePermissions =
    [
        PermissionCodes.FinanceJournalPost,
        PermissionCodes.ApPost
    ];

    public static IEndpointRouteBuilder MapPaymentsAndBankingEndpoints(this IEndpointRouteBuilder app)
    {
        MapBankMatchingRules(app);
        MapBankEntries(app);
        MapBankStatementClose(app);
        MapBankPaymentSearch(app);
        const string profilePath = "/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/bank-accounts/{bankAccountId:guid}/csv-profile";
        app.MapGet(profilePath, (Guid tenantId, Guid entityId, Guid bankAccountId, UserManager<ApplicationUser> users,
            TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteReadScopeAsync(tenantId, entityId, ReadPermissions, "You do not have permission to read bank configuration.",
                users, executor, http, async (_, _, inner) =>
                {
                    var bank = await FindBankAsync(db, tenantId, entityId, bankAccountId, inner);
                    return bank is null ? EndpointSupport.NotFound(http, "bank_account_not_found", "Bank account was not found.")
                        : Results.Ok(new BankCsvProfileDto(bank.GetCsvProfile()));
                }, ct)).RequireAuthorization().WithName("GetBankCsvProfile").Produces<BankCsvProfileDto>()
            .ProducesProblem(403).ProducesProblem(404);

        app.MapPut(profilePath, (Guid tenantId, Guid entityId, Guid bankAccountId, BankCsvProfileDto request,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, ITenantOutboxSignal signal,
            AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            ExecuteMutatingScopeAsync(tenantId, entityId, [PermissionCodes.FinanceConfigManage], "You do not have permission to change bank configuration.",
                users, executor, signal, http, async (_, actor, inner) =>
                {
                    await BankReconciliationCoordinator.LockStatementAccountAsync(db, bankAccountId, inner);
                    var bank = await FindBankAsync(db, tenantId, entityId, bankAccountId, inner);
                    if (bank is null)
                        return (EndpointSupport.NotFound(http, "bank_account_not_found", "Bank account was not found."), false);
                    var previous = bank.GetCsvProfile();
                    var now = DateTimeOffset.UtcNow;
                    try { bank.SetCsvProfile(request.Profile, now); }
                    catch (ArgumentException ex) { return (EndpointSupport.BadRequest(http, "invalid_bank_csv_profile", ex.Message), false); }
                    db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actor,
                        "CASH_BANK_CSV_PROFILE_CHANGED", "BANK_ACCOUNT", bankAccountId.ToString("D"),
                        "Changed bank statement CSV profile", JsonSerializer.Serialize(new { Previous = previous, Current = request.Profile }), now));
                    await db.SaveChangesAsync(inner);
                    return (Results.Ok(request), false);
                }, ct)).RequireAuthorization().WithName("SetBankCsvProfile").Produces<BankCsvProfileDto>()
            .ProducesProblem(400).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);

        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/overview", async (
            Guid tenantId,
            Guid entityId,
            int? statementPage,
            int? linePage,
            int? matchPage,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteReadScopeAsync(
                tenantId,
                entityId,
                ReadPermissions,
                "Your active grants for this legal entity do not permit viewing supplier payments and bank reconciliation.",
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var statements = statementPage ?? 0;
                    var lines = linePage ?? 0;
                    var matches = matchPage ?? 0;
                    if (statements < 0 || statements > int.MaxValue / StatementPageSize ||
                        lines < 0 || lines > int.MaxValue / StatementLinePageSize ||
                        matches < 0 || matches > int.MaxValue / MatchPageSize)
                        return EndpointSupport.BadRequest(httpContext, "invalid_bank_page", "The bank statement, line or match page is out of range.");
                    var overview = await BuildOverviewAsync(db, tenantId, entityId, innerCt, statements, lines, matches);
                    return Results.Ok(overview);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("GetPaymentsOverview")
        .Produces<PaymentsOverviewResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapGet("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/{paymentId:guid}", async (
            Guid tenantId,
            Guid entityId,
            Guid paymentId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteReadScopeAsync(
                tenantId,
                entityId,
                ReadPermissions,
                "Your active grants for this legal entity do not permit viewing supplier payment details.",
                userManager,
                scopeExecutor,
                httpContext,
                async (_, _, innerCt) =>
                {
                    var detail = await BuildPaymentDetailAsync(db, tenantId, entityId, paymentId, false, innerCt);
                    return detail is null
                        ? EndpointSupport.NotFound(httpContext, "payment_not_found", "Supplier payment was not found in this legal entity.")
                        : Results.Ok(detail);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("GetSupplierPaymentDetail")
        .Produces<SupplierPaymentDetailResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/bank-accounts", async (
            Guid tenantId,
            Guid entityId,
            UpsertBankAccountRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                [PermissionCodes.FinanceConfigManage],
                "Your active grants for this legal entity require finance.config.manage to configure bank accounts.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (scope, actorId, innerCt) =>
                {
                    var outcome = await SupplierSettlementCoordinator.UpsertBankAccountAsync(
                        db,
                        new UpsertBankAccountCommand(
                            tenantId,
                            entityId,
                            scope.Entity.FunctionalCurrencyCode,
                            request.AccountCode,
                            request.BankName,
                            request.BranchName,
                            request.AccountNumber,
                            request.AccountHolderName,
                            request.GlAccountId,
                            request.ClearingGlAccountId,
                            request.Status,
                            actorId,
                            DateTimeOffset.UtcNow,
                            request.CurrencyCode),
                        innerCt);

                    if (!outcome.Succeeded || outcome.BankAccount is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var overview = await BuildOverviewAsync(db, tenantId, entityId, innerCt);
                    var dto = overview.BankAccounts.Single(b => b.BankAccountId == outcome.BankAccount.BankAccountId);
                    return (Results.Ok(dto), false);
                },
                ct);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("UpsertBankAccount")
        .Produces<BankAccountDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments", async (
            Guid tenantId,
            Guid entityId,
            CreateSupplierPaymentProposalRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                PreparePermissions,
                "Your active grants for this legal entity do not permit preparing supplier payment proposals.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (scope, actorId, innerCt) =>
                {
                    var allocs = (request.Allocations ?? Array.Empty<PaymentAllocationInputRequest>())
                        .Select(a => new PaymentAllocationInput(a.PayableItemId, a.AllocatedAmount, a.Notes))
                        .ToList();
                    var resolvedSupplierId = request.SupplierPartnerId;
                    if (resolvedSupplierId == Guid.Empty && allocs.Count > 0)
                    {
                        var firstPayable = await db.PayableItems.AsNoTracking()
                            .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PayableItemId == allocs[0].PayableItemId)
                            .Select(p => (Guid?)p.SupplierPartnerId)
                            .SingleOrDefaultAsync(innerCt);
                        if (!firstPayable.HasValue)
                        {
                            throw new AbortedPaymentEndpointException(StatusCodes.Status404NotFound, "payable_not_found", "One or more payables do not belong to this legal entity.");
                        }
                        resolvedSupplierId = firstPayable.Value;
                    }

                    var outcome = await SupplierSettlementCoordinator.CreatePaymentProposalAsync(
                        db,
                        new CreatePaymentProposalCommand(
                            tenantId,
                            entityId,
                            scope.Entity.FunctionalCurrencyCode,
                            request.BankAccountId,
                            resolvedSupplierId,
                            request.BeneficiaryBankName,
                            request.BeneficiaryAccountNumber,
                            request.BeneficiaryAccountHolder,
                            request.PaymentMethod,
                            request.PaymentDate,
                            request.Notes,
                            allocs,
                            actorId,
                            DateTimeOffset.UtcNow),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Payment is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var detail = await BuildPaymentDetailAsync(db, tenantId, entityId, outcome.Payment.SupplierPaymentId, false, innerCt);
                    return (Results.Created($"/api/workspaces/{tenantId}/entities/{entityId}/payments/{outcome.Payment.SupplierPaymentId}", detail), false);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("CreateSupplierPaymentProposal")
        .Produces<SupplierPaymentDetailResponse>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPut("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/{paymentId:guid}", async (
            Guid tenantId,
            Guid entityId,
            Guid paymentId,
            UpdateSupplierPaymentProposalRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                PreparePermissions,
                "Your active grants for this legal entity do not permit editing supplier payment proposals.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (scope, actorId, innerCt) =>
                {
                    var outcome = await SupplierSettlementCoordinator.UpdatePaymentProposalAsync(
                        db,
                        new UpdatePaymentProposalCommand(
                            tenantId,
                            entityId,
                            paymentId,
                            scope.Entity.FunctionalCurrencyCode,
                            request.BankAccountId,
                            request.BeneficiaryBankName,
                            request.BeneficiaryAccountNumber,
                            request.BeneficiaryAccountHolder,
                            request.PaymentMethod,
                            request.PaymentDate,
                            request.Notes,
                            (request.Allocations ?? Array.Empty<PaymentAllocationInputRequest>())
                                .Select(a => new PaymentAllocationInput(a.PayableItemId, a.AllocatedAmount, a.Notes))
                                .ToList(),
                            actorId,
                            DateTimeOffset.UtcNow),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Payment is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var detail = await BuildPaymentDetailAsync(db, tenantId, entityId, outcome.Payment.SupplierPaymentId, false, innerCt);
                    return (Results.Ok(detail), false);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("UpdateSupplierPaymentProposal")
        .Produces<SupplierPaymentDetailResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/{paymentId:guid}/simulate-file", async (
            Guid tenantId,
            Guid entityId,
            Guid paymentId,
            SimulatePaymentInstructionRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                PreparePermissions,
                "Your active grants for this legal entity do not permit simulating payment instruction files.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (_, actorId, innerCt) =>
                {
                    var outcome = await SupplierSettlementCoordinator.SimulatePaymentInstructionFileAsync(
                        db,
                        new SimulatePaymentFileCommand(
                            tenantId,
                            entityId,
                            paymentId,
                            request.FormatCode ?? PaymentInstructionFormats.SimulatedCsvV1,
                            actorId,
                            DateTimeOffset.UtcNow),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Payment is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var detail = await BuildPaymentDetailAsync(db, tenantId, entityId, outcome.Payment.SupplierPaymentId, false, innerCt);
                    return (Results.Ok(detail), false);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("SimulateSupplierPaymentFile")
        .Produces<SupplierPaymentDetailResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/{paymentId:guid}/submit", async (
            Guid tenantId,
            Guid entityId,
            Guid paymentId,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                PreparePermissions,
                "Your active grants for this legal entity do not permit submitting supplier payments for release.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (_, actorId, innerCt) =>
                {
                    var outcome = await SupplierSettlementCoordinator.SubmitPaymentForReleaseAsync(
                        db,
                        new SubmitPaymentCommand(tenantId, entityId, paymentId, actorId, DateTimeOffset.UtcNow),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Payment is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var detail = await BuildPaymentDetailAsync(db, tenantId, entityId, outcome.Payment.SupplierPaymentId, false, innerCt);
                    return (Results.Ok(detail), true);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("SubmitSupplierPaymentForRelease")
        .Produces<SupplierPaymentDetailResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/{paymentId:guid}/release", async (
            Guid tenantId,
            Guid entityId,
            Guid paymentId,
            ReleaseSupplierPaymentRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                ReleasePermissions,
                "Your active grants for this legal entity do not permit authorizing supplier payment release.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (scope, actorId, innerCt) =>
                {
                    var outcome = await SupplierSettlementCoordinator.ReleasePaymentAsync(
                        db,
                        new ReleasePaymentCommand(
                            tenantId,
                            entityId,
                            paymentId,
                            scope.Entity.FunctionalCurrencyCode,
                            request.PostingDate,
                            request.ReleaseReference,
                            request.IdempotencyKey,
                            actorId,
                            DateTimeOffset.UtcNow,
                            BankConfirmationDocumentId: request.BankConfirmationDocumentId),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Payment is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var detail = await BuildPaymentDetailAsync(db, tenantId, entityId, outcome.Payment.SupplierPaymentId, outcome.IdempotentReplay, innerCt);
                    return (Results.Ok(detail), !outcome.IdempotentReplay);
                },
                ct);
        })
        .RequireAuthorization()
        .RequireRecentAuth()
        .WithName("ReleaseSupplierPayment")
        .Produces<SupplierPaymentDetailResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/{paymentId:guid}/reject-released", async (
            Guid tenantId,
            Guid entityId,
            Guid paymentId,
            RejectReleasedPaymentRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                ReconcilePermissions,
                "Your active grants for this legal entity do not permit recording bank rejections on released payments.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (scope, actorId, innerCt) =>
                {
                    var outcome = await SupplierSettlementCoordinator.RejectReleasedPaymentAsync(
                        db,
                        new RejectReleasedPaymentCommand(
                            tenantId,
                            entityId,
                            paymentId,
                            scope.Entity.FunctionalCurrencyCode,
                            request.ReversalPostingDate,
                            request.Reason,
                            actorId,
                            DateTimeOffset.UtcNow),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Payment is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var detail = await BuildPaymentDetailAsync(db, tenantId, entityId, outcome.Payment.SupplierPaymentId, false, innerCt);
                    return (Results.Ok(detail), true);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("RejectReleasedSupplierPayment")
        .Produces<SupplierPaymentDetailResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/bank-statements", async (
            Guid tenantId,
            Guid entityId,
            ImportBankStatementRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                ReconcilePermissions,
                "Your active grants for this legal entity do not permit importing bank statements.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (_, actorId, innerCt) =>
                {
                    if (request.Lines is { Count: > BankStatementImportLimits.MaxTransactionLines })
                    {
                        throw new AbortedPaymentEndpointException(
                            StatusCodes.Status413PayloadTooLarge,
                            "bank_statement_import_too_large",
                            $"Bank statement imports cannot exceed {BankStatementImportLimits.MaxTransactionLines} transaction lines.");
                    }

                    var outcome = await BankReconciliationCoordinator.ImportBankStatementAsync(
                        db,
                        new ImportBankStatementCommand(
                            tenantId,
                            entityId,
                            request.BankAccountId,
                            request.StatementReference,
                            request.StatementDate,
                            request.OpeningBalance,
                            request.ClosingBalance,
                            request.CsvContent,
                            request.Lines?.Select(l => new BankStatementLineInput(l.ValueDate, l.Direction, l.Amount, l.BankReference, l.CounterpartyName, l.Description)).ToList(),
                            actorId,
                            DateTimeOffset.UtcNow,
                            request.CsvProfile),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Statement is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var email = await db.Users.Where(u => u.Id == actorId).Select(u => u.Email).SingleAsync(innerCt);
                    var dto = ToBankStatementDto(outcome.Statement, email);
                    return (Results.Created($"/api/workspaces/{tenantId}/entities/{entityId}/payments/bank-statements/{dto.BankStatementId}", dto), false);
                },
                ct);
        })
        .RequireAuthorization()
        .WithMetadata(new RequestSizeLimitAttribute(BankStatementImportLimits.MaxRequestBodyBytes))
        .WithName("ImportBankStatement")
        .Produces<BankStatementDto>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/reconcile", async (
            Guid tenantId,
            Guid entityId,
            ReconcileBankStatementLineRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                ReconcilePermissions,
                "Your active grants for this legal entity do not permit posting bank statement reconciliations.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (scope, actorId, innerCt) =>
                {
                    var outcome = await BankReconciliationCoordinator.ReconcileStatementLineAsync(
                        db,
                        new ReconcileBankLineCommand(
                            tenantId,
                            entityId,
                            scope.Entity.FunctionalCurrencyCode,
                            request.BankStatementLineId,
                            request.SupplierPaymentId,
                            request.PostingDate,
                            request.MatchedAmount,
                            request.IdempotencyKey,
                            actorId,
                            DateTimeOffset.UtcNow),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Match is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var matchDto = await LoadBankMatchAsync(db, tenantId, entityId, outcome.Match.BankPaymentMatchId, innerCt);
                    return (Results.Ok(matchDto), !outcome.IdempotentReplay);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ReconcileBankStatementLine")
        .Produces<BankPaymentMatchDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        app.MapPost("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/payments/matches/{matchId:guid}/reverse", async (
            Guid tenantId,
            Guid entityId,
            Guid matchId,
            ReverseBankMatchRequest request,
            UserManager<ApplicationUser> userManager,
            TenantScopeExecutor scopeExecutor,
            ITenantOutboxSignal outboxSignal,
            AtheraDbContext db,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            return await ExecuteMutatingScopeAsync(
                tenantId,
                entityId,
                ReconcilePermissions,
                "Your active grants for this legal entity do not permit reversing bank reconciliations.",
                userManager,
                scopeExecutor,
                outboxSignal,
                httpContext,
                async (scope, actorId, innerCt) =>
                {
                    var outcome = await BankReconciliationCoordinator.ReverseBankMatchAsync(
                        db,
                        new ReverseBankMatchCommand(
                            tenantId,
                            entityId,
                            scope.Entity.FunctionalCurrencyCode,
                            matchId,
                            request.ReversalPostingDate,
                            request.Reason,
                            actorId,
                            DateTimeOffset.UtcNow),
                        innerCt);

                    if (!outcome.Succeeded || outcome.Match is null)
                    {
                        throw new AbortedPaymentEndpointException(outcome.FailureHttpStatus, outcome.ErrorCode!, outcome.ErrorDetail!);
                    }

                    var matchDto = await LoadBankMatchAsync(db, tenantId, entityId, outcome.Match.BankPaymentMatchId, innerCt);
                    return (Results.Ok(matchDto), true);
                },
                ct);
        })
        .RequireAuthorization()
        .WithName("ReverseBankPaymentMatch")
        .Produces<BankPaymentMatchDto>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces<ProblemDetails>(StatusCodes.Status401Unauthorized)
        .Produces<ProblemDetails>(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        return app;
    }

    private static Task<BankPaymentMatchDto> LoadBankMatchAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid matchId, CancellationToken ct)
    {
        var journals = db.JournalEntries.Where(j => j.TenantId == tenantId && j.LegalEntityId == entityId);
        return (
            from match in db.BankPaymentMatches
            join statement in db.BankStatements on new { match.TenantId, match.LegalEntityId, match.BankStatementId }
                equals new { statement.TenantId, statement.LegalEntityId, statement.BankStatementId }
            join line in db.BankStatementLines on new { match.TenantId, match.LegalEntityId, match.BankStatementLineId }
                equals new { line.TenantId, line.LegalEntityId, line.BankStatementLineId }
            join payment in db.SupplierPayments on new { match.TenantId, match.LegalEntityId, match.SupplierPaymentId }
                equals new { payment.TenantId, payment.LegalEntityId, payment.SupplierPaymentId }
            where match.TenantId == tenantId && match.LegalEntityId == entityId && match.BankPaymentMatchId == matchId
            select new BankPaymentMatchDto(match.BankPaymentMatchId, match.MatchNumber, match.BankAccountId,
                statement.BankAccountCodeSnapshot, match.BankStatementId, statement.StatementNumber,
                match.BankStatementLineId, line.BankReference, match.SupplierPaymentId, payment.PaymentNumber ?? payment.DraftCode,
                match.PostingDate, match.MatchedAmount, match.Status, match.ClearingGlJournalId,
                journals.Where(j => j.JournalId == match.ClearingGlJournalId).Select(j => j.JournalNumber).FirstOrDefault() ?? "-",
                match.ReversalGlJournalId,
                journals.Where(j => j.JournalId == match.ReversalGlJournalId).Select(j => j.JournalNumber).FirstOrDefault(),
                match.ReversalReason, db.Users.Where(u => u.Id == match.MatchedByUserId).Select(u => u.Email ?? u.UserName).FirstOrDefault(),
                match.MatchedAtUtc, db.BankStatementCloses.Any(s => s.TenantId == tenantId && s.LegalEntityId == entityId &&
                    s.BankStatementId == match.BankStatementId))).SingleAsync(ct);
    }

    private const int StatementPageSize = 50;
    private const int StatementLinePageSize = 150;
    private const int MatchPageSize = 100;

    private static async Task<PaymentsOverviewResponse> BuildOverviewAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid entityId,
        CancellationToken ct,
        int statementPage = 0,
        int linePage = 0,
        int matchPage = 0)
    {
        var accountsRaw = await db.GlAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.Status == MasterStatuses.Active && a.AllowPosting)
            .OrderBy(a => a.AccountCode)
            .ToListAsync(ct);
        var accountLookup = accountsRaw.ToDictionary(a => a.AccountId);

        var bankAccountsRaw = await db.BankAccounts.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.LegalEntityId == entityId)
            .OrderBy(b => b.AccountCode)
            .ToListAsync(ct);

        var bankDtos = bankAccountsRaw.Select(b =>
        {
            var glAcc = accountLookup.GetValueOrDefault(b.GlAccountId);
            var clAcc = accountLookup.GetValueOrDefault(b.ClearingGlAccountId);
            return new BankAccountDto(
                b.BankAccountId,
                b.AccountCode,
                b.BankName,
                b.BranchName,
                b.AccountNumber,
                b.AccountHolderName,
                b.CurrencyCode,
                b.GlAccountId,
                glAcc?.AccountCode ?? "1110",
                glAcc?.Name ?? "Cash & Bank Operating",
                b.ClearingGlAccountId,
                clAcc?.AccountCode ?? "1120",
                clAcc?.Name ?? "Bank Outbound Clearing",
                b.Status);
        }).ToList();

        var payablesRaw = await db.PayableItems.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId &&
                        (p.Status == PayableStatuses.Open || p.Status == PayableStatuses.PartiallyPaid))
            .OrderBy(p => p.DueDate)
            .ThenBy(p => p.PayableNumber)
            .Take(150)
            .ToListAsync(ct);

        var billIds = payablesRaw.Select(p => p.SupplierBillId).Distinct().ToList();
        var billNums = billIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.SupplierBills.AsNoTracking()
                .Where(b => b.TenantId == tenantId && b.LegalEntityId == entityId && billIds.Contains(b.SupplierBillId))
                .ToDictionaryAsync(b => b.SupplierBillId, b => b.BillNumber ?? b.DraftCode, ct);

        var paymentsRaw = await db.SupplierPayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Take(100)
            .ToListAsync(ct);

        var statementsRaw = await db.BankStatements.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.LegalEntityId == entityId)
            .OrderByDescending(s => s.StatementDate)
            .ThenByDescending(s => s.ImportedAtUtc)
            .ThenBy(s => s.BankStatementId)
            .Skip(statementPage * StatementPageSize)
            .Take(StatementPageSize + 1)
            .ToListAsync(ct);

        var statementLinesRaw = await db.BankStatementLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId)
            .OrderByDescending(l => l.ValueDate)
            .ThenBy(l => l.LineNumber)
            .ThenBy(l => l.BankStatementLineId)
            .Skip(linePage * StatementLinePageSize)
            .Take(StatementLinePageSize + 1)
            .ToListAsync(ct);

        var hasMoreStatements = statementsRaw.Count > StatementPageSize;
        if (hasMoreStatements) statementsRaw.RemoveAt(StatementPageSize);
        var hasMoreStatementLines = statementLinesRaw.Count > StatementLinePageSize;
        if (hasMoreStatementLines) statementLinesRaw.RemoveAt(StatementLinePageSize);

        var scopedMatches = db.BankPaymentMatches.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LegalEntityId == entityId);
        var reconciledTotal = await scopedMatches
            .Where(m => m.Status == BankPaymentMatchStatuses.Posted)
            .SumAsync(m => (decimal?)m.MatchedAmount, ct) ?? 0m;
        var matchesRaw = await scopedMatches
            .OrderByDescending(m => m.PostingDate)
            .ThenByDescending(m => m.MatchedAtUtc)
            .ThenBy(m => m.BankPaymentMatchId)
            .Skip(matchPage * MatchPageSize)
            .Take(MatchPageSize + 1)
            .ToListAsync(ct);
        var hasMoreMatches = matchesRaw.Count > MatchPageSize;
        if (hasMoreMatches) matchesRaw.RemoveAt(MatchPageSize);

        var jrnIds = payablesRaw.Select(p => p.GlJournalId)
            .Concat(paymentsRaw.Where(p => p.ReleaseJournalId.HasValue).Select(p => p.ReleaseJournalId!.Value))
            .Concat(paymentsRaw.Where(p => p.RejectionReversalJournalId.HasValue).Select(p => p.RejectionReversalJournalId!.Value))
            .Concat(matchesRaw.Select(m => m.ClearingGlJournalId))
            .Concat(matchesRaw.Where(m => m.ReversalGlJournalId.HasValue).Select(m => m.ReversalGlJournalId!.Value))
            .Distinct()
            .ToList();
        var jrnNums = jrnIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.JournalEntries.AsNoTracking()
                .Where(j => j.TenantId == tenantId && j.LegalEntityId == entityId && jrnIds.Contains(j.JournalId))
                .ToDictionaryAsync(j => j.JournalId, j => j.JournalNumber, ct);

        var userIds = paymentsRaw.SelectMany(p => new Guid?[] { p.PreparedByUserId, p.SubmittedByUserId, p.ReleasedByUserId })
            .Concat(statementsRaw.Select(s => (Guid?)s.ImportedByUserId))
            .Concat(matchesRaw.Select(m => (Guid?)m.MatchedByUserId))
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();
        var emails = userIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Users.AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? u.Id.ToString("D"), ct);

        var payableDtos = payablesRaw.Select(p => new PayableItemDto(
            p.PayableItemId,
            p.PayableNumber,
            p.SupplierBillId,
            billNums.GetValueOrDefault(p.SupplierBillId, "-"),
            p.SupplierCodeSnapshot,
            p.SupplierLegalNameSnapshot,
            p.SupplierInvoiceNumber,
            p.GlJournalId,
            jrnNums.GetValueOrDefault(p.GlJournalId, "-"),
            p.PostingDate,
            p.DueDate,
            p.CurrencyCode,
            p.GrossBillAmount,
            p.WithholdingTaxAmount,
            p.NetPayableAmount,
            p.PaidAmount,
            p.CreditedAmount,
            p.RemainingOpenAmount,
            p.Status,
            p.PaymentBlockStatus,
            p.PaymentBlockReason)).ToList();

        var paymentDtos = paymentsRaw.Select(p => ToPaymentSummaryDto(p, jrnNums, emails)).ToList();
        var bankCodeMap = bankAccountsRaw.ToDictionary(b => b.BankAccountId, b => b.AccountCode);
        var stmtNumMap = statementsRaw.ToDictionary(s => s.BankStatementId, s => s.StatementNumber);
        var otherStatementIds = statementLinesRaw.Select(l => l.BankStatementId)
            .Concat(matchesRaw.Select(m => m.BankStatementId))
            .Except(stmtNumMap.Keys).ToList();
        if (otherStatementIds.Count > 0)
        {
            var otherStatements = await db.BankStatements.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.LegalEntityId == entityId && otherStatementIds.Contains(s.BankStatementId))
                .Select(s => new { s.BankStatementId, s.StatementNumber }).ToListAsync(ct);
            foreach (var s in otherStatements) stmtNumMap.Add(s.BankStatementId, s.StatementNumber);
        }
        var stmtLineRefMap = statementLinesRaw.ToDictionary(l => l.BankStatementLineId, l => l.BankReference);
        var otherLineIds = matchesRaw.Select(m => m.BankStatementLineId).Except(stmtLineRefMap.Keys).ToList();
        if (otherLineIds.Count > 0)
        {
            var otherLines = await db.BankStatementLines.AsNoTracking()
                .Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId && otherLineIds.Contains(l.BankStatementLineId))
                .Select(l => new { l.BankStatementLineId, l.BankReference }).ToListAsync(ct);
            foreach (var l in otherLines) stmtLineRefMap.Add(l.BankStatementLineId, l.BankReference);
        }
        var payNumMap = paymentsRaw.ToDictionary(p => p.SupplierPaymentId, p => p.PaymentNumber ?? p.DraftCode);
        var otherPaymentIds = matchesRaw.Select(m => m.SupplierPaymentId).Except(payNumMap.Keys).ToList();
        if (otherPaymentIds.Count > 0)
        {
            var otherPayments = await db.SupplierPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId && otherPaymentIds.Contains(p.SupplierPaymentId))
                .Select(p => new { p.SupplierPaymentId, Number = p.PaymentNumber ?? p.DraftCode }).ToListAsync(ct);
            foreach (var p in otherPayments) payNumMap.Add(p.SupplierPaymentId, p.Number);
        }

        var statementIds = statementsRaw.Select(s => s.BankStatementId).Union(matchesRaw.Select(m => m.BankStatementId)).ToList();
        var closes = await db.BankStatementCloses.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.LegalEntityId == entityId && statementIds.Contains(s.BankStatementId))
            .ToDictionaryAsync(s => s.BankStatementId, ct);
        var stmtDtos = statementsRaw.Select(s => ToBankStatementDto(s, emails.GetValueOrDefault(s.ImportedByUserId),
            closes.GetValueOrDefault(s.BankStatementId))).ToList();

        var stmtLineDtos = statementLinesRaw.Select(l => new BankStatementLineDto(
            l.BankStatementLineId,
            l.BankStatementId,
            stmtNumMap.GetValueOrDefault(l.BankStatementId, "-"),
            l.BankAccountId,
            bankCodeMap.GetValueOrDefault(l.BankAccountId, "-"),
            l.LineNumber,
            l.ValueDate,
            l.Direction,
            l.Amount,
            l.MatchedAmount,
            l.UnmatchedAmount,
            l.BankReference,
            l.CounterpartyName,
            l.Description,
            l.Status)).ToList();

        var matchDtos = matchesRaw.Select(m => new BankPaymentMatchDto(
            m.BankPaymentMatchId,
            m.MatchNumber,
            m.BankAccountId,
            bankCodeMap.GetValueOrDefault(m.BankAccountId, "-"),
            m.BankStatementId,
            stmtNumMap.GetValueOrDefault(m.BankStatementId, "-"),
            m.BankStatementLineId,
            stmtLineRefMap.GetValueOrDefault(m.BankStatementLineId, "-"),
            m.SupplierPaymentId,
            payNumMap.GetValueOrDefault(m.SupplierPaymentId, "-"),
            m.PostingDate,
            m.MatchedAmount,
            m.Status,
            m.ClearingGlJournalId,
            jrnNums.GetValueOrDefault(m.ClearingGlJournalId, "-"),
            m.ReversalGlJournalId,
            m.ReversalGlJournalId is { } rj ? jrnNums.GetValueOrDefault(rj) : null,
            m.ReversalReason,
            emails.GetValueOrDefault(m.MatchedByUserId),
            m.MatchedAtUtc,
            closes.ContainsKey(m.BankStatementId))).ToList();

        var clearingGlAccountIds = accountsRaw
            .Where(a => a.AccountCategory == GlAccountCategories.BankOutboundClearing)
            .Select(a => a.AccountId)
            .ToList();
        var cashGlAccountIds = accountsRaw
            .Where(a => a.AccountCategory == GlAccountCategories.CashBank)
            .Select(a => a.AccountId)
            .ToList();

        var commercialLines =
            from line in db.JournalLines.AsNoTracking()
            join journal in db.JournalEntries.AsNoTracking()
                on new { line.TenantId, line.LegalEntityId, line.JournalId }
                equals new { journal.TenantId, journal.LegalEntityId, journal.JournalId }
            where line.TenantId == tenantId && line.LegalEntityId == entityId && journal.AccountingBookId == null
            select line;
        var glClearingCreditNet = clearingGlAccountIds.Count == 0
            ? 0m
            : await commercialLines
                .Where(l => clearingGlAccountIds.Contains(l.AccountId))
                .SumAsync(l => (decimal?)(l.CreditAmount - l.DebitAmount), ct) ?? 0m;

        var glCashNet = cashGlAccountIds.Count == 0
            ? 0m
            : await commercialLines
                .Where(l => cashGlAccountIds.Contains(l.AccountId))
                .SumAsync(l => (decimal?)(l.DebitAmount - l.CreditAmount), ct) ?? 0m;

        var subledgerOpenClearing = await db.SupplierPayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == entityId &&
                        (p.Status == SupplierPaymentStatuses.Released || p.Status == SupplierPaymentStatuses.PartiallyReconciled))
            .SumAsync(p => (decimal?)p.RemainingClearingAmount, ct) ?? 0m;

        var discrepancy = decimal.Round(glClearingCreditNet - subledgerOpenClearing, 4, MidpointRounding.AwayFromZero);
        var glOptions = accountsRaw
            .Where(a => a.AccountCategory == GlAccountCategories.CashBank || a.AccountCategory == GlAccountCategories.BankOutboundClearing)
            .Select(a => new PaymentsGlAccountOptionDto(a.AccountId, a.AccountCode, a.Name, a.AccountCategory))
            .ToList();

        return new PaymentsOverviewResponse(
            Od06DefaultNotice,
            bankDtos,
            glOptions,
            payableDtos,
            paymentDtos,
            stmtDtos,
            stmtLineDtos,
            matchDtos,
            reconciledTotal,
            new ClearingReconciliationProofDto(
                decimal.Round(glClearingCreditNet, 4, MidpointRounding.AwayFromZero),
                decimal.Round(subledgerOpenClearing, 4, MidpointRounding.AwayFromZero),
                discrepancy,
                discrepancy == 0m,
                decimal.Round(glCashNet, 4, MidpointRounding.AwayFromZero)),
            DateTimeOffset.UtcNow,
            hasMoreStatements,
            hasMoreStatementLines,
            hasMoreMatches);
    }

    private static async Task<SupplierPaymentDetailResponse?> BuildPaymentDetailAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid entityId,
        Guid paymentId,
        bool idempotentReplay,
        CancellationToken ct)
    {
        var payment = await db.SupplierPayments.AsNoTracking()
            .SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.SupplierPaymentId == paymentId, ct);
        if (payment is null)
        {
            return null;
        }

        var allocations = await db.PaymentAllocations.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LegalEntityId == entityId && a.SupplierPaymentId == paymentId)
            .OrderBy(a => a.LineNumber)
            .ToListAsync(ct);

        var instructions = await db.PaymentInstructions.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.LegalEntityId == entityId && i.SupplierPaymentId == paymentId)
            .OrderByDescending(i => i.GeneratedAtUtc)
            .ToListAsync(ct);

        var matches = await db.BankPaymentMatches.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LegalEntityId == entityId && m.SupplierPaymentId == paymentId)
            .OrderByDescending(m => m.MatchedAtUtc)
            .ToListAsync(ct);

        var stmtIds = matches.Select(m => m.BankStatementId).Distinct().ToList();
        var lineIds = matches.Select(m => m.BankStatementLineId).Distinct().ToList();
        var stmtNums = stmtIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.BankStatements.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.LegalEntityId == entityId && stmtIds.Contains(s.BankStatementId))
                .ToDictionaryAsync(s => s.BankStatementId, s => s.StatementNumber, ct);
        var frozenStatements = stmtIds.Count == 0
            ? []
            : await db.BankStatementCloses.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.LegalEntityId == entityId && stmtIds.Contains(s.BankStatementId))
                .Select(s => s.BankStatementId).ToListAsync(ct);
        var lineRefs = lineIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.BankStatementLines.AsNoTracking()
                .Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId && lineIds.Contains(l.BankStatementLineId))
                .ToDictionaryAsync(l => l.BankStatementLineId, l => l.BankReference, ct);

        var jrnIds = new[] { payment.ReleaseJournalId, payment.RejectionReversalJournalId }
            .Concat(matches.Select(m => (Guid?)m.ClearingGlJournalId))
            .Concat(matches.Select(m => m.ReversalGlJournalId))
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();
        var jrnNums = jrnIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.JournalEntries.AsNoTracking()
                .Where(j => j.TenantId == tenantId && j.LegalEntityId == entityId && jrnIds.Contains(j.JournalId))
                .ToDictionaryAsync(j => j.JournalId, j => j.JournalNumber, ct);

        var userIds = new Guid?[] { payment.PreparedByUserId, payment.SubmittedByUserId, payment.ReleasedByUserId }
            .Concat(instructions.Select(i => (Guid?)i.GeneratedByUserId))
            .Concat(matches.Select(m => (Guid?)m.MatchedByUserId))
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();
        var emails = userIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Users.AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? u.Id.ToString("D"), ct);

        return new SupplierPaymentDetailResponse(
            ToPaymentSummaryDto(payment, jrnNums, emails),
            allocations.Select(a => new PaymentAllocationDto(
                a.PaymentAllocationId,
                a.LineNumber,
                a.PayableItemId,
                a.PayableNumberSnapshot,
                a.SupplierBillId,
                a.SupplierInvoiceNumberSnapshot,
                a.PayableOpenBeforeAmount,
                a.AllocatedAmount,
                a.PayableRemainingAfterAmount,
                a.Notes)).ToList(),
            instructions.Select(i => new PaymentInstructionDto(
                i.PaymentInstructionId,
                i.InstructionNumber,
                i.FormatCode,
                i.SimulationOnly,
                i.TotalAmount,
                i.CurrencyCode,
                i.PayloadText,
                i.PayloadSha256,
                emails.GetValueOrDefault(i.GeneratedByUserId),
                i.GeneratedAtUtc)).ToList(),
            matches.Select(m => new BankPaymentMatchDto(
                m.BankPaymentMatchId,
                m.MatchNumber,
                m.BankAccountId,
                payment.BankAccountCodeSnapshot,
                m.BankStatementId,
                stmtNums.GetValueOrDefault(m.BankStatementId, "-"),
                m.BankStatementLineId,
                lineRefs.GetValueOrDefault(m.BankStatementLineId, "-"),
                m.SupplierPaymentId,
                payment.PaymentNumber ?? payment.DraftCode,
                m.PostingDate,
                m.MatchedAmount,
                m.Status,
                m.ClearingGlJournalId,
                jrnNums.GetValueOrDefault(m.ClearingGlJournalId, "-"),
                m.ReversalGlJournalId,
                m.ReversalGlJournalId is { } rj ? jrnNums.GetValueOrDefault(rj) : null,
                m.ReversalReason,
                emails.GetValueOrDefault(m.MatchedByUserId),
                m.MatchedAtUtc,
                frozenStatements.Contains(m.BankStatementId))).ToList(),
            idempotentReplay);
    }

    private static SupplierPaymentSummaryDto ToPaymentSummaryDto(
        SupplierPayment p,
        IReadOnlyDictionary<Guid, string> jrnNums,
        IReadOnlyDictionary<Guid, string> emails) =>
        new(
            p.SupplierPaymentId,
            p.DraftCode,
            p.PaymentNumber,
            p.BankAccountId,
            p.BankAccountCodeSnapshot,
            p.BankNameSnapshot,
            p.SupplierPartnerId,
            p.SupplierCodeSnapshot,
            p.SupplierLegalNameSnapshot,
            p.BeneficiaryBankName,
            p.BeneficiaryAccountNumber,
            p.BeneficiaryAccountHolder,
            p.CurrencyCode,
            p.PaymentMethod,
            p.PaymentDate,
            p.TotalAllocatedAmount,
            p.ReconciledAmount,
            p.RemainingClearingAmount,
            p.Status,
            p.SimulatedInstructionCount,
            p.LatestInstructionId,
            p.LatestInstructionCode,
            p.ReleaseReference,
            p.ReleaseJournalId,
            p.ReleaseJournalId is { } rjid ? jrnNums.GetValueOrDefault(rjid) : null,
            p.RejectionReversalJournalId,
            p.RejectionReversalJournalId is { } revj ? jrnNums.GetValueOrDefault(revj) : null,
            p.RejectionReason,
            p.Notes,
            emails.GetValueOrDefault(p.PreparedByUserId),
            p.SubmittedByUserId is { } sid ? emails.GetValueOrDefault(sid) : null,
            p.ReleasedByUserId is { } relid ? emails.GetValueOrDefault(relid) : null,
            p.CreatedAtUtc,
            p.UpdatedAtUtc);

    private static async Task<IResult> ExecuteReadScopeAsync(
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

        var result = await scopeExecutor.ExecuteInEntityAsync(
            actorUserId,
            tenantId,
            entityId,
            null,
            async (scope, innerCt) =>
            {
                if (!EndpointSupport.HasAnyPermission(scope.EffectivePermissions, allowedPermissions))
                {
                    return EndpointSupport.Forbidden(httpContext, "insufficient_entity_permission", deniedDetail);
                }

                return await action(scope, actorUserId, innerCt);
            },
            ct);

        return result.IsAllowed ? result.Value! : EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
    }

    private static async Task<IResult> ExecuteMutatingScopeAsync(
        Guid tenantId,
        Guid entityId,
        string[] allowedPermissions,
        string deniedDetail,
        UserManager<ApplicationUser> userManager,
        TenantScopeExecutor scopeExecutor,
        ITenantOutboxSignal outboxSignal,
        HttpContext httpContext,
        Func<AuthorizedEntityScope, Guid, CancellationToken, Task<(IResult Result, bool NotifyOutbox)>> action,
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
                null,
                async (scope, innerCt) =>
                {
                    if (!EndpointSupport.HasAnyPermission(scope.EffectivePermissions, allowedPermissions))
                    {
                        throw new AbortedPaymentEndpointException(StatusCodes.Status403Forbidden, "insufficient_entity_permission", deniedDetail);
                    }

                    return await action(scope, actorUserId, innerCt);
                },
                ct);

            if (!result.IsAllowed)
            {
                return EndpointSupport.MapScopeDenial(httpContext, result.DenialReason, result.ErrorCode);
            }

            if (result.Value.NotifyOutbox)
            {
                outboxSignal.NotifyTenant(tenantId);
            }

            return result.Value.Result;
        }
        catch (AbortedPaymentEndpointException abEx)
        {
            return abEx.StatusCode switch
            {
                StatusCodes.Status403Forbidden => EndpointSupport.Forbidden(httpContext, abEx.ErrorCode, abEx.ErrorDetail),
                StatusCodes.Status404NotFound => EndpointSupport.NotFound(httpContext, abEx.ErrorCode, abEx.ErrorDetail),
                StatusCodes.Status409Conflict => EndpointSupport.Conflict(httpContext, abEx.ErrorCode, abEx.ErrorDetail),
                StatusCodes.Status413PayloadTooLarge => ProblemResults.Create(
                    httpContext,
                    StatusCodes.Status413PayloadTooLarge,
                    abEx.ErrorCode,
                    "Payload too large",
                    abEx.ErrorDetail),
                _ => EndpointSupport.BadRequest(httpContext, abEx.ErrorCode, abEx.ErrorDetail)
            };
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || (ex is DbUpdateException dbEx && dbEx.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation))
        {
            if (ex is DbUpdateConcurrencyException)
            {
                return EndpointSupport.Conflict(httpContext, "concurrency_conflict", "Concurrent payment or bank reconciliation update detected; reload and retry.");
            }

            var pgEx = (PostgresException)((DbUpdateException)ex).InnerException!;
            return pgEx.ConstraintName switch
            {
                "ux_bank_statements_reference" => EndpointSupport.Conflict(httpContext, "duplicate_bank_statement_reference", "This bank statement reference was already imported for this bank account."),
                "ux_bank_statement_lines_fingerprint" => EndpointSupport.Conflict(httpContext, "duplicate_bank_statement_line", "This bank statement transaction was already imported."),
                _ => EndpointSupport.Conflict(httpContext, "cash_persistence_conflict", "Payment or bank reconciliation conflict occurred.")
            };
        }
    }

    private static BankStatementDto ToBankStatementDto(BankStatement statement, string? email, BankStatementClose? close = null) =>
        new(statement.BankStatementId, statement.StatementNumber, statement.BankAccountId, statement.BankAccountCodeSnapshot,
            statement.StatementReference, statement.StatementDate, statement.CurrencyCode, statement.OpeningBalance,
            statement.ClosingBalance, statement.TotalDebitAmount, statement.TotalCreditAmount, statement.LineCount,
            statement.SourceFormat, email, statement.ImportedAtUtc, close is null ? null : ToBankStatementClose(close));

    private static Task<BankAccount?> FindBankAsync(AtheraDbContext db, Guid tenantId, Guid entityId, Guid bankAccountId, CancellationToken ct) =>
        db.BankAccounts.SingleOrDefaultAsync(b => b.TenantId == tenantId && b.LegalEntityId == entityId && b.BankAccountId == bankAccountId, ct);

    private sealed class AbortedPaymentEndpointException(int statusCode, string errorCode, string errorDetail) : Exception(errorDetail)
    {
        public int StatusCode { get; } = statusCode;
        public string ErrorCode { get; } = errorCode;
        public string ErrorDetail { get; } = errorDetail;
    }
}
