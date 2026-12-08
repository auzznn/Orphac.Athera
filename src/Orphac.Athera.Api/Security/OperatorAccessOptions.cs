namespace Orphac.Athera.Api.Security;

/// <summary>
/// Operator-plane access configuration (S51), bound from OperatorConsole:Access.
/// The network allowlist uses the raw connection remote address only; the proxy
/// assertion is a generic signed-JWT check covering Cloudflare Access and Google IAP.
/// </summary>
public sealed class OperatorAccessOptions
{
    public const string SectionName = "OperatorConsole:Access";

    /// <summary>CIDR entries, e.g. 127.0.0.1/32 or 10.0.0.0/8.</summary>
    public string[] AllowedNetworks { get; set; } = [];

    public ProxyAssertionOptions ProxyAssertion { get; set; } = new();

    public sealed class ProxyAssertionOptions
    {
        public string? Header { get; set; }
        public string? JwksUrl { get; set; }
        public string? Issuer { get; set; }
        public string? Audience { get; set; }
        public string[] Algorithms { get; set; } = [];
        public string EmailClaim { get; set; } = "email";

        public bool IsComplete =>
            !string.IsNullOrWhiteSpace(Header)
            && !string.IsNullOrWhiteSpace(JwksUrl)
            && !string.IsNullOrWhiteSpace(Issuer)
            && !string.IsNullOrWhiteSpace(Audience)
            && Algorithms.Length > 0
            && !string.IsNullOrWhiteSpace(EmailClaim);

        public bool IsEmpty =>
            string.IsNullOrWhiteSpace(Header)
            && string.IsNullOrWhiteSpace(JwksUrl)
            && string.IsNullOrWhiteSpace(Issuer)
            && string.IsNullOrWhiteSpace(Audience)
            && Algorithms.Length == 0;
    }
}
