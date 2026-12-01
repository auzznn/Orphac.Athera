using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.UnitTests;

public sealed class S23DimensionsUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Entity = Guid.NewGuid();

    [Fact]
    public void S23_UNIT_01_PayloadHashPreservesV1WhenDimensionsNullAndDifferentiatesV2()
    {
        var acc1 = Guid.NewGuid();
        var acc2 = Guid.NewGuid();
        var dept1 = Guid.NewGuid();
        var dept2 = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 1);

        GlJournalLineInput[] plain =
        [
            new(acc1, "Dr", 100m, 0m),
            new(acc2, "Cr", 0m, 100m)
        ];
        GlJournalLineInput[] withDept1 =
        [
            new(acc1, "Dr", 100m, 0m, DepartmentId: dept1),
            new(acc2, "Cr", 0m, 100m)
        ];
        GlJournalLineInput[] withDept2 =
        [
            new(acc1, "Dr", 100m, 0m, DepartmentId: dept2),
            new(acc2, "Cr", 0m, 100m)
        ];

        var hashPlainA = GlPostingHash.ComputePayloadHash(date, "IDR", JournalEntryKinds.Standard, null, plain);
        var hashPlainB = GlPostingHash.ComputePayloadHash(date, "IDR", JournalEntryKinds.Standard, null,
            [new(acc1, "Dr", 100m, 0m, null, null, null, null, null, null), new(acc2, "Cr", 0m, 100m)]);
        var hashDept1 = GlPostingHash.ComputePayloadHash(date, "IDR", JournalEntryKinds.Standard, null, withDept1);
        var hashDept2 = GlPostingHash.ComputePayloadHash(date, "IDR", JournalEntryKinds.Standard, null, withDept2);

        Assert.Equal(hashPlainA, hashPlainB);
        Assert.NotEqual(hashPlainA, hashDept1);
        Assert.NotEqual(hashDept1, hashDept2);

        var reqPlain = JournalRequestPayloadHash.Compute("REF-1", JournalRequestKinds.Standard, date, "IDR", "Desc", null, null, plain);
        var reqDept1 = JournalRequestPayloadHash.Compute("REF-1", JournalRequestKinds.Standard, date, "IDR", "Desc", null, null, withDept1);
        Assert.NotEqual(reqPlain, reqDept1);
    }

    [Fact]
    public void S23_UNIT_02_DimensionValueValidationAndEligibilityEvaluator()
    {
        Assert.Throws<ArgumentException>(() =>
            DimensionValue.Create(Guid.NewGuid(), Tenant, "CUSTOM", "C1", "Bad", null, Now));
        Assert.Throws<ArgumentException>(() =>
            DimensionValue.Create(Guid.NewGuid(), Tenant, DimensionTypes.Department, "D1", "Sales", "BAD_SCOPE", Now));

        var allScope = DimensionValue.Create(Guid.NewGuid(), Tenant, DimensionTypes.Department, "SALES", "Sales", DimensionEntityScopes.AllEntities, Now);
        Assert.True(DimensionEligibilityEvaluator.IsEligible(allScope, null));
        var denied = DimensionEntityEligibility.Create(Guid.NewGuid(), Tenant, Entity, allScope.DimensionValueId, false, Now);
        Assert.False(DimensionEligibilityEvaluator.IsEligible(allScope, denied));

        var selectedScope = DimensionValue.Create(Guid.NewGuid(), Tenant, DimensionTypes.Project, "P1", "Project 1", DimensionEntityScopes.SelectedEntities, Now);
        Assert.False(DimensionEligibilityEvaluator.IsEligible(selectedScope, null));
        var granted = DimensionEntityEligibility.Create(Guid.NewGuid(), Tenant, Entity, selectedScope.DimensionValueId, true, Now);
        Assert.True(DimensionEligibilityEvaluator.IsEligible(selectedScope, granted));

        selectedScope.Update("Project One", DimensionEntityScopes.AllEntities, MasterStatuses.Inactive, Now.AddMinutes(1));
        Assert.Equal("Project One", selectedScope.Name);
        Assert.Equal(MasterStatuses.Inactive, selectedScope.Status);
        Assert.Throws<ArgumentException>(() => selectedScope.Update("Project One", null, "ARCHIVED", Now.AddMinutes(2)));
    }
}
