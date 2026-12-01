using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.UnitTests;

public sealed class S22OpeningUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Entity = Guid.NewGuid();
    private static readonly Guid Preparer = Guid.NewGuid();
    private static readonly Guid Approver = Guid.NewGuid();

    [Fact]
    public void S22_UNIT_01_OpeningRunLifecycleAndInvalidTransitions()
    {
        Assert.Throws<ArgumentException>(() =>
            OpeningRun.Create(Guid.NewGuid(), Tenant, Entity, "UNKNOWN", null, Preparer, Now));

        var run = OpeningRun.Create(Guid.NewGuid(), Tenant, Entity, OpeningRunAreas.Gl, "  Initial cutover  ", Preparer, Now);
        Assert.Equal(OpeningRunStatuses.Draft, run.Status);
        Assert.Equal("Initial cutover", run.Notes);
        Assert.Throws<InvalidOperationException>(() => run.MarkPosted(Approver, Now));
        Assert.Throws<InvalidOperationException>(() => run.Reject(Approver, "Bad", Now));
        Assert.Throws<InvalidOperationException>(() => run.BackToDraft(Now));

        run.Submit(Preparer, Now.AddMinutes(1));
        Assert.Equal(OpeningRunStatuses.Submitted, run.Status);
        Assert.Equal(Preparer, run.SubmittedByUserId);
        Assert.Throws<InvalidOperationException>(() => run.Submit(Preparer, Now.AddMinutes(2)));

        run.Reject(Approver, "Fix bank line", Now.AddMinutes(2));
        Assert.Equal(OpeningRunStatuses.Rejected, run.Status);
        Assert.Equal("Fix bank line", run.DecisionNote);

        run.BackToDraft(Now.AddMinutes(3));
        Assert.Equal(OpeningRunStatuses.Draft, run.Status);

        run.Submit(Preparer, Now.AddMinutes(4));
        run.MarkPosted(Approver, Now.AddMinutes(5));
        Assert.Equal(OpeningRunStatuses.Posted, run.Status);
        Assert.Equal(Approver, run.ApprovedByUserId);
        Assert.Throws<InvalidOperationException>(() => run.BackToDraft(Now.AddMinutes(6)));
    }

    [Fact]
    public void S22_UNIT_02_ValidateLineChecksPrecisionBoundsAndAreas()
    {
        var id = Guid.NewGuid();
        var doc = new DateOnly(2025, 11, 1);
        var due = new DateOnly(2025, 12, 1);

        // GL
        Assert.NotNull(OpeningBalanceService.ValidateLine(OpeningRunAreas.Gl,
            new OpeningRunLineInput(null, null, null, null, null, null, null, null, null, 100m, null, null), 1));
        Assert.NotNull(OpeningBalanceService.ValidateLine(OpeningRunAreas.Gl,
            new OpeningRunLineInput(null, null, null, id, null, null, null, null, null, 100m, 50m, null), 1));
        Assert.NotNull(OpeningBalanceService.ValidateLine(OpeningRunAreas.Gl,
            new OpeningRunLineInput(null, null, null, id, null, null, null, null, null, 100.123m, null, null), 1));
        Assert.Null(OpeningBalanceService.ValidateLine(OpeningRunAreas.Gl,
            new OpeningRunLineInput(null, null, null, id, null, null, null, null, null, 100.25m, null, "Cash"), 1));

        // AR / AP
        Assert.NotNull(OpeningBalanceService.ValidateLine(OpeningRunAreas.Ar,
            new OpeningRunLineInput(id, null, null, null, "INV-1", due, doc, null, 100m, null, null, null), 1));
        Assert.NotNull(OpeningBalanceService.ValidateLine(OpeningRunAreas.Ar,
            new OpeningRunLineInput(id, null, null, null, new string('X', 41), doc, due, null, 100m, null, null, null), 1));
        Assert.Null(OpeningBalanceService.ValidateLine(OpeningRunAreas.Ap,
            new OpeningRunLineInput(id, null, null, null, new string('X', 64), doc, due, null, 100m, null, null, null), 1));

        // Inventory / GRNI
        Assert.NotNull(OpeningBalanceService.ValidateLine(OpeningRunAreas.Inventory,
            new OpeningRunLineInput(null, id, id, null, null, null, null, 1.12345m, 100m, null, null, null), 1));
        Assert.NotNull(OpeningBalanceService.ValidateLine(OpeningRunAreas.Inventory,
            new OpeningRunLineInput(null, id, id, null, null, null, null, 0m, 100m, null, null, null), 1));
        Assert.Null(OpeningBalanceService.ValidateLine(OpeningRunAreas.Inventory,
            new OpeningRunLineInput(null, id, id, null, null, null, null, 2.5m, 500m, null, null, null), 1));
        Assert.NotNull(OpeningBalanceService.ValidateLine(OpeningRunAreas.Grni,
            new OpeningRunLineInput(id, id, id, null, "SJ-1", null, null, 2m, 200m, null, null, null, null), 1));
        Assert.Null(OpeningBalanceService.ValidateLine(OpeningRunAreas.Grni,
            new OpeningRunLineInput(id, id, id, null, "SJ-1", null, null, 2m, 200m, null, null, null, id), 1));
    }

    [Fact]
    public void S22_UNIT_03_LegalEntityGoLiveIsIrreversibleAndAttestationRequiresNote()
    {
        var cutover = LegalEntity.Create(Entity, Tenant, "CUT", "PT Cutover", null, "IDR", "ID", "Asia/Jakarta", Now, EntityOperationalStatuses.Cutover);
        Assert.Equal(EntityOperationalStatuses.Cutover, cutover.OperationalStatus);
        Assert.Null(cutover.GoLiveAtUtc);

        cutover.GoLive(Approver, Now.AddHours(1));
        Assert.Equal(EntityOperationalStatuses.Live, cutover.OperationalStatus);
        Assert.Equal(Approver, cutover.GoLiveByUserId);
        Assert.Equal(Now.AddHours(1), cutover.GoLiveAtUtc);

        var ex = Assert.Throws<InvalidOperationException>(() => cutover.GoLive(Approver, Now.AddHours(2)));
        Assert.Contains("entity_already_live", ex.Message);

        Assert.Throws<ArgumentException>(() =>
            TaxCodeAttestation.Create(Guid.NewGuid(), Tenant, Entity, Guid.NewGuid(), "   ", Approver, Now));
        var att = TaxCodeAttestation.Create(Guid.NewGuid(), Tenant, Entity, Guid.NewGuid(), "Advisor signed memo #1", Approver, Now);
        Assert.Equal("Advisor signed memo #1", att.Note);
    }
}
