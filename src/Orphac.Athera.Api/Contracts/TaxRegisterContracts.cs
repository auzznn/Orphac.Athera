namespace Orphac.Athera.Api.Contracts;

public sealed record TaxRegisterItemDto(Guid RowId, string Register, DateOnly TaxDate, string SourceType,
    Guid SourceId, string SourceNumber, Guid? SourceLineId, Guid? OriginalSourceId, Guid? JournalId,
    Guid? TaxVersionId, string TaxCode, string Treatment, string Currency, string BaseAmount, string TaxAmount,
    string EvidenceStatus, string? EvidenceDocumentType, string? EvidenceReference, string? SourceUrl, string? JournalUrl);

public sealed record TaxRegisterPage(IReadOnlyList<TaxRegisterItemDto> Items, int Page, int PageSize, int TotalCount);
