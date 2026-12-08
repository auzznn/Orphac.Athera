namespace Orphac.Athera.Api.Security;

/// <summary>
/// S50 operator role names and the application-level action matrix (OD-36/OD-37).
/// The database enforces the escalation-critical surface (roster and promotion);
/// this matrix covers the Sales/Support split for partner and customer-user
/// mutations through the RequireOperatorRole endpoint filter.
/// </summary>
public static class OperatorRoles
{
    public const string Sales = "SALES";
    public const string Support = "SUPPORT";
    public const string SuperAdmin = "SUPER_ADMIN";

    public static readonly string[] PartnerManagement = { Sales, SuperAdmin };
    public static readonly string[] WorkspaceLifecycle = { Sales, SuperAdmin };
    public static readonly string[] RecoveryAdmin = { Support, SuperAdmin };
    public static readonly string[] CustomerUserActions = { Support, SuperAdmin };
    public static readonly string[] TeamManagement = { SuperAdmin };
}
