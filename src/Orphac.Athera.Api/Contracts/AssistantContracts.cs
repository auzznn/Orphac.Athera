using System.Text.Json;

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
    AssistantRecordContextDto? Context);

public sealed record AssistantCitationDto(
    string RecordType,
    Guid RecordId,
    string Number,
    string? Label);

public sealed record AssistantRunResponse(
    Guid RunId,
    Guid ThreadId,
    string Answer,
    IReadOnlyList<AssistantCitationDto> Citations);

public sealed record AssistantThreadTurnDto(
    Guid RunId,
    string Status,
    string Question,
    string? Answer,
    IReadOnlyList<AssistantCitationDto> Citations,
    string? ErrorCode,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public sealed record AssistantThreadResponse(
    Guid ThreadId,
    IReadOnlyList<AssistantThreadTurnDto> Turns);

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
    IReadOnlyList<string> ReadableEndpoints);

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
    AssistantUsageDto Usage);

public sealed record AssistantServiceErrorResponse(
    string ErrorCode);
