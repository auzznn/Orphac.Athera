using Microsoft.AspNetCore.Identity;
using Orphac.Athera.Api.Security;
using Orphac.Athera.Modules.FixedAssets;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Api.Endpoints;

public static partial class ReportsEndpoints
{
    public sealed record FixedAssetRegisterDto(
        Guid AssetId, Guid ClassId, string Code, string Name, string CurrencyCode, DateOnly ReadyOn, DateOnly PostingDate,
        int LifeMonths, decimal Cost, decimal AccumulatedDepreciation, decimal AccumulatedImpairment,
        decimal CarryingAmount, DateOnly? DepreciatedThrough, bool Disposed, string Status,
        Guid SourceJournalId, Guid SourceLineId, Guid? SourceBillId, Guid? CapitalizationJournalId,
        Guid? ReversalJournalId, Guid PreparedByUserId, Guid? DecisionByUserId, string Reason);
    public sealed record FixedAssetPostingDto(
        Guid PostingId, string Kind, Guid? AssetId, Guid? ReversesPostingId, DateOnly PostingDate, decimal InputAmount,
        decimal ImpactAmount, int AssetCount, string Status, Guid PreparedByUserId, Guid? DecisionByUserId, Guid? JournalId, string Reason);
    public sealed record FixedAssetFiscalDto(Guid FiscalRowId, int FiscalYear, string GroupCode, decimal AnnualRatePercent,
        decimal Amount, string EvidenceReference, string ReviewStatus);
    public sealed record FixedAssetPolicyInput(DateOnly EffectiveFrom, decimal MinimumCost, int MinimumLifeMonths, string Reason);
    public sealed record FixedAssetDecisionInput(bool Approve, string? Reason);
    public sealed record FixedAssetFiscalInput(int FiscalYear, string GroupCode, decimal AnnualRatePercent, decimal Amount, string EvidenceReference);

    private static void MapFixedAssetEndpoints(IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup("/api/workspaces/{tenantId:guid}/entities/{entityId:guid}/finance/fixed-assets").RequireAuthorization();
        string[] read = [PermissionCodes.FinanceRead, PermissionCodes.FinanceConfigManage, PermissionCodes.FinanceJournalPost, PermissionCodes.FinanceJournalApprove];
        string[] configure = [PermissionCodes.FinanceConfigManage];
        string[] prepare = [PermissionCodes.FinanceJournalPost];
        string[] decide = [PermissionCodes.FinanceJournalApprove, PermissionCodes.FinanceJournalPost];

        routes.MapGet("", (Guid tenantId, Guid entityId, string? search,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, read, users, executor, db, http, async (service, _, inner) =>
                Results.Ok((await service.ListAssetsAsync(search, inner)).Select(ToRegisterDto).ToArray()), ct))
            .WithName("ListFixedAssets").Produces<FixedAssetRegisterDto[]>();

        routes.MapGet("/sources", (Guid tenantId, Guid entityId, string? search,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, prepare, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(await service.ListSourcesAsync(search, inner)), ct))
            .WithName("ListFixedAssetSources").Produces<FixedAssetSource[]>();

        routes.MapGet("/classes", (Guid tenantId, Guid entityId,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, read, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(await service.ListClassesAsync(inner)), ct))
            .WithName("ListFixedAssetClasses").Produces<FixedAssetClass[]>();

        routes.MapPost("/classes", (Guid tenantId, Guid entityId, FixedAssetClassInput body,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, configure, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(await service.CreateClassAsync(body, inner)), ct))
            .WithName("CreateFixedAssetClass").Produces<FixedAssetClass>();

        routes.MapGet("/policies", (Guid tenantId, Guid entityId,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, read, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(await service.ListPoliciesAsync(inner)), ct))
            .WithName("ListFixedAssetPolicies").Produces<FixedAssetPolicy[]>();

        routes.MapPost("/policies", (Guid tenantId, Guid entityId, FixedAssetPolicyInput body,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, configure, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(await service.CreatePolicyAsync(body.EffectiveFrom, body.MinimumCost, body.MinimumLifeMonths, body.Reason, inner)), ct))
            .WithName("CreateFixedAssetPolicy").Produces<FixedAssetPolicy>();

        routes.MapPost("", (Guid tenantId, Guid entityId, PrepareFixedAssetInput body,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, prepare, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(ToRegisterDto(await service.PrepareAssetAsync(body, inner))), ct))
            .WithName("PrepareFixedAsset").Produces<FixedAssetRegisterDto>();

        routes.MapPost("/{assetId:guid}/decision", (Guid tenantId, Guid entityId, Guid assetId, FixedAssetDecisionInput body,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, decide, users, executor, db, http, async (service, scope, inner) =>
            {
                RequireDecisionGrant(body, scope);
                return Results.Ok(ToRegisterDto(await service.DecideAssetAsync(assetId, body.Approve, body.Reason, inner)));
            }, ct)).RequireRecentAuth()
            .WithName("DecideFixedAsset").Produces<FixedAssetRegisterDto>();

        routes.MapGet("/postings", (Guid tenantId, Guid entityId,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, read, users, executor, db, http, async (service, _, inner) =>
                Results.Ok((await service.ListPostingsAsync(inner)).Select(ToPostingDto).ToArray()), ct))
            .WithName("ListFixedAssetPostings").Produces<FixedAssetPostingDto[]>();

        routes.MapPost("/postings", (Guid tenantId, Guid entityId, PrepareFixedAssetPostingInput body,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, prepare, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(ToPostingDto(await service.PreparePostingAsync(body, inner))), ct))
            .WithName("PrepareFixedAssetPosting").Produces<FixedAssetPostingDto>();

        routes.MapPost("/postings/{postingId:guid}/decision", (Guid tenantId, Guid entityId, Guid postingId, FixedAssetDecisionInput body,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, decide, users, executor, db, http, async (service, scope, inner) =>
            {
                RequireDecisionGrant(body, scope);
                return Results.Ok(ToPostingDto(await service.DecidePostingAsync(postingId, body.Approve, body.Reason, inner)));
            }, ct)).RequireRecentAuth()
            .WithName("DecideFixedAssetPosting").Produces<FixedAssetPostingDto>();

        routes.MapGet("/{assetId:guid}/history", (Guid tenantId, Guid entityId, Guid assetId,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, read, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(await service.ListHistoryAsync(assetId, inner)), ct))
            .WithName("ListFixedAssetHistory").Produces<FixedAssetHistoryRow[]>();

        routes.MapGet("/{assetId:guid}/fiscal", (Guid tenantId, Guid entityId, Guid assetId,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, read, users, executor, db, http, async (service, _, inner) =>
                Results.Ok((await service.ListFiscalRowsAsync(assetId, inner)).Select(ToFiscalDto).ToArray()), ct))
            .WithName("ListFixedAssetFiscalSchedule").Produces<FixedAssetFiscalDto[]>();

        routes.MapPost("/{assetId:guid}/fiscal", (Guid tenantId, Guid entityId, Guid assetId, FixedAssetFiscalInput body,
            UserManager<ApplicationUser> users, TenantScopeExecutor executor, AtheraDbContext db, HttpContext http, CancellationToken ct) =>
            Run(tenantId, entityId, configure, users, executor, db, http, async (service, _, inner) =>
                Results.Ok(ToFiscalDto(await service.RecordFiscalRowAsync(assetId, body.FiscalYear, body.GroupCode,
                    body.AnnualRatePercent, body.Amount, body.EvidenceReference, inner))), ct))
            .WithName("RecordFixedAssetFiscalRow").Produces<FixedAssetFiscalDto>();
    }

    private static void RequireDecisionGrant(FixedAssetDecisionInput input, AuthorizedEntityScope scope) =>
        Abort(scope.EffectivePermissions.Contains(input.Approve ? PermissionCodes.FinanceJournalApprove : PermissionCodes.FinanceJournalPost),
            403, "insufficient_entity_permission", "Your active grants do not permit this asset decision.");

    private static Task<IResult> Run(Guid tenantId, Guid entityId, string[] permissions, UserManager<ApplicationUser> users,
        TenantScopeExecutor executor, AtheraDbContext db, HttpContext http,
        Func<FixedAssetService, AuthorizedEntityScope, CancellationToken, Task<IResult>> action, CancellationToken ct) =>
        ExecuteAsync(tenantId, entityId, permissions, users, executor, http, async (scope, actor, inner) =>
        {
            try
            {
                return await action(new FixedAssetService(db, tenantId, entityId, actor, scope.EvaluatedAtUtc), scope, inner);
            }
            catch (FixedAssetException e)
            {
                throw new ReportsProblemException(e.Status, e.Code, e.Message);
            }
            catch (ArgumentException e)
            {
                throw new ReportsProblemException(400, "fixed_asset_invalid", e.Message);
            }
        }, ct);

    private static FixedAssetRegisterDto ToRegisterDto(FixedAsset asset) => ToRegisterDto(new FixedAssetSummary(asset,
        0m, 0m, asset.Status == FixedAssetStatuses.Posted ? asset.Cost : 0m, null, false));

    private static FixedAssetRegisterDto ToRegisterDto(FixedAssetSummary summary)
    {
        var a = summary.Asset;
        return new FixedAssetRegisterDto(a.AssetId, a.ClassId, a.Code, a.Name, a.CurrencyCode, a.ReadyOn, a.PostingDate,
            a.LifeMonths, a.Cost, summary.AccumulatedDepreciation, summary.AccumulatedImpairment, summary.CarryingAmount,
            summary.DepreciatedThrough, summary.Disposed, a.Status, a.SourceJournalId, a.SourceLineId, a.SourceBillId,
            a.CapitalizationJournalId, a.ReversalJournalId, a.PreparedByUserId, a.DecisionByUserId, a.Reason);
    }

    private static FixedAssetPostingDto ToPostingDto(FixedAssetPosting p) => new(p.PostingId, p.Kind, p.AssetId, p.ReversesPostingId,
        p.PostingDate, p.InputAmount, p.ImpactAmount, p.AssetCount, p.Status, p.PreparedByUserId, p.DecisionByUserId, p.JournalId, p.Reason);

    private static FixedAssetFiscalDto ToFiscalDto(FixedAssetFiscalRow row) => new(row.FiscalRowId, row.FiscalYear, row.GroupCode,
        row.AnnualRatePercent, row.Amount, row.EvidenceReference, "UNREVIEWED");
}
