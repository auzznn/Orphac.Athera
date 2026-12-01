using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class ExchangeRateTypes
{
    public const string Accounting = "ACCOUNTING";
    public const string Tax = "TAX";

    public static readonly IReadOnlyList<string> All = [Accounting, Tax];

    public static string Normalize(string? raw)
    {
        var value = string.IsNullOrWhiteSpace(raw) ? Accounting : raw.Trim().ToUpperInvariant();
        if (!All.Contains(value, StringComparer.Ordinal))
        {
            throw new ArgumentException($"Unsupported exchange rate type '{raw}'. Expected ACCOUNTING or TAX.", nameof(raw));
        }

        return value;
    }
}

public static class ExchangeRateStatuses
{
    public const string Draft = "DRAFT";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";

    public static readonly IReadOnlyList<string> All = [Draft, Approved, Rejected];
}

public static class FxConversion
{
    public static decimal ConvertToFunctional(decimal transactionAmount, decimal exchangeRate, int scale = 4)
    {
        if (exchangeRate <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(exchangeRate), "Exchange rate must be strictly positive.");
        }

        return decimal.Round(transactionAmount * exchangeRate, scale, MidpointRounding.AwayFromZero);
    }
}

/// <summary>Tenant-scoped ISO-4217 currency master (S28 / OD-18).</summary>
public sealed class CurrencyRecord
{
    public Guid TenantId { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Symbol { get; private set; } = string.Empty;
    public int DecimalPlaces { get; private set; } = 2;
    public string Status { get; private set; } = MasterStatuses.Active;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private CurrencyRecord() { }

    public static CurrencyRecord Create(
        Guid tenantId,
        string currencyCode,
        string name,
        string symbol,
        int decimalPlaces,
        DateTimeOffset nowUtc)
    {
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        var code = GuardValidation.RequireExactIsoCode(currencyCode, string.Empty, 3, nameof(currencyCode));
        if (decimalPlaces is < 0 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "DecimalPlaces must be between 0 and 4.");
        }

        return new CurrencyRecord
        {
            TenantId = tenantId,
            CurrencyCode = code,
            Name = GuardValidation.RequireName(name, nameof(name), 120),
            Symbol = GuardValidation.RequireName(symbol, nameof(symbol), 16),
            DecimalPlaces = decimalPlaces,
            Status = MasterStatuses.Active,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void Update(string name, string symbol, int decimalPlaces, string? status, DateTimeOffset nowUtc)
    {
        if (decimalPlaces is < 0 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "DecimalPlaces must be between 0 and 4.");
        }

        Name = GuardValidation.RequireName(name, nameof(name), 120);
        Symbol = GuardValidation.RequireName(symbol, nameof(symbol), 16);
        DecimalPlaces = decimalPlaces;
        if (!string.IsNullOrWhiteSpace(status))
        {
            Status = MasterStatuses.Normalize(status);
        }

        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

/// <summary>
/// Effective-dated tenant exchange rate governed by four-eyes approval (OD-18 / OD-02).
/// Rate expresses 1 unit of FromCurrencyCode in ToCurrencyCode (e.g. 1 USD = 16000.00000000 IDR).
/// </summary>
public sealed class ExchangeRate
{
    public Guid ExchangeRateId { get; private set; }
    public Guid TenantId { get; private set; }
    public string FromCurrencyCode { get; private set; } = string.Empty;
    public string ToCurrencyCode { get; private set; } = "IDR";
    public string RateType { get; private set; } = ExchangeRateTypes.Accounting;
    public DateOnly EffectiveDate { get; private set; }
    public decimal Rate { get; private set; }
    public string SourceReference { get; private set; } = string.Empty;
    public string Status { get; private set; } = ExchangeRateStatuses.Draft;
    public Guid CreatedByUserId { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private ExchangeRate() { }

    public static ExchangeRate CreateDraft(
        Guid exchangeRateId,
        Guid tenantId,
        string fromCurrencyCode,
        string toCurrencyCode,
        string rateType,
        DateOnly effectiveDate,
        decimal rate,
        string sourceReference,
        Guid createdByUserId,
        DateTimeOffset nowUtc)
    {
        GuardValidation.RequireNonEmptyGuid(exchangeRateId, nameof(exchangeRateId));
        GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId));
        GuardValidation.RequireNonEmptyGuid(createdByUserId, nameof(createdByUserId));

        var from = GuardValidation.RequireExactIsoCode(fromCurrencyCode, string.Empty, 3, nameof(fromCurrencyCode));
        var to = GuardValidation.RequireExactIsoCode(toCurrencyCode, "IDR", 3, nameof(toCurrencyCode));
        if (string.Equals(from, to, StringComparison.Ordinal))
        {
            throw new ArgumentException("FromCurrencyCode and ToCurrencyCode must differ.", nameof(fromCurrencyCode));
        }

        var normalizedRate = decimal.Round(rate, 8, MidpointRounding.AwayFromZero);
        if (normalizedRate <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(rate), "Exchange rate must be strictly positive.");
        }

        return new ExchangeRate
        {
            ExchangeRateId = exchangeRateId,
            TenantId = tenantId,
            FromCurrencyCode = from,
            ToCurrencyCode = to,
            RateType = ExchangeRateTypes.Normalize(rateType),
            EffectiveDate = effectiveDate,
            Rate = normalizedRate,
            SourceReference = GuardValidation.RequireName(sourceReference, nameof(sourceReference), 160),
            Status = ExchangeRateStatuses.Draft,
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };
    }

    public void Approve(Guid approverUserId, DateTimeOffset nowUtc)
    {
        GuardValidation.RequireNonEmptyGuid(approverUserId, nameof(approverUserId));
        if (Status != ExchangeRateStatuses.Draft)
        {
            throw new InvalidOperationException($"exchange_rate_already_decided: Exchange rate is already '{Status}'.");
        }

        if (approverUserId == CreatedByUserId)
        {
            throw new InvalidOperationException("four_eyes_violation: The preparer cannot approve their own exchange rate (OD-02/OD-18).");
        }

        Status = ExchangeRateStatuses.Approved;
        ApprovedByUserId = approverUserId;
        ApprovedAtUtc = nowUtc;
        RejectionReason = null;
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    public void Reject(Guid deciderUserId, string reason, DateTimeOffset nowUtc)
    {
        GuardValidation.RequireNonEmptyGuid(deciderUserId, nameof(deciderUserId));
        if (Status != ExchangeRateStatuses.Draft)
        {
            throw new InvalidOperationException($"exchange_rate_already_decided: Exchange rate is already '{Status}'.");
        }

        if (deciderUserId == CreatedByUserId)
        {
            throw new InvalidOperationException("four_eyes_violation: The preparer cannot decide their own exchange rate (OD-02/OD-18).");
        }

        Status = ExchangeRateStatuses.Rejected;
        ApprovedByUserId = deciderUserId;
        ApprovedAtUtc = nowUtc;
        RejectionReason = GuardValidation.RequireName(reason, nameof(reason), 300);
        UpdatedAtUtc = nowUtc;
        Version++;
    }
}
