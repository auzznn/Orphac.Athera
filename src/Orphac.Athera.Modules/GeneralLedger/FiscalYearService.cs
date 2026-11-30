using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class FiscalYearBlockers
{
    public const string AlreadyClosed = "fiscal_year_already_closed";
    public const string PeriodsMissing = "fiscal_year_periods_missing";
    public const string PeriodsNotClosed = "fiscal_year_periods_not_closed";
    public const string AdjustmentPeriodNotOpen = "adjustment_period_not_open";
    public const string PriorYearNotClosed = "prior_fiscal_year_not_closed";
    public const string RetainedEarningsUnmapped = "retained_earnings_unmapped";
}

public sealed record FiscalYearSummary(
    int FiscalYear,
    string Status,
    int PeriodCount,
    int ClosedPeriodCount,
    string? AdjustmentPeriodStatus,
    Guid? ClosingJournalId,
    DateTimeOffset? ClosedAtUtc,
    Guid? ClosedByUserId,
    DateTimeOffset? ReopenedAtUtc,
    string? ReopenReason,
    IReadOnlyList<string> Blockers);

public sealed record FiscalYearOutcome(
    bool Succeeded,
    int FailureHttpStatus,
    string? ErrorCode,
    string? ErrorDetail,
    FiscalYear? Year,
    JournalEntry? Journal)
{
    public static FiscalYearOutcome Fail(int status, string code, string detail) => new(false, status, code, detail, null, null);
    public static FiscalYearOutcome Ok(FiscalYear year, JournalEntry? journal = null) => new(true, 200, null, null, year, journal);
}

public static class FiscalYearService
{
    public static IReadOnlyList<string> ComputeBlockers(
        int fiscalYear,
        IReadOnlyList<FinancialPeriod> allPeriods,
        IReadOnlyDictionary<int, FiscalYear> rows,
        bool retainedEarningsMapped)
    {
        var blockers = new List<string>();
        if (rows.TryGetValue(fiscalYear, out var row) && row.Status == FiscalYearStatuses.Closed)
        {
            blockers.Add(FiscalYearBlockers.AlreadyClosed);
            return blockers;
        }

        var periods = allPeriods.Where(p => p.FiscalYear == fiscalYear).ToList();
        if (Enumerable.Range(1, 13).Any(n => periods.All(p => p.PeriodNumber != n)))
            blockers.Add(FiscalYearBlockers.PeriodsMissing);
        if (periods.Any(p => p.PeriodNumber <= 12 && p.Status == FinancialPeriodStatuses.Open))
            blockers.Add(FiscalYearBlockers.PeriodsNotClosed);
        var adjustment = periods.FirstOrDefault(p => p.PeriodNumber == 13);
        if (adjustment is not null && adjustment.Status != FinancialPeriodStatuses.Open)
            blockers.Add(FiscalYearBlockers.AdjustmentPeriodNotOpen);
        if (allPeriods.Any(p => p.FiscalYear == fiscalYear - 1)
            && !(rows.TryGetValue(fiscalYear - 1, out var prior) && prior.Status == FiscalYearStatuses.Closed))
            blockers.Add(FiscalYearBlockers.PriorYearNotClosed);
        if (!retainedEarningsMapped)
            blockers.Add(FiscalYearBlockers.RetainedEarningsUnmapped);
        return blockers;
    }

    /// <summary>One line per non-zero P&amp;L balance that zeroes it; the net goes to Retained Earnings.</summary>
    public static IReadOnlyList<GlJournalLineInput> BuildClosingLines(
        IEnumerable<(Guid AccountId, decimal NetDebit)> profitAndLossBalances,
        Guid retainedEarningsAccountId,
        int fiscalYear)
    {
        var lines = new List<GlJournalLineInput>();
        var net = 0m;
        foreach (var (accountId, netDebit) in profitAndLossBalances.Where(b => b.NetDebit != 0m).OrderBy(b => b.AccountId))
        {
            lines.Add(new GlJournalLineInput(accountId, $"Penutupan tahun buku {fiscalYear}",
                DebitAmount: netDebit < 0m ? -netDebit : 0m,
                CreditAmount: netDebit > 0m ? netDebit : 0m));
            net += netDebit;
        }

        if (net != 0m)
        {
            lines.Add(new GlJournalLineInput(retainedEarningsAccountId, $"Laba ditahan tahun buku {fiscalYear}",
                DebitAmount: net > 0m ? net : 0m,
                CreditAmount: net < 0m ? -net : 0m));
        }

        return lines;
    }

    public static async Task<IReadOnlyList<FiscalYearSummary>> ListAsync(AtheraDbContext db, Guid tenantId, Guid legalEntityId, CancellationToken ct)
    {
        var periods = await db.FinancialPeriods.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId)
            .ToListAsync(ct);
        var rows = await db.FiscalYears.AsNoTracking()
            .Where(y => y.TenantId == tenantId && y.LegalEntityId == legalEntityId)
            .ToDictionaryAsync(y => y.Year, ct);
        var reMapped = await RetainedEarningsAccountIdAsync(db, tenantId, legalEntityId, ct) is not null;

        return periods.Select(p => p.FiscalYear).Concat(rows.Keys).Distinct().OrderByDescending(y => y)
            .Select(fy =>
            {
                var yearPeriods = periods.Where(p => p.FiscalYear == fy).ToList();
                rows.TryGetValue(fy, out var row);
                return new FiscalYearSummary(
                    fy,
                    row?.Status ?? FiscalYearStatuses.Open,
                    yearPeriods.Count,
                    yearPeriods.Count(p => p.PeriodNumber <= 12 && p.Status != FinancialPeriodStatuses.Open),
                    yearPeriods.FirstOrDefault(p => p.PeriodNumber == 13)?.Status,
                    row?.Status == FiscalYearStatuses.Closed ? row.ClosingJournalId : null,
                    row?.ClosedAtUtc,
                    row?.ClosedByUserId,
                    row?.ReopenedAtUtc,
                    row?.ReopenReason,
                    ComputeBlockers(fy, periods, rows, reMapped));
            })
            .ToList();
    }

    public static async Task<FiscalYearOutcome> CreateAsync(
        AtheraDbContext db, Guid tenantId, Guid legalEntityId, int fiscalYear, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (fiscalYear is < 2000 or > 2100)
            return FiscalYearOutcome.Fail(400, "invalid_fiscal_year", "Fiscal year must be between 2000 and 2100.");

        var yearStart = new DateOnly(fiscalYear, 1, 1);
        var yearEnd = new DateOnly(fiscalYear, 12, 31);
        var existing = await db.FinancialPeriods.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId
                && (p.FiscalYear == fiscalYear || (p.StartDate <= yearEnd && p.EndDate >= yearStart)))
            .ToListAsync(ct);
        if (existing.Any(p => p.FiscalYear != fiscalYear))
            return FiscalYearOutcome.Fail(409, "fiscal_year_period_shape_conflict", $"An existing period of another fiscal year overlaps calendar year {fiscalYear}.");

        var created = new List<string>();
        for (var n = 1; n <= 13; n++)
        {
            if (existing.Any(p => p.PeriodNumber == n)) continue;
            var start = n <= 12 ? new DateOnly(fiscalYear, n, 1) : yearEnd;
            var end = n <= 12 ? start.AddMonths(1).AddDays(-1) : yearEnd;
            var period = FinancialPeriod.Create(Guid.NewGuid(), tenantId, legalEntityId, $"{fiscalYear:D4}-{n:D2}", fiscalYear, n, start, end, FinancialPeriodStatuses.Open, nowUtc);
            db.FinancialPeriods.Add(period);
            created.Add(period.PeriodCode);
        }

        var row = await db.FiscalYears.SingleOrDefaultAsync(y => y.TenantId == tenantId && y.LegalEntityId == legalEntityId && y.Year == fiscalYear, ct);
        if (row is null)
        {
            row = FiscalYear.Create(tenantId, legalEntityId, fiscalYear, nowUtc);
            db.FiscalYears.Add(row);
        }

        if (created.Count > 0)
        {
            AppendAuditAndOutbox(db, tenantId, legalEntityId, actorUserId, "GL_FISCAL_YEAR_CREATED", fiscalYear,
                $"Created fiscal year {fiscalYear} periods: {string.Join(", ", created)}", "gl.fiscal_year.created",
                new { fiscalYear, created }, nowUtc);
        }

        await db.SaveChangesAsync(ct);
        return FiscalYearOutcome.Ok(row);
    }

    public static async Task<FiscalYearOutcome> CloseAsync(
        AtheraDbContext db, Guid tenantId, Guid legalEntityId, string functionalCurrency, int fiscalYear, string? note,
        Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var row = await LockRowAsync(db, tenantId, legalEntityId, fiscalYear, nowUtc, ct);
        var periods = await db.FinancialPeriods.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && (p.FiscalYear == fiscalYear || p.FiscalYear == fiscalYear - 1))
            .ToListAsync(ct);
        var rows = await db.FiscalYears.AsNoTracking()
            .Where(y => y.TenantId == tenantId && y.LegalEntityId == legalEntityId && y.Year == fiscalYear - 1)
            .ToDictionaryAsync(y => y.Year, ct);
        rows[fiscalYear] = row;
        var reAccountId = await RetainedEarningsAccountIdAsync(db, tenantId, legalEntityId, ct);
        var blockers = ComputeBlockers(fiscalYear, periods, rows, reAccountId is not null);
        if (blockers.Count > 0)
            return FiscalYearOutcome.Fail(409, blockers[0], $"Fiscal year {fiscalYear} cannot be closed: {string.Join(", ", blockers)}.");

        var periodIds = periods.Where(p => p.FiscalYear == fiscalYear).Select(p => p.PeriodId).ToList();
        var balances = await (
            from b in db.PeriodAccountBalances.AsNoTracking()
            join a in db.GlAccounts.AsNoTracking()
                on new { b.TenantId, b.LegalEntityId, b.AccountId } equals new { a.TenantId, a.LegalEntityId, a.AccountId }
            where b.TenantId == tenantId && b.LegalEntityId == legalEntityId && periodIds.Contains(b.PeriodId)
                && (a.AccountType == GlAccountTypes.Revenue || a.AccountType == GlAccountTypes.Expense)
            group b by b.AccountId into g
            select new { AccountId = g.Key, NetDebit = g.Sum(x => x.DebitTotal - x.CreditTotal) })
            .ToListAsync(ct);

        var lines = BuildClosingLines(balances.Select(b => (b.AccountId, b.NetDebit)), reAccountId!.Value, fiscalYear);
        JournalEntry? journal = null;
        if (lines.Count > 0)
        {
            var post = await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(
                tenantId, legalEntityId, functionalCurrency, new DateOnly(fiscalYear, 12, 31), functionalCurrency,
                $"Penutupan tahun buku {fiscalYear}", GlSourceModules.YearEnd, "FISCAL_YEAR_CLOSE", fiscalYear.ToString("D4"),
                $"fy:{fiscalYear:D4}:close:{row.NextCloseSequence()}", lines, actorUserId, nowUtc,
                UseAdjustmentPeriod: true), ct);
            if (!post.Succeeded || post.Journal is null)
                return FiscalYearOutcome.Fail(post.FailureHttpStatus, post.ErrorCode ?? "fiscal_year_close_posting_failed", post.ErrorDetail ?? "Closing journal failed.");
            journal = post.Journal;
            await db.SaveChangesAsync(ct);
            // The closing journal must pass the deferred integrity trigger while period 13 is still OPEN.
            await db.Database.ExecuteSqlRawAsync("SET CONSTRAINTS gl.trg_enforce_journal_entry_integrity IMMEDIATE", ct);
        }

        var adjustment = periods.Single(p => p.FiscalYear == fiscalYear && p.PeriodNumber == 13);
        var close = await AccountingReportsService.ClosePeriodAsync(db, tenantId, legalEntityId, adjustment.PeriodId,
            note ?? $"Penutupan tahun buku {fiscalYear}", true, actorUserId, nowUtc, ct);
        if (!close.Succeeded)
            return FiscalYearOutcome.Fail(close.StatusCode, close.ErrorCode!, close.Detail!);

        row.MarkClosed(journal?.JournalId, actorUserId, nowUtc);
        AppendAuditAndOutbox(db, tenantId, legalEntityId, actorUserId, "GL_FISCAL_YEAR_CLOSED", fiscalYear,
            journal is null ? $"Closed fiscal year {fiscalYear} (no P&L balances)" : $"Closed fiscal year {fiscalYear} with {journal.JournalNumber}",
            "gl.fiscal_year.closed", new { fiscalYear, closingJournalId = journal?.JournalId, row.CloseSequence }, nowUtc);
        await db.SaveChangesAsync(ct);
        return FiscalYearOutcome.Ok(row, journal);
    }

    public static async Task<FiscalYearOutcome> ReopenAsync(
        AtheraDbContext db, Guid tenantId, Guid legalEntityId, string functionalCurrency, int fiscalYear, string? reason,
        Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return FiscalYearOutcome.Fail(400, "fiscal_year_reopen_reason_required", "A written reason is required to reopen a fiscal year.");

        var row = await LockRowAsync(db, tenantId, legalEntityId, fiscalYear, nowUtc, ct);
        if (row.Status != FiscalYearStatuses.Closed)
            return FiscalYearOutcome.Fail(409, "fiscal_year_not_closed", $"Fiscal year {fiscalYear} is not closed.");

        var nextClosed = await db.FiscalYears.AsNoTracking()
            .AnyAsync(y => y.TenantId == tenantId && y.LegalEntityId == legalEntityId && y.Year == fiscalYear + 1 && y.Status == FiscalYearStatuses.Closed, ct);
        if (nextClosed)
            return FiscalYearOutcome.Fail(409, "next_fiscal_year_closed", $"Fiscal year {fiscalYear + 1} is closed; reopen it first.");

        var adjustment = await db.FinancialPeriods.AsNoTracking()
            .SingleAsync(p => p.TenantId == tenantId && p.LegalEntityId == legalEntityId && p.FiscalYear == fiscalYear && p.PeriodNumber == 13, ct);
        var reopen = await AccountingReportsService.ReopenPeriodAsync(db, tenantId, legalEntityId, adjustment.PeriodId, reason, actorUserId, nowUtc, ct, viaFiscalYearReopen: true);
        if (!reopen.Succeeded)
            return FiscalYearOutcome.Fail(reopen.StatusCode, reopen.ErrorCode!, reopen.Detail!);

        JournalEntry? reversal = null;
        if (row.ClosingJournalId is { } closingId)
        {
            var rev = await GlPostingKernel.ReverseJournalAsync(db, new GlReverseJournalCommand(
                tenantId, legalEntityId, functionalCurrency, closingId, new DateOnly(fiscalYear, 12, 31),
                $"Pembukaan kembali tahun buku {fiscalYear}: {reason.Trim()}", actorUserId, nowUtc, GlSourceModules.YearEnd), ct);
            if (!rev.Succeeded || rev.Journal is null)
                return FiscalYearOutcome.Fail(rev.FailureHttpStatus, rev.ErrorCode ?? "fiscal_year_reopen_reversal_failed", rev.ErrorDetail ?? "Closing journal reversal failed.");
            reversal = rev.Journal;
        }

        row.MarkReopened(actorUserId, reason.Trim(), nowUtc);
        AppendAuditAndOutbox(db, tenantId, legalEntityId, actorUserId, "GL_FISCAL_YEAR_REOPENED", fiscalYear,
            $"Reopened fiscal year {fiscalYear}: {reason.Trim()}", "gl.fiscal_year.reopened",
            new { fiscalYear, reversalJournalId = reversal?.JournalId, reason = reason.Trim() }, nowUtc);
        await db.SaveChangesAsync(ct);
        return FiscalYearOutcome.Ok(row, reversal);
    }

    private static async Task<Guid?> RetainedEarningsAccountIdAsync(AtheraDbContext db, Guid tenantId, Guid legalEntityId, CancellationToken ct) =>
        await db.AccountMappings.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LegalEntityId == legalEntityId && m.PurposeCode == GlMappingPurposes.RetainedEarnings)
            .Select(m => (Guid?)m.AccountId)
            .FirstOrDefaultAsync(ct);

    private static async Task<FiscalYear> LockRowAsync(AtheraDbContext db, Guid tenantId, Guid legalEntityId, int fiscalYear, DateTimeOffset nowUtc, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO gl.fiscal_years (tenant_id, legal_entity_id, fiscal_year, status, close_sequence, created_at_utc, updated_at_utc, version)
            VALUES ({tenantId}, {legalEntityId}, {fiscalYear}, {FiscalYearStatuses.Open}, 0, {nowUtc}, {nowUtc}, 1)
            ON CONFLICT (tenant_id, legal_entity_id, fiscal_year) DO NOTHING
            """, ct);
        return await db.FiscalYears
            .FromSqlInterpolated($"""
                SELECT * FROM gl.fiscal_years
                WHERE tenant_id = {tenantId} AND legal_entity_id = {legalEntityId} AND fiscal_year = {fiscalYear}
                FOR UPDATE
                """)
            .SingleAsync(ct);
    }

    private static void AppendAuditAndOutbox(AtheraDbContext db, Guid tenantId, Guid legalEntityId, Guid actorUserId,
        string auditType, int fiscalYear, string summary, string eventType, object payload, DateTimeOffset nowUtc)
    {
        var json = JsonSerializer.Serialize(payload);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            auditType, "FiscalYear", fiscalYear.ToString("D4"), summary, json, nowUtc));
        db.OutboxMessages.Add(OutboxMessage.Create(Guid.NewGuid(), tenantId, legalEntityId, eventType,
            $"{fiscalYear:D4}:{Guid.NewGuid():N}", json, nowUtc));
    }
}
