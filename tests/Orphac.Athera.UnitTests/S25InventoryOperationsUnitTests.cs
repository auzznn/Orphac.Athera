using Orphac.Athera.Modules.Inventory;

namespace Orphac.Athera.UnitTests;

public sealed class S25InventoryOperationsUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Entity = Guid.NewGuid();
    private static readonly Guid Item = Guid.NewGuid();
    private static readonly Guid Uom = Guid.NewGuid();
    private static readonly Guid UserA = Guid.NewGuid();
    private static readonly Guid UserB = Guid.NewGuid();

    [Fact]
    public void S25_UNIT_01_BonusGoodsDilutesUnitCostAndValueAdjustmentGuardsPositiveCarryingValue()
    {
        var pool = ValuationPool.CreateInitial(Guid.NewGuid(), Tenant, Entity, Item, "IDR", Uom, Now);
        pool.ApplyReceiptValuation(10m, 1_000m, Now);
        Assert.Equal(100m, pool.MovingAverageUnitCost);

        // OD-04 approved bonus goods: +10 units at 0 value dilutes unit cost to 50 without changing carrying value.
        var bonus = pool.ApplyBonusGoodsReceipt(10m, Now.AddMinutes(1));
        Assert.Equal(20m, bonus.NewBaseQuantity);
        Assert.Equal(1_000m, bonus.NewCarryingValue);
        Assert.Equal(50m, bonus.NewMovingAverageCost);

        // Value write-down cannot make carrying value <= 0.
        Assert.Throws<InvalidOperationException>(() => { pool.ApplyValueAdjustment(-1_000m, Now.AddMinutes(2)); });

        var adj = pool.ApplyValueAdjustment(-200m, Now.AddMinutes(3));
        Assert.Equal(800m, adj.NewCarryingValue);
        Assert.Equal(40m, adj.NewMovingAverageCost);
    }

    [Fact]
    public void S25_UNIT_02_TransferOrderAndAdjustmentFourEyesAndValidation()
    {
        var wh1 = Guid.NewGuid();
        var wh2 = Guid.NewGuid();
        var loc1 = Guid.NewGuid();
        var loc2 = Guid.NewGuid();
        var date = new DateOnly(2026, 7, 1);

        Assert.Throws<ArgumentException>(() =>
            InventoryTransferOrder.CreateSubmitted(Guid.NewGuid(), Tenant, Entity, "TRF-1", Item, wh1, loc1, wh1, loc2, 5m, date, "Same wh", UserA, Now));

        var trf = InventoryTransferOrder.CreateSubmitted(Guid.NewGuid(), Tenant, Entity, "TRF-2", Item, wh1, loc1, wh2, loc2, 5m, date, "Move", UserA, Now);
        trf.MarkDispatched(UserA, 500m, Guid.NewGuid(), Guid.NewGuid(), Now.AddMinutes(1));
        Assert.Throws<InvalidOperationException>(() => trf.MarkReceived(UserA, Guid.NewGuid(), Guid.NewGuid(), Now.AddMinutes(2)));
        trf.MarkReceived(UserB, Guid.NewGuid(), Guid.NewGuid(), Now.AddMinutes(2));
        Assert.Equal(InventoryOperationStatuses.Received, trf.Status);

        var adj = InventoryAdjustment.CreateSubmitted(Guid.NewGuid(), Tenant, Entity, "ADJ-1", InventoryAdjustmentKinds.BonusGoods,
            Item, wh1, loc1, 5m, null, 0m, null, null, date, "Vendor bonus", UserA, Now);
        Assert.Throws<InvalidOperationException>(() => adj.MarkPosted(UserA, 0m, null, null, null, Now));
        adj.MarkPosted(UserB, 0m, Guid.NewGuid(), Guid.NewGuid(), null, Now);
        Assert.Equal(InventoryOperationStatuses.Posted, adj.Status);
    }
}
