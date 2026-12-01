using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Partners;

namespace Orphac.Athera.UnitTests;

public sealed class S24ApArCompletenessUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Entity = Guid.NewGuid();
    private static readonly Guid Preparer = Guid.NewGuid();
    private static readonly Guid Approver = Guid.NewGuid();

    [Fact]
    public void S24_UNIT_01_NonPoExpenseBillRoundingPolicyAndFourEyes()
    {
        var supplier = Partner.Create(Guid.NewGuid(), Tenant, "SUP-1", "PT Vendor", "PT Vendor", true, false, null, "UNKNOWN", "ALL_ENTITIES", Now);
        var expAcc = Guid.NewGuid();
        var dept = Guid.NewGuid();
        var doc = Guid.NewGuid();
        var date = new DateOnly(2026, 5, 1);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            SupplierBill.CreateNonPoExpense(Guid.NewGuid(), Tenant, Entity, "EXP-1", supplier, "INV-1",
                date, date.AddDays(30), expAcc, dept, null, null, doc, 500_000m, 1_000.01m, null, Preparer, Now));
        Assert.Contains("rounding_exceeds_policy_limit", ex.Message);

        var bill = SupplierBill.CreateNonPoExpense(Guid.NewGuid(), Tenant, Entity, "EXP-2", supplier, "INV-2",
            date, date.AddDays(30), expAcc, dept, null, null, doc, 500_000m, -250m, "Utilities", Preparer, Now);
        Assert.Equal(499_750m, bill.ComputedGrossTotal);
        Assert.Equal(-250m, bill.HeaderRoundingAmount);

        var selfEx = Assert.Throws<InvalidOperationException>(() =>
            bill.ApproveAndMarkNonPoPosted("BILL-EXP-1", "k1", Guid.NewGuid(), Preparer, Now.AddMinutes(1)));
        Assert.Contains("four_eyes_violation", selfEx.Message);

        bill.ApproveAndMarkNonPoPosted("BILL-EXP-1", "k1", Guid.NewGuid(), Approver, Now.AddMinutes(1));
        Assert.Equal(SupplierBillStatuses.Posted, bill.Status);
    }

    [Fact]
    public void S24_UNIT_02_AdvanceConservationRefundReceivableWriteOffAndCreditLimit()
    {
        var partnerId = Guid.NewGuid();
        var date = new DateOnly(2026, 5, 1);

        var supAdv = SupplierAdvance.CreateSubmitted(Guid.NewGuid(), Tenant, Entity, "SADV-1", partnerId, date, "DP-1", 1_000m, Preparer, Now);
        Assert.Throws<InvalidOperationException>(() => supAdv.Approve(Preparer, Guid.NewGuid(), Now));
        supAdv.Approve(Approver, Guid.NewGuid(), Now);
        supAdv.Apply(600m, Now);
        Assert.Equal(400m, supAdv.RemainingAmount);
        Assert.Equal(AdvanceStatuses.PartiallyApplied, supAdv.Status);
        Assert.Throws<InvalidOperationException>(() => supAdv.Apply(401m, Now));
        supAdv.Refund(400m, Now);
        Assert.Equal(0m, supAdv.RemainingAmount);
        Assert.Equal(AdvanceStatuses.Refunded, supAdv.Status);

        var custAdv = CustomerAdvance.CreateSubmitted(Guid.NewGuid(), Tenant, Entity, "CADV-1", partnerId, date, "DEP-1", 500m, Preparer, Now);
        Assert.Throws<InvalidOperationException>(() => custAdv.Approve(Preparer, Guid.NewGuid(), Now));
        custAdv.Approve(Approver, Guid.NewGuid(), Now);
        custAdv.Apply(500m, Now);
        Assert.Equal(AdvanceStatuses.Applied, custAdv.Status);

        var wo = ReceivableWriteOff.CreateSubmitted(Guid.NewGuid(), Tenant, Entity, "ARWO-1", Guid.NewGuid(), partnerId, Guid.NewGuid(), null, 100m, date, "Bad debt", Preparer, Now);
        Assert.Throws<InvalidOperationException>(() => wo.Approve(Preparer, Guid.NewGuid(), Now));
        wo.Approve(Approver, Guid.NewGuid(), Now);
        Assert.Equal(WriteOffStatuses.Posted, wo.Status);

        var partner = Partner.Create(partnerId, Tenant, "CUST-1", "PT Buyer", "PT Buyer", false, true, null, "UNKNOWN", "ALL_ENTITIES", Now);
        var profile = PartnerEntityProfile.CreateForPartner(Guid.NewGuid(), partner, Entity, false, true, 30, null, Now);
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.SetCreditLimit(-1m, Now));
        profile.SetCreditLimit(2_500_000m, Now);
        Assert.Equal(2_500_000m, profile.CreditLimitIdr);
    }
}
