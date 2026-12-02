using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Cash;

public static class BankEntryPosting
{
    public static async Task<BankStatementLine?> LockLineAsync(AtheraDbContext db, Guid tenant, Guid entity, Guid lineId, CancellationToken ct)
    {
        var lines = await db.BankStatementLines.FromSqlInterpolated($"""
            SELECT * FROM cash.bank_statement_lines
            WHERE tenant_id = {tenant} AND legal_entity_id = {entity} AND bank_statement_line_id = {lineId}
            FOR UPDATE
            """).ToListAsync(ct);
        return lines.SingleOrDefault();
    }

    public static async Task<GlPostingOutcome> PostAsync(AtheraDbContext db, BankEntryProposal proposal,
        BankStatementLine line, BankAccount bank, string functionalCurrency, Guid actor, DateTimeOffset now,
        CancellationToken ct, bool validateOnly = false)
    {
        var charge = proposal.Action == BankMatchingRule.Charge;
        if (line.Status != BankStatementLineStatuses.Unmatched || line.BankAccountId != bank.BankAccountId
            || bank.Status != MasterStatuses.Active || bank.GlAccountId != proposal.BankGlAccountId
            || (charge ? BankStatementLineDirections.Debit : BankStatementLineDirections.Credit) != line.Direction)
            return GlPostingOutcome.Fail(409, "bank_entry_source_changed", "The statement line is no longer unmatched or its bank mapping changed.");

        var expectedType = charge ? GlAccountTypes.Expense : GlAccountTypes.Revenue;
        var validOffset = await db.GlAccounts.AnyAsync(a => a.TenantId == line.TenantId && a.LegalEntityId == line.LegalEntityId
            && a.AccountId == proposal.OffsetAccountId && a.AccountType == expectedType && !a.IsControlAccount
            && a.AccountId != bank.GlAccountId && a.AccountId != bank.ClearingGlAccountId, ct);
        if (!validOffset)
            return GlPostingOutcome.Fail(409, "bank_entry_offset_invalid", $"Select a non-control {expectedType} GL account in this entity.");

        var amount = line.UnmatchedAmount;
        var foreign = bank.CurrencyCode != functionalCurrency;
        decimal rate = 1m;
        if (foreign)
        {
            var (approved, error) = await CurrencyService.ResolveApprovedRateAsync(db, line.TenantId, bank.CurrencyCode,
                functionalCurrency, ExchangeRateTypes.Accounting, line.ValueDate, ct);
            if (approved is null || error is not null)
                return GlPostingOutcome.Fail(error?.Status ?? 409, error?.Code ?? "fx_rate_not_found",
                    error?.Message ?? "An approved accounting exchange rate is required for the line value date.");
            rate = approved.Rate;
        }
        var functionalAmount = foreign ? FxConversion.ConvertToFunctional(amount, rate, 4) : amount;
        GlJournalLineInput JournalLine(Guid account, bool debit) => new(account, proposal.Action,
            debit ? functionalAmount : 0m, debit ? 0m : functionalAmount,
            DepartmentId: proposal.DepartmentId, BranchId: proposal.BranchId, ProjectId: proposal.ProjectId,
            TransactionCurrencyCode: foreign ? bank.CurrencyCode : null, ExchangeRate: foreign ? rate : null,
            TransactionDebitAmount: foreign ? (debit ? amount : 0m) : null,
            TransactionCreditAmount: foreign ? (debit ? 0m : amount) : null);

        return await GlPostingKernel.PostJournalAsync(db, new GlPostJournalCommand(line.TenantId, line.LegalEntityId,
            functionalCurrency, line.ValueDate, bank.CurrencyCode, $"{proposal.Action} · statement line {line.BankStatementLineId:D}",
            "CASH", "BANK_STATEMENT_ENTRY", line.BankStatementLineId.ToString("D"), $"cash:bank-entry:{line.BankStatementLineId:D}",
            [JournalLine(proposal.OffsetAccountId, charge), JournalLine(bank.GlAccountId, !charge)], actor, now), ct, validateOnly);
    }
}
