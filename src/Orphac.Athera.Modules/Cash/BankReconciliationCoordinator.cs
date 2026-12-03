using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Integration;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Cash;

public sealed record BankStatementLineInput(
    DateOnly ValueDate,
    string Direction,
    decimal Amount,
    string BankReference,
    string? CounterpartyName,
    string Description);

public sealed class BankStatementImportLimitException : ArgumentException
{
    public BankStatementImportLimitException(string message) : base(message)
    {
    }
}

public static class BankStatementImportLimits
{
    public const long MaxRequestBodyBytes = 8L * 1024 * 1024;
    public const int MaxCsvEncodedBytes = 1024 * 1024;
    public const int MaxCsvDecodedBytes = 1024 * 1024;
    public const int MaxTransactionLines = 1000;
    public const int MaxCsvColumns = 64;
    public const int MaxFieldCharacters = 300;
    private const int MaxCsvDelimitersPerRecord =
        (MaxCsvColumns * MaxFieldCharacters) + MaxCsvColumns - 1;

    public static void ValidatePayload(string? csvContent, IReadOnlyList<BankStatementLineInput>? lines)
    {
        if (csvContent is not null)
        {
            ValidateCsvContent(csvContent);
        }

        if (lines is not null)
        {
            ValidateRowCount(lines.Count);
            foreach (var line in lines)
            {
                ValidateLine(line);
            }
        }
    }

    public static void ValidateCsvContent(string csvContent)
    {
        if ((long)csvContent.Length * sizeof(char) > MaxCsvDecodedBytes)
        {
            throw new BankStatementImportLimitException(
                $"Bank statement CSV exceeds the {MaxCsvDecodedBytes}-byte decoded-text limit.");
        }

        if (Encoding.UTF8.GetByteCount(csvContent) > MaxCsvEncodedBytes)
        {
            throw new BankStatementImportLimitException(
                $"Bank statement CSV exceeds the {MaxCsvEncodedBytes}-byte UTF-8 limit.");
        }
    }

    public static void ValidateRowCount(int count)
    {
        if (count > MaxTransactionLines)
        {
            throw new BankStatementImportLimitException(
                $"Bank statement imports cannot exceed {MaxTransactionLines} transaction lines.");
        }
    }

    public static void ValidateCsvShape(string csvContent, char delimiter)
    {
        var columns = 1;
        var fieldCharacters = 0;
        var delimiters = 0;
        var inQuotes = false;
        var onlyWhitespaceBeforeQuote = true;

        for (var i = 0; i < csvContent.Length; i++)
        {
            var current = csvContent[i];
            if (i == 0 && current == '\uFEFF')
            {
                continue;
            }

            if (current == delimiter && ++delimiters > MaxCsvDelimitersPerRecord)
            {
                throw new BankStatementImportLimitException(
                    $"Bank statement CSV records cannot exceed {MaxCsvDelimitersPerRecord} delimiter characters.");
            }

            if (inQuotes)
            {
                if (current == '"')
                {
                    if (i + 1 < csvContent.Length && csvContent[i + 1] == '"')
                    {
                        fieldCharacters++;
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    fieldCharacters++;
                }

                ValidateFieldLength(fieldCharacters);
                continue;
            }

            if (current == '"' && onlyWhitespaceBeforeQuote)
            {
                inQuotes = true;
            }
            else if (current == delimiter)
            {
                ValidateColumnCount(++columns);
                fieldCharacters = 0;
                onlyWhitespaceBeforeQuote = true;
            }
            else if (current is '\r' or '\n')
            {
                columns = 1;
                fieldCharacters = 0;
                delimiters = 0;
                onlyWhitespaceBeforeQuote = true;
            }
            else
            {
                fieldCharacters++;
                onlyWhitespaceBeforeQuote &= char.IsWhiteSpace(current);
            }

            ValidateFieldLength(fieldCharacters);
        }
    }

    public static void ValidateCsvRecord(string[] fields, long rowNumber)
    {
        ValidateColumnCount(fields.Length);
        foreach (var field in fields)
        {
            if (field.Length > MaxFieldCharacters)
            {
                throw new BankStatementImportLimitException(
                    $"CSV row {rowNumber} contains a field longer than {MaxFieldCharacters} characters.");
            }
        }
    }

    public static void ValidateLine(BankStatementLineInput line)
    {
        ValidateField(line.Direction, nameof(line.Direction));
        ValidateField(line.BankReference, nameof(line.BankReference));
        ValidateField(line.CounterpartyName, nameof(line.CounterpartyName));
        ValidateField(line.Description, nameof(line.Description));
    }

    private static void ValidateColumnCount(int count)
    {
        if (count > MaxCsvColumns)
        {
            throw new BankStatementImportLimitException(
                $"Bank statement CSV rows cannot exceed {MaxCsvColumns} columns.");
        }
    }

    private static void ValidateFieldLength(int count)
    {
        if (count > MaxFieldCharacters)
        {
            throw new BankStatementImportLimitException(
                $"Bank statement CSV contains a field exceeding the {MaxFieldCharacters}-character decoded limit.");
        }
    }

    private static void ValidateField(string? value, string name)
    {
        if (value?.Length > MaxFieldCharacters)
        {
            throw new BankStatementImportLimitException(
                $"Bank statement field {name} cannot exceed {MaxFieldCharacters} characters.");
        }
    }
}

public sealed record ImportBankStatementCommand(
    Guid TenantId,
    Guid LegalEntityId,
    Guid BankAccountId,
    string StatementReference,
    DateOnly StatementDate,
    decimal OpeningBalance,
    decimal ClosingBalance,
    string? CsvContent,
    IReadOnlyList<BankStatementLineInput>? Lines,
    Guid ActorUserId,
    DateTimeOffset NowUtc,
    BankCsvProfile? CsvProfile = null);

public sealed record BankStatementImportOutcome(
    bool Succeeded,
    int FailureHttpStatus,
    string? ErrorCode,
    string? ErrorDetail,
    BankStatement? Statement,
    IReadOnlyList<BankStatementLine> Lines)
{
    public static BankStatementImportOutcome Fail(int status, string code, string detail) =>
        new(false, status, code, detail, null, Array.Empty<BankStatementLine>());

    public static BankStatementImportOutcome Success(BankStatement statement, IReadOnlyList<BankStatementLine> lines) =>
        new(true, 201, null, null, statement, lines);
}

public sealed record ReconcileBankLineCommand(
    Guid TenantId,
    Guid LegalEntityId,
    string ExpectedFunctionalCurrencyCode,
    Guid BankStatementLineId,
    Guid SupplierPaymentId,
    DateOnly PostingDate,
    decimal? MatchedAmount,
    string IdempotencyKey,
    Guid ActorUserId,
    DateTimeOffset NowUtc,
    Func<Task>? OnAfterGlPostedBeforeCommitAsync = null);

public sealed record ReverseBankMatchCommand(
    Guid TenantId,
    Guid LegalEntityId,
    string ExpectedFunctionalCurrencyCode,
    Guid BankPaymentMatchId,
    DateOnly ReversalPostingDate,
    string Reason,
    Guid ActorUserId,
    DateTimeOffset NowUtc);

public sealed record BankReconciliationOutcome(
    bool Succeeded,
    bool IdempotentReplay,
    int FailureHttpStatus,
    string? ErrorCode,
    string? ErrorDetail,
    BankPaymentMatch? Match,
    BankStatementLine? StatementLine,
    SupplierPayment? Payment,
    JournalEntry? Journal)
{
    public static BankReconciliationOutcome Fail(int status, string code, string detail) =>
        new(false, false, status, code, detail, null, null, null, null);

    public static BankReconciliationOutcome Success(
        BankPaymentMatch match,
        BankStatementLine line,
        SupplierPayment payment,
        JournalEntry? journal,
        bool replay = false) =>
        new(true, replay, replay ? 200 : 201, null, null, match, line, payment, journal);
}

public static class BankReconciliationCoordinator
{
    public static IReadOnlyList<BankStatementLineInput> ParseCsvLines(string csvContent)
    {
        BankStatementImportLimits.ValidateCsvContent(csvContent);
        if (string.IsNullOrWhiteSpace(csvContent))
        {
            return Array.Empty<BankStatementLineInput>();
        }

        BankStatementImportLimits.ValidateCsvShape(csvContent, ',');
        var results = new List<BankStatementLineInput>();
        using var reader = new StringReader(csvContent);
        var rowNumber = 0;

        while (reader.ReadLine() is { } line)
        {
            rowNumber++;
            var rawRow = line.Trim();
            if (rawRow.Length == 0)
            {
                continue;
            }

            if (rawRow.StartsWith('#'))
            {
                continue;
            }

            var cols = rawRow.Split(',', BankStatementImportLimits.MaxCsvColumns + 1, StringSplitOptions.TrimEntries);
            BankStatementImportLimits.ValidateCsvRecord(cols, rowNumber);
            if (cols.Length < 4)
            {
                throw new ArgumentException($"Invalid CSV bank statement row '{rawRow}'. Expected: ValueDate,Direction,Amount,BankReference[,Counterparty,Description].");
            }

            if (cols[0].Equals("ValueDate", StringComparison.OrdinalIgnoreCase) ||
                cols[0].Equals("Date", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!DateOnly.TryParseExact(cols[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var valueDate))
            {
                throw new ArgumentException($"Invalid ValueDate '{cols[0]}'. Expected yyyy-MM-dd.");
            }

            if (!decimal.TryParse(cols[2], NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            {
                throw new ArgumentException($"Invalid statement amount '{cols[2]}'.");
            }

            var counterparty = cols.Length > 4 ? cols[4] : null;
            var description = cols.Length > 5 ? string.Join(", ", cols.Skip(5)) : $"{cols[1].ToUpperInvariant()} {cols[3]}";

            BankStatementImportLimits.ValidateRowCount(results.Count + 1);
            var result = new BankStatementLineInput(valueDate, cols[1], amount, cols[3], counterparty, description);
            BankStatementImportLimits.ValidateLine(result);
            results.Add(result);
        }

        return results;
    }

    public static async Task<BankStatementImportOutcome> ImportBankStatementAsync(
        AtheraDbContext db,
        ImportBankStatementCommand cmd,
        CancellationToken ct)
    {
        var tx = db.Database.CurrentTransaction ?? throw new InvalidOperationException("ImportBankStatementAsync requires active entity transaction.");
        try
        {
            BankStatementImportLimits.ValidatePayload(cmd.CsvContent, cmd.Lines);
        }
        catch (BankStatementImportLimitException ex)
        {
            return BankStatementImportOutcome.Fail(413, "bank_statement_import_too_large", ex.Message);
        }

        const string sp = "sp_import_bank_statement";
        await tx.CreateSavepointAsync(sp, ct);

        try
        {
            await LockStatementAccountAsync(db, cmd.BankAccountId, ct);
            var bankAccount = await db.BankAccounts.SingleOrDefaultAsync(
                b => b.TenantId == cmd.TenantId && b.LegalEntityId == cmd.LegalEntityId && b.BankAccountId == cmd.BankAccountId,
                ct);
            if (bankAccount is null || bankAccount.Status != MasterStatuses.Active)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankStatementImportOutcome.Fail(400, "invalid_bank_account", "Active bank account was not found in this legal entity.");
            }

            var cleanRef = GuardValidation.RequireName(cmd.StatementReference, nameof(cmd.StatementReference), 100);
            var statements = db.BankStatements.AsNoTracking().Where(s => s.TenantId == cmd.TenantId &&
                     s.LegalEntityId == cmd.LegalEntityId &&
                     s.BankAccountId == bankAccount.BankAccountId);
            var duplicateStatement = await statements.AnyAsync(s => s.StatementReference == cleanRef, ct);
            if (duplicateStatement)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankStatementImportOutcome.Fail(
                    409,
                    "duplicate_bank_statement_reference",
                    $"Bank statement reference '{cleanRef}' was already imported for bank account '{bankAccount.AccountCode}'.");
            }

            var hasCsv = !string.IsNullOrWhiteSpace(cmd.CsvContent);
            if ((hasCsv && cmd.Lines is { Count: > 0 }) || (!hasCsv && cmd.CsvProfile is not null))
                throw new ArgumentException("Provide either CSV (with an optional CSV profile) or structured lines.");
            var profile = hasCsv ? cmd.CsvProfile ?? bankAccount.GetCsvProfile() : null;
            var parsedInputs = hasCsv
                ? profile?.Parse(cmd.CsvContent!) ?? ParseCsvLines(cmd.CsvContent!)
                : cmd.Lines ?? [];
            if (parsedInputs.Count == 0)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankStatementImportOutcome.Fail(400, "statement_lines_required", "Provide at least one valid bank statement line or CSV row.");
            }

            var rawPayload = hasCsv ? cmd.CsvContent! : JsonSerializer.Serialize(parsedInputs);
            var payloadHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawPayload)));
            if (await statements.AnyAsync(s => s.PayloadSha256 == payloadHash, ct))
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankStatementImportOutcome.Fail(409, "duplicate_bank_statement_payload", "The same statement content was previously imported for this bank account.");
            }

            var statementId = Guid.NewGuid();
            var lines = new List<BankStatementLine>(parsedInputs.Count);
            var fingerprints = new HashSet<string>(StringComparer.Ordinal);
            decimal debitSum = 0m;
            decimal creditSum = 0m;

            for (var i = 0; i < parsedInputs.Count; i++)
            {
                var input = parsedInputs[i];
                RequireStatementPrecision(input.Amount);
                var line = BankStatementLine.Create(
                    Guid.NewGuid(),
                    cmd.TenantId,
                    cmd.LegalEntityId,
                    statementId,
                    bankAccount.BankAccountId,
                    i + 1,
                    input.ValueDate,
                    input.Direction,
                    input.Amount,
                    input.BankReference,
                    input.CounterpartyName,
                    input.Description,
                    cmd.NowUtc);

                if (!fingerprints.Add(line.LineFingerprintSha256))
                {
                    await tx.RollbackToSavepointAsync(sp, ct);
                    return BankStatementImportOutcome.Fail(
                        409,
                        "duplicate_bank_statement_line",
                        $"Statement contains duplicate transaction fingerprint for reference '{line.BankReference}'.");
                }

                if (line.Direction == BankStatementLineDirections.Debit) debitSum += line.Amount;
                else creditSum += line.Amount;

                lines.Add(line);
            }

            var existingFingerprints = await db.BankStatementLines.AsNoTracking()
                .Where(l => l.TenantId == cmd.TenantId &&
                            l.LegalEntityId == cmd.LegalEntityId &&
                            l.BankAccountId == bankAccount.BankAccountId &&
                            fingerprints.Contains(l.LineFingerprintSha256))
                .Select(l => l.BankReference)
                .ToListAsync(ct);

            if (existingFingerprints.Count > 0)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankStatementImportOutcome.Fail(
                    409,
                    "duplicate_bank_statement_line",
                    $"Duplicate statement transaction detected (reference '{existingFingerprints[0]}') — previously imported line cannot be re-imported to settle twice.");
            }

            RequireStatementPrecision(cmd.OpeningBalance);
            RequireStatementPrecision(cmd.ClosingBalance);
            RequireStatementPrecision(debitSum);
            RequireStatementPrecision(creditSum);
            if (cmd.OpeningBalance + creditSum - debitSum != cmd.ClosingBalance)
                throw new ArgumentException("Statement opening balance plus credits less debits must equal closing balance.");
            var previous = await statements.OrderByDescending(s => s.StatementDate)
                .ThenByDescending(s => s.StatementNumber.Length).ThenByDescending(s => s.StatementNumber)
                .Select(s => new { s.StatementDate, s.ClosingBalance }).FirstOrDefaultAsync(ct);
            if (previous is not null && (cmd.StatementDate < previous.StatementDate || cmd.OpeningBalance != previous.ClosingBalance))
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankStatementImportOutcome.Fail(409, "bank_statement_discontinuity",
                    "Append statements in date order with an opening balance equal to the previous closing balance.");
            }

            var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(
                db, "cash.statement_sequences", cmd.TenantId, cmd.LegalEntityId, cmd.StatementDate.Year, ct);
            var statementNumber = $"BST-{cmd.StatementDate.Year:D4}-{seq:D5}";

            var sourceFormat = hasCsv ? "CSV_UPLOAD" : "MANUAL_STAGE";

            var statement = BankStatement.RecordImport(
                statementId,
                cmd.TenantId,
                cmd.LegalEntityId,
                statementNumber,
                bankAccount,
                cleanRef,
                cmd.StatementDate,
                cmd.OpeningBalance,
                cmd.ClosingBalance,
                debitSum,
                creditSum,
                lines.Count,
                sourceFormat,
                rawPayload,
                cmd.ActorUserId,
                cmd.NowUtc);

            db.BankStatements.Add(statement);
            db.BankStatementLines.AddRange(lines);

            db.AuditEvents.Add(AuditEvent.Append(
                Guid.NewGuid(),
                cmd.TenantId,
                cmd.LegalEntityId,
                cmd.ActorUserId,
                "CASH_BANK_STATEMENT_IMPORTED",
                "BANK_STATEMENT",
                statement.BankStatementId.ToString("D"),
                $"Imported statement {statement.StatementNumber} ({cleanRef}) for {bankAccount.AccountCode}: {lines.Count} line(s), DEBIT={debitSum:N0} IDR",
                JsonSerializer.Serialize(new { statement.BankStatementId, statement.StatementNumber, cleanRef, Lines = lines.Count, DebitSum = debitSum, CsvProfile = profile }),
                cmd.NowUtc));

            await db.SaveChangesAsync(ct);
            await tx.ReleaseSavepointAsync(sp, ct);
            return BankStatementImportOutcome.Success(statement, lines);
        }
        catch (BankStatementImportLimitException ex)
        {
            await tx.RollbackToSavepointAsync(sp, ct);
            return BankStatementImportOutcome.Fail(413, "bank_statement_import_too_large", ex.Message);
        }
        catch (ArgumentException ex)
        {
            await tx.RollbackToSavepointAsync(sp, ct);
            return BankStatementImportOutcome.Fail(400, "statement_validation_failed", ex.Message);
        }
    }

    private static void RequireStatementPrecision(decimal value)
    {
        if (value <= -100_000_000_000_000m || value >= 100_000_000_000_000m || decimal.Round(value, 4) != value)
            throw new ArgumentException("Statement amounts must fit the 18-digit, four-decimal ledger precision exactly.");
    }

    public static Task LockStatementAccountAsync(AtheraDbContext db, Guid bankAccountId, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext('bank-statement-import'), hashtext({bankAccountId.ToString("D")}))", ct);

    public static async Task<BankReconciliationOutcome> ReconcileStatementLineAsync(
        AtheraDbContext db,
        ReconcileBankLineCommand cmd,
        CancellationToken ct)
    {
        var tx = db.Database.CurrentTransaction ?? throw new InvalidOperationException("ReconcileStatementLineAsync requires active entity transaction.");
        const string sp = "sp_reconcile_bank_line";
        await tx.CreateSavepointAsync(sp, ct);

        try
        {
            var idempKey = GuardValidation.RequireName(cmd.IdempotencyKey, nameof(cmd.IdempotencyKey), 80);

            var existingMatch = await db.BankPaymentMatches.SingleOrDefaultAsync(
                m => m.TenantId == cmd.TenantId && m.LegalEntityId == cmd.LegalEntityId && m.MatchIdempotencyKey == idempKey,
                ct);
            if (existingMatch is not null)
            {
                var lineSnap = await db.BankStatementLines.AsNoTracking().SingleAsync(
                    l => l.TenantId == cmd.TenantId && l.LegalEntityId == cmd.LegalEntityId && l.BankStatementLineId == existingMatch.BankStatementLineId, ct);
                var paySnap = await db.SupplierPayments.AsNoTracking().SingleAsync(
                    p => p.TenantId == cmd.TenantId && p.LegalEntityId == cmd.LegalEntityId && p.SupplierPaymentId == existingMatch.SupplierPaymentId, ct);
                var jrnSnap = await db.JournalEntries.AsNoTracking().SingleOrDefaultAsync(
                    j => j.TenantId == cmd.TenantId && j.LegalEntityId == cmd.LegalEntityId && j.JournalId == existingMatch.ClearingGlJournalId, ct);
                await tx.ReleaseSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Success(existingMatch, lineSnap, paySnap, jrnSnap, replay: true);
            }

            var line = (await db.BankStatementLines
                .FromSqlInterpolated(
                    $"""
                    SELECT * FROM cash.bank_statement_lines
                    WHERE tenant_id = {cmd.TenantId}
                      AND legal_entity_id = {cmd.LegalEntityId}
                      AND bank_statement_line_id = {cmd.BankStatementLineId}
                    FOR UPDATE
                    """)
                .ToListAsync(ct))
                .SingleOrDefault();

            if (line is null)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(404, "statement_line_not_found", "Bank statement line was not found in this legal entity.");
            }

            if (await BankStatementClose.IsFrozenAsync(db, line, ct))
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(409, "bank_statement_frozen", "A reconciled statement cannot be changed.");
            }

            var payment = await CashCoordinatorHelpers.LockPaymentForUpdateAsync(db, cmd.TenantId, cmd.LegalEntityId, cmd.SupplierPaymentId, ct);
            if (payment is null)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(404, "payment_not_found", "Supplier payment was not found in this legal entity.");
            }

            // Re-check idempotency after acquiring row locks so simultaneous duplicate retries return clean replay.
            var concurrentMatch = await db.BankPaymentMatches.SingleOrDefaultAsync(
                m => m.TenantId == cmd.TenantId && m.LegalEntityId == cmd.LegalEntityId && m.MatchIdempotencyKey == idempKey,
                ct);
            if (concurrentMatch is not null)
            {
                var cJrn = await db.JournalEntries.AsNoTracking().SingleOrDefaultAsync(
                    j => j.TenantId == cmd.TenantId && j.LegalEntityId == cmd.LegalEntityId && j.JournalId == concurrentMatch.ClearingGlJournalId, ct);
                await tx.ReleaseSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Success(concurrentMatch, line, payment, cJrn, replay: true);
            }

            if (payment.BankAccountId != line.BankAccountId)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(409, "bank_account_mismatch", "Statement line belongs to a different bank account than the released payment.");
            }

            var amountToMatch = cmd.MatchedAmount.HasValue
                ? decimal.Round(cmd.MatchedAmount.Value, 4, MidpointRounding.AwayFromZero)
                : Math.Min(line.UnmatchedAmount, payment.RemainingClearingAmount);

            if (amountToMatch <= 0m)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(409, "statement_line_or_payment_already_settled", "No open unmatched statement balance or outbound clearing balance remains to match.");
            }

            line.ApplyMatch(amountToMatch, cmd.NowUtc);
            var clearingFunc = payment.ApplyBankReconciliation(amountToMatch, cmd.NowUtc);

            var bankAccount = await db.BankAccounts.AsNoTracking().SingleAsync(
                b => b.TenantId == cmd.TenantId && b.LegalEntityId == cmd.LegalEntityId && b.BankAccountId == payment.BankAccountId, ct);

            var funcCcy = GuardValidation.RequireExactIsoCode(cmd.ExpectedFunctionalCurrencyCode, "IDR", 3, nameof(cmd.ExpectedFunctionalCurrencyCode));
            var isFxMatch = !string.Equals(bankAccount.CurrencyCode, funcCcy, StringComparison.Ordinal);
            decimal matchRate = 1m;
            if (isFxMatch)
            {
                var (resRate, rateErr) = await CurrencyService.ResolveApprovedRateAsync(
                    db, cmd.TenantId, bankAccount.CurrencyCode, funcCcy, ExchangeRateTypes.Accounting, cmd.PostingDate, ct);
                if (rateErr is not null || resRate is null)
                {
                    await tx.RollbackToSavepointAsync(sp, ct);
                    return BankReconciliationOutcome.Fail(rateErr?.Status ?? 409, rateErr?.Code ?? "fx_rate_not_found",
                        rateErr?.Message ?? $"No approved ACCOUNTING rate found for {bankAccount.CurrencyCode}/{funcCcy}.");
                }

                matchRate = resRate.Rate;
            }

            var bankFunc = isFxMatch ? FxConversion.ConvertToFunctional(amountToMatch, matchRate, 4) : amountToMatch;
            var fxDelta = decimal.Round(clearingFunc - bankFunc, 4, MidpointRounding.AwayFromZero);

            var matchId = Guid.NewGuid();
            var seq = await InventoryValuationService.IncrementEntityYearSequenceAsync(
                db, "cash.match_sequences", cmd.TenantId, cmd.LegalEntityId, cmd.PostingDate.Year, ct);
            var matchNumber = $"BMK-{cmd.PostingDate.Year:D4}-{seq:D5}";

            var journalLines = new List<GlJournalLineInput>
            {
                new(bankAccount.ClearingGlAccountId, $"Clear outbound clearing {matchNumber} ({payment.PaymentNumber ?? payment.DraftCode})",
                    DebitAmount: clearingFunc, CreditAmount: 0m, PartnerId: payment.SupplierPartnerId,
                    TransactionCurrencyCode: isFxMatch ? bankAccount.CurrencyCode : null,
                    ExchangeRate: isFxMatch ? (payment.ExchangeRate > 0m ? payment.ExchangeRate : matchRate) : null,
                    TransactionDebitAmount: isFxMatch ? amountToMatch : null,
                    TransactionCreditAmount: isFxMatch ? 0m : null),
                new(bankAccount.GlAccountId, $"Bank settlement {matchNumber} ({bankAccount.AccountCode} Ref:{line.BankReference})",
                    DebitAmount: 0m, CreditAmount: bankFunc, PartnerId: payment.SupplierPartnerId,
                    TransactionCurrencyCode: isFxMatch ? bankAccount.CurrencyCode : null,
                    ExchangeRate: isFxMatch ? matchRate : null,
                    TransactionDebitAmount: isFxMatch ? 0m : null,
                    TransactionCreditAmount: isFxMatch ? amountToMatch : null)
            };

            if (fxDelta != 0m)
            {
                var purpose = fxDelta > 0m ? GlMappingPurposes.FxRealizedGain : GlMappingPurposes.FxRealizedLoss;
                var fxAccId = await db.AccountMappings.AsNoTracking()
                    .Where(m => m.TenantId == cmd.TenantId && m.LegalEntityId == cmd.LegalEntityId && m.PurposeCode == purpose)
                    .Select(m => (Guid?)m.AccountId)
                    .SingleOrDefaultAsync(ct);
                if (!fxAccId.HasValue)
                {
                    await tx.RollbackToSavepointAsync(sp, ct);
                    return BankReconciliationOutcome.Fail(409, $"missing_{purpose.ToLowerInvariant()}_mapping", $"Entity GL mapping {purpose} is required for FX bank clearing.");
                }

                journalLines.Add(fxDelta > 0m
                    ? new GlJournalLineInput(fxAccId.Value, $"Realized FX Gain on bank match {matchNumber}", 0m, fxDelta, PartnerId: payment.SupplierPartnerId)
                    : new GlJournalLineInput(fxAccId.Value, $"Realized FX Loss on bank match {matchNumber}", Math.Abs(fxDelta), 0m, PartnerId: payment.SupplierPartnerId));
            }

            var jrnOutcome = await GlPostingKernel.PostJournalAsync(
                db,
                new GlPostJournalCommand(
                    cmd.TenantId,
                    cmd.LegalEntityId,
                    funcCcy,
                    cmd.PostingDate,
                    bankAccount.CurrencyCode,
                    $"Bank statement match {matchNumber}: {payment.PaymentNumber ?? payment.DraftCode} <-> {line.BankReference}",
                    "CASH",
                    "BANK_PAYMENT_RECONCILIATION",
                    matchId.ToString("D"),
                    $"cash:bank-match:{matchId:D}",
                    journalLines,
                    cmd.ActorUserId,
                    cmd.NowUtc),
                ct);

            if (!jrnOutcome.Succeeded || jrnOutcome.Journal is null)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(jrnOutcome.FailureHttpStatus, jrnOutcome.ErrorCode ?? "gl_posting_failed", jrnOutcome.ErrorDetail ?? "GL bank clearing failed.");
            }

            var match = BankPaymentMatch.Record(
                matchId,
                cmd.TenantId,
                cmd.LegalEntityId,
                matchNumber,
                line,
                payment.SupplierPaymentId,
                cmd.PostingDate,
                amountToMatch,
                idempKey,
                jrnOutcome.Journal.JournalId,
                cmd.ActorUserId,
                cmd.NowUtc);
            db.BankPaymentMatches.Add(match);

            var payload = JsonSerializer.Serialize(new
            {
                match.BankPaymentMatchId,
                match.MatchNumber,
                payment.SupplierPaymentId,
                payment.PaymentNumber,
                line.BankStatementLineId,
                line.BankReference,
                amountToMatch,
                jrnOutcome.Journal.JournalId,
                jrnOutcome.Journal.JournalNumber
            });

            db.AuditEvents.Add(AuditEvent.Append(
                Guid.NewGuid(),
                cmd.TenantId,
                cmd.LegalEntityId,
                cmd.ActorUserId,
                "CASH_BANK_PAYMENT_RECONCILED",
                "BANK_PAYMENT_MATCH",
                match.BankPaymentMatchId.ToString("D"),
                $"Reconciled {match.MatchNumber}: {payment.PaymentNumber ?? payment.DraftCode} vs {line.BankReference} ({amountToMatch:N0} {bankAccount.CurrencyCode}) -> {jrnOutcome.Journal.JournalNumber} (Dr 1120 / Cr 1110)",
                payload,
                cmd.NowUtc));

            db.OutboxMessages.Add(OutboxMessage.Create(
                Guid.NewGuid(),
                cmd.TenantId,
                cmd.LegalEntityId,
                "cash.bank_payment.reconciled.v1",
                $"cash:bank-match:{match.BankPaymentMatchId:D}",
                payload,
                cmd.NowUtc));

            await db.SaveChangesAsync(ct);

            if (cmd.OnAfterGlPostedBeforeCommitAsync is not null)
            {
                await cmd.OnAfterGlPostedBeforeCommitAsync();
            }

            await tx.ReleaseSavepointAsync(sp, ct);
            return BankReconciliationOutcome.Success(match, line, payment, jrnOutcome.Journal);
        }
        catch (ArgumentException ex)
        {
            await tx.RollbackToSavepointAsync(sp, ct);
            return BankReconciliationOutcome.Fail(400, "reconcile_validation_failed", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            await tx.RollbackToSavepointAsync(sp, ct);
            var (status, code, detail) = CashCoordinatorHelpers.ClassifyDomainError(ex);
            return BankReconciliationOutcome.Fail(status, code, detail);
        }
        catch
        {
            await tx.RollbackToSavepointAsync(sp, ct);
            throw;
        }
    }

    public static async Task<BankReconciliationOutcome> ReverseBankMatchAsync(
        AtheraDbContext db,
        ReverseBankMatchCommand cmd,
        CancellationToken ct)
    {
        var tx = db.Database.CurrentTransaction ?? throw new InvalidOperationException("ReverseBankMatchAsync requires active entity transaction.");
        const string sp = "sp_reverse_bank_match";
        await tx.CreateSavepointAsync(sp, ct);

        try
        {
            var match = (await db.BankPaymentMatches
                .FromSqlInterpolated(
                    $"""
                    SELECT * FROM cash.bank_payment_matches
                    WHERE tenant_id = {cmd.TenantId}
                      AND legal_entity_id = {cmd.LegalEntityId}
                      AND bank_payment_match_id = {cmd.BankPaymentMatchId}
                    FOR UPDATE
                    """)
                .ToListAsync(ct))
                .SingleOrDefault();

            if (match is null)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(404, "bank_match_not_found", "Bank payment match was not found.");
            }

            if (match.Status != BankPaymentMatchStatuses.Posted)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(409, "match_already_reversed", $"Bank payment match '{match.MatchNumber}' is already '{match.Status}'.");
            }

            var line = (await db.BankStatementLines
                .FromSqlInterpolated(
                    $"""
                    SELECT * FROM cash.bank_statement_lines
                    WHERE tenant_id = {cmd.TenantId}
                      AND legal_entity_id = {cmd.LegalEntityId}
                      AND bank_statement_line_id = {match.BankStatementLineId}
                    FOR UPDATE
                    """)
                .ToListAsync(ct))
                .Single();

            if (await BankStatementClose.IsFrozenAsync(db, line, ct))
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(409, "bank_statement_frozen", "A reconciled statement cannot be changed.");
            }

            var payment = await CashCoordinatorHelpers.LockPaymentForUpdateAsync(db, cmd.TenantId, cmd.LegalEntityId, match.SupplierPaymentId, ct)
                ?? throw new InvalidOperationException("linked_payment_missing");

            var revOutcome = await GlPostingKernel.ReverseJournalAsync(
                db,
                new GlReverseJournalCommand(
                    cmd.TenantId,
                    cmd.LegalEntityId,
                    cmd.ExpectedFunctionalCurrencyCode,
                    match.ClearingGlJournalId,
                    cmd.ReversalPostingDate,
                    $"Reverse bank match {match.MatchNumber}: {cmd.Reason}",
                    cmd.ActorUserId,
                    cmd.NowUtc),
                ct);

            if (!revOutcome.Succeeded || revOutcome.Journal is null)
            {
                await tx.RollbackToSavepointAsync(sp, ct);
                return BankReconciliationOutcome.Fail(revOutcome.FailureHttpStatus, revOutcome.ErrorCode ?? "gl_reversal_failed", revOutcome.ErrorDetail ?? "GL reversal failed.");
            }

            match.MarkReversed(revOutcome.Journal.JournalId, cmd.Reason, cmd.ActorUserId, cmd.NowUtc);
            line.ReverseMatch(match.MatchedAmount, cmd.NowUtc);
            payment.ReverseBankReconciliation(match.MatchedAmount, cmd.NowUtc);

            var payload = JsonSerializer.Serialize(new
            {
                match.BankPaymentMatchId,
                match.MatchNumber,
                payment.SupplierPaymentId,
                ReversalJournalId = revOutcome.Journal.JournalId,
                revOutcome.Journal.JournalNumber,
                cmd.Reason
            });

            db.AuditEvents.Add(AuditEvent.Append(
                Guid.NewGuid(),
                cmd.TenantId,
                cmd.LegalEntityId,
                cmd.ActorUserId,
                "CASH_BANK_RECONCILIATION_REVERSED",
                "BANK_PAYMENT_MATCH",
                match.BankPaymentMatchId.ToString("D"),
                $"Reversed bank match {match.MatchNumber} via {revOutcome.Journal.JournalNumber} (Dr 1110 / Cr 1120)",
                payload,
                cmd.NowUtc));

            db.OutboxMessages.Add(OutboxMessage.Create(
                Guid.NewGuid(),
                cmd.TenantId,
                cmd.LegalEntityId,
                "cash.bank_payment.reconciliation_reversed.v1",
                $"cash:bank-match-reverse:{match.BankPaymentMatchId:D}",
                payload,
                cmd.NowUtc));

            await db.SaveChangesAsync(ct);
            await tx.ReleaseSavepointAsync(sp, ct);
            return BankReconciliationOutcome.Success(match, line, payment, revOutcome.Journal);
        }
        catch (ArgumentException ex)
        {
            await tx.RollbackToSavepointAsync(sp, ct);
            return BankReconciliationOutcome.Fail(400, "reconcile_validation_failed", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            await tx.RollbackToSavepointAsync(sp, ct);
            var (status, code, detail) = CashCoordinatorHelpers.ClassifyDomainError(ex);
            return BankReconciliationOutcome.Fail(status, code, detail);
        }
    }
}
