using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.Cash;

public sealed class BankStatementClose
{
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid BankStatementId { get; private set; }
    public Guid GlAccountId { get; private set; }
    public decimal LedgerBalance { get; private set; }
    public Guid ReconciledByUserId { get; private set; }
    public DateTimeOffset ReconciledAtUtc { get; private set; }
    public string Reason { get; private set; } = "";

    private BankStatementClose() { }

    public static BankStatementClose Record(BankStatement statement, BankAccount account, decimal ledgerBalance,
        Guid actor, DateTimeOffset now, string reason) =>
        new()
        {
            TenantId = statement.TenantId, LegalEntityId = statement.LegalEntityId, BankStatementId = statement.BankStatementId,
            GlAccountId = account.GlAccountId, LedgerBalance = ledgerBalance, ReconciledByUserId = actor,
            ReconciledAtUtc = now, Reason = reason
        };

    public static Task LockAsync(AtheraDbContext db, Guid statementId, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext('bank-statement-close'), hashtext({statementId.ToString("D")}))", ct);

    public static async Task<bool> IsFrozenAsync(AtheraDbContext db, BankStatementLine line, CancellationToken ct)
    {
        await LockAsync(db, line.BankStatementId, ct);
        return await db.BankStatementCloses.AnyAsync(c => c.TenantId == line.TenantId && c.LegalEntityId == line.LegalEntityId
            && c.BankStatementId == line.BankStatementId, ct);
    }

    public static Task<decimal> LedgerBalanceAsync(AtheraDbContext db, BankStatement statement, BankAccount bank,
        string functionalCurrency, CancellationToken ct)
    {
        var lines =
            from l in db.JournalLines
            join j in db.JournalEntries on new { l.TenantId, l.LegalEntityId, l.JournalId }
                equals new { j.TenantId, j.LegalEntityId, j.JournalId }
            where j.TenantId == statement.TenantId && j.LegalEntityId == statement.LegalEntityId
                && j.AccountingBookId == null && j.PostingDate <= statement.StatementDate && l.AccountId == bank.GlAccountId
            select l;
        return statement.CurrencyCode == functionalCurrency
            ? lines.SumAsync(l => l.DebitAmount - l.CreditAmount, ct)
            : lines.Where(l => l.TransactionCurrencyCode == statement.CurrencyCode)
                .SumAsync(l => (l.TransactionDebitAmount ?? 0m) - (l.TransactionCreditAmount ?? 0m), ct);
    }
}
