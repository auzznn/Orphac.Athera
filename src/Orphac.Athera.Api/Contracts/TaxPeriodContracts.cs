namespace Orphac.Athera.Api.Contracts;

public sealed record TaxPeriodDto(Guid TaxPeriodId, string Code, DateOnly StartDate, DateOnly EndDate, string Status,
    string? RequestedStatus, Guid RequestedBy, string RequestNote, Guid? DecidedBy, string? DecisionNote, int Version);
public sealed record TaxPeriodListResponse(IReadOnlyList<TaxPeriodDto> Items);
public sealed record PrepareTaxPeriodRequest(string Code, DateOnly StartDate, DateOnly EndDate, string Note);
public sealed record RequestTaxPeriodStatus(string Status, string Note);
public sealed record DecideTaxPeriodRequest(bool Approve, int Version, string Note);
