using Orphac.Athera.Modules.GeneralLedger;

namespace Orphac.Athera.UnitTests;

public sealed class IntercompanyCalendarTests
{
    [Theory]
    [InlineData(2024, 2, 29, "2024-02")]
    [InlineData(2026, 2, 28, "2026-02")]
    [InlineData(2026, 12, 31, "2026-12")]
    public void BaseCalendarUsesGregorianBoundaries(int year, int month, int lastDay, string code)
    {
        var calendar = TenantCalendarMonth.ForDate(new DateOnly(year, month, lastDay));
        Assert.Equal(new DateOnly(year, month, 1), calendar.StartDate);
        Assert.Equal(new DateOnly(year, month, lastDay), calendar.EndDate);
        Assert.Equal(code, calendar.PeriodCode);
    }
}
