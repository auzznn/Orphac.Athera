using Orphac.Athera.Modules.GeneralLedger;

namespace Orphac.Athera.UnitTests;

public sealed class S30FxRevaluationUnitTests
{
    [Fact]
    public void S30_UNIT_01_UnrealizedGainLossSignConventionAndDeterministicSnapshotHash()
    {
        // AR Asset: USD appreciates (16,000 -> 16,500) => Gain (+500,000)
        Assert.Equal(500_000m, FxRevaluationService.ComputeUnrealizedGainLoss(
            FxRevaluationItemCategories.ArReceivable, 16_000_000m, 16_500_000m));

        // AP Liability: USD appreciates (8,000,000 -> 8,250,000) => Loss (-250,000)
        Assert.Equal(-250_000m, FxRevaluationService.ComputeUnrealizedGainLoss(
            FxRevaluationItemCategories.ApPayable, 8_000_000m, 8_250_000m));

        // AP Liability: USD weakens (8,000,000 -> 7,800,000) => Gain (+200,000)
        Assert.Equal(200_000m, FxRevaluationService.ComputeUnrealizedGainLoss(
            FxRevaluationItemCategories.ApPayable, 8_000_000m, 7_800_000m));

        // Monetary Bank USD Asset: USD appreciates (3,200,000 -> 3,300,000) => Gain (+100,000)
        Assert.Equal(100_000m, FxRevaluationService.ComputeUnrealizedGainLoss(
            FxRevaluationItemCategories.MonetaryAccount, 3_200_000m, 3_300_000m));

        var acc1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var acc2 = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var l1 = new FxRevaluationPreviewLine(FxRevaluationItemCategories.ArReceivable, acc1, "1200", "AR", null, "AR-1", null, "USD", 1000m, 16_000_000m, 16_500m, 16_500_000m, 500_000m);
        var l2 = new FxRevaluationPreviewLine(FxRevaluationItemCategories.ApPayable, acc2, "2100", "AP", null, "AP-1", null, "USD", 500m, 8_000_000m, 16_500m, 8_250_000m, -250_000m);

        var hA = FxRevaluationService.ComputeSnapshotHash(new DateOnly(2026, 1, 31), [l1, l2]);
        var hB = FxRevaluationService.ComputeSnapshotHash(new DateOnly(2026, 1, 31), [l2, l1]);
        Assert.Equal(hA, hB); // order-independent

        var l2ChangedRate = l2 with { ClosingRate = 16_600m };
        var hC = FxRevaluationService.ComputeSnapshotHash(new DateOnly(2026, 1, 31), [l1, l2ChangedRate]);
        Assert.NotEqual(hA, hC);
    }
}
