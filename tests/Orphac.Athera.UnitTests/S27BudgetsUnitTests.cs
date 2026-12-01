using Orphac.Athera.Modules.GeneralLedger;

namespace Orphac.Athera.UnitTests;

public sealed class S27BudgetsUnitTests
{
    [Fact]
    public void S27_UNIT_01_BudgetVersionLockingAndVarianceMath()
    {
        var now = DateTimeOffset.UtcNow;
        var ver = BudgetVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2026, "FY26-ORIG", "FY 2026 Original", BudgetCategories.Original, Guid.NewGuid(), now);
        ver.EnsureDraft();
        ver.Lock(now.AddMinutes(1));
        Assert.Equal(BudgetVersionStatuses.Locked, ver.Status);
        var ex = Assert.Throws<InvalidOperationException>(() => ver.EnsureDraft());
        Assert.Contains("budget_version_locked", ex.Message);

        // Revenue: actual 1,200 vs budget 1,000 -> +200 (+20%) favorable.
        var (revFav, revPct) = BudgetService.ComputeVariance(GlAccountTypes.Revenue, 1_000m, 1_200m);
        Assert.Equal(200m, revFav);
        Assert.Equal(20m, revPct);

        // Expense: actual 450 vs budget 500 -> +50 (+10%) favorable; zero budget -> null %.
        var (expFav, expPct) = BudgetService.ComputeVariance(GlAccountTypes.Expense, 500m, 450m);
        Assert.Equal(50m, expFav);
        Assert.Equal(10m, expPct);

        var (zeroFav, zeroPct) = BudgetService.ComputeVariance(GlAccountTypes.Expense, 0m, 100m);
        Assert.Equal(-100m, zeroFav);
        Assert.Null(zeroPct);
    }
}
