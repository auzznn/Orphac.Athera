using Orphac.Athera.Modules.GeneralLedger;

namespace Orphac.Athera.UnitTests;

public sealed class S21CloseManagementUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);

    private static FinancialPeriod Nov(string status = FinancialPeriodStatuses.Open) =>
        FinancialPeriod.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "2026-11", 2026, 11, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), status, Now);

    [Theory]
    [InlineData("ACCOUNTS_PAYABLE", "AP")]
    [InlineData("AP_CASH", "AP")]
    [InlineData("BILLING", "AR")]
    [InlineData("RECEIVABLES", "AR")]
    [InlineData("FULFILLMENT", "OTHER")]
    [InlineData("GL_MANUAL", "OTHER")]
    public void S21_UNIT_01_SourceModuleArea(string module, string area) =>
        Assert.Equal(area, PeriodLockAreas.ForSourceModule(module));

    [Fact]
    public void S21_UNIT_02_BlockingLockMatrix()
    {
        var p = Nov();
        Assert.Null(PeriodLockAreas.BlockingLock(p, "BILLING", "AR"));
        p.SetSoftLocks(apLocked: false, arLocked: true, allLocked: false, Now);
        Assert.Equal("AR", PeriodLockAreas.BlockingLock(p, "BILLING", "AR"));
        Assert.Null(PeriodLockAreas.BlockingLock(p, "ACCOUNTS_PAYABLE", "AP"));
        Assert.Equal("AR", PeriodLockAreas.BlockingLock(p, "GL_REVERSAL", "AR")); // reversal of an AR journal
        p.SetSoftLocks(apLocked: false, arLocked: false, allLocked: true, Now);
        Assert.Equal("ALL", PeriodLockAreas.BlockingLock(p, "GL_MANUAL", "OTHER"));
        Assert.Null(PeriodLockAreas.BlockingLock(p, "GL_YEAR_END", "OTHER"));
    }

    [Fact]
    public void S21_UNIT_03_SoftLocksOnlyOnOpenPeriodsAndReopenStartsNewCycle()
    {
        var p = Nov();
        var actor = Guid.NewGuid();
        p.Close(actor, "close", Now);
        Assert.Throws<InvalidOperationException>(() => p.SetSoftLocks(true, true, true, Now));
        Assert.Equal(0, p.ReopenCount);
        p.ReopenFromClosed(actor, "late entry", Now);
        Assert.Equal(1, p.ReopenCount);
        Assert.Equal(202611, p.OrderKey);
    }

    [Fact]
    public void S21_UNIT_04_DispatchedUninvoicedHashTracksOpenQuantityOnly()
    {
        var id = Guid.NewGuid();
        DispatchedUninvoicedLine Line(decimal open, string shipment = "SHP-1") =>
            new(id, shipment, new DateOnly(2026, 11, 19), "PT Pelanggan", "ITM", "Item", 4m, 4m - open, open, 100m * open);
        Assert.Equal(PeriodCloseChecklistService.HashLines([Line(4m)]), PeriodCloseChecklistService.HashLines([Line(4m, "SHP-renamed")]));
        Assert.NotEqual(PeriodCloseChecklistService.HashLines([Line(4m)]), PeriodCloseChecklistService.HashLines([Line(2m)]));
        Assert.NotEqual(PeriodCloseChecklistService.HashLines([]), PeriodCloseChecklistService.HashLines([Line(1m)]));
    }
}
