namespace Orphac.Athera.Api.Security;

/// <summary>
/// The deployment plane of this instance (S51). One codebase serves two planes:
/// the public customer app and the hidden operator console. The value is read
/// once at startup from Athera:Plane (default Customer).
/// </summary>
public enum AtheraPlaneKind
{
    Customer,
    Operator,
}

public static class AtheraPlane
{
    public const string CustomerSessionCookie = "athera.session";
    public const string OperatorSessionCookie = "athera.ops.session";
    public const string CustomerCsrfCookie = "athera.csrf";
    public const string OperatorCsrfCookie = "athera.ops.csrf";
    public const string CustomerMfaPendingCookie = "athera.mfa-pending";
    public const string OperatorMfaPendingCookie = "athera.ops.mfa-pending";

    public static AtheraPlaneKind Read(IConfiguration configuration)
    {
        var raw = configuration["Athera:Plane"];
        if (string.IsNullOrWhiteSpace(raw))
        {
            return AtheraPlaneKind.Customer;
        }

        if (string.Equals(raw.Trim(), "Customer", StringComparison.OrdinalIgnoreCase))
        {
            return AtheraPlaneKind.Customer;
        }

        if (string.Equals(raw.Trim(), "Operator", StringComparison.OrdinalIgnoreCase))
        {
            return AtheraPlaneKind.Operator;
        }

        throw new InvalidOperationException("Athera:Plane must be Customer or Operator.");
    }

    public static bool IsOperator(this AtheraPlaneKind plane) => plane == AtheraPlaneKind.Operator;

    public static string SessionCookie(this AtheraPlaneKind plane) =>
        plane.IsOperator() ? OperatorSessionCookie : CustomerSessionCookie;

    public static string CsrfCookie(this AtheraPlaneKind plane) =>
        plane.IsOperator() ? OperatorCsrfCookie : CustomerCsrfCookie;

    public static string MfaPendingCookie(this AtheraPlaneKind plane) =>
        plane.IsOperator() ? OperatorMfaPendingCookie : CustomerMfaPendingCookie;

    public static string SessionPlaneValue(this AtheraPlaneKind plane) =>
        plane.IsOperator() ? "OPERATOR" : "CUSTOMER";
}
