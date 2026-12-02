using Orphac.Athera.Modules.GeneralLedger;

namespace Orphac.Athera.UnitTests;

public sealed class S36ConsolidationTests
{
    [Fact]
    public void TranslatesEachBasisSeparatelyAndReconcilesEliminationsCtaAndNci()
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();
        var cash = Guid.NewGuid();
        var capital = Guid.NewGuid();
        var revenue = Guid.NewGuid();
        var dueFrom = Guid.NewGuid();
        var dueTo = Guid.NewGuid();
        var month = new DateOnly(2026, 2, 1);
        var january = month.AddMonths(-1);
        ConsolidationMember[] members = [new(root, null, "Parent", "IDR", Guid.NewGuid(), 0, []),
            new(child, root, "Child", "USD", Guid.NewGuid(), 0, [])];
        ConsolidationAccount[] accounts = [new(child, cash, "100", "Cash", "ASSET", "GENERAL"),
            new(child, capital, "300", "Equity", "EQUITY", "GENERAL"), new(child, revenue, "400", "Revenue", "REVENUE", "GENERAL"),
            new(root, dueFrom, "110", "Due from", "ASSET", "GENERAL"), new(child, dueTo, "210", "Due to", "LIABILITY", "GENERAL"),
            new(root, capital, "300", "Equity", "EQUITY", "GENERAL")];
        ConsolidationMovement[] movements = [
            new(child, cash, january, 2026, 1, false, 120m), new(child, capital, january, 2026, 1, false, -100m),
            new(child, revenue, january, 2026, 1, false, -20m),
            new(child, cash, month, 2026, 2, false, 40m), new(child, dueTo, month, 2026, 2, false, -10m),
            new(child, revenue, month, 2026, 2, false, -30m),
            new(root, dueFrom, month, 2026, 2, false, 50m), new(root, capital, month, 2026, 2, false, -50m)];
        var input = new ConsolidationInput(Guid.NewGuid(), month, [
            new(child, "HISTORICAL", january, 2m, "Equity evidence"),
            new(child, "AVERAGE", january, 3m, "January average"),
            new(child, "AVERAGE", month, 4m, "February average"),
            new(child, "CLOSING", month.AddMonths(1).AddDays(-1), 5m, "February close")],
            [new(child, 80m, "Control register")], []);
        ConsolidationAdjustment[] Eliminate(IReadOnlyDictionary<(Guid, Guid), (decimal Ending, decimal Activity)> values)
        {
            Assert.Equal(50m, values[(root, dueFrom)].Ending);
            Assert.Equal(-50m, values[(child, dueTo)].Ending);
            return [new("PAIR", "matched", [new(root, dueFrom, null, 0m, 50m), new(child, dueTo, null, 50m, 0m)])];
        }

        var report = ConsolidationCalculation.Build("IDR", month, members, accounts, movements, input, Eliminate);
        Assert.Equal(800m, report.Statements.Assets);
        Assert.Equal(0m, report.Statements.Liabilities);
        Assert.Equal(370m, report.Statements.TranslationReserve);
        Assert.Equal(120m, report.Statements.Profit);
        Assert.Equal(24m, report.Statements.NciProfit);
        Assert.Equal(150m, report.Statements.NciEquity);
        Assert.Equal(report.Statements.TrialBalanceDebit, report.Statements.TrialBalanceCredit);
        Assert.All(report.TrialBalance, line => Assert.Equal(line.TranslatedEnding + line.AdjustmentEnding, line.Ending));
        Assert.Equal("consolidation_rate_missing", Assert.Throws<ConsolidationException>(() =>
            ConsolidationCalculation.Build("IDR", month, members, accounts, movements, input with { Rates = input.Rates[1..] }, Eliminate)).Code);
    }

    [Theory]
    [InlineData("1.00005", "1.0001")]
    [InlineData("-1.00005", "-1.0001")]
    public void TranslatesAtFourDecimalsMidpointAwayFromZero(string value, string result)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        Assert.Equal(decimal.Parse(result, culture), ConsolidationCalculation.Translate(decimal.Parse(value, culture), 1m));
    }

    [Fact]
    public void IncludesDecemberAdjustmentPeriodInDecemberProfit()
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();
        var cash = Guid.NewGuid();
        var revenue = Guid.NewGuid();
        var month = new DateOnly(2026, 12, 1);
        var end = month.AddMonths(1).AddDays(-1);
        var members = new[] { new ConsolidationMember(root, null, "Parent", "IDR", Guid.NewGuid(), 0, []),
            new ConsolidationMember(child, root, "Child", "USD", Guid.NewGuid(), 0, []) };
        var accounts = new[] { new ConsolidationAccount(child, cash, "100", "Cash", "ASSET", "GENERAL"),
            new ConsolidationAccount(child, revenue, "400", "Revenue", "REVENUE", "GENERAL") };
        var movements = new[] {
            new ConsolidationMovement(child, cash, month, 2026, 12, false, 100m),
            new ConsolidationMovement(child, revenue, month, 2026, 12, false, -100m),
            new ConsolidationMovement(child, cash, end, 2026, 13, false, 20m),
            new ConsolidationMovement(child, revenue, end, 2026, 13, false, -20m) };
        var input = new ConsolidationInput(Guid.NewGuid(), month,
            [new(child, "AVERAGE", month, 2m, "December average"), new(child, "CLOSING", end, 2m, "December close")],
            [new(child, 100m, "Control register")], []);

        var report = ConsolidationCalculation.Build("IDR", month, members, accounts, movements, input, _ => []);

        Assert.Equal(-240m, report.TrialBalance.Single(x => x.AccountId == revenue).Activity);
        Assert.Equal(240m, report.Statements.Profit);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TransfersTranslatedProfitEvenWithoutLocalRetainedEarningsLine(bool hasLocalClosingJournal)
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();
        var cash = Guid.NewGuid();
        var revenue = Guid.NewGuid();
        var expense = Guid.NewGuid();
        var equity = Guid.NewGuid();
        var month = new DateOnly(2026, 12, 1);
        var november = month.AddMonths(-1);
        var end = month.AddMonths(1).AddDays(-1);
        var members = new[] { new ConsolidationMember(root, null, "Parent", "IDR", Guid.NewGuid(), 0, []),
            new ConsolidationMember(child, root, "Child", "USD", Guid.NewGuid(), 0, []) };
        var accounts = new[] { new ConsolidationAccount(child, cash, "100", "Cash", "ASSET", "GENERAL"),
            new ConsolidationAccount(child, revenue, "400", "Revenue", "REVENUE", "GENERAL"),
            new ConsolidationAccount(child, expense, "500", "Expense", "EXPENSE", "GENERAL"),
            new ConsolidationAccount(child, equity, "300", "Equity", "EQUITY", "GENERAL") };
        var movements = new List<ConsolidationMovement> {
            new(child, cash, november, 2026, 11, false, -100m),
            new(child, hasLocalClosingJournal ? expense : revenue, november, 2026, 11, false, 100m),
            new ConsolidationMovement(child, cash, month, 2026, 12, false, 100m),
            new ConsolidationMovement(child, revenue, month, 2026, 12, false, -100m) };
        var localBalances = movements.Where(m => m.AccountId != cash).GroupBy(m => m.AccountId)
            .Select(g => (g.Key, g.Sum(m => m.Net)));
        var close = FiscalYearService.BuildClosingLines(localBalances, equity, 2026);
        Assert.Equal(hasLocalClosingJournal ? 2 : 0, close.Count);
        movements.AddRange(close.Select(l => new ConsolidationMovement(child, l.AccountId, end, 2026, 13, true, l.DebitAmount - l.CreditAmount)));
        var input = new ConsolidationInput(Guid.NewGuid(), month,
            [new(child, "AVERAGE", november, 1m, "November average"), new(child, "AVERAGE", month, 2m, "December average")],
            [new(child, 100m, "Control register")], []);

        var report = ConsolidationCalculation.Build("IDR", month, members, accounts, movements.ToArray(), input, _ => [],
            new Dictionary<(Guid, int), Guid?> { [(child, 2026)] = equity });

        Assert.Equal(0m, report.TrialBalance.Single(x => x.AccountId == revenue).TranslatedEnding);
        Assert.Equal(-100m, report.TrialBalance.Single(x => x.AccountId == equity).TranslatedEnding);
        Assert.Equal(200m, report.Statements.Profit);
    }

    [Fact]
    public void ExcludesAReciprocalPairAndItsApprovedReversalFromControls()
    {
        var originalId = Guid.NewGuid();
        var reversalId = Guid.NewGuid();
        var original = new IntercompanyJournalRequest
        {
            TenantId = Guid.NewGuid(), RequestId = originalId, ReceivableEntityId = Guid.NewGuid(), PayableEntityId = Guid.NewGuid(),
            DueFromAccountId = Guid.NewGuid(), DueToAccountId = Guid.NewGuid(), TransactionAmount = 100m,
            PreparedByUserId = Guid.NewGuid()
        };
        original.RecordApproval(Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid(), Guid.NewGuid());
        var reversal = new IntercompanyJournalRequest
        {
            TenantId = original.TenantId, RequestId = reversalId, ReceivableEntityId = original.ReceivableEntityId,
            PayableEntityId = original.PayableEntityId, DueFromAccountId = original.DueFromAccountId, DueToAccountId = original.DueToAccountId,
            TransactionAmount = original.TransactionAmount, ReversesRequestId = originalId, PreparedByUserId = Guid.NewGuid()
        };
        reversal.RecordApproval(Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid(), Guid.NewGuid());

        var remaining = ConsolidationService.ExcludeFullyReversedPairs([original, reversal]);

        Assert.Empty(remaining);
    }
}
