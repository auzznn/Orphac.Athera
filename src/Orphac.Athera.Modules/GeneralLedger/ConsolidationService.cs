using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;
using static Orphac.Athera.Modules.GeneralLedger.ConsolidationCalculation;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record ConsolidationRunSummary(Guid RunId, DateOnly Month, Guid PreparedByUserId, DateTimeOffset PreparedAtUtc,
    Guid? PublishedByUserId, DateTimeOffset? PublishedAtUtc, Guid? ReplacesRunId);
public sealed record ConsolidationPackage(ConsolidationRunSummary Run, ConsolidationInput Input, ConsolidationReport Report, bool Stale);
public sealed record ConsolidationRegister(ConsolidationRunSummary[] Runs, int Total, int Page, int PageSize);
public sealed record ConsolidationWorkspace(string Currency, ConsolidationWorkspaceMember[] Members);
public sealed record ConsolidationWorkspaceMember(Guid EntityId, Guid? ParentEntityId, string Name, string Currency);

public sealed class ConsolidationService(AtheraDbContext db, TenantScopeExecutor executor, TenantScopeContext scope)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private Guid Tenant => scope.Tenant.TenantId;
    private Guid Actor => scope.ActorUserId;
    private DateTimeOffset Now => scope.EvaluatedAtUtc;
    private IQueryable<ConsolidationRun> Runs(Guid root) => db.Set<ConsolidationRun>()
        .Where(x => x.TenantId == Tenant && x.RootEntityId == root);

    public async Task<ConsolidationWorkspace> WorkspaceAsync(Guid root, string permission, CancellationToken ct)
    {
        var members = await MembersAsync(root, permission, ct);
        return new(members[0].Currency, members);
    }

    public async Task<ConsolidationRegister> ListAsync(Guid root, DateOnly month, int page, int size, CancellationToken ct)
    {
        ValidateMonth(month);
        Require(page is >= 1 and <= 20_000_000 && size is >= 1 and <= 100, 400,
            "consolidation_invalid_page", "Select a positive page and a page size of 1–100.");
        await MembersAsync(root, PermissionCodes.FinanceRead, ct);
        var query = Runs(root).AsNoTracking().Where(x => x.Month == month);
        var count = await query.CountAsync(ct);
        var pageRows = await query.OrderByDescending(x => x.PreparedAtUtc).ThenByDescending(x => x.RunId)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new ConsolidationRunSummary(x.RunId, x.Month, x.PreparedByUserId, x.PreparedAtUtc,
                x.PublishedByUserId, x.PublishedAtUtc, x.ReplacesRunId)).ToArrayAsync(ct);
        return new(pageRows, count, page, size);
    }

    public async Task<ConsolidationPackage> ReadAsync(Guid root, Guid id, string permission, CancellationToken ct)
    {
        var members = await MembersAsync(root, permission, ct);
        var row = await FindAsync(root, id, ct);
        var package = Deserialize(row);
        await AuthorizeSnapshotAsync(members, package.Report.Members, permission, ct);
        var current = await SourcesAsync(members, row.Month, false, ct);
        return package with { Stale = current is null || !SameSources(package.Report.Members, current) };
    }

    public async Task<ConsolidationReport> PreviewAsync(Guid root, ConsolidationInput input, CancellationToken ct)
    {
        ValidateInput(input);
        await LockGroupAsync(root, ct);
        var members = await MembersAsync(root, PermissionCodes.FinanceConfigManage, ct);
        return await BuildAsync(members, input, ct);
    }

    public async Task<ConsolidationPackage> PrepareAsync(Guid root, ConsolidationInput input, CancellationToken ct)
    {
        ValidateInput(input);
        await LockGroupAsync(root, ct);
        var members = await MembersAsync(root, PermissionCodes.FinanceConfigManage, ct);
        var existing = await Runs(root).AsNoTracking().SingleOrDefaultAsync(x => x.RunId == input.RunId, ct);
        if (existing is not null)
        {
            Require(existing.PreparedByUserId == Actor, 409, "consolidation_run_conflict", "This run ID is already in use.");
            var replay = Deserialize(existing);
            Require(Serialize(input) == Serialize(replay.Input), 409, "consolidation_run_conflict", "This run ID was prepared with different inputs.");
            await AuthorizeSnapshotAsync(members, replay.Report.Members, PermissionCodes.FinanceConfigManage, ct);
            var current = await SourcesAsync(members, input.Month, false, ct);
            return replay with { Stale = current is null || !SameSources(replay.Report.Members, current) };
        }

        await RequirePublicationHeadAsync(root, input, ct);
        var report = await BuildAsync(members, input, ct);
        var run = new ConsolidationRun
        {
            TenantId = Tenant, RootEntityId = root, RunId = input.RunId, Month = input.Month,
            ReplacesRunId = input.ReplacesRunId, PreparedByUserId = Actor, PreparedAtUtc = Now,
            InputJson = Serialize(input), ReportJson = Serialize(report)
        };
        db.Add(run);
        Audit(run, "CONSOLIDATION_PREPARED");
        await db.SaveChangesAsync(ct);
        return new(Summary(run), input, report, false);
    }

    public async Task<ConsolidationPackage> PublishAsync(Guid root, Guid id, CancellationToken ct)
    {
        await LockGroupAsync(root, ct);
        var members = await MembersAsync(root, PermissionCodes.FinancePeriodApprove, ct);
        var run = await FindAsync(root, id, ct);
        var package = Deserialize(run);
        await AuthorizeSnapshotAsync(members, package.Report.Members, PermissionCodes.FinancePeriodApprove, ct);
        if (run.PublishedAtUtc.HasValue)
        {
            var current = await SourcesAsync(members, run.Month, false, ct);
            return package with { Stale = current is null || !SameSources(package.Report.Members, current) };
        }
        Require(run.PreparedByUserId != Actor, 409, "consolidation_self_approval", "An independent approver must publish the package.");
        await RequirePublicationHeadAsync(root, package.Input, ct);
        var refreshed = await BuildAsync(members, package.Input, ct);
        Require(Serialize(refreshed) == Serialize(package.Report), 409, "consolidation_stale", "Group sources changed after preparation; prepare a new package.");
        run.Publish(Actor, Now);
        Audit(run, "CONSOLIDATION_PUBLISHED");
        await db.SaveChangesAsync(ct);
        return package with { Run = Summary(run) };
    }

    private async Task<ConsolidationReport> BuildAsync(ConsolidationWorkspaceMember[] members, ConsolidationInput input, CancellationToken ct)
    {
        var source = await SourcesAsync(members, input.Month, true, ct);
        Require(source is not null, 409, "consolidation_period_not_closed", "All members need aligned, closed or locked GL periods through the selected month.");
        var ids = members.Select(x => x.EntityId).ToArray();
        var accountRows = await db.GlAccounts.AsNoTracking().Where(a => a.TenantId == Tenant && ids.Contains(a.LegalEntityId))
            .OrderBy(a => a.LegalEntityId).ThenBy(a => a.AccountCode).ThenBy(a => a.AccountId)
            .Select(a => new ConsolidationAccount(a.LegalEntityId, a.AccountId, a.AccountCode, a.Name, a.AccountType, a.AccountCategory)).ToArrayAsync(ct);
        var month = TenantCalendarMonth.ForDate(input.Month);
        var lastCompleteYear = month.StartDate.Year - (month.StartDate.Month == 12 ? 0 : 1);
        var closedYears = await db.FiscalYears.AsNoTracking()
            .Where(y => y.TenantId == Tenant && ids.Contains(y.LegalEntityId)
                && y.Year <= lastCompleteYear && y.Status == FiscalYearStatuses.Closed)
            .ToArrayAsync(ct);
        var retainedEarnings = await db.AccountMappings.AsNoTracking()
            .Where(m => m.TenantId == Tenant && ids.Contains(m.LegalEntityId)
                && m.PurposeCode == GlMappingPurposes.RetainedEarnings)
            .ToDictionaryAsync(m => m.LegalEntityId, m => (Guid?)m.AccountId, ct);
        var posted =
            from j in db.JournalEntries.AsNoTracking().Where(j => j.AccountingBookId == null)
            join p in db.FinancialPeriods.AsNoTracking() on new { j.TenantId, j.LegalEntityId, j.PeriodId } equals new { p.TenantId, p.LegalEntityId, p.PeriodId }
            join l in db.JournalLines.AsNoTracking() on new { j.TenantId, j.LegalEntityId, j.JournalId } equals new { l.TenantId, l.LegalEntityId, l.JournalId }
            where j.TenantId == Tenant && ids.Contains(j.LegalEntityId) && p.EndDate <= month.EndDate
            select new { j.LegalEntityId, j.JournalId, j.SourceModule, j.PostingDate, p.FiscalYear, p.PeriodNumber,
                l.AccountId, Net = l.DebitAmount - l.CreditAmount,
                TxNet = (l.TransactionDebitAmount ?? l.DebitAmount) - (l.TransactionCreditAmount ?? l.CreditAmount) };
        var movement = await posted.GroupBy(x => new { x.LegalEntityId, x.AccountId, x.PostingDate, x.FiscalYear, x.PeriodNumber,
                YearEnd = x.SourceModule == GlSourceModules.YearEnd })
            .Select(g => new ConsolidationMovement(g.Key.LegalEntityId, g.Key.AccountId, g.Key.PostingDate, g.Key.FiscalYear, g.Key.PeriodNumber,
                g.Key.YearEnd, g.Sum(x => x.Net))).ToArrayAsync(ct);
        var controls = accountRows.Where(x => GlAccountCategories.IsIntercompanyControl(x.Category)).Select(x => x.AccountId).ToArray();
        var controlLines = await posted.Where(x => controls.Contains(x.AccountId)).ToArrayAsync(ct);
        var pairs = await db.Set<IntercompanyJournalRequest>().AsNoTracking()
            .Where(x => x.TenantId == Tenant && x.ApprovedAtUtc != null && x.PostingDate <= month.EndDate
                && (ids.Contains(x.ReceivableEntityId) || ids.Contains(x.PayableEntityId)))
            .OrderBy(x => x.RequestId).ToArrayAsync(ct);
        var byJournal = controlLines.ToLookup(x => (x.LegalEntityId, x.JournalId, x.AccountId));
        var livePairs = ExcludeFullyReversedPairs(pairs);
        var internalPairs = livePairs
            .Where(p => ids.Contains(p.ReceivableEntityId) && ids.Contains(p.PayableEntityId)).ToArray();
        var pairGroups = internalPairs.GroupBy(p => (p.ReceivableEntityId, p.DueFromAccountId, p.PayableEntityId, p.DueToAccountId)).ToArray();
        var touched = pairGroups.SelectMany(g => new[] { (g.Key.ReceivableEntityId, g.Key.DueFromAccountId), (g.Key.PayableEntityId, g.Key.DueToAccountId) }).ToArray();
        var externalKeys = livePairs.Except(internalPairs).SelectMany(p => new[] { (p.ReceivableEntityId, p.DueFromAccountId), (p.PayableEntityId, p.DueToAccountId) }).ToHashSet();
        var matchedPairs = internalPairs.Concat(pairs.Except(livePairs)).ToArray();
        var journalKeys = matchedPairs.SelectMany(p => new[] { (p.ReceivableEntityId, p.ReceivableJournalId, p.DueFromAccountId),
            (p.PayableEntityId, p.PayableJournalId, p.DueToAccountId) }).ToHashSet();
        Require(touched.Distinct().Count() == touched.Length && !touched.Any(externalKeys.Contains)
            && !controlLines.Any(l => touched.Contains((l.LegalEntityId, l.AccountId)) && l.SourceModule != GlSourceModules.FxRevaluation
                && !journalKeys.Contains((l.LegalEntityId, (Guid?)l.JournalId, l.AccountId))),
            409, "consolidation_ambiguous_controls", "Internal balances share control accounts with unmatched or other-counterparty balances; segregate and reconcile them before group close.");
        foreach (var pair in matchedPairs)
        {
            var sign = pair.ReversesRequestId.HasValue ? -1m : 1m;
            var receivable = byJournal[(pair.ReceivableEntityId, pair.ReceivableJournalId!.Value, pair.DueFromAccountId)].Sum(l => l.TxNet);
            var payable = byJournal[(pair.PayableEntityId, pair.PayableJournalId!.Value, pair.DueToAccountId)].Sum(l => l.TxNet);
            Require((!ids.Contains(pair.ReceivableEntityId) || receivable == sign * pair.TransactionAmount)
                && (!ids.Contains(pair.PayableEntityId) || payable == -sign * pair.TransactionAmount), 409, "consolidation_pair_mismatch",
                $"Intercompany pair {pair.RequestId} does not match its posted reciprocal amounts.");
        }

        ValidateAcquisition(input, members, accountRows, touched);
        return Build(members[0].Currency, input.Month, source, accountRows, movement, input, amounts =>
        {
            foreach (var allocated in input.AcquisitionEntries.SelectMany(e => e.Lines).GroupBy(l => (l.EntityId!.Value, l.AccountId!.Value)))
            {
                var ending = amounts.GetValueOrDefault(allocated.Key).Ending;
                var debit = allocated.Sum(l => l.Debit);
                var credit = allocated.Sum(l => l.Credit);
                Require(debit <= Math.Max(0m, -ending) && credit <= Math.Max(0m, ending),
                    409, "consolidation_acquisition_exceeds_balance", "An acquisition cancellation exceeds the translated source balance of its investment or equity account.");
            }
            var entries = new List<ConsolidationAdjustment>();
            foreach (var group in pairGroups)
            {
                var from = amounts.GetValueOrDefault((group.Key.ReceivableEntityId, group.Key.DueFromAccountId)).Ending;
                var to = amounts.GetValueOrDefault((group.Key.PayableEntityId, group.Key.DueToAccountId)).Ending;
                Require(from + to == 0m && from >= 0m, 409, "consolidation_elimination_mismatch",
                    $"Reciprocal balances for pair {group.First().RequestId} do not agree in group currency.");
                if (from != 0m)
                    entries.Add(new($"PAIR:{group.First().RequestId:D}", "Verified S35 reciprocal control balances",
                    [
                        new(group.Key.ReceivableEntityId, group.Key.DueFromAccountId, null, 0m, from),
                        new(group.Key.PayableEntityId, group.Key.DueToAccountId, null, from, 0m)
                    ], group.Select(p => p.RequestId).ToArray()));
            }
            return entries.ToArray();
        }, closedYears.ToDictionary(y => (y.LegalEntityId, y.Year), y => retainedEarnings.GetValueOrDefault(y.LegalEntityId)));
    }

    internal static IReadOnlyList<IntercompanyJournalRequest> ExcludeFullyReversedPairs(
        IReadOnlyList<IntercompanyJournalRequest> pairs)
    {
        var byId = pairs.ToDictionary(p => p.RequestId);
        var canceled = pairs
            .Where(p => p.ApprovedAtUtc.HasValue && p.ReversesRequestId is { } originalId
                && byId.TryGetValue(originalId, out var original)
                && original.ApprovedAtUtc.HasValue
                && p.TransactionAmount == original.TransactionAmount
                && p.ReceivableEntityId == original.ReceivableEntityId
                && p.PayableEntityId == original.PayableEntityId
                && p.DueFromAccountId == original.DueFromAccountId
                && p.DueToAccountId == original.DueToAccountId)
            .SelectMany(p => new[] { p.RequestId, p.ReversesRequestId!.Value })
            .ToHashSet();
        return pairs.Where(p => !canceled.Contains(p.RequestId)).ToArray();
    }

    private static void ValidateAcquisition(ConsolidationInput input, ConsolidationWorkspaceMember[] members,
        ConsolidationAccount[] accounts, (Guid, Guid)[] controlKeys)
    {
        var accountMap = accounts.ToDictionary(x => (x.EntityId, x.AccountId));
        var entries = input.AcquisitionEntries;
        Require(entries.All(e => e?.Lines is { Length: >= 2 } && e.PairIds is null && e.Lines.All(l => l?.EntityId is Guid entity
            && l.AccountId is Guid account && !controlKeys.Contains((entity, account)) && l.GroupEquityCode is null
            && accountMap.TryGetValue((entity, account), out var row)
            && ((row.Type == GlAccountTypes.Asset && row.Category == GlAccountCategories.General && l.Credit > 0 && l.Debit == 0)
                || (row.Type == GlAccountTypes.Equity && l.Debit > 0 && l.Credit == 0)))),
            400, "consolidation_invalid_acquisition", "Acquisition entries must debit documented subsidiary equity and credit the parent's investment asset.");
        foreach (var child in members.Skip(1))
        {
            Require(entries.Any(e => e.Lines.Any(l => l.EntityId == child.EntityId && l.Debit > 0)
                    && e.Lines.All(l => (l.EntityId == child.EntityId && l.Debit > 0)
                        || (l.EntityId == child.ParentEntityId && l.Credit > 0))),
                409, "consolidation_acquisition_missing", $"Supply the investment/pre-control equity elimination for {child.Name}.");
        }
        Require(entries.Length == members.Length - 1, 400, "consolidation_duplicate_acquisition", "Supply one acquisition cancellation per controlled entity.");
    }

    private async Task<ConsolidationWorkspaceMember[]> MembersAsync(Guid root, string permission, CancellationToken ct)
    {
        var rootEntity = await EntityAsync(root, permission, ct);
        var links = (await db.Set<EntityHierarchyLink>().AsNoTracking().Where(l => l.TenantId == Tenant)
            .OrderBy(l => l.ChildEntityId).ToArrayAsync(ct)).ToLookup(l => l.ParentEntityId);
        var members = new List<ConsolidationWorkspaceMember> { new(root, null, rootEntity.Name, rootEntity.FunctionalCurrencyCode) };
        var visited = new HashSet<Guid> { root };
        for (var i = 0; i < members.Count; i++)
        {
            foreach (var link in links[members[i].EntityId])
            {
                Require(visited.Add(link.ChildEntityId), 409, "consolidation_hierarchy_invalid", "The group hierarchy contains a cycle.");
                var child = await EntityAsync(link.ChildEntityId, permission, ct);
                members.Add(new(child.LegalEntityId, link.ParentEntityId, child.Name, child.FunctionalCurrencyCode));
            }
        }
        return members.ToArray();
    }

    private async Task<ConsolidationMember[]?> SourcesAsync(ConsolidationWorkspaceMember[] members, DateOnly date, bool lockPeriods, CancellationToken ct)
    {
        var calendar = TenantCalendarMonth.ForDate(date);
        var result = new List<ConsolidationMember>();
        foreach (var member in members.OrderBy(m => m.EntityId))
        {
            var query = lockPeriods ? db.FinancialPeriods.FromSqlInterpolated($"""
                SELECT * FROM gl.financial_periods WHERE tenant_id = {Tenant} AND legal_entity_id = {member.EntityId}
                AND end_date <= {calendar.EndDate} ORDER BY start_date, period_id FOR SHARE
                """) : db.FinancialPeriods.Where(p => p.TenantId == Tenant && p.LegalEntityId == member.EntityId && p.EndDate <= calendar.EndDate);
            var periods = await query.AsNoTracking().ToArrayAsync(ct);
            var current = periods.SingleOrDefault(calendar.Matches);
            if (current is null || periods.Any(p => p.Status == FinancialPeriodStatuses.Open
                || (p.PeriodNumber <= 12 && !TenantCalendarMonth.ForDate(p.StartDate).Matches(p))))
                return null;
            result.Add(new(member.EntityId, member.ParentEntityId, member.Name, member.Currency, current.PeriodId, current.ReopenCount,
                periods.OrderBy(p => p.PeriodId).Select(p => new ConsolidationSourcePeriod(p.PeriodId, p.ReopenCount)).ToArray()));
        }
        var sources = result.ToDictionary(m => m.EntityId);
        return members.Select(m => sources[m.EntityId]).ToArray();
    }

    private async Task<LegalEntity> EntityAsync(Guid id, string permission, CancellationToken ct)
    {
        var resolved = await executor.ResolveEntityAsync(scope, id, permission, ct);
        Require(resolved.IsAllowed, 403, "consolidation_group_permission_required", "The operation requires an active grant in every group member.");
        return resolved.Value!.Entity;
    }

    private async Task AuthorizeSnapshotAsync(ConsolidationWorkspaceMember[] members, ConsolidationMember[] snapshot, string permission, CancellationToken ct)
    {
        var current = members.Select(m => m.EntityId).ToHashSet();
        foreach (var member in snapshot.Where(m => !current.Contains(m.EntityId)))
            await EntityAsync(member.EntityId, permission, ct);
    }

    private async Task RequirePublicationHeadAsync(Guid root, ConsolidationInput input, CancellationToken ct)
    {
        var published = Runs(root).AsNoTracking().Where(x => x.Month == input.Month && x.PublishedAtUtc != null);
        var head = await published.Where(x => !published.Any(next => next.ReplacesRunId == x.RunId))
            .Select(x => (Guid?)x.RunId).SingleOrDefaultAsync(ct);
        Require(head == input.ReplacesRunId, 409, "consolidation_replacement_required", "Select the latest published run as the replacement source.");
    }

    private async Task<ConsolidationRun> FindAsync(Guid root, Guid id, CancellationToken ct) =>
        await Runs(root).SingleOrDefaultAsync(x => x.RunId == id, ct)
        ?? throw new ConsolidationException(404, "consolidation_run_not_found", "The consolidation run was not found at this group root.");

    private async Task LockGroupAsync(Guid root, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({$"intercompany:{Tenant:D}:hierarchy"}), hashtext({Tenant.ToString("D")}))", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({$"consolidation:{Tenant:D}"}), hashtext({root.ToString("D")}))", ct);
    }

    private void Audit(ConsolidationRun row, string action) => db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), Tenant,
        row.RootEntityId, Actor, action, nameof(ConsolidationRun), row.RunId.ToString("D"),
        $"Group consolidation for {row.Month:yyyy-MM}", Serialize(new { row.Month, row.ReplacesRunId }), Now));

    private static ConsolidationRunSummary Summary(ConsolidationRun row) => new(row.RunId, row.Month, row.PreparedByUserId,
        row.PreparedAtUtc, row.PublishedByUserId, row.PublishedAtUtc, row.ReplacesRunId);
    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Json);
    private static ConsolidationPackage Deserialize(ConsolidationRun row) => new(Summary(row),
        JsonSerializer.Deserialize<ConsolidationInput>(row.InputJson, Json)!,
        JsonSerializer.Deserialize<ConsolidationReport>(row.ReportJson, Json)!, false);
    private static bool SameSources(ConsolidationMember[] a, ConsolidationMember[] b) => Serialize(a) == Serialize(b);
    private static void ValidateMonth(DateOnly month) => Require(month.Day == 1 && month.Year >= 1900, 400,
        "consolidation_invalid_month", "Select the first day of a valid consolidation month.");
    private static void ValidateInput(ConsolidationInput input)
    {
        ValidateMonth(input.Month);
        Require(input.RunId != Guid.Empty && input.ReplacesRunId != input.RunId
            && input.Rates is not null && input.Ownership is not null && input.AcquisitionEntries is not null,
            400, "consolidation_invalid_input", "Supply a unique run ID and the group input collections.");
    }
}
