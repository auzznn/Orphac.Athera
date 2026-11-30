using Orphac.Athera.Modules.GeneralLedger;

namespace Orphac.Athera.UnitTests;

public sealed class S20FiscalYearUnitTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 5, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Entity = Guid.NewGuid();

    private static FinancialPeriod Period(int fy, int n, string status = FinancialPeriodStatuses.Closed)
    {
        var start = n <= 12 ? new DateOnly(fy, n, 1) : new DateOnly(fy, 12, 31);
        var end = n <= 12 ? start.AddMonths(1).AddDays(-1) : start;
        return FinancialPeriod.Create(Guid.NewGuid(), Tenant, Entity, $"{fy}-{n:D2}", fy, n, start, end, status, Now);
    }

    private static List<FinancialPeriod> FullYear(int fy) =>
        Enumerable.Range(1, 13).Select(n => Period(fy, n, n == 13 ? FinancialPeriodStatuses.Open : FinancialPeriodStatuses.Closed)).ToList();

    [Theory]
    [InlineData("2026-02", 2026, 2, "2026-02-01", "2026-02-27")]
    [InlineData("2026-2", 2026, 2, "2026-02-01", "2026-02-28")]
    [InlineData("2026-13", 2026, 13, "2026-12-01", "2026-12-31")]
    [InlineData("2026-12", 2026, 12, "2026-12-31", "2026-12-31")]
    public void S20_UNIT_01_PeriodShapeIsCalendarMonthOrAdjustmentDay(string code, int fy, int n, string start, string end)
    {
        Assert.Throws<ArgumentException>(() => FinancialPeriod.Create(
            Guid.NewGuid(), Tenant, Entity, code, fy, n, DateOnly.Parse(start), DateOnly.Parse(end), FinancialPeriodStatuses.Open, Now));
    }

    [Fact]
    public void S20_UNIT_02_ValidShapesAccepted()
    {
        Assert.Equal(new DateOnly(2028, 2, 29), Period(2028, 2).EndDate);
        var adj = Period(2026, 13);
        Assert.Equal(adj.StartDate, adj.EndDate);
        Assert.Equal("2026-13", adj.PeriodCode);
    }

    [Fact]
    public void S20_UNIT_03_ClosingLinesZeroEveryBalanceAndPlugRetainedEarnings()
    {
        var revenue = Guid.NewGuid();
        var cogs = Guid.NewGuid();
        var opex = Guid.NewGuid();
        var re = Guid.NewGuid();
        var lines = FiscalYearService.BuildClosingLines(
            [(revenue, -1_000_000m), (cogs, 600_000m), (opex, 150_000.5m), (Guid.NewGuid(), 0m)], re, 2026);

        Assert.Equal(4, lines.Count);
        Assert.All(lines, l => Assert.True((l.DebitAmount > 0m) ^ (l.CreditAmount > 0m)));
        Assert.Equal(lines.Sum(l => l.DebitAmount), lines.Sum(l => l.CreditAmount));
        Assert.Equal(1_000_000m, lines.Single(l => l.AccountId == revenue).DebitAmount);
        Assert.Equal(600_000m, lines.Single(l => l.AccountId == cogs).CreditAmount);
        Assert.Equal(249_999.5m, lines.Single(l => l.AccountId == re).CreditAmount); // profit credits retained earnings
    }

    [Fact]
    public void S20_UNIT_04_ClosingLinesLossDebitsRetainedEarningsAndEmptyWhenNoBalances()
    {
        var re = Guid.NewGuid();
        var loss = FiscalYearService.BuildClosingLines([(Guid.NewGuid(), -100m), (Guid.NewGuid(), 300m)], re, 2026);
        Assert.Equal(200m, loss.Single(l => l.AccountId == re).DebitAmount);

        var breakEven = FiscalYearService.BuildClosingLines([(Guid.NewGuid(), -100m), (Guid.NewGuid(), 100m)], re, 2026);
        Assert.Equal(2, breakEven.Count);
        Assert.DoesNotContain(breakEven, l => l.AccountId == re);

        Assert.Empty(FiscalYearService.BuildClosingLines([(Guid.NewGuid(), 0m)], re, 2026));
    }

    [Fact]
    public void S20_UNIT_05_BlockersReflectPeriodsPriorYearAndMapping()
    {
        var periods = FullYear(2026);
        Assert.Empty(FiscalYearService.ComputeBlockers(2026, periods, new Dictionary<int, FiscalYear>(), true));

        Assert.Contains(FiscalYearBlockers.RetainedEarningsUnmapped,
            FiscalYearService.ComputeBlockers(2026, periods, new Dictionary<int, FiscalYear>(), false));

        var withOpenJuly = FullYear(2026);
        withOpenJuly[6] = Period(2026, 7, FinancialPeriodStatuses.Open);
        Assert.Contains(FiscalYearBlockers.PeriodsNotClosed,
            FiscalYearService.ComputeBlockers(2026, withOpenJuly, new Dictionary<int, FiscalYear>(), true));

        var missingAdjustment = FullYear(2026).Where(p => p.PeriodNumber != 13).ToList();
        Assert.Contains(FiscalYearBlockers.PeriodsMissing,
            FiscalYearService.ComputeBlockers(2026, missingAdjustment, new Dictionary<int, FiscalYear>(), true));

        var closedAdjustment = FullYear(2026);
        closedAdjustment[12] = Period(2026, 13, FinancialPeriodStatuses.Closed);
        Assert.Contains(FiscalYearBlockers.AdjustmentPeriodNotOpen,
            FiscalYearService.ComputeBlockers(2026, closedAdjustment, new Dictionary<int, FiscalYear>(), true));

        var twoYears = FullYear(2025).Concat(FullYear(2026)).ToList();
        Assert.Contains(FiscalYearBlockers.PriorYearNotClosed,
            FiscalYearService.ComputeBlockers(2026, twoYears, new Dictionary<int, FiscalYear>(), true));

        var closed2025 = FiscalYear.Create(Tenant, Entity, 2025, Now);
        closed2025.MarkClosed(null, Guid.NewGuid(), Now);
        var rows = new Dictionary<int, FiscalYear> { [2025] = closed2025 };
        Assert.Empty(FiscalYearService.ComputeBlockers(2026, twoYears, rows, true));
        Assert.Equal([FiscalYearBlockers.AlreadyClosed], FiscalYearService.ComputeBlockers(2025, twoYears, rows, true));
    }

    [Fact]
    public void S20_UNIT_06_FiscalYearStateMachine()
    {
        var year = FiscalYear.Create(Tenant, Entity, 2026, Now);
        var actor = Guid.NewGuid();
        Assert.Equal(1, year.NextCloseSequence());
        year.MarkClosed(Guid.NewGuid(), actor, Now);
        Assert.Equal(FiscalYearStatuses.Closed, year.Status);
        Assert.Throws<InvalidOperationException>(() => year.MarkClosed(null, actor, Now));
        Assert.Throws<ArgumentException>(() => year.MarkReopened(actor, " ", Now));
        year.MarkReopened(actor, "Audit adjustment", Now);
        Assert.Equal(FiscalYearStatuses.Open, year.Status);
        Assert.Equal(2, year.NextCloseSequence());
        Assert.Throws<InvalidOperationException>(() => year.MarkReopened(actor, "again", Now));
    }

    [Fact]
    public void S20_UNIT_07_CashFlowIndirectReconcilesToCashChange()
    {
        GlAccount Account(string code, string type, string category) =>
            GlAccount.Create(Guid.NewGuid(), Tenant, Entity, code, code, type, category, null, true, false, Now);
        var cash = Account("1110", GlAccountTypes.Asset, GlAccountCategories.CashBank);
        var ar = Account("1200", GlAccountTypes.Asset, GlAccountCategories.AccountsReceivable);
        var ap = Account("2100", GlAccountTypes.Liability, GlAccountCategories.AccountsPayable);
        var capital = Account("3100", GlAccountTypes.Equity, GlAccountCategories.EquityCapital);
        var revenue = Account("4100", GlAccountTypes.Revenue, GlAccountCategories.SalesRevenue);
        var expense = Account("5300", GlAccountTypes.Expense, GlAccountCategories.OperatingExpense);

        // Capital 1,000 in cash; sales 500 on credit, 200 collected; expense 300 of which 100 unpaid.
        var activity = new Dictionary<Guid, decimal>
        {
            [cash.AccountId] = 1_000m + 200m - 200m,
            [capital.AccountId] = -1_000m,
            [ar.AccountId] = 500m - 200m,
            [revenue.AccountId] = -500m,
            [expense.AccountId] = 300m,
            [ap.AccountId] = -100m
        };
        var ending = new Dictionary<Guid, decimal> { [cash.AccountId] = 1_500m };

        var cf = AccountingReportsService.BuildCashFlow([cash, ar, ap, capital, revenue, expense], activity, ending, netIncome: 200m);

        Assert.Equal(-300m + 100m, cf.OperatingActivities);
        Assert.Equal(1_000m, cf.FinancingActivities);
        Assert.Equal(0m, cf.InvestingActivities);
        Assert.Equal(1_000m, cf.NetChangeInCash);
        Assert.Equal(500m, cf.OpeningCash);
        Assert.Equal(1_500m, cf.ClosingCash);
        Assert.True(cf.IsReconciled);
        Assert.DoesNotContain(cf.OperatingLines, l => l.AccountId == revenue.AccountId || l.AccountId == cash.AccountId);
    }
}
