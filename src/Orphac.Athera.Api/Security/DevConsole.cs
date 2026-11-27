namespace Orphac.Athera.Api.Security;

/// <summary>
/// Static capability gate for the synthetic local development console.
/// </summary>
public static class DevConsole
{
    public static readonly Guid OperatorUserId = Guid.Parse("11111111-1111-1111-1111-1111111111d0");
    public const string OperatorEmail = "operator@demo.athera.local";

    public static bool IsEnabled(IHostEnvironment env, IConfiguration cfg) =>
        env.IsDevelopment() && cfg.GetValue<bool>("DevConsole:Enabled");

    public static bool CanUse(IHostEnvironment env, IConfiguration cfg, Guid userId) =>
        IsEnabled(env, cfg) && userId == OperatorUserId;
}
