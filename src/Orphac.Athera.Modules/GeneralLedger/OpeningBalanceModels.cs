using Orphac.Athera.Modules.Platform;
using System.Text.Json.Serialization;

namespace Orphac.Athera.Modules.GeneralLedger;

/// <summary>
/// S22 opening-balance cutover: batch runs per area, four-eyes approved, posted through the kernel
/// with the reserved OPENING_BALANCE source module. Lines carry nullable area-specific columns;
/// per-area validation lives in OpeningBalanceService.
/// </summary>
public static class OpeningRunAreas
{
    public const string Ar = "AR";
    public const string Ap = "AP";
    public const string Inventory = "INVENTORY";
    public const string Grni = "GRNI";
    public const string Gl = "GL";

    public static readonly IReadOnlyList<string> All = [Ar, Ap, Inventory, Grni, Gl];

    public static bool IsValid(string? area) => area is not null && All.Contains(area, StringComparer.Ordinal);
}

public static class OpeningRunStatuses
{
    public const string Draft = "DRAFT";
    public const string Submitted = "SUBMITTED";
    public const string Posted = "POSTED";
    public const string Rejected = "REJECTED";
}

public sealed class OpeningRun
{
    public Guid RunId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string Area { get; private set; } = string.Empty;
    public string Status { get; private set; } = OpeningRunStatuses.Draft;
    public string? Notes { get; private set; }
    public string? DecisionNote { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public Guid? SubmittedByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private OpeningRun() { }

    public static OpeningRun Create(
        Guid runId, Guid tenantId, Guid legalEntityId, string area, string? notes, Guid actorUserId, DateTimeOffset nowUtc)
    {
        if (!OpeningRunAreas.IsValid(area))
        {
            throw new ArgumentException($"opening_area_invalid: '{area}' is not a valid opening area.", nameof(area));
        }

        return new OpeningRun
        {
            RunId = GuardValidation.RequireNonEmptyGuid(runId, nameof(runId)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId)),
            Area = area,
            Status = OpeningRunStatuses.Draft,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void Submit(Guid actorUserId, DateTimeOffset nowUtc)
    {
        if (Status != OpeningRunStatuses.Draft && Status != OpeningRunStatuses.Rejected)
        {
            throw new InvalidOperationException($"opening_run_not_submittable: Run is {Status}.");
        }

        Status = OpeningRunStatuses.Submitted;
        SubmittedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId));
        SubmittedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void MarkPosted(Guid approverUserId, DateTimeOffset nowUtc)
    {
        if (Status != OpeningRunStatuses.Submitted)
        {
            throw new InvalidOperationException($"opening_run_not_approvable: Run is {Status}.");
        }

        Status = OpeningRunStatuses.Posted;
        ApprovedByUserId = approverUserId;
        ApprovedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void Reject(Guid approverUserId, string decisionNote, DateTimeOffset nowUtc)
    {
        if (Status != OpeningRunStatuses.Submitted)
        {
            throw new InvalidOperationException($"opening_run_not_rejectable: Run is {Status}.");
        }

        Status = OpeningRunStatuses.Rejected;
        ApprovedByUserId = approverUserId;
        DecisionNote = GuardValidation.RequireName(decisionNote, nameof(decisionNote), 500);
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void BackToDraft(DateTimeOffset nowUtc)
    {
        if (Status != OpeningRunStatuses.Rejected)
        {
            throw new InvalidOperationException($"opening_run_not_redraftable: Run is {Status}.");
        }

        Status = OpeningRunStatuses.Draft;
        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

public sealed class OpeningRunLine
{
    public Guid LineId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid RunId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid? PartnerId { get; private set; }
    public Guid? ItemId { get; private set; }
    public Guid? GoodsReceiptLineId { get; private set; }
    public string? LotNumber { get; private set; }
    public Guid? WarehouseId { get; private set; }
    public Guid? AccountId { get; private set; }
    public string? ExternalReference { get; private set; }
    public DateOnly? DocumentDate { get; private set; }
    public DateOnly? DueDate { get; private set; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public decimal Quantity { get; private set; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public decimal Amount { get; private set; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public decimal? DebitAmount { get; private set; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public decimal? CreditAmount { get; private set; }
    public string? Description { get; private set; }
    public Guid? JournalId { get; private set; }
    public Guid? DocumentId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private OpeningRunLine() { }

    public static OpeningRunLine Create(
        Guid lineId, Guid tenantId, Guid legalEntityId, Guid runId, int lineNumber,
        Guid? partnerId, Guid? itemId, Guid? warehouseId, Guid? accountId,
        string? externalReference, DateOnly? documentDate, DateOnly? dueDate,
        decimal quantity, decimal amount, decimal? debitAmount, decimal? creditAmount,
        string? description, DateTimeOffset nowUtc, Guid? goodsReceiptLineId = null, string? lotNumber = null)
    {
        return new OpeningRunLine
        {
            LineId = GuardValidation.RequireNonEmptyGuid(lineId, nameof(lineId)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId)),
            RunId = GuardValidation.RequireNonEmptyGuid(runId, nameof(runId)),
            LineNumber = lineNumber,
            PartnerId = partnerId,
            GoodsReceiptLineId = goodsReceiptLineId, LotNumber = lotNumber?.Trim(),
            ItemId = itemId,
            WarehouseId = warehouseId,
            AccountId = accountId,
            ExternalReference = string.IsNullOrWhiteSpace(externalReference) ? null : externalReference.Trim(),
            DocumentDate = documentDate,
            DueDate = dueDate,
            Quantity = quantity,
            Amount = amount,
            DebitAmount = debitAmount,
            CreditAmount = creditAmount,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            CreatedAtUtc = nowUtc
        };
    }

    public void MarkPosted(Guid journalId, Guid? documentId)
    {
        JournalId = journalId;
        DocumentId = documentId;
    }
}

/// <summary>OD-07: internal attestation that an advisor-reviewed tax treatment is correct. Insert-only evidence.</summary>
public sealed class TaxCodeAttestation
{
    public Guid AttestationId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid TaxCodeId { get; private set; }
    public string Note { get; private set; } = string.Empty;
    public Guid AttestedByUserId { get; private set; }
    public DateTimeOffset AttestedAtUtc { get; private set; }

    private TaxCodeAttestation() { }

    public static TaxCodeAttestation Create(
        Guid attestationId, Guid tenantId, Guid legalEntityId, Guid taxCodeId, string note, Guid actorUserId, DateTimeOffset nowUtc)
    {
        return new TaxCodeAttestation
        {
            AttestationId = GuardValidation.RequireNonEmptyGuid(attestationId, nameof(attestationId)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId)),
            TaxCodeId = GuardValidation.RequireNonEmptyGuid(taxCodeId, nameof(taxCodeId)),
            Note = GuardValidation.RequireName(note, nameof(note), 500),
            AttestedByUserId = GuardValidation.RequireNonEmptyGuid(actorUserId, nameof(actorUserId)),
            AttestedAtUtc = nowUtc
        };
    }
}
