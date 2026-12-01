using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Approval;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record ResolvedExchangeRate(
    Guid? ExchangeRateId,
    string FromCurrencyCode,
    string ToCurrencyCode,
    string RateType,
    DateOnly EffectiveDate,
    decimal Rate,
    string SourceReference);

public sealed record CurrencyServiceError(int Status, string Code, string Message);

/// <summary>
/// S28 currency master, effective-dated four-eyes exchange rate management,
/// rate resolution, and entity functional currency immutability enforcement (OD-18).
/// </summary>
public static class CurrencyService
{
    public static async Task<bool> IsCurrencyActiveAsync(
        AtheraDbContext db,
        Guid tenantId,
        string currencyCode,
        string entityFunctionalCurrencyCode,
        CancellationToken ct)
    {
        var code = GuardValidation.RequireExactIsoCode(currencyCode, entityFunctionalCurrencyCode, 3, nameof(currencyCode));
        var func = GuardValidation.RequireExactIsoCode(entityFunctionalCurrencyCode, "IDR", 3, nameof(entityFunctionalCurrencyCode));

        var row = await db.Currencies.AsNoTracking()
            .SingleOrDefaultAsync(c => c.TenantId == tenantId && c.CurrencyCode == code, ct);
        if (row is not null)
        {
            return row.Status == MasterStatuses.Active;
        }

        // Entity functional currency is implicitly active even before explicit seeding so legacy IDR flows stay undisturbed.
        return string.Equals(code, func, StringComparison.Ordinal);
    }

    public static async Task<(CurrencyRecord? Currency, CurrencyServiceError? Error)> UpsertCurrencyAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        string currencyCode,
        string name,
        string symbol,
        int decimalPlaces,
        string? status,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        string code;
        try
        {
            code = GuardValidation.RequireExactIsoCode(currencyCode, string.Empty, 3, nameof(currencyCode));
        }
        catch (ArgumentException ex)
        {
            return (null, new CurrencyServiceError(400, "invalid_currency_code", ex.Message));
        }

        var existing = await db.Currencies
            .SingleOrDefaultAsync(c => c.TenantId == tenantId && c.CurrencyCode == code, ct);

        try
        {
            if (existing is null)
            {
                var created = CurrencyRecord.Create(tenantId, code, name, symbol, decimalPlaces, nowUtc);
                db.Currencies.Add(created);
                db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
                    "GL_CURRENCY_CREATED", "Currency", code,
                    $"Added currency {code} ({created.Name})",
                    JsonSerializer.Serialize(new { created.CurrencyCode, created.Name, created.Symbol, created.DecimalPlaces }),
                    nowUtc));
                await db.SaveChangesAsync(ct);
                return (created, null);
            }

            if (string.Equals(status?.Trim(), MasterStatuses.Inactive, StringComparison.OrdinalIgnoreCase))
            {
                var inUseAsFunctional = await db.LegalEntities.AsNoTracking()
                    .AnyAsync(e => e.TenantId == tenantId && e.FunctionalCurrencyCode == code, ct);
                if (inUseAsFunctional)
                {
                    return (null, new CurrencyServiceError(409, "functional_currency_cannot_deactivate",
                        $"Currency '{code}' is the functional currency of a legal entity and cannot be deactivated."));
                }
            }

            existing.Update(name, symbol, decimalPlaces, status, nowUtc);
            db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
                "GL_CURRENCY_UPDATED", "Currency", code,
                $"Updated currency {code} ({existing.Status})",
                JsonSerializer.Serialize(new { existing.CurrencyCode, existing.Name, existing.Symbol, existing.DecimalPlaces, existing.Status }),
                nowUtc));
            await db.SaveChangesAsync(ct);
            return (existing, null);
        }
        catch (ArgumentException ex)
        {
            return (null, new CurrencyServiceError(400, "currency_validation_failed", ex.Message));
        }
    }

    public static async Task<(ExchangeRate? Rate, CurrencyServiceError? Error)> CreateDraftRateAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        string entityFunctionalCurrencyCode,
        string fromCurrencyCode,
        string toCurrencyCode,
        string rateType,
        DateOnly effectiveDate,
        decimal rate,
        string sourceReference,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        ExchangeRate draft;
        try
        {
            draft = ExchangeRate.CreateDraft(
                Guid.NewGuid(),
                tenantId,
                fromCurrencyCode,
                toCurrencyCode,
                rateType,
                effectiveDate,
                rate,
                sourceReference,
                actorUserId,
                nowUtc);
        }
        catch (ArgumentException ex)
        {
            return (null, new CurrencyServiceError(400, "exchange_rate_validation_failed", ex.Message));
        }

        if (!await IsCurrencyActiveAsync(db, tenantId, draft.FromCurrencyCode, entityFunctionalCurrencyCode, ct))
        {
            return (null, new CurrencyServiceError(400, "currency_not_active",
                $"Currency '{draft.FromCurrencyCode}' is not configured or inactive in tenant currency master."));
        }

        if (!await IsCurrencyActiveAsync(db, tenantId, draft.ToCurrencyCode, entityFunctionalCurrencyCode, ct))
        {
            return (null, new CurrencyServiceError(400, "currency_not_active",
                $"Currency '{draft.ToCurrencyCode}' is not configured or inactive in tenant currency master."));
        }

        db.ExchangeRates.Add(draft);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            "GL_EXCHANGE_RATE_SUBMITTED", "ExchangeRate", draft.ExchangeRateId.ToString("D"),
            $"Submitted {draft.RateType} rate {draft.FromCurrencyCode}/{draft.ToCurrencyCode} = {draft.Rate:F8} effective {draft.EffectiveDate:yyyy-MM-dd}",
            JsonSerializer.Serialize(new { draft.ExchangeRateId, draft.FromCurrencyCode, draft.ToCurrencyCode, draft.RateType, draft.EffectiveDate, draft.Rate, draft.SourceReference }),
            nowUtc));
        await db.SaveChangesAsync(ct);
        return (draft, null);
    }

    public static async Task<(ExchangeRate? Rate, CurrencyServiceError? Error)> DecideRateAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        Guid exchangeRateId,
        string decision,
        string? reason,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        var rate = await db.ExchangeRates
            .SingleOrDefaultAsync(r => r.TenantId == tenantId && r.ExchangeRateId == exchangeRateId, ct);
        if (rate is null)
        {
            return (null, new CurrencyServiceError(404, "exchange_rate_not_found", "Exchange rate was not found in this tenant."));
        }

        var normalizedDecision = decision?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalizedDecision is not (ApprovalDecisions.Approved or ApprovalDecisions.Rejected))
        {
            return (null, new CurrencyServiceError(400, "invalid_exchange_rate_decision", "Decision must be APPROVED or REJECTED."));
        }

        if (normalizedDecision == ApprovalDecisions.Approved)
        {
            var duplicateApproved = await db.ExchangeRates.AsNoTracking().AnyAsync(
                r => r.TenantId == tenantId
                    && r.FromCurrencyCode == rate.FromCurrencyCode
                    && r.ToCurrencyCode == rate.ToCurrencyCode
                    && r.RateType == rate.RateType
                    && r.EffectiveDate == rate.EffectiveDate
                    && r.Status == ExchangeRateStatuses.Approved
                    && r.ExchangeRateId != rate.ExchangeRateId,
                ct);
            if (duplicateApproved)
            {
                return (null, new CurrencyServiceError(409, "exchange_rate_already_approved_for_date",
                    $"An approved {rate.RateType} rate for {rate.FromCurrencyCode}/{rate.ToCurrencyCode} on {rate.EffectiveDate:yyyy-MM-dd} already exists."));
            }
        }

        try
        {
            if (normalizedDecision == ApprovalDecisions.Approved)
            {
                rate.Approve(actorUserId, nowUtc);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(reason))
                {
                    return (null, new CurrencyServiceError(400, "exchange_rate_rejection_reason_required", "A written reason is required to reject an exchange rate."));
                }

                rate.Reject(actorUserId, reason, nowUtc);
            }
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("four_eyes_violation", StringComparison.Ordinal))
        {
            return (null, new CurrencyServiceError(403, "four_eyes_violation", ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return (null, new CurrencyServiceError(409, "exchange_rate_already_decided", ex.Message));
        }
        catch (ArgumentException ex)
        {
            return (null, new CurrencyServiceError(400, "exchange_rate_validation_failed", ex.Message));
        }

        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            rate.Status == ExchangeRateStatuses.Approved ? "GL_EXCHANGE_RATE_APPROVED" : "GL_EXCHANGE_RATE_REJECTED",
            "ExchangeRate", rate.ExchangeRateId.ToString("D"),
            $"{rate.Status} {rate.RateType} rate {rate.FromCurrencyCode}/{rate.ToCurrencyCode} = {rate.Rate:F8} ({rate.EffectiveDate:yyyy-MM-dd})",
            JsonSerializer.Serialize(new { rate.ExchangeRateId, rate.Status, rate.Rate, rate.RejectionReason }),
            nowUtc));
        await db.SaveChangesAsync(ct);
        return (rate, null);
    }

    public static async Task<(ResolvedExchangeRate? Rate, CurrencyServiceError? Error)> ResolveApprovedRateAsync(
        AtheraDbContext db,
        Guid tenantId,
        string fromCurrencyCode,
        string toCurrencyCode,
        string rateType,
        DateOnly asOfDate,
        CancellationToken ct)
    {
        string from, to, type;
        try
        {
            from = GuardValidation.RequireExactIsoCode(fromCurrencyCode, toCurrencyCode, 3, nameof(fromCurrencyCode));
            to = GuardValidation.RequireExactIsoCode(toCurrencyCode, "IDR", 3, nameof(toCurrencyCode));
            type = ExchangeRateTypes.Normalize(rateType);
        }
        catch (ArgumentException ex)
        {
            return (null, new CurrencyServiceError(400, "exchange_rate_validation_failed", ex.Message));
        }

        if (string.Equals(from, to, StringComparison.Ordinal))
        {
            return (new ResolvedExchangeRate(null, from, to, type, asOfDate, 1.00000000m, "IDENTITY"), null);
        }

        var row = await db.ExchangeRates.AsNoTracking()
            .Where(r => r.TenantId == tenantId
                && r.FromCurrencyCode == from
                && r.ToCurrencyCode == to
                && r.RateType == type
                && r.Status == ExchangeRateStatuses.Approved
                && r.EffectiveDate <= asOfDate)
            .OrderByDescending(r => r.EffectiveDate)
            .ThenByDescending(r => r.ApprovedAtUtc)
            .FirstOrDefaultAsync(ct);

        if (row is null)
        {
            return (null, new CurrencyServiceError(409, "fx_rate_not_found",
                $"No approved {type} exchange rate exists for {from}/{to} on or before {asOfDate:yyyy-MM-dd} (OD-18)."));
        }

        return (new ResolvedExchangeRate(row.ExchangeRateId, row.FromCurrencyCode, row.ToCurrencyCode, row.RateType, row.EffectiveDate, row.Rate, row.SourceReference), null);
    }

    public static async Task<(LegalEntity? Entity, CurrencyServiceError? Error)> SetEntityFunctionalCurrencyAsync(
        AtheraDbContext db,
        Guid tenantId,
        Guid legalEntityId,
        string newCurrencyCode,
        Guid actorUserId,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        string code;
        try
        {
            code = GuardValidation.RequireExactIsoCode(newCurrencyCode, string.Empty, 3, nameof(newCurrencyCode));
        }
        catch (ArgumentException ex)
        {
            return (null, new CurrencyServiceError(400, "invalid_currency_code", ex.Message));
        }

        var entity = await db.LegalEntities
            .SingleOrDefaultAsync(e => e.TenantId == tenantId && e.LegalEntityId == legalEntityId, ct);
        if (entity is null)
        {
            return (null, new CurrencyServiceError(404, "entity_not_found", "Legal entity was not found."));
        }

        if (string.Equals(entity.FunctionalCurrencyCode, code, StringComparison.Ordinal))
        {
            return (entity, null);
        }

        var hasPostings = await db.JournalEntries.AsNoTracking()
            .AnyAsync(j => j.TenantId == tenantId && j.LegalEntityId == legalEntityId, ct);
        if (hasPostings)
        {
            return (null, new CurrencyServiceError(409, "functional_currency_immutable",
                $"Functional currency '{entity.FunctionalCurrencyCode}' cannot be changed after the legal entity has posted journal entries (S28)."));
        }

        if (!await IsCurrencyActiveAsync(db, tenantId, code, entity.FunctionalCurrencyCode, ct))
        {
            return (null, new CurrencyServiceError(400, "currency_not_active",
                $"Target functional currency '{code}' must exist and be ACTIVE in the tenant currency master."));
        }

        var oldCode = entity.FunctionalCurrencyCode;
        entity.SetFunctionalCurrency(code, nowUtc);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, legalEntityId, actorUserId,
            "GL_FUNCTIONAL_CURRENCY_UPDATED", "LegalEntity", legalEntityId.ToString("D"),
            $"Changed entity functional currency from {oldCode} to {code} (no prior postings)",
            JsonSerializer.Serialize(new { Previous = oldCode, Current = code }),
            nowUtc));
        await db.SaveChangesAsync(ct);
        return (entity, null);
    }
}
