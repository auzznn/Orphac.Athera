using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Partners;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Receivables;

namespace Orphac.Athera.UnitTests;

public sealed class S29ForeignCurrencySubledgersUnitTests
{
    [Fact]
    public void S29_UNIT_01_PartialFxSettlementSweepsFunctionalRoundingDustOnFinalSettlement()
    {
        var now = DateTimeOffset.UtcNow;
        var tid = Guid.NewGuid();
        var eid = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var supplier = Partner.Create(Guid.NewGuid(), tid, "SUP-FX", "Global Foundry Supply LLC", "Global Foundry Supply", true, false, null, TaxPkpStatuses.NonPkp, EntityScopeModes.AllEntities, now);

        // Non-PO USD bill: $100 @ 16,333.3333 IDR = 1,633,333.33 IDR functional.
        var bill = SupplierBill.CreateNonPoExpense(
            Guid.NewGuid(), tid, eid, "EXP-FX-01", supplier, "INV-USD-1",
            new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1),
            Guid.NewGuid(), Guid.NewGuid(), null, null, Guid.NewGuid(),
            100m, 0m, null, actor, now, "USD", 16_333.3333m);
        var payable = PayableItem.Create(Guid.NewGuid(), tid, eid, "AP-2026-00001", bill, Guid.NewGuid(), new DateOnly(2026, 9, 1), actor, now);

        Assert.Equal("USD", payable.CurrencyCode);
        Assert.Equal(1_633_333.33m, payable.FunctionalNetPayableAmount);

        // Settle in 3 partial payments ($33.33, $33.33, $33.34) -> final sweep must leave 0.00 functional dust!
        var f1 = payable.ApplyPaymentSettlement(33.33m, now.AddDays(1));
        var f2 = payable.ApplyPaymentSettlement(33.33m, now.AddDays(2));
        var f3 = payable.ApplyPaymentSettlement(33.34m, now.AddDays(3));
        Assert.Equal(0m, payable.RemainingOpenAmount);
        Assert.Equal(0m, payable.FunctionalRemainingOpenAmount);
        Assert.Equal(payable.FunctionalNetPayableAmount, f1 + f2 + f3);

        // Same sweep check on CustomerReceivable ($100 @ 16,333.3333).
        var rec = CustomerReceivable.Create(
            Guid.NewGuid(), tid, eid, "AR-2026-00001", Guid.NewGuid(), "INV-2026-00001",
            Guid.NewGuid(), "CUST-FX", "Overseas Buyer", new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1),
            "USD", 100m, Guid.NewGuid(), "JRN-1", now, 16_333.3333m, 1_633_333.33m);
        var r1 = rec.ApplyReceipt(33.33m, now.AddDays(1));
        var r2 = rec.ApplyReceipt(33.33m, now.AddDays(2));
        var r3 = rec.ApplyReceipt(33.34m, now.AddDays(3));
        Assert.Equal(0m, rec.OpenAmount);
        Assert.Equal(0m, rec.FunctionalOpenAmount);
        Assert.Equal(1_633_333.33m, r1 + r2 + r3);

        // Reversal restores exact functional balance.
        rec.ReverseReceipt(33.34m, now.AddDays(4), r3);
        Assert.Equal(33.34m, rec.OpenAmount);
        Assert.Equal(r3, rec.FunctionalOpenAmount);
    }

    [Fact]
    public void S29_UNIT_02_NonPoFxRoundingCapEnforcedInFunctionalCurrency()
    {
        var now = DateTimeOffset.UtcNow;
        var tid = Guid.NewGuid();
        var eid = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var supplier = Partner.Create(Guid.NewGuid(), tid, "SUP-FX2", "Overseas Vendor", "Overseas Vendor", true, false, null, TaxPkpStatuses.NonPkp, EntityScopeModes.AllEntities, now);

        // $1 rounding @ 16,000 = 16,000 IDR > Rp 1,000 cap (OD-03) -> blocked!
        var ex = Assert.Throws<InvalidOperationException>(() => SupplierBill.CreateNonPoExpense(
            Guid.NewGuid(), tid, eid, "EXP-FX-02", supplier, "INV-USD-2",
            new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1),
            Guid.NewGuid(), Guid.NewGuid(), null, null, Guid.NewGuid(),
            100m, 1m, null, actor, now, "USD", 16_000m));
        Assert.Contains("rounding_exceeds_policy_limit", ex.Message);

        // $0.05 rounding @ 16,000 = 800 IDR <= Rp 1,000 cap -> allowed!
        var okBill = SupplierBill.CreateNonPoExpense(
            Guid.NewGuid(), tid, eid, "EXP-FX-03", supplier, "INV-USD-3",
            new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1),
            Guid.NewGuid(), Guid.NewGuid(), null, null, Guid.NewGuid(),
            100m, 0.05m, null, actor, now, "USD", 16_000m);
        Assert.Equal(1_600_800m, okBill.FunctionalNetPayableAmount);
    }
}
