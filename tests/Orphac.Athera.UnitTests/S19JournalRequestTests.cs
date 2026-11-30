using Orphac.Athera.Modules.GeneralLedger;

namespace Orphac.Athera.UnitTests;

public sealed class S19JournalRequestTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid EntityId = Guid.NewGuid();
    private static readonly Guid RequesterId = Guid.NewGuid();
    private static readonly Guid ApproverId = Guid.NewGuid();

    [Fact]
    public void StandardRequestStartsPendingAndIndependentApprovalSetsDecisionFields()
    {
        var request = CreateStandardRequest();
        var now = DateTimeOffset.UtcNow;
        var postedJournalId = Guid.NewGuid();
        var autoReversalId = Guid.NewGuid();

        Assert.Equal(JournalRequestStatuses.Pending, request.Status);
        Assert.Null(request.DecidedByUserId);

        request.MarkApproved(ApproverId, now, postedJournalId, autoReversalId, "  Approved after review  ");

        Assert.Equal(JournalRequestStatuses.Approved, request.Status);
        Assert.Equal(ApproverId, request.DecidedByUserId);
        Assert.Equal(now, request.DecidedAtUtc);
        Assert.Equal(postedJournalId, request.PostedJournalId);
        Assert.Equal(autoReversalId, request.AutoReversalJournalId);
        Assert.Equal("Approved after review", request.DecisionReason);
        Assert.Equal(2, request.Version);
    }

    [Fact]
    public void PreparerCannotApproveOrRejectOwnRequest()
    {
        var approve = CreateStandardRequest();
        var approveEx = Assert.Throws<InvalidOperationException>(() =>
            approve.MarkApproved(RequesterId, DateTimeOffset.UtcNow, Guid.NewGuid(), null));
        Assert.Contains("four_eyes_violation", approveEx.Message);

        var reject = CreateStandardRequest();
        var rejectEx = Assert.Throws<InvalidOperationException>(() =>
            reject.MarkRejected(RequesterId, DateTimeOffset.UtcNow, "No"));
        Assert.Contains("four_eyes_violation", rejectEx.Message);
    }

    [Fact]
    public void DecidedRequestCannotTransitionAgain()
    {
        var request = CreateStandardRequest();
        request.MarkRejected(ApproverId, DateTimeOffset.UtcNow, "Wrong account");

        var approveEx = Assert.Throws<InvalidOperationException>(() =>
            request.MarkApproved(Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid(), null));
        Assert.Contains("journal_request_already_decided", approveEx.Message);

        var cancelEx = Assert.Throws<InvalidOperationException>(() => request.Cancel(RequesterId));
        Assert.Contains("journal_request_already_decided", cancelEx.Message);
    }

    [Fact]
    public void OnlyPreparerCanCancelPendingRequest()
    {
        var stranger = CreateStandardRequest();
        var denied = Assert.Throws<InvalidOperationException>(() => stranger.Cancel(Guid.NewGuid()));
        Assert.Contains("journal_request_not_owner", denied.Message);

        var own = CreateStandardRequest();
        own.Cancel(RequesterId);
        Assert.Equal(JournalRequestStatuses.Cancelled, own.Status);
        Assert.Null(own.DecidedByUserId);
        Assert.Equal(2, own.Version);
    }

    [Fact]
    public void ShapeValidationRejectsInvalidDatesKindsAndAmountPrecision()
    {
        Assert.Throws<ArgumentException>(() => JournalRequest.CreateStandard(
            Guid.NewGuid(), TenantId, EntityId, "REF", new DateOnly(2026, 11, 10), "IDR", "Bad auto reversal",
            100m, new DateOnly(2026, 11, 10), new string('a', 64), RequesterId, DateTimeOffset.UtcNow));

        Assert.Throws<ArgumentOutOfRangeException>(() => JournalRequest.CreateStandard(
            Guid.NewGuid(), TenantId, EntityId, "REF", new DateOnly(2026, 11, 10), "IDR", "Bad precision",
            100.00001m, null, new string('a', 64), RequesterId, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ReversalKindRequiresTargetAndRejectsAutoReversal()
    {
        Assert.Throws<ArgumentException>(() => JournalRequest.CreateReversal(
            Guid.NewGuid(), TenantId, EntityId, "REV-1", new DateOnly(2026, 11, 10), "IDR", "Missing target",
            100m, Guid.Empty, new string('a', 64), RequesterId, DateTimeOffset.UtcNow));

        var reversal = JournalRequest.CreateReversal(
            Guid.NewGuid(), TenantId, EntityId, "REV-1", new DateOnly(2026, 11, 10), "IDR", "Valid reversal",
            100m, Guid.NewGuid(), new string('a', 64), RequesterId, DateTimeOffset.UtcNow);
        Assert.Equal(JournalRequestKinds.Reversal, reversal.Kind);
    }

    private static JournalRequest CreateStandardRequest() =>
        JournalRequest.CreateStandard(
            Guid.NewGuid(),
            TenantId,
            EntityId,
            "REQ-UNIT-1",
            new DateOnly(2026, 11, 10),
            "IDR",
            "Unit test request",
            100m,
            null,
            new string('a', 64),
            RequesterId,
            DateTimeOffset.UtcNow);
}
