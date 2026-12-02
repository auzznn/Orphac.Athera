using System.Security.Cryptography;
using System.Text;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class JournalRequestKinds
{
    public const string Standard = "STANDARD";
    public const string Reversal = "REVERSAL";

    public static readonly IReadOnlyList<string> All = [Standard, Reversal];
}

public static class JournalRequestStatuses
{
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlyList<string> All = [Pending, Approved, Rejected, Cancelled];
}

public static class JournalRequestPayloadHash
{
    public static string Compute(
        string reference,
        string kind,
        DateOnly postingDate,
        string currencyCode,
        string description,
        DateOnly? autoReverseOn,
        Guid? reversalOfJournalId,
        IReadOnlyList<GlJournalLineInput> lines,
        bool useAdjustmentPeriod = false,
        Guid? accountingBookId = null)
    {
        var hasDimensions = lines.Any(l => l.DepartmentId.HasValue || l.BranchId.HasValue || l.ProjectId.HasValue);
        var hasFx = lines.Any(l => !string.IsNullOrWhiteSpace(l.TransactionCurrencyCode) || l.ExchangeRate.HasValue || l.TransactionDebitAmount.HasValue || l.TransactionCreditAmount.HasValue);
        var sb = new StringBuilder()
            .Append(reference).Append('|')
            .Append(kind).Append('|')
            .Append(postingDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)).Append('|')
            .Append(currencyCode).Append('|')
            .Append(description).Append('|')
            .Append(autoReverseOn?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty).Append('|')
            .Append(reversalOfJournalId?.ToString("D") ?? string.Empty)
            .Append(accountingBookId is { } bookId ? $"|book:{bookId:D}" : string.Empty)
            .Append(useAdjustmentPeriod ? "|adjustment" : string.Empty)
            .Append(hasFx ? "|v3" : hasDimensions ? "|v2" : string.Empty);

        foreach (var line in lines)
        {
            sb.Append('\n')
                .Append(line.AccountId.ToString("D")).Append('|')
                .Append(line.Description ?? string.Empty).Append('|')
                .Append(line.DebitAmount.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)).Append('|')
                .Append(line.CreditAmount.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)).Append('|')
                .Append(line.PartnerId?.ToString("D") ?? string.Empty).Append('|')
                .Append(line.ItemId?.ToString("D") ?? string.Empty).Append('|')
                .Append(line.TaxCodeId?.ToString("D") ?? string.Empty);
            if (hasDimensions || hasFx)
            {
                sb.Append('|')
                    .Append(line.DepartmentId?.ToString("D") ?? string.Empty).Append('|')
                    .Append(line.BranchId?.ToString("D") ?? string.Empty).Append('|')
                    .Append(line.ProjectId?.ToString("D") ?? string.Empty);
            }

            if (hasFx)
            {
                sb.Append('|')
                    .Append(line.TransactionCurrencyCode?.Trim().ToUpperInvariant() ?? string.Empty).Append('|')
                    .Append(line.ExchangeRate?.ToString("F8", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty).Append('|')
                    .Append(line.TransactionDebitAmount?.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty).Append('|')
                    .Append(line.TransactionCreditAmount?.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
            }
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }
}

/// <summary>
/// Four-eyes controlled manual journal request. Content is immutable; only
/// decision/status fields change while the request is pending.
/// </summary>
public sealed class JournalRequest
{
    public Guid JournalRequestId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid? AccountingBookId { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public string Kind { get; private set; } = JournalRequestKinds.Standard;
    public string Status { get; private set; } = JournalRequestStatuses.Pending;
    public DateOnly PostingDate { get; private set; }
    public string CurrencyCode { get; private set; } = "IDR";
    public string Description { get; private set; } = string.Empty;
    public decimal TotalDebit { get; private set; }
    public DateOnly? AutoReverseOn { get; private set; }
    public Guid? ReversalOfJournalId { get; private set; }
    public string PayloadHash { get; private set; } = string.Empty;
    public bool UseAdjustmentPeriod { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public DateTimeOffset RequestedAtUtc { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? DecisionReason { get; private set; }
    public Guid? PostedJournalId { get; private set; }
    public Guid? AutoReversalJournalId { get; private set; }
    public long Version { get; private set; }

    private JournalRequest()
    {
    }

    public static JournalRequest CreateStandard(
        Guid journalRequestId,
        Guid tenantId,
        Guid legalEntityId,
        string reference,
        DateOnly postingDate,
        string currencyCode,
        string description,
        decimal totalDebit,
        DateOnly? autoReverseOn,
        string payloadHash,
        Guid requestedByUserId,
        DateTimeOffset requestedAtUtc,
        Guid? accountingBookId = null) =>
        CreateStandard(journalRequestId, tenantId, legalEntityId, reference, postingDate, currencyCode, description, totalDebit, autoReverseOn, false, payloadHash, requestedByUserId, requestedAtUtc, accountingBookId);

    public static JournalRequest CreateStandard(
        Guid journalRequestId,
        Guid tenantId,
        Guid legalEntityId,
        string reference,
        DateOnly postingDate,
        string currencyCode,
        string description,
        decimal totalDebit,
        DateOnly? autoReverseOn,
        bool useAdjustmentPeriod,
        string payloadHash,
        Guid requestedByUserId,
        DateTimeOffset requestedAtUtc,
        Guid? accountingBookId = null) =>
        Create(
            journalRequestId,
            tenantId,
            legalEntityId,
            reference,
            JournalRequestKinds.Standard,
            postingDate,
            currencyCode,
            description,
            totalDebit,
            autoReverseOn,
            null,
            useAdjustmentPeriod,
            payloadHash,
            requestedByUserId,
            requestedAtUtc,
            accountingBookId);

    public static JournalRequest CreateReversal(
        Guid journalRequestId,
        Guid tenantId,
        Guid legalEntityId,
        string reference,
        DateOnly postingDate,
        string currencyCode,
        string description,
        decimal totalDebit,
        Guid reversalOfJournalId,
        string payloadHash,
        Guid requestedByUserId,
        DateTimeOffset requestedAtUtc,
        Guid? accountingBookId = null) =>
        Create(
            journalRequestId,
            tenantId,
            legalEntityId,
            reference,
            JournalRequestKinds.Reversal,
            postingDate,
            currencyCode,
            description,
            totalDebit,
            null,
            reversalOfJournalId,
            false,
            payloadHash,
            requestedByUserId,
            requestedAtUtc,
            accountingBookId);

    private static JournalRequest Create(
        Guid journalRequestId,
        Guid tenantId,
        Guid legalEntityId,
        string reference,
        string kind,
        DateOnly postingDate,
        string currencyCode,
        string description,
        decimal totalDebit,
        DateOnly? autoReverseOn,
        Guid? reversalOfJournalId,
        bool useAdjustmentPeriod,
        string payloadHash,
        Guid requestedByUserId,
        DateTimeOffset requestedAtUtc,
        Guid? accountingBookId = null)
    {
        GuardValidation.RequireNonEmptyGuid(journalRequestId, nameof(journalRequestId));
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId));
        GuardValidation.RequireNonEmptyGuid(requestedByUserId, nameof(requestedByUserId));

        if (!JournalRequestKinds.All.Contains(kind, StringComparer.Ordinal))
        {
            throw new ArgumentException($"Unsupported journal request kind '{kind}'.", nameof(kind));
        }

        if (kind == JournalRequestKinds.Reversal && (reversalOfJournalId is null || reversalOfJournalId == Guid.Empty))
        {
            throw new ArgumentException("Reversal requests require ReversalOfJournalId.", nameof(reversalOfJournalId));
        }

        if (kind == JournalRequestKinds.Standard && reversalOfJournalId is not null)
        {
            throw new ArgumentException("Standard requests cannot reference ReversalOfJournalId.", nameof(reversalOfJournalId));
        }

        if (autoReverseOn is not null && autoReverseOn <= postingDate)
        {
            throw new ArgumentException("AutoReverseOn must be after PostingDate.", nameof(autoReverseOn));
        }

        if (totalDebit <= 0m || decimal.Round(totalDebit, 4, MidpointRounding.AwayFromZero) != totalDebit)
        {
            throw new ArgumentOutOfRangeException(nameof(totalDebit), "TotalDebit must be positive with at most 4 decimals.");
        }

        return new JournalRequest
        {
            JournalRequestId = journalRequestId,
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            AccountingBookId = accountingBookId,
            Reference = GuardValidation.RequireName(reference, nameof(reference), 100),
            Kind = kind,
            Status = JournalRequestStatuses.Pending,
            PostingDate = postingDate,
            CurrencyCode = GuardValidation.RequireExactIsoCode(currencyCode, "IDR", 3, nameof(currencyCode)),
            Description = GuardValidation.RequireName(description, nameof(description), 300),
            TotalDebit = totalDebit,
            AutoReverseOn = autoReverseOn,
            ReversalOfJournalId = reversalOfJournalId,
            PayloadHash = GuardValidation.RequireName(payloadHash, nameof(payloadHash), 64),
            UseAdjustmentPeriod = useAdjustmentPeriod,
            RequestedByUserId = requestedByUserId,
            RequestedAtUtc = requestedAtUtc,
            Version = 1L
        };
    }

    public void EnsureCanDecide(Guid actorUserId)
    {
        if (Status != JournalRequestStatuses.Pending)
        {
            throw new InvalidOperationException("journal_request_already_decided: Journal request has already been decided or cancelled.");
        }

        if (actorUserId == RequestedByUserId)
        {
            throw new InvalidOperationException("four_eyes_violation: The preparer cannot decide their own journal request.");
        }
    }

    public void MarkApproved(Guid actorUserId, DateTimeOffset decidedAtUtc, Guid postedJournalId, Guid? autoReversalJournalId, string? reason = null)
    {
        EnsureCanDecide(actorUserId);
        GuardValidation.RequireNonEmptyGuid(postedJournalId, nameof(postedJournalId));

        Status = JournalRequestStatuses.Approved;
        DecidedByUserId = actorUserId;
        DecidedAtUtc = decidedAtUtc;
        DecisionReason = GuardValidation.NormalizeOptional(reason, 300, nameof(reason));
        PostedJournalId = postedJournalId;
        AutoReversalJournalId = autoReversalJournalId;
        Version++;
    }

    public void MarkRejected(Guid actorUserId, DateTimeOffset decidedAtUtc, string reason)
    {
        EnsureCanDecide(actorUserId);

        Status = JournalRequestStatuses.Rejected;
        DecidedByUserId = actorUserId;
        DecidedAtUtc = decidedAtUtc;
        DecisionReason = GuardValidation.RequireName(reason, nameof(reason), 300);
        Version++;
    }

    public void Cancel(Guid actorUserId)
    {
        if (actorUserId != RequestedByUserId)
        {
            throw new InvalidOperationException("journal_request_not_owner: Only the preparer can cancel this journal request.");
        }

        if (Status != JournalRequestStatuses.Pending)
        {
            throw new InvalidOperationException("journal_request_already_decided: Journal request has already been decided or cancelled.");
        }

        Status = JournalRequestStatuses.Cancelled;
        Version++;
    }
}

/// <summary>Insert-only immutable payload line of a controlled journal request.</summary>
public sealed class JournalRequestLine
{
    public Guid LineId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid JournalRequestId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid AccountId { get; private set; }
    public string? Description { get; private set; }
    public decimal DebitAmount { get; private set; }
    public decimal CreditAmount { get; private set; }
    public Guid? PartnerId { get; private set; }
    public Guid? ItemId { get; private set; }
    public Guid? TaxCodeId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public string? TransactionCurrencyCode { get; private set; }
    public decimal? ExchangeRate { get; private set; }
    public decimal? TransactionDebitAmount { get; private set; }
    public decimal? TransactionCreditAmount { get; private set; }

    private JournalRequestLine()
    {
    }

    public static JournalRequestLine Create(
        Guid lineId,
        Guid tenantId,
        Guid legalEntityId,
        Guid journalRequestId,
        int lineNumber,
        Guid accountId,
        string? description,
        decimal debitAmount,
        decimal creditAmount,
        Guid? partnerId,
        Guid? itemId,
        Guid? taxCodeId,
        Guid? departmentId = null,
        Guid? branchId = null,
        Guid? projectId = null,
        string? transactionCurrencyCode = null,
        decimal? exchangeRate = null,
        decimal? transactionDebitAmount = null,
        decimal? transactionCreditAmount = null)
    {
        GuardValidation.RequireNonEmptyGuid(lineId, nameof(lineId));
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId));
        GuardValidation.RequireNonEmptyGuid(journalRequestId, nameof(journalRequestId));
        GuardValidation.RequireNonEmptyGuid(accountId, nameof(accountId));

        if (lineNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(lineNumber), "LineNumber must be positive.");
        }

        if (debitAmount < 0m || creditAmount < 0m ||
            decimal.Round(debitAmount, 4, MidpointRounding.AwayFromZero) != debitAmount ||
            decimal.Round(creditAmount, 4, MidpointRounding.AwayFromZero) != creditAmount)
        {
            throw new ArgumentException("Amounts must be non-negative with at most 4 decimals.", nameof(debitAmount));
        }

        var validSide = (debitAmount > 0m && creditAmount == 0m) || (creditAmount > 0m && debitAmount == 0m);
        if (!validSide)
        {
            throw new ArgumentException("Each line must carry either a positive Debit or positive Credit.", nameof(debitAmount));
        }

        string? txCcy = null;
        decimal? txRate = null;
        decimal? txDr = null;
        decimal? txCr = null;
        if (!string.IsNullOrWhiteSpace(transactionCurrencyCode) || exchangeRate.HasValue || transactionDebitAmount.HasValue || transactionCreditAmount.HasValue)
        {
            txCcy = GuardValidation.RequireExactIsoCode(transactionCurrencyCode, string.Empty, 3, nameof(transactionCurrencyCode));
            if (!exchangeRate.HasValue || exchangeRate.Value <= 0m)
            {
                throw new ArgumentException("Foreign-currency line requires a strictly positive ExchangeRate.", nameof(exchangeRate));
            }

            txRate = decimal.Round(exchangeRate.Value, 8, MidpointRounding.AwayFromZero);
            txDr = decimal.Round(transactionDebitAmount ?? 0m, 4, MidpointRounding.AwayFromZero);
            txCr = decimal.Round(transactionCreditAmount ?? 0m, 4, MidpointRounding.AwayFromZero);
        }

        return new JournalRequestLine
        {
            LineId = lineId,
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            JournalRequestId = journalRequestId,
            LineNumber = lineNumber,
            AccountId = accountId,
            Description = GuardValidation.NormalizeOptional(description, 240, nameof(description)),
            DebitAmount = debitAmount,
            CreditAmount = creditAmount,
            PartnerId = partnerId,
            ItemId = itemId,
            TaxCodeId = taxCodeId,
            DepartmentId = departmentId,
            BranchId = branchId,
            ProjectId = projectId,
            TransactionCurrencyCode = txCcy,
            ExchangeRate = txRate,
            TransactionDebitAmount = txDr,
            TransactionCreditAmount = txCr
        };
    }
}
