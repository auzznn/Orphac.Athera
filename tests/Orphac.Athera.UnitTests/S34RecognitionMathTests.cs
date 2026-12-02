using Orphac.Athera.Modules.Recognition;

namespace Orphac.Athera.UnitTests;

public sealed class S34RecognitionMathTests
{
    [Fact]
    public void InclusiveDailyScheduleClearsFractionalResidual()
    {
        var first = new DateOnly(2026, 1, 16);
        var last = new DateOnly(2026, 2, 14);
        Assert.Equal(0m, RecognitionMath.EarnedThrough(3000.01m, first, last, first.AddDays(-1)));
        Assert.Equal(1600.01m, RecognitionMath.EarnedThrough(3000.01m, first, last, new DateOnly(2026, 1, 31)));
        Assert.Equal(3000.01m, RecognitionMath.EarnedThrough(3000.01m, first, last, last));
        Assert.Equal(3000.01m, RecognitionMath.EarnedThrough(3000.01m, first, last, last.AddMonths(3)));
        Assert.Equal(0.009m, RecognitionMath.EarnedThrough(0.009m, first, last, last.AddDays(-1)));
    }

    [Fact]
    public void LastInvoiceReceivesTheOutstandingRounding()
    {
        Assert.Equal(3.33m, RecognitionMath.Allocate(10m, 3m, 1m));
        Assert.Equal(3.34m, RecognitionMath.Allocate(6.67m, 2m, 1m));
        Assert.Equal(3.33m, RecognitionMath.Allocate(3.33m, 1m, 1m));
    }
}
