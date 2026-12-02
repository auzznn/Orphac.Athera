using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.FixedAssets;

public sealed record FixedAssetSummary(FixedAsset Asset, decimal AccumulatedDepreciation,
    decimal AccumulatedImpairment, decimal CarryingAmount, DateOnly? DepreciatedThrough, bool Disposed);

public sealed record FixedAssetHistoryRow(Guid PostingId, string Kind, DateOnly PostingDate, Guid? JournalId,
    Guid? ReversesPostingId, decimal DepreciationDelta, decimal ImpairmentDelta, bool Disposal, string Reason);

public sealed partial class FixedAssetService
{
    private sealed record AssetEvent(FixedAssetMovement Movement, FixedAssetPosting Posting);

    private sealed class AssetState(FixedAsset asset, IReadOnlyList<AssetEvent> events)
    {
        private readonly HashSet<Guid> reversed = events.Where(x => x.Posting.ReversesPostingId.HasValue)
            .Select(x => x.Posting.ReversesPostingId!.Value).ToHashSet();

        internal FixedAsset Asset => asset;
        internal AssetEvent? Latest => events.LastOrDefault();
        internal AssetEvent? LatestActive => events.LastOrDefault(x => x.Posting.Kind != FixedAssetKinds.Reverse &&
            !reversed.Contains(x.Posting.PostingId));
        internal decimal AccumulatedDepreciation => events.Sum(x => x.Movement.DepreciationDelta);
        internal decimal AccumulatedImpairment => events.Sum(x => x.Movement.ImpairmentDelta);
        internal decimal BookValue => asset.Cost - AccumulatedDepreciation - AccumulatedImpairment;
        internal bool Disposed => events.Any(e => e.Movement.DisposalDelta && !reversed.Contains(e.Posting.PostingId));
        internal DateOnly? DepreciatedThrough => events.Where(e => e.Posting.Kind == FixedAssetKinds.Depreciate &&
            !reversed.Contains(e.Posting.PostingId)).Select(e => (DateOnly?)FixedAssetMath.Month(e.Posting.PostingDate)).Max();

        internal DateOnly? NextDueMonth
        {
            get
            {
                if (Disposed || BookValue == 0m) return null;
                var next = DepreciatedThrough?.AddMonths(1) ?? FixedAssetMath.Month(asset.ReadyOn);
                return FixedAssetMath.MonthsBetween(asset.ReadyOn, next) < asset.LifeMonths ? next : null;
            }
        }

        internal FixedAssetSummary Summary() => new(asset, AccumulatedDepreciation, AccumulatedImpairment,
            Disposed || asset.Status is FixedAssetStatuses.Draft or FixedAssetStatuses.Cancelled ? 0m : BookValue,
            DepreciatedThrough, Disposed);
    }

    private sealed record PlanLine(AssetState State, decimal Depreciation, decimal Impairment, bool Disposal);
    private sealed record PostingPlan(FinancialPeriod Period, IReadOnlyList<PlanLine> Lines, decimal Impact, Guid? ReversalJournalId = null)
    {
        internal string Hash() => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new
            {
                Period.PeriodId, Impact = Impact.ToString("F4", CultureInfo.InvariantCulture), ReversalJournalId,
                Lines = Lines.OrderBy(x => x.State.Asset.AssetId).Select(x => new
                {
                    x.State.Asset.AssetId,
                    Sequence = x.State.Latest?.Movement.Sequence ?? 0,
                    Depreciation = x.Depreciation.ToString("F4", CultureInfo.InvariantCulture),
                    Impairment = x.Impairment.ToString("F4", CultureInfo.InvariantCulture),
                    x.Disposal
                }).ToArray()
            })));
    }

    public async Task<List<FixedAssetSummary>> ListAssetsAsync(string? search, CancellationToken ct)
    {
        var source = Assets.AsNoTracking();
        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
            source = source.Where(x => x.Code.Contains(term) || x.Name.Contains(term));
        var assets = await source.OrderByDescending(x => x.PreparedAtUtc).ThenByDescending(x => x.AssetId).Take(200).ToListAsync(ct);
        var states = await LoadStatesAsync(assets, null, ct);
        return states.Select(x => x.Summary()).ToList();
    }

    public async Task<List<FixedAssetHistoryRow>> ListHistoryAsync(Guid assetId, CancellationToken ct)
    {
        if (!await Assets.AnyAsync(x => x.AssetId == assetId, ct))
            throw Missing("fixed_asset_not_found", "The asset is unavailable in this entity.");
        return await (
            from move in db.Set<FixedAssetMovement>().AsNoTracking()
            join posting in Postings.AsNoTracking() on new { move.TenantId, move.LegalEntityId, move.PostingId }
                equals new { posting.TenantId, posting.LegalEntityId, posting.PostingId }
            where move.TenantId == tenantId && move.LegalEntityId == entityId && move.AssetId == assetId
            orderby move.Sequence descending
            select new FixedAssetHistoryRow(posting.PostingId, posting.Kind, posting.PostingDate, posting.JournalId,
                posting.ReversesPostingId, move.DepreciationDelta, move.ImpairmentDelta, move.DisposalDelta, posting.Reason))
            .ToListAsync(ct);
    }

    public async Task<FixedAssetPosting> PreparePostingAsync(PrepareFixedAssetPostingInput input, CancellationToken ct)
    {
        GuardValidation.RequireNonEmptyGuid(input.RequestId, nameof(input.RequestId));
        var reason = GuardValidation.RequireName(input.Reason, nameof(input.Reason), 300);
        await LockEntityAsync(ct);
        var existing = await Postings.SingleOrDefaultAsync(p => p.PostingId == input.RequestId, ct);
        if (existing is not null)
        {
            if (existing.PreparedByUserId == actor && existing.Kind == input.Kind && existing.AssetId == input.AssetId &&
                existing.ReversesPostingId == input.ReversesPostingId && existing.PostingDate == input.PostingDate &&
                existing.InputAmount == input.Amount && existing.Reason == reason)
                return existing;
            throw Conflict("fixed_asset_request_conflict", "This request identifier was used with a different posting.");
        }
        var plan = await BuildPlanAsync(input.Kind, input.AssetId, input.ReversesPostingId, input.PostingDate, input.Amount, ct);
        var record = FixedAssetPosting.Prepare(input.RequestId, tenantId, entityId, input.Kind, input.AssetId, input.ReversesPostingId,
            plan.Period.PeriodId, input.PostingDate, input.Amount, plan.Impact, plan.Lines.Count, plan.Hash(), reason, actor, now);
        db.Set<FixedAssetPosting>().Add(record);
        Audit("FIXED_ASSET_POSTING_PREPARED", record.PostingId, reason, new { record.Kind, record.ImpactAmount, record.AssetCount, record.PostingDate });
        await db.SaveChangesAsync(ct);
        return record;
    }

    public async Task<FixedAssetPosting> DecidePostingAsync(Guid postingId, bool approve, string? reason, CancellationToken ct)
    {
        await LockEntityAsync(ct);
        var posting = await Postings.SingleOrDefaultAsync(x => x.PostingId == postingId, ct) ??
            throw Missing("fixed_asset_posting_not_found", "The posting request is unavailable in this entity.");
        var target = approve ? FixedAssetStatuses.Posted : FixedAssetStatuses.Cancelled;
        if (posting.Status == target) return posting;
        EnsureDraft(posting.Status, posting.PreparedByUserId, approve, reason);
        if (!approve)
        {
            posting.Decide(target, null, actor, now);
            Audit("FIXED_ASSET_POSTING_CANCELLED", posting.PostingId, reason!, new { posting.Kind });
            await db.SaveChangesAsync(ct);
            return posting;
        }

        var legalEntity = await EntityAsync(ct);
        EnsurePostingDate(posting.PostingDate, legalEntity);
        var plan = await BuildPlanAsync(posting.Kind, posting.AssetId, posting.ReversesPostingId,
            posting.PostingDate, posting.InputAmount, ct);
        if (!string.Equals(plan.Hash(), posting.PlanHash, StringComparison.Ordinal))
            throw Conflict("fixed_asset_plan_changed", "Asset balances or eligibility changed. Cancel and prepare the request again.");

        Guid? journalId;
        if (plan.ReversalJournalId is { } originalJournal)
        {
            journalId = RequireJournal(await GlPostingKernel.ReverseJournalAsync(db, new GlReverseJournalCommand(
                tenantId, entityId, legalEntity.FunctionalCurrencyCode, originalJournal, posting.PostingDate, posting.Reason,
                actor, now, SourceModule), ct));
        }
        else
        {
            var lines = posting.Kind == FixedAssetKinds.Reverse ? [] : await LedgerLinesAsync(posting, plan.Lines, ct);
            if (lines.Count == 0)
            {
                await ValidateZeroPostingAsync(legalEntity.FunctionalCurrencyCode, posting, ct);
                journalId = null;
            }
            else
                journalId = await PostAsync(legalEntity.FunctionalCurrencyCode, posting.PostingDate, posting.Kind, posting.PostingId, lines, ct);
        }

        if (posting.Kind == FixedAssetKinds.Reverse && posting.ReversesPostingId is null)
        {
            var asset = await Assets.SingleAsync(x => x.AssetId == posting.AssetId, ct);
            asset.ReverseCapitalization(journalId!.Value);
        }

        db.Set<FixedAssetMovement>().AddRange(plan.Lines.Select(line => new FixedAssetMovement(Guid.NewGuid(), tenantId, entityId,
            line.State.Asset.AssetId, posting.PostingId, (line.State.Latest?.Movement.Sequence ?? 0) + 1,
            line.Depreciation, line.Impairment, line.Disposal)));
        posting.Decide(target, journalId, actor, now);
        Audit("FIXED_ASSET_POSTING_POSTED", posting.PostingId, posting.Reason, new { posting.Kind, posting.JournalId, posting.AssetCount });
        await db.SaveChangesAsync(ct);
        return posting;
    }

    internal static Task<bool> HasMissingDepreciationAsync(AtheraDbContext db, FinancialPeriod period, CancellationToken ct) =>
        new FixedAssetService(db, period.TenantId, period.LegalEntityId, Guid.Empty, default).HasMissingDepreciationAsync(period, ct);

    private async Task<bool> HasMissingDepreciationAsync(FinancialPeriod period, CancellationToken ct)
    {
        if (period.PeriodNumber > 12) return false;
        var assets = await PostedAssetsOnAsync(period.EndDate, ct);
        if (assets.Count == 0) return false;
        var states = await LoadStatesAsync(assets, period.EndDate, ct);
        return states.Any(x => x.NextDueMonth <= FixedAssetMath.Month(period.EndDate));
    }

    private Task<List<FixedAsset>> PostedAssetsOnAsync(DateOnly through, CancellationToken ct) =>
        Assets.AsNoTracking().Where(x => x.PostingDate <= through &&
            (x.Status == FixedAssetStatuses.Posted || x.Status == FixedAssetStatuses.Reversed)).ToListAsync(ct);

    private async Task<List<AssetState>> LoadStatesAsync(IReadOnlyList<FixedAsset> assets, DateOnly? through, CancellationToken ct)
    {
        if (assets.Count == 0) return [];
        var assetIds = assets.Select(x => x.AssetId).ToArray();
        var events = await (
            from move in db.Set<FixedAssetMovement>().AsNoTracking()
            join posting in Postings.AsNoTracking() on new { move.TenantId, move.LegalEntityId, move.PostingId }
                equals new { posting.TenantId, posting.LegalEntityId, posting.PostingId }
            where move.TenantId == tenantId && move.LegalEntityId == entityId && assetIds.Contains(move.AssetId)
                && posting.Status == FixedAssetStatuses.Posted && (!through.HasValue || posting.PostingDate <= through.Value)
            orderby move.Sequence
            select new AssetEvent(move, posting)).ToListAsync(ct);
        var byAsset = events.ToLookup(x => x.Movement.AssetId);
        return assets.Select(x => new AssetState(x, byAsset[x.AssetId].ToArray())).ToList();
    }

    private async Task<PostingPlan> BuildPlanAsync(string kind, Guid? assetId, Guid? reversesPostingId,
        DateOnly postingDate, decimal amount, CancellationToken ct)
    {
        if (!IsPostingAmount(amount) || amount < 0m || postingDate == default ||
            (kind != FixedAssetKinds.Impair && kind != FixedAssetKinds.Dispose && amount != 0m))
            throw Invalid("fixed_asset_posting_input_invalid", "Check the posting date and amount.");
        var period = await db.FinancialPeriods.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == tenantId &&
            x.LegalEntityId == entityId && x.PeriodNumber <= 12 && x.StartDate <= postingDate && x.EndDate >= postingDate, ct) ??
            throw Conflict("fixed_asset_period_not_found", "Configure a regular fiscal period for the posting date.");
        if (!period.IsOpenForPosting(postingDate))
            throw Conflict("period_closed", "The selected period is closed.");
        if (period.StartDate != FixedAssetMath.Month(period.EndDate) || period.EndDate.Day != DateTime.DaysInMonth(period.EndDate.Year, period.EndDate.Month))
            throw Conflict("fixed_asset_period_not_monthly", "The fixed assets schedule requires a full calendar month fiscal period.");

        return kind switch
        {
            FixedAssetKinds.Depreciate when assetId is null && reversesPostingId is null =>
                await PlanDepreciationAsync(period, postingDate, ct),
            FixedAssetKinds.Impair or FixedAssetKinds.Dispose when assetId.HasValue && reversesPostingId is null =>
                await PlanAdjustmentAsync(period, kind, assetId.Value, postingDate, amount, ct),
            FixedAssetKinds.Reverse when assetId.HasValue != reversesPostingId.HasValue =>
                await PlanReversalAsync(period, assetId, reversesPostingId, postingDate, ct),
            _ => throw Invalid("fixed_asset_posting_kind_invalid", "Choose a supported posting and the correct asset or original request.")
        };
    }

    private async Task<PostingPlan> PlanDepreciationAsync(FinancialPeriod period, DateOnly date, CancellationToken ct)
    {
        if (date != period.EndDate)
            throw Invalid("fixed_asset_depreciation_date_invalid", "Post monthly depreciation on the last day of the period.");
        var states = await LoadStatesAsync(await PostedAssetsOnAsync(date, ct), null, ct);
        var month = FixedAssetMath.Month(date);
        var lines = new List<PlanLine>();
        foreach (var state in states)
        {
            if (state.NextDueMonth is not { } next || next > month) continue;
            if (next < month)
                throw Conflict("fixed_asset_depreciation_prior_month_missing", $"Asset {state.Asset.Code} still needs depreciation for {next:yyyy-MM}.");
            EnsureChronology(state, date);
            var remaining = state.Asset.LifeMonths - FixedAssetMath.MonthsBetween(state.Asset.ReadyOn, month);
            lines.Add(new PlanLine(state, FixedAssetMath.Depreciation(state.BookValue, remaining), 0m, false));
        }
        if (lines.Count == 0)
            throw Conflict("fixed_asset_depreciation_nothing_due", "No registered assets are due for depreciation in this month.");
        return new PostingPlan(period, lines, lines.Sum(x => x.Depreciation));
    }

    private async Task<PostingPlan> PlanAdjustmentAsync(FinancialPeriod period, string kind, Guid assetId,
        DateOnly date, decimal amount, CancellationToken ct)
    {
        var asset = await Assets.AsNoTracking().SingleOrDefaultAsync(x => x.AssetId == assetId && x.Status == FixedAssetStatuses.Posted, ct) ??
            throw Missing("fixed_asset_not_found", "Select a registered asset in this entity.");
        var state = (await LoadStatesAsync([asset], null, ct)).Single();
        if (state.Disposed) throw Conflict("fixed_asset_disposed", "This asset was disposed.");
        EnsureChronology(state, date);
        if (state.NextDueMonth < FixedAssetMath.Month(date))
            throw Conflict("fixed_asset_depreciation_prior_month_missing", "Complete any depreciation due before the adjustment month.");

        if (kind == FixedAssetKinds.Impair)
        {
            if (amount <= 0m || amount > state.BookValue)
                throw Invalid("fixed_asset_impairment_invalid", "Impairment must be positive and cannot exceed carrying value.");
            return new PostingPlan(period, [new PlanLine(state, 0m, amount, false)], amount);
        }

        return new PostingPlan(period, [new PlanLine(state, 0m, 0m, true)], amount - state.BookValue);
    }

    private async Task<PostingPlan> PlanReversalAsync(FinancialPeriod period, Guid? assetId, Guid? originalId, DateOnly date, CancellationToken ct)
    {
        if (assetId is { } id)
        {
            var asset = await Assets.AsNoTracking().SingleOrDefaultAsync(x => x.AssetId == id && x.Status == FixedAssetStatuses.Posted, ct) ??
                throw Missing("fixed_asset_not_found", "Select a registered asset in this entity.");
            var state = (await LoadStatesAsync([asset], null, ct)).Single();
            if (asset.PostingDate != date || state.LatestActive is not null)
                throw Conflict("fixed_asset_capitalization_reversal_blocked", "Use the original posting date and reverse any subsequent activity through its posting request first.");
            return new PostingPlan(period, [new PlanLine(state, 0m, 0m, true)], -asset.Cost, asset.CapitalizationJournalId);
        }

        var original = await Postings.AsNoTracking().SingleOrDefaultAsync(x => x.PostingId == originalId &&
            x.Status == FixedAssetStatuses.Posted && x.Kind != FixedAssetKinds.Reverse, ct) ??
            throw Missing("fixed_asset_posting_not_found", "Select a posted asset transaction in this entity.");
        if (original.PostingDate != date || original.PeriodId != period.PeriodId ||
            await Postings.AnyAsync(x => x.ReversesPostingId == original.PostingId && x.Status == FixedAssetStatuses.Posted, ct))
            throw Conflict("fixed_asset_reversal_blocked", "Use the original posting date for a transaction that has not been reversed.");
        var affected = db.Set<FixedAssetMovement>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId && x.PostingId == original.PostingId)
            .Select(x => x.AssetId);
        var states = await LoadStatesAsync(await Assets.AsNoTracking().Where(x => affected.Contains(x.AssetId)).ToListAsync(ct), null, ct);
        var lines = new List<PlanLine>(states.Count);
        foreach (var state in states)
        {
            var latest = state.LatestActive;
            if (latest?.Posting.PostingId != original.PostingId)
                throw Conflict("fixed_asset_reversal_not_latest", "Reverse subsequent affected asset transactions first.");
            lines.Add(new PlanLine(state, -latest.Movement.DepreciationDelta, -latest.Movement.ImpairmentDelta, false));
        }
        if (lines.Count != original.AssetCount)
            throw Conflict("fixed_asset_movement_missing", "The original posting does not match its asset movement history.");
        return new PostingPlan(period, lines, -original.ImpactAmount, original.JournalId);
    }

    private static void EnsureChronology(AssetState state, DateOnly date)
    {
        if (date < (state.LatestActive?.Posting.PostingDate ?? state.Asset.PostingDate))
            throw Conflict("fixed_asset_posting_out_of_order", $"Asset {state.Asset.Code} already has a later posting.");
    }

    private async Task<List<GlJournalLineInput>> LedgerLinesAsync(FixedAssetPosting posting, IReadOnlyList<PlanLine> entries, CancellationToken ct)
    {
        var classIds = entries.Select(x => x.State.Asset.ClassId).Distinct().ToArray();
        var classes = await Classes.AsNoTracking().Where(x => classIds.Contains(x.ClassId)).ToDictionaryAsync(x => x.ClassId, ct);
        foreach (var assetClass in classes.Values)
            await ValidateClassAccountsAsync(assetClass, ct);
        var signedEntries = new Dictionary<(Guid AccountId, Guid? DepartmentId), decimal>();
        foreach (var entry in entries)
        {
            var state = entry.State;
            var asset = state.Asset;
            var assetClass = classes[asset.ClassId];
            switch (posting.Kind)
            {
                case FixedAssetKinds.Depreciate:
                    Add(assetClass.DepreciationExpenseAccountId, entry.Depreciation, asset.DepartmentId);
                    Add(assetClass.AccumulatedDepreciationAccountId, -entry.Depreciation);
                    break;
                case FixedAssetKinds.Impair:
                    Add(assetClass.ImpairmentExpenseAccountId, entry.Impairment, asset.DepartmentId);
                    Add(assetClass.AccumulatedImpairmentAccountId, -entry.Impairment);
                    break;
                case FixedAssetKinds.Dispose:
                    Add(assetClass.CostAccountId, -asset.Cost);
                    Add(assetClass.AccumulatedDepreciationAccountId, state.AccumulatedDepreciation);
                    Add(assetClass.AccumulatedImpairmentAccountId, state.AccumulatedImpairment);
                    Add(assetClass.DisposalClearingAccountId, posting.InputAmount);
                    var loss = state.BookValue - posting.InputAmount;
                    Add(loss > 0m ? assetClass.DisposalLossAccountId : assetClass.DisposalGainAccountId, loss, asset.DepartmentId);
                    break;
            }
        }
        if (!IsPostingAmount(signedEntries.Values.Where(x => x > 0m).Sum()))
            throw Conflict("fixed_asset_journal_amount_overflow", "The posting exceeds journal precision.");
        return signedEntries.Where(x => x.Value != 0m).OrderBy(x => x.Key.AccountId).ThenBy(x => x.Key.DepartmentId)
            .Select(x => new GlJournalLineInput(x.Key.AccountId, posting.Kind, Math.Max(0m, x.Value),
                -Math.Min(0m, x.Value), DepartmentId: x.Key.DepartmentId)).ToList();

        void Add(Guid accountId, decimal value, Guid? department = null)
        {
            var key = (accountId, department);
            signedEntries[key] = signedEntries.GetValueOrDefault(key) + value;
        }
    }

    private async Task ValidateZeroPostingAsync(string currency, FixedAssetPosting posting, CancellationToken ct)
    {
        var result = await GlPostingKernel.ValidateQuantityOnlyStockMovementAsync(db,
            new GlPostJournalCommand(tenantId, entityId, currency, posting.PostingDate, currency,
                "Zero-valued fixed asset schedule activity", SourceModule, posting.Kind, posting.PostingId.ToString("D"),
                $"fixed-asset:{posting.Kind}:{posting.PostingId:D}", [], actor, now), ct);
        if (!result.Succeeded)
            throw new FixedAssetException(result.FailureHttpStatus, result.ErrorCode ?? "fixed_asset_posting_failed",
                result.ErrorDetail ?? "The period cannot record fixed asset activity.");
    }
}
