using Orphac.Athera.Modules.GeneralLedger;

namespace Orphac.Athera.UnitTests;

public sealed class S26RecurringAllocationsUnitTests
{
    [Fact]
    public void S26_UNIT_01_DistributeByWeightsConservesExactCentsAndRejectsZeroWeights()
    {
        var thirds = RecurringAllocationStatisticalService.DistributeByWeights(100m, [1m, 1m, 1m]);
        Assert.Equal([33.33m, 33.33m, 33.34m], thirds);
        Assert.Equal(100m, thirds.Sum());

        var stat = RecurringAllocationStatisticalService.DistributeByWeights(1_000m, [3m, 0m, 1m]);
        Assert.Equal([750m, 0m, 250m], stat);

        Assert.Throws<InvalidOperationException>(() =>
            RecurringAllocationStatisticalService.DistributeByWeights(100m, [0m, 0m]));
    }

    [Fact]
    public void S26_UNIT_02_RecurringCadenceAdvancesCorrectly()
    {
        var now = DateTimeOffset.UtcNow;
        var monthly = RecurringJournalTemplate.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "RENT", "Monthly Rent", "Office rent accrual", RecurringCadences.Monthly, new DateOnly(2026, 1, 25), Guid.NewGuid(), now);
        monthly.AdvanceNextRunDate(new DateOnly(2026, 1, 25), now);
        Assert.Equal(new DateOnly(2026, 2, 25), monthly.NextRunDate);

        var quarterly = RecurringJournalTemplate.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "AUDIT", "Quarterly Audit", "Audit fee accrual", RecurringCadences.Quarterly, new DateOnly(2026, 3, 31), Guid.NewGuid(), now);
        quarterly.AdvanceNextRunDate(new DateOnly(2026, 3, 31), now);
        Assert.Equal(new DateOnly(2026, 6, 30), quarterly.NextRunDate);
    }
}
