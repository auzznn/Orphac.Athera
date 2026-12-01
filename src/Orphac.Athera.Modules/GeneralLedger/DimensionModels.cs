using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

/// <summary>
/// S23 accounting dimensions (ATH-CR-017 OD-17): Department (mandatory on P&amp;L when enabled),
/// Branch and Project (optional).
/// </summary>
public static class DimensionTypes
{
    public const string Department = "DEPARTMENT";
    public const string Branch = "BRANCH";
    public const string Project = "PROJECT";

    public static readonly IReadOnlyList<string> All = [Department, Branch, Project];

    public static string Normalize(string? raw)
    {
        var value = raw?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!All.Contains(value, StringComparer.Ordinal))
        {
            throw new ArgumentException($"dimension_type_invalid: Unsupported dimension type '{raw}'.", nameof(raw));
        }

        return value;
    }

    public static bool IsValid(string? raw) =>
        raw is not null && All.Contains(raw.Trim().ToUpperInvariant(), StringComparer.Ordinal);
}

public static class DimensionEntityScopes
{
    public const string AllEntities = "ALL_ENTITIES";
    public const string SelectedEntities = "SELECTED_ENTITIES";

    public static readonly IReadOnlyList<string> All = [AllEntities, SelectedEntities];

    public static string Normalize(string? raw)
    {
        var value = string.IsNullOrWhiteSpace(raw) ? AllEntities : raw.Trim().ToUpperInvariant();
        if (!All.Contains(value, StringComparer.Ordinal))
        {
            throw new ArgumentException($"dimension_scope_invalid: Unsupported entity scope '{raw}'.", nameof(raw));
        }

        return value;
    }
}

public sealed class DimensionValue
{
    public Guid DimensionValueId { get; private set; }
    public Guid TenantId { get; private set; }
    public string DimensionType { get; private set; } = DimensionTypes.Department;
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string EntityScope { get; private set; } = DimensionEntityScopes.AllEntities;
    public string Status { get; private set; } = MasterStatuses.Active;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Version { get; private set; }

    private DimensionValue()
    {
    }

    public static DimensionValue Create(
        Guid dimensionValueId,
        Guid tenantId,
        string dimensionType,
        string code,
        string name,
        string? entityScope,
        DateTimeOffset nowUtc) =>
        new()
        {
            DimensionValueId = GuardValidation.RequireNonEmptyGuid(dimensionValueId, nameof(dimensionValueId)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            DimensionType = DimensionTypes.Normalize(dimensionType),
            Code = GuardValidation.RequireMasterCode(code, nameof(code), 1, 32),
            Name = GuardValidation.RequireName(name, nameof(name), 120),
            EntityScope = DimensionEntityScopes.Normalize(entityScope),
            Status = MasterStatuses.Active,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = 1L
        };

    public void Update(string name, string? entityScope, string? status, DateTimeOffset nowUtc)
    {
        Name = GuardValidation.RequireName(name, nameof(name), 120);
        if (entityScope is not null)
        {
            EntityScope = DimensionEntityScopes.Normalize(entityScope);
        }

        if (status is not null)
        {
            var normalized = status.Trim().ToUpperInvariant();
            if (normalized is not (MasterStatuses.Active or MasterStatuses.Inactive))
            {
                throw new ArgumentException($"dimension_status_invalid: Unsupported status '{status}'.", nameof(status));
            }

            Status = normalized;
        }

        UpdatedAtUtc = nowUtc;
        Version++;
    }
}

public sealed class DimensionEntityEligibility
{
    public Guid EligibilityId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid LegalEntityId { get; private set; }
    public Guid DimensionValueId { get; private set; }
    public bool IsEligible { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private DimensionEntityEligibility()
    {
    }

    public static DimensionEntityEligibility Create(
        Guid eligibilityId,
        Guid tenantId,
        Guid legalEntityId,
        Guid dimensionValueId,
        bool isEligible,
        DateTimeOffset nowUtc) =>
        new()
        {
            EligibilityId = GuardValidation.RequireNonEmptyGuid(eligibilityId, nameof(eligibilityId)),
            TenantId = GuardValidation.RequireNonEmptyGuid(tenantId, nameof(tenantId)),
            LegalEntityId = GuardValidation.RequireNonEmptyGuid(legalEntityId, nameof(legalEntityId)),
            DimensionValueId = GuardValidation.RequireNonEmptyGuid(dimensionValueId, nameof(dimensionValueId)),
            IsEligible = isEligible,
            UpdatedAtUtc = nowUtc
        };

    public void SetEligible(bool isEligible, DateTimeOffset nowUtc)
    {
        IsEligible = isEligible;
        UpdatedAtUtc = nowUtc;
    }
}

public static class DimensionEligibilityEvaluator
{
    public static bool IsEligible(DimensionValue dimension, DimensionEntityEligibility? overrideRow) =>
        dimension.EntityScope == DimensionEntityScopes.AllEntities
            ? overrideRow?.IsEligible ?? true
            : overrideRow?.IsEligible == true;
}
