using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.FixedAssets;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using System.Security.Cryptography;
using System.Text.Json;

namespace Orphac.Athera.Modules.Recognition;

public sealed class RecognitionException(int status, string code, string detail) : Exception(detail)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

public sealed record RecognitionInput(
    Guid RequestId, string Kind, Guid? SourceLineId, Guid? PeriodId, Guid? ReversesRequestId,
    DateOnly? BeginsOn, DateOnly? EndsOn, DateOnly? PostingDate, string Evidence);

public sealed record RecognitionSource(Guid LineId, Guid JournalId, string Reference, DateOnly PostingDate,
    string AccountCode, string? Description, string Kind, decimal Amount);

public sealed record RecognitionPeriodPreview(Guid PeriodId, string PeriodCode, DateOnly PostingDate,
    int DispatchCount, int ScheduleCount, decimal GoodsAmount, decimal ScheduleAmount);

public sealed record RecognitionRegisterRow(RecognitionRequest Request, decimal RecognizedAmount);

public sealed partial class RecognitionService(AtheraDbContext db, Guid tenant, Guid entity, Guid actor, DateTimeOffset now)
{
    public const string Module = "RECOGNITION";
    internal const string InvoiceClearing = "INVOICE_CLEARING";

    private sealed record SchedulePlan(RecognitionRequest Schedule, JournalLine Source, decimal Amount);
    private sealed record RunPlan(IReadOnlyList<DispatchAccrual> Goods, IReadOnlyList<SchedulePlan> Releases, string Hash)
    {
        internal decimal GoodsAmount => Goods.Sum(x => x.FunctionalAmount);
        internal decimal ReleaseAmount => Releases.Sum(x => x.Amount);
    }

    private IQueryable<RecognitionRequest> Requests => db.Set<RecognitionRequest>()
        .Where(x => x.TenantId == tenant && x.LegalEntityId == entity);
    private IQueryable<DispatchAccrual> Accruals => db.Set<DispatchAccrual>().AsNoTracking()
        .Where(x => x.TenantId == tenant && x.LegalEntityId == entity);
    private IQueryable<InvoiceAccrualClearance> Clearances => db.Set<InvoiceAccrualClearance>().AsNoTracking()
        .Where(x => x.TenantId == tenant && x.LegalEntityId == entity);
    private IQueryable<ScheduleRelease> Releases => db.Set<ScheduleRelease>().AsNoTracking()
        .Where(x => x.TenantId == tenant && x.LegalEntityId == entity);
    private IQueryable<JournalEntry> Journals => db.JournalEntries.AsNoTracking()
        .Where(x => x.TenantId == tenant && x.LegalEntityId == entity && x.AccountingBookId == null);
    private IQueryable<JournalLine> JournalLines => db.JournalLines.AsNoTracking()
        .Where(x => x.TenantId == tenant && x.LegalEntityId == entity);

    public static async Task LockEntityAsync(AtheraDbContext db, Guid entity, CancellationToken ct) =>
        _ = await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext('recognition-entity'), hashtext({entity.ToString("D")}))", ct);

    private sealed class SourceRow
    {
        public required JournalLine Line { get; init; }
        public required JournalEntry Journal { get; init; }
        public Guid? BillId { get; init; }
        public required string AccountCode { get; init; }
        public required string AccountType { get; init; }
    }

    private IQueryable<SourceRow> EligibleSources() =>
        from line in JournalLines
        join journal in Journals on line.JournalId equals journal.JournalId
        join account in db.GlAccounts.AsNoTracking().Where(x => x.TenantId == tenant && x.LegalEntityId == entity)
            on line.AccountId equals account.AccountId
        join bill in db.SupplierBills.AsNoTracking().Where(x => x.TenantId == tenant && x.LegalEntityId == entity &&
                x.BillType == SupplierBillTypes.NonPoExpense && x.Status == SupplierBillStatuses.Posted)
            on (Guid?)journal.JournalId equals bill.PostedJournalId into bills
        from bill in bills.DefaultIfEmpty()
        where journal.EntryKind == JournalEntryKinds.Standard && line.TaxCodeId == null && line.ItemId == null &&
            account.Status == MasterStatuses.Active && account.AllowPosting && !account.IsControlAccount &&
            ((account.AccountType == GlAccountTypes.Revenue && line.CreditAmount > 0 && journal.SourceModule == GlSourceModules.Manual) ||
             (account.AccountType == GlAccountTypes.Expense && line.DebitAmount > 0 &&
                (journal.SourceModule == GlSourceModules.Manual ||
                 (bill != null && journal.SourceDocumentType == "NON_PO_EXPENSE_BILL" && line.LineNumber == 1 &&
                    line.AccountId == bill.ExpenseAccountId)))) &&
            !Journals.Any(reversal => reversal.ReversalOfJournalId == journal.JournalId) &&
            !db.Set<FixedAsset>().Any(x => x.TenantId == tenant && x.LegalEntityId == entity &&
                x.SourceLineId == line.LineId && x.Status == FixedAssetStatuses.Posted) &&
            (bill == null || !db.Set<LandedCostVoucher>().Any(voucher => voucher.TenantId == tenant &&
                voucher.LegalEntityId == entity && voucher.SourceBillId == bill.SupplierBillId &&
                voucher.CorrectsVoucherId == null && voucher.Status == "POSTED" &&
                !db.Set<LandedCostVoucher>().Any(correction => correction.TenantId == tenant &&
                    correction.LegalEntityId == entity && correction.CorrectsVoucherId == voucher.VoucherId && correction.Status == "POSTED")))
        select new SourceRow { Line = line, Journal = journal, BillId = bill == null ? null : bill.SupplierBillId,
            AccountCode = account.AccountCode, AccountType = account.AccountType };

    public async Task<List<RecognitionSource>> SourcesAsync(string? search, CancellationToken ct)
    {
        var query = EligibleSources().Where(s => !Requests.Any(r => r.SourceLineId == s.Line.LineId &&
            (r.Status == RecognitionStatuses.Draft || r.Status == RecognitionStatuses.Posted)));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.Journal.JournalNumber.Contains(term) || (s.Line.Description != null && s.Line.Description.Contains(term)));
        }
        return await query.OrderByDescending(s => s.Journal.PostingDate).ThenByDescending(s => s.Journal.JournalId)
            .ThenBy(s => s.Line.LineNumber).Take(100)
            .Select(s => new RecognitionSource(s.Line.LineId, s.Journal.JournalId, s.Journal.JournalNumber, s.Journal.PostingDate,
                s.AccountCode, s.Line.Description, s.AccountType == GlAccountTypes.Expense ? RecognitionKinds.PrepaidExpense : RecognitionKinds.DeferredRevenue,
                s.Line.DebitAmount + s.Line.CreditAmount)).ToListAsync(ct);
    }

    public async Task<List<RecognitionRegisterRow>> RegisterAsync(CancellationToken ct)
    {
        var rows = await Requests.AsNoTracking().OrderByDescending(x => x.PreparedAtUtc).ThenBy(x => x.RequestId).Take(150).ToListAsync(ct);
        var ids = rows.Select(x => x.RequestId).ToArray();
        var releases = await (from l in Releases
            join r in Requests.AsNoTracking() on l.RequestId equals r.RequestId
            where r.Status == RecognitionStatuses.Posted && ids.Contains(l.ScheduleId)
            group l by l.ScheduleId into g
            select new { Id = g.Key, Amount = g.Sum(x => x.Amount) }).ToDictionaryAsync(x => x.Id, x => x.Amount, ct);
        return rows.Select(x => new RecognitionRegisterRow(x, releases.GetValueOrDefault(x.RequestId))).ToList();
    }

    public async Task<RecognitionPeriodPreview> PreviewAsync(Guid periodId, CancellationToken ct)
    {
        var period = await GetPeriodAsync(periodId, null, false, ct);
        var plan = await BuildRunAsync(period, Guid.Empty, ct);
        return new(periodId, period.PeriodCode, period.EndDate, plan.Goods.Count, plan.Releases.Count, plan.GoodsAmount, plan.ReleaseAmount);
    }

    public async Task<RecognitionRequest> PrepareAsync(RecognitionInput input, CancellationToken ct)
    {
        var id = GuardValidation.RequireNonEmptyGuid(input.RequestId, nameof(input.RequestId));
        var evidence = GuardValidation.RequireName(input.Evidence, nameof(input.Evidence), 300);
        var kind = input.Kind.Trim().ToUpperInvariant();
        await LockEntityAsync(db, entity, ct);
        var old = await Requests.AsNoTracking().SingleOrDefaultAsync(x => x.RequestId == id, ct);
        if (old is not null)
        {
            if (old.PreparedByUserId == actor && old.Kind == kind && old.Evidence == evidence && old.SourceLineId == input.SourceLineId &&
                old.BeginsOn == input.BeginsOn && old.EndsOn == input.EndsOn && old.ReversesRequestId == input.ReversesRequestId &&
                (input.PeriodId == null || old.PeriodId == input.PeriodId) &&
                (input.PostingDate == null || old.PostingDate == input.PostingDate))
                return old;
            throw Conflict("recognition_request_replay_conflict", "The request identifier was already used with different details.");
        }

        FinancialPeriod period;
        SourceRow? source = null;
        Guid? control = null;
        DateOnly date;
        decimal amount;
        string hash;
        if (RecognitionKinds.IsSchedule(kind) && input.SourceLineId is { } lineId && input.PostingDate is { } supplied &&
            input.BeginsOn is { } begins && input.EndsOn is { } ends && input.ReversesRequestId is null && input.PeriodId is null)
        {
            source = await RequireSourceAsync(lineId, kind, supplied, begins, ends, ct);
            period = await GetPeriodAsync(null, supplied, false, ct);
            control = await MapAsync(kind, ct);
            date = supplied;
            amount = source.Line.DebitAmount + source.Line.CreditAmount;
            if (await Requests.AnyAsync(x => x.SourceLineId == lineId &&
                (x.Status == RecognitionStatuses.Posted || x.Status == RecognitionStatuses.Draft), ct))
                throw Conflict("recognition_source_claimed", "This source line already funds a recognition arrangement.");
            hash = Hash(new { lineId, control, begins, ends, date, Amount = amount.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) });
        }
        else if (kind == RecognitionKinds.PeriodRun && input.PeriodId is { } periodId &&
            input.SourceLineId is null && input.ReversesRequestId is null && input.BeginsOn is null && input.EndsOn is null && input.PostingDate is null)
        {
            period = await GetPeriodAsync(periodId, null, false, ct);
            date = period.EndDate;
            var plan = await BuildRunAsync(period, id, ct);
            amount = plan.GoodsAmount + plan.ReleaseAmount;
            if (amount <= 0m) throw Conflict("recognition_nothing_due", "No recognition is due for this period.");
            hash = plan.Hash;
        }
        else if (kind == RecognitionKinds.Reversal && input.ReversesRequestId is { } targetId &&
            input.SourceLineId is null && input.PeriodId is null && input.BeginsOn is null && input.EndsOn is null && input.PostingDate is null)
        {
            var original = await RequireReversibleAsync(targetId, ct);
            if (await Requests.AnyAsync(x => x.ReversesRequestId == targetId && x.Status == RecognitionStatuses.Draft, ct))
                throw Conflict("recognition_reversal_pending", "This transaction already has a pending reversal.");
            period = await GetPeriodAsync(original.PeriodId, null, false, ct);
            date = original.PostingDate;
            amount = original.Amount;
            hash = Hash(new { original.RequestId, original.JournalId });
        }
        else
        {
            throw Invalid("recognition_input_invalid", "Choose a matching request kind, source, and dates.");
        }

        var request = new RecognitionRequest
        {
            TenantId = tenant, LegalEntityId = entity, RequestId = id, Kind = kind, PeriodId = period.PeriodId,
            PostingDate = date, Amount = amount, PlanHash = hash, ControlAccountId = control,
            SourceJournalId = source?.Journal.JournalId, SourceLineId = source?.Line.LineId, SourceBillId = source?.BillId,
            ReversesRequestId = input.ReversesRequestId, BeginsOn = input.BeginsOn, EndsOn = input.EndsOn,
            Evidence = evidence, PreparedByUserId = actor, PreparedAtUtc = now
        };
        db.Set<RecognitionRequest>().Add(request);
        Audit("RECOGNITION_PREPARED", request, evidence);
        await db.SaveChangesAsync(ct);
        return request;
    }

    public async Task<RecognitionRequest> DecideAsync(Guid id, bool approve, string? reason, CancellationToken ct)
    {
        await LockEntityAsync(db, entity, ct);
        var request = await Requests.SingleOrDefaultAsync(x => x.RequestId == id, ct) ??
            throw Missing("recognition_request_not_found", "The request is unavailable in this entity.");
        if (request.Status == (approve ? RecognitionStatuses.Posted : RecognitionStatuses.Cancelled)) return request;
        if (request.Status != RecognitionStatuses.Draft)
            throw Conflict("recognition_request_decided", "This request already has a decision.");
        if (approve && request.PreparedByUserId == actor)
            throw new RecognitionException(403, "four_eyes_violation", "A different user must approve recognition.");
        if (!approve)
        {
            if (request.PreparedByUserId != actor)
                throw new RecognitionException(403, "recognition_cancel_preparer_required", "Only the preparer can cancel the request.");
            request.Decide(false, null, actor, now);
            Audit("RECOGNITION_CANCELLED", request, GuardValidation.RequireName(reason, nameof(reason), 300));
            await db.SaveChangesAsync(ct);
            return request;
        }

        if (request.SourceJournalId is { } sourceJournal)
            await FixedAssetService.LockSourceJournalAsync(db, sourceJournal, ct);
        var period = await GetPeriodAsync(request.PeriodId, null, true, ct);
        var legalEntity = await db.LegalEntities.AsNoTracking().SingleAsync(x => x.TenantId == tenant && x.LegalEntityId == entity, ct);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(legalEntity.TimeZoneId)).DateTime);
        if (request.PostingDate > today)
            throw Conflict("recognition_future_posting", "Approve on or after the posting date in the entity's time zone.");

        Guid journalId;
        if (RecognitionKinds.IsSchedule(request.Kind))
        {
            var source = await RequireSourceAsync(request.SourceLineId!.Value, request.Kind, request.PostingDate,
                request.BeginsOn!.Value, request.EndsOn!.Value, ct);
            if (request.ControlAccountId != await MapAsync(request.Kind, ct))
                throw Conflict("recognition_snapshot_changed", "The account mapping changed. Prepare a fresh request.");
            journalId = await PostAsync(legalEntity.FunctionalCurrencyCode, request.PostingDate, request.Kind,
                request.RequestId.ToString("D"), ScheduleLines(source.Line, request.ControlAccountId!.Value, request.Kind, request.Amount, false), ct);
        }
        else if (request.Kind == RecognitionKinds.PeriodRun)
        {
            var plan = await BuildRunAsync(period, request.RequestId, ct);
            if (plan.Hash != request.PlanHash)
                throw Conflict("recognition_snapshot_changed", "Dispatches, invoices, schedules, or mappings changed. Prepare a fresh run.");
            journalId = await PostRunAsync(request, plan, legalEntity.FunctionalCurrencyCode, ct);
        }
        else
        {
            var original = await RequireReversibleAsync(request.ReversesRequestId!.Value, ct);
            var reversed = await GlPostingKernel.ReverseJournalAsync(db,
                new GlReverseJournalCommand(tenant, entity, legalEntity.FunctionalCurrencyCode, original.JournalId!.Value,
                    request.PostingDate, request.Evidence, actor, now, SourceModule: Module), ct);
            journalId = RequireJournal(reversed);
            original.MarkReversed(journalId);
        }

        request.Decide(true, journalId, actor, now);
        Audit("RECOGNITION_POSTED", request, request.Evidence);
        await db.SaveChangesAsync(ct);
        return request;
    }

    private async Task<SourceRow> RequireSourceAsync(Guid lineId, string kind, DateOnly date, DateOnly begins, DateOnly ends, CancellationToken ct)
    {
        var source = await EligibleSources().SingleOrDefaultAsync(s => s.Line.LineId == lineId, ct) ??
            throw Missing("recognition_source_unavailable", "Select an eligible posted source from this entity.");
        if ((kind == RecognitionKinds.PrepaidExpense) != (source.AccountType == GlAccountTypes.Expense) ||
            source.Journal.PostingDate > date || date > begins || begins > ends ||
            source.Journal.PostingDate.Year != date.Year || source.Journal.PostingDate.Month != date.Month)
            throw Invalid("recognition_source_dates_invalid", "Reclassify in the source month, on or after the source date and by the service start date.");
        return source;
    }

    private async Task<RecognitionRequest> RequireReversibleAsync(Guid id, CancellationToken ct)
    {
        var target = await Requests.SingleOrDefaultAsync(x => x.RequestId == id && x.Status == RecognitionStatuses.Posted &&
            x.Kind != RecognitionKinds.Reversal, ct) ?? throw Missing("recognition_original_unavailable", "Select an active posted recognition transaction.");
        var hasClearing = await Clearances.AnyAsync(x => Accruals.Any(a => a.AccrualId == x.AccrualId && a.RequestId == id), ct);
        var hasRelease = await (from l in Releases
            join r in Requests.AsNoTracking() on l.RequestId equals r.RequestId
            where r.Status == RecognitionStatuses.Posted && l.ScheduleId == id select l).AnyAsync(ct);
        var hasLaterRun = target.Kind == RecognitionKinds.PeriodRun && await (from l in Releases
            join later in Requests.AsNoTracking() on l.RequestId equals later.RequestId
            where later.Status == RecognitionStatuses.Posted && later.PostingDate > target.PostingDate &&
                Releases.Any(prior => prior.RequestId == id && prior.ScheduleId == l.ScheduleId) select l).AnyAsync(ct);
        if (hasClearing || hasRelease || hasLaterRun)
            throw Conflict("recognition_reversal_has_dependents", "Resolve linked invoice clearances or later releases before reversing this transaction.");
        return target;
    }

    private async Task<FinancialPeriod> GetPeriodAsync(Guid? periodId, DateOnly? date, bool forUpdate, CancellationToken ct)
    {
        var query = forUpdate
            ? db.FinancialPeriods.FromSqlInterpolated($"SELECT * FROM gl.financial_periods WHERE tenant_id = {tenant} AND legal_entity_id = {entity} AND period_id = {periodId} FOR UPDATE")
            : db.FinancialPeriods.AsNoTracking();
        var period = await query.SingleOrDefaultAsync(x => x.TenantId == tenant && x.LegalEntityId == entity && x.PeriodNumber <= 12 &&
            (periodId.HasValue ? x.PeriodId == periodId : x.StartDate <= date && x.EndDate >= date), ct) ??
            throw Missing("recognition_period_not_found", "Select a regular financial period in this entity.");
        if (period.Status != FinancialPeriodStatuses.Open)
            throw Conflict("period_not_open", "Recognition requires an open period.");
        return period;
    }

    private async Task<List<SchedulePlan>> SchedulePlansAsync(FinancialPeriod period, bool enforceOrder, CancellationToken ct)
    {
        var active = await Requests.AsNoTracking().Where(x => x.Status == RecognitionStatuses.Posted &&
            (x.Kind == RecognitionKinds.DeferredRevenue || x.Kind == RecognitionKinds.PrepaidExpense) && x.BeginsOn <= period.EndDate)
            .ToListAsync(ct);
        if (active.Count == 0) return [];
        var released = await (from l in Releases
            join r in Requests.AsNoTracking() on l.RequestId equals r.RequestId
            where r.Status == RecognitionStatuses.Posted
            select new { l.ScheduleId, l.Amount, r.PostingDate }).ToListAsync(ct);
        var totals = released.ToLookup(x => x.ScheduleId);
        var lineIds = active.Select(x => x.SourceLineId!.Value).ToArray();
        var sources = await JournalLines.Where(x => lineIds.Contains(x.LineId)).ToDictionaryAsync(x => x.LineId, ct);
        var result = new List<SchedulePlan>();
        foreach (var schedule in active)
        {
            var first = schedule.BeginsOn!.Value;
            var last = schedule.EndsOn!.Value;
            var movements = totals[schedule.RequestId];
            var starting = period.StartDate.AddDays(-1);
            var prior = movements.Where(x => x.PostingDate <= starting).Sum(x => x.Amount);
            var through = movements.Where(x => x.PostingDate <= period.EndDate).Sum(x => x.Amount);
            var due = RecognitionMath.EarnedThrough(schedule.Amount, first, last, period.EndDate) - through;
            if (due <= 0) continue;
            if (enforceOrder && (prior != RecognitionMath.EarnedThrough(schedule.Amount, first, last, starting) ||
                movements.Any(x => x.PostingDate > period.EndDate)))
                throw Conflict("recognition_schedule_period_out_of_order", "Complete or correct earlier recognition before running this period.");
            result.Add(new(schedule, sources[schedule.SourceLineId!.Value], due));
        }
        return result;
    }

    private async Task<Guid> MapAsync(string purpose, CancellationToken ct) =>
        await db.AccountMappings.AsNoTracking().Where(x => x.TenantId == tenant && x.LegalEntityId == entity && x.PurposeCode == purpose)
            .Select(x => (Guid?)x.AccountId).SingleOrDefaultAsync(ct) ??
            throw Conflict("recognition_mapping_required", $"Configure the {purpose} general ledger mapping.");

    private static List<GlJournalLineInput> ScheduleLines(JournalLine source, Guid control, string kind, decimal amount, bool release)
    {
        var debitSource = (kind == RecognitionKinds.DeferredRevenue) != release;
        return
        [
            new(source.AccountId, release ? "Recognition release" : "Recognition deferral", debitSource ? amount : 0m, debitSource ? 0m : amount,
                source.PartnerId, DepartmentId: source.DepartmentId, BranchId: source.BranchId, ProjectId: source.ProjectId),
            new(control, release ? "Recognition release" : "Recognition deferral", debitSource ? 0m : amount, debitSource ? amount : 0m, source.PartnerId)
        ];
    }

    private async Task<Guid> PostAsync(string currency, DateOnly date, string type, string sourceId,
        IReadOnlyList<GlJournalLineInput> lines, CancellationToken ct) =>
        RequireJournal(await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(tenant, entity, currency, date, currency,
            $"Recognition {type}", Module, type, sourceId, $"recognition:{type}:{sourceId}", lines, actor, now), ct));

    private static Guid RequireJournal(GlPostingOutcome outcome) =>
        outcome.Journal?.JournalId ?? throw new RecognitionException(outcome.FailureHttpStatus,
            outcome.ErrorCode ?? "recognition_posting_failed", outcome.ErrorDetail ?? "The journal could not be posted.");

    private void Audit(string code, RecognitionRequest row, string evidence) =>
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenant, entity, actor, code, "RecognitionRequest", row.RequestId.ToString("D"),
            evidence, JsonSerializer.Serialize(new { row.Kind, row.JournalId, row.Amount, row.PeriodId, row.SourceJournalId }), now));

    private static string Hash<T>(T value) => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));
    private static RecognitionException Conflict(string code, string detail) => new(409, code, detail);
    private static RecognitionException Missing(string code, string detail) => new(404, code, detail);
    private static RecognitionException Invalid(string code, string detail) => new(400, code, detail);
}
