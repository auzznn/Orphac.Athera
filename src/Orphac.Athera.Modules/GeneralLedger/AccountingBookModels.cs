using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class AccountingBookKinds
{
    public const string Commercial = "COMMERCIAL";
    public const string Adjustment = "ADJUSTMENT";
}

public static class AccountingBookStatuses
{
    public const string Active = "ACTIVE";
}

public static class AccountingBookPeriodStatuses
{
    public const string Open = "OPEN";
    public const string Closed = "CLOSED";
}

public sealed class AccountingBook
{
    public Guid BookId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Kind { get; private set; } = AccountingBookKinds.Adjustment;
    public string Status { get; private set; } = AccountingBookStatuses.Active;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public long Version { get; private set; } = 1;

    private AccountingBook() { }

    public static AccountingBook Create(Guid bookId, Guid tenantId, Guid legalEntityId, string code, string name,
        Guid actor, DateTimeOffset now)
    {
        GuardValidation.RequireNonEmptyGuid(bookId, nameof(bookId));
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId));
        GuardValidation.RequireNonEmptyGuid(actor, nameof(actor));
        var normalizedCode = GuardValidation.RequireMasterCode(code, nameof(code), 2, 32);
        if (string.Equals(normalizedCode, AccountingBookKinds.Commercial, StringComparison.Ordinal))
            throw new ArgumentException("The commercial book is the existing default ledger and cannot be created.", nameof(code));
        return new()
        {
            BookId = bookId, TenantId = tenantId, LegalEntityId = legalEntityId,
            Code = normalizedCode, Name = GuardValidation.RequireName(name, nameof(name), 120),
            Kind = AccountingBookKinds.Adjustment, Status = AccountingBookStatuses.Active,
            CreatedByUserId = actor, CreatedAtUtc = now
        };
    }
}

public sealed class AccountingBookPeriod
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid BookId { get; private set; }
    public Guid PeriodId { get; private set; }
    public string Status { get; private set; } = AccountingBookPeriodStatuses.Open;
    public Guid? ClosedByUserId { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public string? CloseNote { get; private set; }
    public long Version { get; private set; } = 1;

    private AccountingBookPeriod() { }

    public static async Task<AccountingBookPeriod?> LockAsync(AtheraDbContext db, Guid tenantId, Guid entityId,
        Guid bookId, Guid periodId, CancellationToken ct) =>
        (await db.AccountingBookPeriods.FromSqlInterpolated($"""
            SELECT * FROM gl.accounting_book_periods
            WHERE tenant_id = {tenantId} AND legal_entity_id = {entityId} AND book_id = {bookId} AND period_id = {periodId}
            FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();

    public static AccountingBookPeriod Open(Guid tenantId, Guid legalEntityId, Guid bookId, Guid periodId) => new()
    {
        TenantId = tenantId, LegalEntityId = legalEntityId, BookId = bookId, PeriodId = periodId
    };

    public void Close(Guid actor, string note, DateTimeOffset now)
    {
        if (Status != AccountingBookPeriodStatuses.Open)
            throw new InvalidOperationException("accounting_book_period_not_open: The book period is already closed.");
        ClosedByUserId = GuardValidation.RequireNonEmptyGuid(actor, nameof(actor));
        CloseNote = GuardValidation.RequireName(note, nameof(note), 300);
        ClosedAtUtc = now;
        Status = AccountingBookPeriodStatuses.Closed;
        Version++;
    }

    public void Reopen(string reason)
    {
        if (Status != AccountingBookPeriodStatuses.Closed)
            throw new InvalidOperationException("accounting_book_period_not_closed: The book period is not closed.");
        CloseNote = GuardValidation.RequireName(reason, nameof(reason), 300);
        Status = AccountingBookPeriodStatuses.Open;
        ClosedByUserId = null;
        ClosedAtUtc = null;
        Version++;
    }
}

public sealed record AccountingBookDto(Guid BookId, Guid LegalEntityId, string Code, string Name, string Kind, string Status);
public sealed record AccountingBookPeriodDto(Guid PeriodId, string PeriodCode, int FiscalYear, int PeriodNumber, string Status,
    Guid? ClosedByUserId, DateTimeOffset? ClosedAtUtc, string? CloseNote, long Version);
public sealed record AccountingBookListResponse(IReadOnlyList<AccountingBookDto> Items);
public sealed record AccountingBookPeriodListResponse(IReadOnlyList<AccountingBookPeriodDto> Items);
