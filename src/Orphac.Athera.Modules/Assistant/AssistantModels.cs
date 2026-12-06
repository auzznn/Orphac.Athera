namespace Orphac.Athera.Modules.Assistant;

public static class AssistantRunStatuses
{
    public const string Running = "RUNNING";
    public const string Completed = "COMPLETED";
    public const string Failed = "FAILED";
    public const string Cancelled = "CANCELLED";
}

public static class AssistantReadOutcomes
{
    public const string Allowed = "ALLOWED";
    public const string DeniedMethod = "DENIED_METHOD";
    public const string DeniedScope = "DENIED_SCOPE";
    public const string DeniedEndpoint = "DENIED_ENDPOINT";
    public const string DeniedRunState = "DENIED_RUN_STATE";
}

public static class AssistantRecordTypes
{
    public const string Partner = "PARTNER";
    public const string Item = "ITEM";
    public const string PurchaseOrder = "PURCHASE_ORDER";
    public const string GoodsReceipt = "GOODS_RECEIPT";
    public const string ValuedAcceptance = "VALUED_ACCEPTANCE";
    public const string SalesOrder = "SALES_ORDER";
    public const string SupplierBill = "SUPPLIER_BILL";
    public const string SupplierPayment = "SUPPLIER_PAYMENT";
    public const string SupplierReturn = "SUPPLIER_RETURN";
    public const string CustomerInvoice = "CUSTOMER_INVOICE";
    public const string Journal = "JOURNAL";

    public static readonly IReadOnlyList<string> KnownCitationTypes =
    [
        Partner,
        Item,
        PurchaseOrder,
        GoodsReceipt,
        ValuedAcceptance,
        SalesOrder,
        SupplierBill,
        SupplierPayment,
        SupplierReturn,
        CustomerInvoice,
        Journal
    ];
}

public sealed class AssistantRun
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid RunId { get; private set; }
    public Guid ThreadId { get; private set; }
    public Guid? ReplacesRunId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public string Status { get; private set; } = AssistantRunStatuses.Running;
    public string Locale { get; private set; } = string.Empty;
    public string Question { get; private set; } = string.Empty;
    public string? ContextRecordType { get; private set; }
    public Guid? ContextRecordId { get; private set; }
    public Guid? AttachmentId { get; private set; }
    public string? Answer { get; private set; }
    public string CitationsJson { get; private set; } = "[]";
    public string? TranscriptJson { get; private set; }
    public string? ModelId { get; private set; }
    public string? PromptVersion { get; private set; }
    public int? InputTokens { get; private set; }
    public int? OutputTokens { get; private set; }
    public int? ModelRequests { get; private set; }
    public string? ErrorCode { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    private AssistantRun()
    {
    }

    public static AssistantRun Start(
        Guid tenantId,
        Guid legalEntityId,
        Guid runId,
        Guid threadId,
        Guid actorUserId,
        string locale,
        string question,
        string? contextRecordType,
        Guid? contextRecordId,
        DateTimeOffset startedAtUtc,
        Guid? attachmentId = null,
        Guid? replacesRunId = null)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must not be empty.", nameof(tenantId));
        if (legalEntityId == Guid.Empty) throw new ArgumentException("LegalEntityId must not be empty.", nameof(legalEntityId));
        if (runId == Guid.Empty) throw new ArgumentException("RunId must not be empty.", nameof(runId));
        if (threadId == Guid.Empty) throw new ArgumentException("ThreadId must not be empty.", nameof(threadId));
        if (actorUserId == Guid.Empty) throw new ArgumentException("ActorUserId must not be empty.", nameof(actorUserId));

        var normalizedLocale = locale?.Trim() ?? string.Empty;
        if (normalizedLocale is not ("id-ID" or "en-US"))
        {
            throw new ArgumentException("Locale must be id-ID or en-US.", nameof(locale));
        }

        var trimmedQuestion = question?.Trim() ?? string.Empty;
        if (trimmedQuestion.Length is < 1 or > 4000)
        {
            throw new ArgumentException("Question must be between 1 and 4000 characters.", nameof(question));
        }

        var normalizedContextType = string.IsNullOrWhiteSpace(contextRecordType) ? null : contextRecordType.Trim().ToUpperInvariant();
        if ((normalizedContextType is null) != (contextRecordId is null))
        {
            throw new ArgumentException("Context record type and id must either both be set or both be empty.", nameof(contextRecordType));
        }

        if (normalizedContextType is not null && normalizedContextType is not (AssistantRecordTypes.PurchaseOrder or AssistantRecordTypes.SalesOrder))
        {
            throw new ArgumentException("Context record type is not supported.", nameof(contextRecordType));
        }

        if (contextRecordId == Guid.Empty)
        {
            throw new ArgumentException("Context record id must not be empty.", nameof(contextRecordId));
        }

        return new AssistantRun
        {
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            RunId = runId,
            ThreadId = threadId,
            ReplacesRunId = replacesRunId,
            ActorUserId = actorUserId,
            Status = AssistantRunStatuses.Running,
            Locale = normalizedLocale,
            Question = trimmedQuestion,
            ContextRecordType = normalizedContextType,
            ContextRecordId = contextRecordId,
            AttachmentId = attachmentId,
            CitationsJson = "[]",
            StartedAtUtc = startedAtUtc
        };
    }

    public void Complete(
        string answer,
        string citationsJson,
        string transcriptJson,
        string modelId,
        string promptVersion,
        int inputTokens,
        int outputTokens,
        int modelRequests,
        DateTimeOffset completedAtUtc)
    {
        EnsureRunning();
        var trimmedAnswer = answer?.Trim() ?? string.Empty;
        if (trimmedAnswer.Length == 0) throw new ArgumentException("Answer must not be empty.", nameof(answer));
        if (string.IsNullOrWhiteSpace(citationsJson)) throw new ArgumentException("Citations JSON must not be empty.", nameof(citationsJson));
        if (string.IsNullOrWhiteSpace(transcriptJson)) throw new ArgumentException("Transcript JSON must not be empty.", nameof(transcriptJson));
        if (string.IsNullOrWhiteSpace(modelId) || modelId.Length > 120) throw new ArgumentException("ModelId invalid.", nameof(modelId));
        if (string.IsNullOrWhiteSpace(promptVersion) || promptVersion.Length > 40) throw new ArgumentException("PromptVersion invalid.", nameof(promptVersion));
        if (inputTokens < 0 || outputTokens < 0 || modelRequests < 0) throw new ArgumentException("Usage counters must not be negative.");

        Status = AssistantRunStatuses.Completed;
        Answer = trimmedAnswer;
        CitationsJson = citationsJson;
        TranscriptJson = transcriptJson;
        ModelId = modelId.Trim();
        PromptVersion = promptVersion.Trim();
        InputTokens = inputTokens;
        OutputTokens = outputTokens;
        ModelRequests = modelRequests;
        ErrorCode = null;
        CompletedAtUtc = completedAtUtc;
    }

    public void Fail(string errorCode, DateTimeOffset completedAtUtc)
    {
        EnsureRunning();
        var normalized = errorCode?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalized.Length is < 1 or > 60) throw new ArgumentException("ErrorCode must be between 1 and 60 characters.", nameof(errorCode));

        Status = AssistantRunStatuses.Failed;
        Answer = null;
        TranscriptJson = null;
        ErrorCode = normalized;
        CompletedAtUtc = completedAtUtc;
    }

    public void Cancel(DateTimeOffset completedAtUtc)
    {
        Fail("cancelled", completedAtUtc);
        Status = AssistantRunStatuses.Cancelled;
    }

    private void EnsureRunning()
    {
        if (Status != AssistantRunStatuses.Running)
        {
            throw new InvalidOperationException($"Assistant run '{RunId}' is already finished ({Status}).");
        }
    }
}

public sealed class AssistantRunRead
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid ReadId { get; private set; }
    public Guid RunId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public string Method { get; private set; } = string.Empty;
    public string? EndpointName { get; private set; }
    public string PathAndQuery { get; private set; } = string.Empty;
    public string Outcome { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; private set; }

    private AssistantRunRead()
    {
    }

    public static AssistantRunRead Create(
        Guid tenantId,
        Guid legalEntityId,
        Guid readId,
        Guid runId,
        Guid actorUserId,
        string method,
        string? endpointName,
        string pathAndQuery,
        string outcome,
        DateTimeOffset occurredAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must not be empty.", nameof(tenantId));
        if (legalEntityId == Guid.Empty) throw new ArgumentException("LegalEntityId must not be empty.", nameof(legalEntityId));
        if (readId == Guid.Empty) throw new ArgumentException("ReadId must not be empty.", nameof(readId));
        if (runId == Guid.Empty) throw new ArgumentException("RunId must not be empty.", nameof(runId));
        if (actorUserId == Guid.Empty) throw new ArgumentException("ActorUserId must not be empty.", nameof(actorUserId));
        if (string.IsNullOrWhiteSpace(method) || method.Length > 8) throw new ArgumentException("Method invalid.", nameof(method));
        if (endpointName is { Length: > 120 }) throw new ArgumentException("EndpointName too long.", nameof(endpointName));
        if (string.IsNullOrEmpty(pathAndQuery) || pathAndQuery.Length > 1000) throw new ArgumentException("PathAndQuery invalid.", nameof(pathAndQuery));
        if (outcome is not (AssistantReadOutcomes.Allowed or AssistantReadOutcomes.DeniedMethod or AssistantReadOutcomes.DeniedScope or AssistantReadOutcomes.DeniedEndpoint or AssistantReadOutcomes.DeniedRunState))
        {
            throw new ArgumentException("Outcome invalid.", nameof(outcome));
        }

        return new AssistantRunRead
        {
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            ReadId = readId,
            RunId = runId,
            ActorUserId = actorUserId,
            Method = method,
            EndpointName = endpointName,
            PathAndQuery = pathAndQuery,
            Outcome = outcome,
            OccurredAtUtc = occurredAtUtc
        };
    }
}


public static class AssistantProposalStatuses
{
    public const string Pending = "PENDING";
    public const string Confirmed = "CONFIRMED";
    public const string Dismissed = "DISMISSED";
}

public static class AssistantProposalKinds
{
    public const string SalesOrderDraft = "SALES_ORDER_DRAFT";
}

public sealed class AssistantAttachment
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid AttachmentId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long ByteSize { get; private set; }
    public string Sha256Hash { get; private set; } = string.Empty;
    public byte[] ContentBytes { get; private set; } = [];
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private AssistantAttachment()
    {
    }

    public static AssistantAttachment Create(
        Guid tenantId,
        Guid legalEntityId,
        Guid attachmentId,
        Guid actorUserId,
        string fileName,
        string contentType,
        byte[] contentBytes,
        string sha256Hash,
        DateTimeOffset createdAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must not be empty.", nameof(tenantId));
        if (legalEntityId == Guid.Empty) throw new ArgumentException("LegalEntityId must not be empty.", nameof(legalEntityId));
        if (attachmentId == Guid.Empty) throw new ArgumentException("AttachmentId must not be empty.", nameof(attachmentId));
        if (actorUserId == Guid.Empty) throw new ArgumentException("ActorUserId must not be empty.", nameof(actorUserId));
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Trim().Length > 180) throw new ArgumentException("FileName invalid.", nameof(fileName));
        if (!string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("ContentType must be application/pdf.", nameof(contentType));
        if (contentBytes.Length == 0) throw new ArgumentException("ContentBytes must not be empty.", nameof(contentBytes));
        if (sha256Hash is not { Length: 64 }) throw new ArgumentException("Sha256Hash invalid.", nameof(sha256Hash));

        return new AssistantAttachment
        {
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            AttachmentId = attachmentId,
            ActorUserId = actorUserId,
            FileName = fileName.Trim(),
            ContentType = "application/pdf",
            ByteSize = contentBytes.Length,
            Sha256Hash = sha256Hash.ToLowerInvariant(),
            ContentBytes = contentBytes,
            CreatedAtUtc = createdAtUtc
        };
    }
}

public sealed class AssistantProposal
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid ProposalId { get; private set; }
    public Guid RunId { get; private set; }
    public Guid AttachmentId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public string Kind { get; private set; } = AssistantProposalKinds.SalesOrderDraft;
    public string Status { get; private set; } = AssistantProposalStatuses.Pending;
    public string ProposedPayloadJson { get; private set; } = string.Empty;
    public string? FinalPayloadJson { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? ResultRecordType { get; private set; }
    public Guid? ResultRecordId { get; private set; }
    public string? ResultRecordNumber { get; private set; }
    public string? DismissalReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private AssistantProposal()
    {
    }

    public static AssistantProposal Create(
        Guid tenantId,
        Guid legalEntityId,
        Guid proposalId,
        Guid runId,
        Guid attachmentId,
        Guid actorUserId,
        string kind,
        string proposedPayloadJson,
        DateTimeOffset createdAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must not be empty.", nameof(tenantId));
        if (legalEntityId == Guid.Empty) throw new ArgumentException("LegalEntityId must not be empty.", nameof(legalEntityId));
        if (proposalId == Guid.Empty) throw new ArgumentException("ProposalId must not be empty.", nameof(proposalId));
        if (runId == Guid.Empty) throw new ArgumentException("RunId must not be empty.", nameof(runId));
        if (attachmentId == Guid.Empty) throw new ArgumentException("AttachmentId must not be empty.", nameof(attachmentId));
        if (actorUserId == Guid.Empty) throw new ArgumentException("ActorUserId must not be empty.", nameof(actorUserId));
        if (kind != AssistantProposalKinds.SalesOrderDraft) throw new ArgumentException("Unsupported proposal kind.", nameof(kind));
        if (string.IsNullOrWhiteSpace(proposedPayloadJson)) throw new ArgumentException("Proposed payload required.", nameof(proposedPayloadJson));

        return new AssistantProposal
        {
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            ProposalId = proposalId,
            RunId = runId,
            AttachmentId = attachmentId,
            ActorUserId = actorUserId,
            Kind = kind,
            Status = AssistantProposalStatuses.Pending,
            ProposedPayloadJson = proposedPayloadJson,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void Confirm(string finalPayloadJson, Guid actorUserId, DateTimeOffset decidedAtUtc, Guid resultRecordId, string resultRecordNumber)
    {
        EnsurePendingAndActor(actorUserId);
        if (string.IsNullOrWhiteSpace(finalPayloadJson)) throw new ArgumentException("Final payload required.", nameof(finalPayloadJson));
        if (resultRecordId == Guid.Empty) throw new ArgumentException("Result record id must not be empty.", nameof(resultRecordId));
        if (string.IsNullOrWhiteSpace(resultRecordNumber) || resultRecordNumber.Length > 80) throw new ArgumentException("Result record number invalid.", nameof(resultRecordNumber));

        Status = AssistantProposalStatuses.Confirmed;
        FinalPayloadJson = finalPayloadJson;
        DecidedByUserId = actorUserId;
        DecidedAtUtc = decidedAtUtc;
        ResultRecordType = AssistantRecordTypes.SalesOrder;
        ResultRecordId = resultRecordId;
        ResultRecordNumber = resultRecordNumber.Trim();
        DismissalReason = null;
    }

    public void Dismiss(string? reason, Guid actorUserId, DateTimeOffset decidedAtUtc)
    {
        EnsurePendingAndActor(actorUserId);
        var normalized = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (normalized is { Length: > 300 }) throw new ArgumentException("Dismissal reason too long.", nameof(reason));

        Status = AssistantProposalStatuses.Dismissed;
        FinalPayloadJson = null;
        DecidedByUserId = actorUserId;
        DecidedAtUtc = decidedAtUtc;
        ResultRecordType = null;
        ResultRecordId = null;
        ResultRecordNumber = null;
        DismissalReason = normalized;
    }

    private void EnsurePendingAndActor(Guid actorUserId)
    {
        if (actorUserId != ActorUserId) throw new ArgumentException("Only the proposal actor may decide it.", nameof(actorUserId));
        if (Status != AssistantProposalStatuses.Pending) throw new InvalidOperationException($"Assistant proposal '{ProposalId}' is already decided ({Status}).");
    }
}
