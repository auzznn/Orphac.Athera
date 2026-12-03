using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Recognition;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.FixedAssets;

public sealed class FixedAssetException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

public sealed record FixedAssetSource(
    Guid LineId, Guid JournalId, string JournalNumber, DateOnly PostingDate, Guid? SupplierBillId,
    string? SupplierBillNumber, string AccountCode, string? Description, decimal FunctionalAmount, string CurrencyCode);

public sealed record FixedAssetClassInput(string Code, string Name, int DefaultLifeMonths,
    Guid CostAccountId, Guid AccumulatedDepreciationAccountId, Guid DepreciationExpenseAccountId,
    Guid AccumulatedImpairmentAccountId, Guid ImpairmentExpenseAccountId,
    Guid DisposalClearingAccountId, Guid DisposalGainAccountId, Guid DisposalLossAccountId);

public sealed record PrepareFixedAssetInput(Guid RequestId, Guid SourceLineId, Guid ClassId, string Code,
    string Name, DateOnly ReadyOn, DateOnly PostingDate, int? LifeMonths, Guid? DepartmentId, string Reason);

public sealed record PrepareFixedAssetPostingInput(Guid RequestId, string Kind, Guid? AssetId, Guid? ReversesPostingId,
    DateOnly PostingDate, decimal Amount, string Reason);

public sealed partial class FixedAssetService(
    AtheraDbContext db, Guid tenantId, Guid entityId, Guid actor, DateTimeOffset now)
{
    public const string SourceModule = "FIXED_ASSETS";
    private const int MaximumLifeMonths = 1200;

    private IQueryable<FixedAsset> Assets => db.Set<FixedAsset>()
        .Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId);
    private IQueryable<FixedAssetClass> Classes => db.Set<FixedAssetClass>()
        .Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId);
    private IQueryable<FixedAssetPolicy> Policies => db.Set<FixedAssetPolicy>()
        .Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId);
    private IQueryable<FixedAssetPosting> Postings => db.Set<FixedAssetPosting>()
        .Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId);
    private IQueryable<FixedAssetFiscalRow> FiscalRows => db.Set<FixedAssetFiscalRow>()
        .Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId);
    private IQueryable<JournalEntry> Journals => db.JournalEntries.AsNoTracking()
        .Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId && x.AccountingBookId == null);

    public Task<List<FixedAssetClass>> ListClassesAsync(CancellationToken ct) =>
        Classes.AsNoTracking().OrderBy(x => x.Code).ToListAsync(ct);

    public Task<List<FixedAssetPolicy>> ListPoliciesAsync(CancellationToken ct) =>
        Policies.AsNoTracking().OrderByDescending(x => x.EffectiveFrom).ToListAsync(ct);

    public Task<List<FixedAssetPosting>> ListPostingsAsync(CancellationToken ct) =>
        Postings.AsNoTracking().OrderByDescending(x => x.PreparedAtUtc).ThenByDescending(x => x.PostingId).Take(100).ToListAsync(ct);

    public async Task<List<FixedAssetSource>> ListSourcesAsync(string? search, CancellationToken ct)
    {
        var eligible = SourceRows().Where(x => !Assets.Any(asset => asset.SourceLineId == x.Line.LineId
            && (asset.Status == FixedAssetStatuses.Draft || asset.Status == FixedAssetStatuses.Posted)));
        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
            eligible = eligible.Where(x => x.Journal.JournalNumber.Contains(term) ||
                (x.BillNumber != null && x.BillNumber.Contains(term)) || (x.Line.Description != null && x.Line.Description.Contains(term)));
        return await eligible.OrderByDescending(x => x.Journal.PostingDate).ThenByDescending(x => x.Journal.JournalNumber)
            .ThenBy(x => x.Line.LineNumber).Take(100).Select(x => new FixedAssetSource(
                x.Line.LineId, x.Journal.JournalId, x.Journal.JournalNumber, x.Journal.PostingDate, x.BillId,
                x.BillNumber, x.AccountCode, x.Line.Description, x.Line.DebitAmount, x.Journal.CurrencyCode)).ToListAsync(ct);
    }

    public async Task<FixedAssetPolicy> CreatePolicyAsync(DateOnly effectiveFrom, decimal minimumCost,
        int minimumLifeMonths, string reason, CancellationToken ct)
    {
        await LockEntityAsync(ct);
        var legalEntity = await EntityAsync(ct);
        if (effectiveFrom < LocalToday(legalEntity) || !IsPostingAmount(minimumCost) || minimumCost <= 0 ||
            minimumLifeMonths is < 1 or >= MaximumLifeMonths)
            throw Invalid("fixed_asset_policy_invalid", "Enter an effective date from today, a positive threshold, and a minimum life between 1 and 1199 months.");
        if (await Policies.AnyAsync(x => x.EffectiveFrom == effectiveFrom, ct))
            throw Conflict("fixed_asset_policy_date_used", "A policy version already starts on this date.");
        var entry = new FixedAssetPolicy(Guid.NewGuid(), tenantId, entityId, effectiveFrom, minimumCost,
            minimumLifeMonths, GuardValidation.RequireName(reason, nameof(reason), 300), actor, now);
        db.Set<FixedAssetPolicy>().Add(entry);
        Audit("FIXED_ASSET_POLICY_CREATED", entry.PolicyId, entry.Reason, new { entry.EffectiveFrom, minimumCost, minimumLifeMonths });
        await db.SaveChangesAsync(ct);
        return entry;
    }

    public async Task<FixedAssetClass> CreateClassAsync(FixedAssetClassInput input, CancellationToken ct)
    {
        await LockEntityAsync(ct);
        var code = GuardValidation.RequireMasterCode(input.Code, nameof(input.Code), 1, 32);
        if (input.DefaultLifeMonths is < 2 or > MaximumLifeMonths)
            throw Invalid("fixed_asset_life_invalid", "Default useful life must be between 2 and 1200 months.");
        if (await Classes.AnyAsync(x => x.Code == code, ct))
            throw Conflict("fixed_asset_class_code_used", "This asset class code is already in use.");
        var entry = new FixedAssetClass(Guid.NewGuid(), tenantId, entityId, code,
            GuardValidation.RequireName(input.Name, nameof(input.Name), 120), input.DefaultLifeMonths,
            input.CostAccountId, input.AccumulatedDepreciationAccountId, input.DepreciationExpenseAccountId,
            input.AccumulatedImpairmentAccountId, input.ImpairmentExpenseAccountId, input.DisposalClearingAccountId,
            input.DisposalGainAccountId, input.DisposalLossAccountId);
        await ValidateClassAccountsAsync(entry, ct);
        db.Set<FixedAssetClass>().Add(entry);
        Audit("FIXED_ASSET_CLASS_CREATED", entry.ClassId, entry.Name, new { entry.Code, entry.DefaultLifeMonths });
        await db.SaveChangesAsync(ct);
        return entry;
    }

    public async Task<FixedAsset> PrepareAssetAsync(PrepareFixedAssetInput input, CancellationToken ct)
    {
        GuardValidation.RequireNonEmptyGuid(input.RequestId, nameof(input.RequestId));
        var code = GuardValidation.RequireMasterCode(input.Code, nameof(input.Code), 1, 32);
        var name = GuardValidation.RequireName(input.Name, nameof(input.Name), 160);
        var reason = GuardValidation.RequireName(input.Reason, nameof(input.Reason), 300);
        await LockEntityAsync(ct);
        var assetClass = await RequireClassAsync(input.ClassId, ct);
        var source = await SourceRows().SingleOrDefaultAsync(x => x.Line.LineId == input.SourceLineId, ct);
        var existing = await Assets.SingleOrDefaultAsync(x => x.AssetId == input.RequestId, ct);
        var months = input.LifeMonths ?? assetClass.DefaultLifeMonths;
        var department = input.DepartmentId ?? source?.Line.DepartmentId ?? existing?.DepartmentId;
        if (existing is not null)
        {
            if (existing.PreparedByUserId == actor && existing.SourceLineId == input.SourceLineId && existing.ClassId == input.ClassId &&
                existing.Code == code && existing.Name == name && existing.Reason == reason && existing.LifeMonths == months &&
                existing.ReadyOn == input.ReadyOn && existing.PostingDate == input.PostingDate && existing.DepartmentId == department)
                return existing;
            throw Conflict("fixed_asset_request_conflict", "This request identifier was used with different asset details.");
        }
        if (source is null)
            throw Missing("fixed_asset_source_invalid", "Select an eligible posted debit line from this entity.");
        var legalEntity = await EntityAsync(ct);
        var policy = await PolicyAtAsync(input.ReadyOn, ct);
        ValidateCapitalization(source, input.ReadyOn, input.PostingDate, months, policy, legalEntity.FunctionalCurrencyCode);
        await ValidateDepartmentAsync(department, legalEntity.RequireDepartmentOnPnl, ct);
        if (await Assets.AnyAsync(x => (x.Code == code && x.Status != FixedAssetStatuses.Cancelled) ||
                (x.SourceLineId == input.SourceLineId && (x.Status == FixedAssetStatuses.Draft || x.Status == FixedAssetStatuses.Posted)), ct))
            throw Conflict("fixed_asset_source_or_code_used", "The asset code or source debit line is already claimed.");
        var asset = FixedAsset.Prepare(input.RequestId, tenantId, entityId, input.ClassId, policy?.PolicyId, source.Journal.JournalId,
            source.Line.LineId, source.BillId, department, code, name, legalEntity.FunctionalCurrencyCode,
            input.ReadyOn, input.PostingDate, months, source.Line.DebitAmount, reason, actor, now);
        db.Set<FixedAsset>().Add(asset);
        Audit("FIXED_ASSET_CAPITALIZATION_PREPARED", asset.AssetId, reason, new { asset.SourceLineId, asset.Cost, asset.Code });
        await db.SaveChangesAsync(ct);
        return asset;
    }

    public async Task<FixedAsset> DecideAssetAsync(Guid assetId, bool approve, string? reason, CancellationToken ct)
    {
        await LockEntityAsync(ct);
        var asset = await Assets.SingleOrDefaultAsync(x => x.AssetId == assetId, ct) ??
            throw Missing("fixed_asset_not_found", "The asset is unavailable in this entity.");
        var target = approve ? FixedAssetStatuses.Posted : FixedAssetStatuses.Cancelled;
        if (asset.Status == target) return asset;
        EnsureDraft(asset.Status, asset.PreparedByUserId, approve, reason);
        if (!approve)
        {
            asset.Decide(target, null, actor, now);
            Audit("FIXED_ASSET_CAPITALIZATION_CANCELLED", asset.AssetId, reason!, new { asset.Code });
            await db.SaveChangesAsync(ct);
            return asset;
        }

        await LockSourceJournalAsync(db, asset.SourceJournalId, ct);
        var source = await SourceRows().SingleOrDefaultAsync(x => x.Line.LineId == asset.SourceLineId, ct) ??
            throw Conflict("fixed_asset_source_unavailable", "The acquisition source is no longer eligible.");
        var legalEntity = await EntityAsync(ct);
        var policy = await PolicyAtAsync(asset.ReadyOn, ct);
        if (policy?.PolicyId != asset.PolicyId)
            throw Conflict("fixed_asset_policy_changed", "The capitalization policy changed. Cancel and prepare the request again.");
        ValidateCapitalization(source, asset.ReadyOn, asset.PostingDate, asset.LifeMonths, policy, legalEntity.FunctionalCurrencyCode);
        await ValidateDepartmentAsync(asset.DepartmentId, legalEntity.RequireDepartmentOnPnl, ct);
        EnsurePostingDate(asset.PostingDate, legalEntity);
        var assetClass = await RequireClassAsync(asset.ClassId, ct);
        await ValidateClassAccountsAsync(assetClass, ct);
        var journal = await PostAsync(legalEntity.FunctionalCurrencyCode, asset.PostingDate, FixedAssetKinds.Capitalize, asset.AssetId,
            [
                new GlJournalLineInput(assetClass.CostAccountId, asset.Code, asset.Cost, 0m),
                new GlJournalLineInput(source.Line.AccountId, asset.Code, 0m, asset.Cost, PartnerId: source.Line.PartnerId, DepartmentId: source.Line.DepartmentId,
                    BranchId: source.Line.BranchId, ProjectId: source.Line.ProjectId)
            ], ct);
        asset.Decide(target, journal, actor, now);
        Audit("FIXED_ASSET_CAPITALIZATION_POSTED", asset.AssetId, asset.Reason, new { asset.SourceJournalId, JournalId = journal, asset.Cost });
        await db.SaveChangesAsync(ct);
        return asset;
    }

    public async Task<List<FixedAssetFiscalRow>> ListFiscalRowsAsync(Guid assetId, CancellationToken ct)
    {
        if (!await Assets.AnyAsync(x => x.AssetId == assetId, ct))
            throw Missing("fixed_asset_not_found", "The asset is unavailable in this entity.");
        return await FiscalRows.AsNoTracking().Where(x => x.AssetId == assetId).OrderBy(x => x.FiscalYear).ToListAsync(ct);
    }

    public async Task<FixedAssetFiscalRow> RecordFiscalRowAsync(Guid assetId, int fiscalYear, string groupCode,
        decimal annualRatePercent, decimal amount, string evidenceReference, CancellationToken ct)
    {
        await LockEntityAsync(ct);
        if (!await Assets.AnyAsync(x => x.AssetId == assetId && x.Status == FixedAssetStatuses.Posted, ct))
            throw Missing("fixed_asset_not_found", "Select a registered asset in this entity.");
        if (fiscalYear is < 1900 or > 9999 || annualRatePercent is < 0 or > 100 ||
            decimal.Round(annualRatePercent, 6) != annualRatePercent || !IsPostingAmount(amount) || amount < 0)
            throw Invalid("fixed_asset_fiscal_values_invalid", "Enter a valid fiscal year, rate percentage, and amount from the supplied schedule.");
        if (await FiscalRows.AnyAsync(x => x.AssetId == assetId && x.FiscalYear == fiscalYear, ct))
            throw Conflict("fixed_asset_fiscal_year_registered", "A fiscal schedule row already exists for this asset and year.");
        var row = new FixedAssetFiscalRow(Guid.NewGuid(), tenantId, entityId, assetId, fiscalYear,
            GuardValidation.RequireMasterCode(groupCode, nameof(groupCode), 1, 32), annualRatePercent, amount,
            GuardValidation.RequireName(evidenceReference, nameof(evidenceReference), 300), actor, now);
        db.Set<FixedAssetFiscalRow>().Add(row);
        Audit("FIXED_ASSET_FISCAL_SCHEDULE_RECORDED", row.FiscalRowId, row.EvidenceReference,
            new { assetId, fiscalYear, row.GroupCode, row.Amount, ReviewStatus = "UNREVIEWED" });
        await db.SaveChangesAsync(ct);
        return row;
    }

    private sealed class SourceRow
    {
        internal required JournalLine Line { get; init; }
        internal required JournalEntry Journal { get; init; }
        internal Guid? BillId { get; init; }
        internal string? BillNumber { get; init; }
        internal required string AccountCode { get; init; }
    }

    private IQueryable<SourceRow> SourceRows() =>
        from line in db.JournalLines.AsNoTracking()
        join journal in Journals on new { line.TenantId, line.LegalEntityId, line.JournalId }
            equals new { journal.TenantId, journal.LegalEntityId, journal.JournalId }
        join account in db.GlAccounts.AsNoTracking() on new { line.TenantId, line.LegalEntityId, line.AccountId }
            equals new { account.TenantId, account.LegalEntityId, account.AccountId }
        join bill in db.SupplierBills.AsNoTracking().Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId &&
                x.BillType == SupplierBillTypes.NonPoExpense && x.Status == SupplierBillStatuses.Posted)
            on (Guid?)journal.JournalId equals bill.PostedJournalId into bills
        from bill in bills.DefaultIfEmpty()
        where line.TenantId == tenantId && line.LegalEntityId == entityId && line.DebitAmount > 0m &&
            line.ItemId == null && line.TaxCodeId == null && journal.EntryKind == JournalEntryKinds.Standard &&
            account.AllowPosting && account.Status == MasterStatuses.Active && !account.IsControlAccount &&
            (account.AccountType == GlAccountTypes.Expense || account.AccountType == GlAccountTypes.Asset) &&
            (account.AccountCategory == GlAccountCategories.General || account.AccountCategory == GlAccountCategories.OperatingExpense) &&
            (journal.SourceModule == GlSourceModules.Manual ||
                (journal.SourceModule == "ACCOUNTS_PAYABLE" && journal.SourceDocumentType == "NON_PO_EXPENSE_BILL"
                    && bill != null && line.AccountId == bill.ExpenseAccountId && line.LineNumber == 1)) &&
            !Journals.Any(reversal => reversal.ReversalOfJournalId == journal.JournalId) &&
            !db.Set<RecognitionRequest>().Any(r => r.TenantId == tenantId && r.LegalEntityId == entityId &&
                r.SourceLineId == line.LineId && r.Status == RecognitionStatuses.Posted) &&
            (bill == null || !db.Set<LandedCostVoucher>().Any(voucher => voucher.TenantId == tenantId &&
                voucher.LegalEntityId == entityId && voucher.SourceBillId == bill.SupplierBillId &&
                voucher.CorrectsVoucherId == null && voucher.Status == "POSTED" &&
                !db.Set<LandedCostVoucher>().Any(correction => correction.TenantId == tenantId &&
                    correction.LegalEntityId == entityId && correction.CorrectsVoucherId == voucher.VoucherId && correction.Status == "POSTED"))) &&
            !db.AccountMappings.Any(x => x.TenantId == tenantId && x.LegalEntityId == entityId &&
                x.AccountId == line.AccountId && GlMappingPurposes.SubledgerControl.Contains(x.PurposeCode))
        select new SourceRow
        {
            Line = line, Journal = journal, BillId = bill == null ? null : bill.SupplierBillId,
            BillNumber = bill == null ? null : bill.BillNumber, AccountCode = account.AccountCode
        };

    private Task<FixedAssetPolicy?> PolicyAtAsync(DateOnly date, CancellationToken ct) =>
        Policies.AsNoTracking().Where(x => x.EffectiveFrom <= date).OrderByDescending(x => x.EffectiveFrom).FirstOrDefaultAsync(ct);

    private static void ValidateCapitalization(SourceRow source, DateOnly ready, DateOnly posting, int life,
        FixedAssetPolicy? policy, string currencyCode)
    {
        if (ready == default || posting < ready || FixedAssetMath.Month(ready) != FixedAssetMath.Month(posting) ||
            source.Journal.PostingDate > posting || source.Journal.CurrencyCode != currencyCode)
            throw Invalid("fixed_asset_dates_invalid", "Capitalize in the ready-for-use month on or after the ready date and source posting date.");
        if (policy is null && currencyCode != "IDR")
            throw Conflict("fixed_asset_policy_required", "Set a capitalization threshold in the entity's functional currency.");
        if (life <= (policy?.MinimumLifeMonths ?? 12) || life > MaximumLifeMonths ||
            source.Line.DebitAmount < (policy?.MinimumCost ?? 5_000_000m))
            throw Conflict("fixed_asset_below_policy", "The source amount and useful life must meet the effective capitalization policy.");
    }

    private async Task<FixedAssetClass> RequireClassAsync(Guid id, CancellationToken ct) =>
        await Classes.AsNoTracking().SingleOrDefaultAsync(x => x.ClassId == id, ct) ??
            throw Missing("fixed_asset_class_not_found", "The asset class is unavailable in this entity.");

    private async Task ValidateClassAccountsAsync(FixedAssetClass assetClass, CancellationToken ct)
    {
        (Guid Id, string Type, string Balance, bool Control)[] roles =
        [
            (assetClass.CostAccountId, GlAccountTypes.Asset, GlNormalBalances.Debit, true),
            (assetClass.AccumulatedDepreciationAccountId, GlAccountTypes.Asset, GlNormalBalances.Credit, true),
            (assetClass.AccumulatedImpairmentAccountId, GlAccountTypes.Asset, GlNormalBalances.Credit, true),
            (assetClass.DepreciationExpenseAccountId, GlAccountTypes.Expense, GlNormalBalances.Debit, false),
            (assetClass.ImpairmentExpenseAccountId, GlAccountTypes.Expense, GlNormalBalances.Debit, false),
            (assetClass.DisposalClearingAccountId, GlAccountTypes.Asset, GlNormalBalances.Debit, false),
            (assetClass.DisposalGainAccountId, GlAccountTypes.Revenue, GlNormalBalances.Credit, false),
            (assetClass.DisposalLossAccountId, GlAccountTypes.Expense, GlNormalBalances.Debit, false)
        ];
        var ids = roles.Select(x => x.Id).Distinct().ToArray();
        if (roles.Where(x => x.Control).Select(x => x.Id).Distinct().Count() != 3)
            throw Invalid("fixed_asset_accounts_invalid", "Use distinct cost, accumulated depreciation, and accumulated impairment accounts.");
        var accounts = await db.GlAccounts.AsNoTracking().Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId &&
            ids.Contains(x.AccountId)).ToDictionaryAsync(x => x.AccountId, ct);
        var disallowed = await db.AccountMappings.AsNoTracking().Where(x => x.TenantId == tenantId && x.LegalEntityId == entityId &&
            ids.Contains(x.AccountId) && GlMappingPurposes.SubledgerControl.Contains(x.PurposeCode)).Select(x => x.AccountId).ToListAsync(ct);
        foreach (var role in roles)
        {
            if (!accounts.TryGetValue(role.Id, out var account) || !account.AllowPosting ||
                account.Status != MasterStatuses.Active || account.AccountType != role.Type || account.NormalBalance != role.Balance ||
                disallowed.Contains(role.Id) ||
                (role.Control ? account.AccountCategory != (role.Balance == GlNormalBalances.Credit
                    ? GlAccountCategories.FixedAssetContra : GlAccountCategories.FixedAssetControl) :
                    (account.IsControlAccount || GlAccountCategories.IsFixedAssetControl(account.AccountCategory))) ||
                (role.Id == assetClass.DisposalClearingAccountId && account.AccountCategory != GlAccountCategories.General))
                throw Invalid("fixed_asset_accounts_invalid", "Select active accounts with the required account types, normal balances, and fixed asset control category.");
        }
    }

    private async Task ValidateDepartmentAsync(Guid? department, bool required, CancellationToken ct)
    {
        if (department is null && !required) return;
        var value = await db.DimensionValues.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == tenantId &&
            x.DimensionValueId == department && x.DimensionType == DimensionTypes.Department && x.Status == MasterStatuses.Active, ct);
        var eligibility = department is null ? null : await db.DimensionEntityEligibilities.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.LegalEntityId == entityId && x.DimensionValueId == department, ct);
        if (value is null || !DimensionEligibilityEvaluator.IsEligible(value, eligibility))
            throw Invalid("fixed_asset_department_invalid", "Select an eligible department for the asset's expense postings.");
    }

    private Task<LegalEntity> EntityAsync(CancellationToken ct) =>
        db.LegalEntities.AsNoTracking().SingleAsync(x => x.TenantId == tenantId && x.LegalEntityId == entityId, ct);

    private DateOnly LocalToday(LegalEntity entity) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(entity.TimeZoneId)).DateTime);

    private void EnsurePostingDate(DateOnly date, LegalEntity entity)
    {
        if (date > LocalToday(entity))
            throw Conflict("fixed_asset_future_posting", "Approve the transaction on or after its posting date in the entity's time zone.");
    }

    private async Task LockEntityAsync(CancellationToken ct) =>
        _ = await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext('fixed-assets-entity'), hashtext({entityId.ToString("D")}))", ct);

    internal static async Task LockSourceJournalAsync(AtheraDbContext db, Guid journalId, CancellationToken ct) =>
        _ = await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext('fixed-assets-source'), hashtext({journalId.ToString("D")}))", ct);

    private void EnsureDraft(string status, Guid preparer, bool approve, string? reason)
    {
        if (status != FixedAssetStatuses.Draft)
            throw Conflict("fixed_asset_decision_conflict", "This request has already been decided.");
        if (approve && actor == preparer)
            throw new FixedAssetException(403, "four_eyes_violation", "The approver must differ from the preparer.");
        if (!approve)
        {
            if (actor != preparer) throw new FixedAssetException(403, "fixed_asset_cancel_forbidden", "Only the preparer can cancel this request.");
            GuardValidation.RequireName(reason, nameof(reason), 300);
        }
    }

    private async Task<Guid> PostAsync(string currency, DateOnly postingDate, string kind, Guid id,
        IReadOnlyList<GlJournalLineInput> lines, CancellationToken ct)
    {
        var result = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(tenantId, entityId, currency, postingDate,
            currency, $"Fixed assets {kind.ToLowerInvariant()} {id:D}", SourceModule, kind, id.ToString("D"), $"fixed-asset:{kind}:{id:D}",
            lines, actor, now), ct);
        return RequireJournal(result);
    }

    private static Guid RequireJournal(GlPostingOutcome result)
    {
        if (!result.Succeeded || result.Journal is null)
            throw new FixedAssetException(result.FailureHttpStatus, result.ErrorCode ?? "fixed_asset_posting_failed",
                result.ErrorDetail ?? "The fixed asset journal could not be posted.");
        return result.Journal.JournalId;
    }

    private void Audit(string code, Guid id, string description, object payload) =>
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actor, code, SourceModule,
            id.ToString("D"), description, JsonSerializer.Serialize(payload), now));

    private static bool IsPostingAmount(decimal amount) => amount is <= 99999999999999.9999m and >= -99999999999999.9999m &&
        decimal.Round(amount, 4) == amount;

    private static FixedAssetException Invalid(string code, string detail) => new(400, code, detail);
    private static FixedAssetException Missing(string code, string detail) => new(404, code, detail);
    private static FixedAssetException Conflict(string code, string detail) => new(409, code, detail);
}
