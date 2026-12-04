namespace Orphac.Athera.Modules.Assistant;

public static class AssistantRunStatuses
{
    public const string Running = "RUNNING";
    public const string Completed = "COMPLETED";
    public const string Failed = "FAILED";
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

    public static readonly IReadOnlyList<string> KnownCitationTypes =
    [
        Partner,
        Item,
        PurchaseOrder,
        GoodsReceipt,
        ValuedAcceptance,
        SalesOrder
    ];
}

public sealed class AssistantRun
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid RunId { get; private set; }
    public Guid ThreadId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public string Status { get; private set; } = AssistantRunStatuses.Running;
    public string Locale { get; private set; } = string.Empty;
    public string Question { get; private set; } = string.Empty;
    public string? ContextRecordType { get; private set; }
    public Guid? ContextRecordId { get; private set; }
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
        DateTimeOffset startedAtUtc)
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
            ActorUserId = actorUserId,
            Status = AssistantRunStatuses.Running,
            Locale = normalizedLocale,
            Question = trimmedQuestion,
            ContextRecordType = normalizedContextType,
            ContextRecordId = contextRecordId,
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
