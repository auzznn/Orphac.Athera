using Orphac.Athera.Modules.FixedAssets;

namespace Orphac.Athera.UnitTests;

public sealed class S33FixedAssetMathTests
{
    [Fact]
    public void S33_MonthlyDepreciationExhaustsResidualExactlyAndRestartsAfterImpairment()
    {
        var carry = 1_000_000m;
        var first = FixedAssetMath.Depreciation(carry, 3);
        var second = FixedAssetMath.Depreciation(carry - first, 2);
        var final = FixedAssetMath.Depreciation(carry - first - second, 1);
        Assert.Equal(333_333.3333m, first);
        Assert.Equal(carry, first + second + final);
        Assert.Equal(400_000m, FixedAssetMath.Depreciation(9_200_000m, 23));
        Assert.Equal(0m, FixedAssetMath.Depreciation(0m, 23));
        Assert.Equal(1, FixedAssetMath.MonthsBetween(new DateOnly(2025, 12, 31), new DateOnly(2026, 1, 1)));
    }
}
