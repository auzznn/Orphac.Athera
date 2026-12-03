using Orphac.Athera.Modules.Inventory;

namespace Orphac.Athera.UnitTests;

public sealed class S31FifoCostingUnitTests
{
    [Fact]
    public void ConsumesOldestLayersAndSweepsFinalRoundingResidual()
    {
        var first = new FifoLayerBalance(Guid.NewGuid(), 1, 3m, 10m);
        var second = new FifoLayerBalance(Guid.NewGuid(), 2, 2m, 30m);

        var partial = Assert.Single(FifoCosting.Consume([second, first], 1m));
        Assert.Equal(new FifoLayerUse(first.LayerId, 1m, 3.3333m), partial);

        var rest = FifoCosting.Consume([second, first with { RemainingQuantity = 2m, RemainingValue = 6.6667m }], 3m);
        Assert.Collection(rest,
            use => Assert.Equal(new FifoLayerUse(first.LayerId, 2m, 6.6667m), use),
            use => Assert.Equal(new FifoLayerUse(second.LayerId, 1m, 15m), use));
    }

    [Fact]
    public void SupportsZeroCostStockAndRejectsInsufficientEligibleQuantity()
    {
        var bonus = new FifoLayerBalance(Guid.NewGuid(), 1, 2m, 0m);
        Assert.Equal(new FifoLayerUse(bonus.LayerId, 1m, 0m), Assert.Single(FifoCosting.Consume([bonus], 1m)));
        var error = Assert.Throws<InvalidOperationException>(() => FifoCosting.Consume([bonus], 3m));
        Assert.StartsWith("fifo_layer_quantity_insufficient:", error.Message);
    }

    [Fact]
    public void SplitsPartialReceiptBillsWithoutCountingTheSameCoverageTwice()
    {
        var balance = new FifoLayerBalance(Guid.NewGuid(), 1, 40m, 400m);
        var first = FifoCosting.InvoiceDifference([new(balance, 40m)], 100m, 50m, 100m);
        Assert.Equal((20m, 40m, 60m), (first.CoveredQuantity, first.InventoryValue, first.ExpenseValue));
        Assert.Equal(new FifoLayerUse(balance.LayerId, 20m, 40m), Assert.Single(first.LayerAdjustments));

        var second = FifoCosting.InvoiceDifference(
            [new(balance with { RemainingValue = 440m }, 20m)], 50m, 50m, 100m);
        Assert.Equal((20m, 40m, 60m), (second.CoveredQuantity, second.InventoryValue, second.ExpenseValue));
    }

    [Fact]
    public void RecordsCoverageForEqualPriceAndRespectsLayerFloorForCredits()
    {
        var balance = new FifoLayerBalance(Guid.NewGuid(), 1, 2m, 1m);
        var samePrice = FifoCosting.InvoiceDifference([new(balance, 2m)], 2m, 1m, 0m);
        Assert.Equal(new FifoLayerUse(balance.LayerId, 1m, 0m), Assert.Single(samePrice.LayerAdjustments));

        var credit = FifoCosting.InvoiceDifference([new(balance, 1m)], 1m, 1m, -5m);
        Assert.Equal((1m, -1m, -4m), (credit.CoveredQuantity, credit.InventoryValue, credit.ExpenseValue));
    }

    [Fact]
    public void RejectsRepeatedLayersAndImpossibleReceiptCoverage()
    {
        var balance = new FifoLayerBalance(Guid.NewGuid(), 1, 1m, 1m);
        Assert.Throws<InvalidOperationException>(() => FifoCosting.Consume([balance, balance], 1m));
        Assert.Throws<InvalidOperationException>(() => FifoCosting.InvoiceDifference([new(balance, 2m)], 2m, 2m, 1m));
    }

    [Fact]
    public void AppliesExactLayerValueToPoolAndAllowsZeroCostStockToLeave()
    {
        var now = DateTimeOffset.UtcNow;
        var pool = ValuationPool.CreateInitial(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "IDR", Guid.NewGuid(), now);
        pool.ApplyBonusGoodsReceipt(1m, now);
        pool.ApplyReceiptValuation(2m, 200m, now);

        var freeIssue = pool.ApplyLayerIssue(1m, 0m, now);
        Assert.Equal(0m, freeIssue.IssuedCarryingAmount);
        Assert.Equal(200m, pool.CarryingValueAmount);
        Assert.Throws<InvalidOperationException>(() => pool.ApplyLayerIssue(2m, 100m, now));

        var depletion = pool.ApplyLayerIssue(2m, 200m, now);
        Assert.Equal(100m, depletion.AppliedUnitCost);
        Assert.Equal(0m, pool.ValuedBaseQuantity);
        Assert.Equal(0m, pool.CarryingValueAmount);
    }
}
