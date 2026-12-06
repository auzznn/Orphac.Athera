using System.Text.Json;
using System.Text.Json.Serialization;

namespace Orphac.Athera.Api.Contracts;

public sealed record AssistantStatusResponse(
    bool Enabled,
    bool CanUse);

public sealed record AssistantRecordContextDto(
    string RecordType,
    Guid RecordId);

public sealed record StartAssistantRunRequest(
    Guid? ThreadId,
    string Message,
    string Locale,
    AssistantRecordContextDto? Context,
    Guid? AttachmentId = null,
    Guid? ReplacesRunId = null);


public sealed record UploadAssistantAttachmentRequest(
    string FileName,
    string ContentType,
    string ContentBase64);

public sealed record AssistantAttachmentDto(
    Guid AttachmentId,
    string FileName,
    long ByteSize,
    string Sha256Hash);

public sealed record AssistantProposalSummaryDto(
    Guid ProposalId,
    string Kind,
    string Status,
    string? CustomerReference,
    string? CustomerName,
    int LineCount,
    int AttentionCount,
    string? ResultRecordNumber = null);

public sealed record AssistantProposalDto(
    Guid ProposalId,
    string Kind,
    string Status,
    Guid AttachmentId,
    string FileName,
    JsonElement Proposed,
    string? ResultRecordType,
    Guid? ResultRecordId,
    string? ResultRecordNumber,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? DecidedAtUtc);

public sealed record DismissAssistantProposalRequest(string? Reason);

public sealed record AssistantAttachmentReferenceDto(
    Guid AttachmentId,
    string FileName);

public sealed record AssistantThreadProposalDto(
    string Status,
    string? CustomerReference,
    string? ResultRecordNumber);

public sealed record AssistantCitationDto(
    string RecordType,
    Guid RecordId,
    string Number,
    string? Label);

public sealed record AssistantRunStartedDto(Guid RunId, Guid ThreadId, Guid? ParentThreadId = null);

public sealed record AssistantRunStepDto(
    string Kind,
    [property: JsonNumberHandling(JsonNumberHandling.Strict)] long OffsetMilliseconds);

public sealed record AssistantRunActivityDto(
    [property: JsonNumberHandling(JsonNumberHandling.Strict)] long ElapsedMilliseconds,
    IReadOnlyList<AssistantRunStepDto> Steps);

public sealed record RateAssistantRunRequest(string Rating);

public sealed record AssistantRunResponse(
    Guid RunId,
    Guid ThreadId,
    string Answer,
    IReadOnlyList<AssistantCitationDto> Citations,
    AssistantProposalSummaryDto? Proposal = null,
    AssistantRunActivityDto? Activity = null);

public sealed record AssistantThreadTurnDto(
    Guid RunId,
    string Status,
    string Question,
    string? Answer,
    IReadOnlyList<AssistantCitationDto> Citations,
    string? ErrorCode,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    AssistantProposalSummaryDto? Proposal = null,
    AssistantRunActivityDto? Activity = null,
    string? Rating = null);

public sealed record AssistantThreadResponse(
    Guid ThreadId,
    IReadOnlyList<AssistantThreadTurnDto> Turns,
    Guid? ParentThreadId = null,
    IReadOnlyList<Guid>? EditedThreadIds = null);

public sealed record AssistantHistoryTurnDto(
    string Question,
    string Answer);

public sealed record AssistantServiceRunRequest(
    Guid RunId,
    string RunToken,
    Guid TenantId,
    Guid EntityId,
    string Locale,
    string Message,
    AssistantRecordContextDto? Context,
    IReadOnlyList<AssistantHistoryTurnDto> History,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> ReadableEndpoints,
    AssistantAttachmentReferenceDto? Attachment = null,
    IReadOnlyList<AssistantThreadProposalDto>? ThreadProposals = null);

public sealed record AssistantUsageDto(
    int InputTokens,
    int OutputTokens,
    int Requests);

public sealed record AssistantServiceRunResponse(
    string Answer,
    IReadOnlyList<AssistantCitationDto> Citations,
    JsonElement Transcript,
    string ModelId,
    string PromptVersion,
    AssistantUsageDto Usage,
    JsonElement? Proposal = null);

public sealed record AssistantServiceErrorResponse(
    string ErrorCode);
