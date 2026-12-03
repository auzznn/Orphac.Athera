using Orphac.Athera.Modules.Inventory;

namespace Orphac.Athera.UnitTests;

public sealed class S32CostingUnitTests
{
    [Fact]
    public void StandardReceiptBalancesActualAccrualWithInventoryAndSignedVariance()
    {
        var favorable = StandardAndLandedCosting.ValueReceipt(3m, 295m, 100m);
        var unfavorable = StandardAndLandedCosting.ValueReceipt(3m, 320m, 100m);
        Assert.Equal(new StandardReceiptValue(300m, 295m, -5m), favorable);
        Assert.Equal(new StandardReceiptValue(300m, 320m, 20m), unfavorable);
    }

    [Fact]
    public void RevaluesRecordedOnHandAndTransitBalancesExactly()
    {
        var change = StandardAndLandedCosting.Revalue(2.5m, 250.0001m, 2m, 200m, 125m);
        Assert.Equal(new StandardRevaluation(62.4999m, 50m), change);
        Assert.Throws<InvalidOperationException>(() => StandardAndLandedCosting.Revalue(0m, 0.0001m, 0m, 0m, 100m));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LandedCostConservesRoundingAndSeparatesOnHandTransitAndIssued(bool reversal)
    {
        var a = new LandedCostReceipt(Guid.Parse("00000000-0000-0000-0000-000000000001"), 1m, 4m, 2m, 1m);
        var b = new LandedCostReceipt(Guid.Parse("00000000-0000-0000-0000-000000000002"), 2m, 1m, 0m, 0m);
        var direction = reversal ? -1m : 1m;
        var results = StandardAndLandedCosting.AllocateLandedCost(1m * direction, [b, a]);

        Assert.Equal(1m * direction, results.Sum(line => line.Total));
        Assert.Equal(new LandedCostAllocation(a.ReceiptLineId, 0.1667m * direction, 0.0833m * direction, 0.0833m * direction), results[0]);
        Assert.Equal(new LandedCostAllocation(b.ReceiptLineId, 0m, 0m, 0.6667m * direction), results[1]);
    }

    [Fact]
    public void LandedCostRejectsRepeatedSourcesAndImpossibleAllocationBasis()
    {
        var receipt = new LandedCostReceipt(Guid.NewGuid(), 1m, 1m, 1m, 0m);
        Assert.Throws<InvalidOperationException>(() => StandardAndLandedCosting.AllocateLandedCost(1m, [receipt, receipt]));
        Assert.Throws<InvalidOperationException>(() => StandardAndLandedCosting.AllocateLandedCost(1m, [receipt with { AllocationWeight = 0m }]));
        Assert.Throws<InvalidOperationException>(() => StandardAndLandedCosting.AllocateLandedCost(1m, [receipt with { InTransitQuantity = 1m }]));
    }
}
