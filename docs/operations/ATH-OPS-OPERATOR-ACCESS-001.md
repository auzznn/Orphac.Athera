# ATH-OPS-OPERATOR-ACCESS-001 — Operator console access

The operator console is a separate, hidden deployment of the same Athera binary and web build.
It is never reachable from the public internet: two independent controls sit in front of it,
and the application refuses to start without them outside Development/Testing.

This guide covers access setup only. It never creates operator accounts — account provisioning
is the deployment CLI's job (`--create-operator`), which prints a one-time setup link.

## Planes

| Plane | What it serves | Config |
|---|---|---|
| Customer (default) | The public app. Never maps `/api/operator/*`, never holds the operator credential. | `Athera:Plane` unset or `Customer` |
| Operator | Only health, the auth family and `/api/operator/*`. Sessions use separate `athera.ops.*` cookies and plane-bound session rows. | `Athera:Plane=Operator` |

Required operator-plane configuration:

- `Athera:Plane` = `Operator`
- `ConnectionStrings:Operator` — the `athera_operator` login (separate database role; the customer plane must not hold this)
- `OperatorConsole:BaseUrl` — the console's own origin, e.g. `https://ops-internal.example.com`
- `OperatorConsole:CustomerAppBaseUrl` — the public app origin (used only for customer-facing setup links)
- `OperatorConsole:Access:AllowedNetworks` — non-empty CIDR list outside Development/Testing
- `OperatorConsole:Access:ProxyAssertion` — complete assertion block outside Development/Testing

Outside Development/Testing the API refuses to start if the assertion block is incomplete or
the network list is empty. A partially configured assertion block fails startup everywhere.

## The two gates

1. **Network allowlist.** `OperatorConsole:Access:AllowedNetworks` is a list of CIDR entries
   (`10.0.0.0/8`, `fd00::/8`). The gate reads the **raw connection remote address only** —
   `X-Forwarded-For` is never trusted — so the connector must be a direct, local peer.
2. **Proxy assertion.** A signed JWT emitted by the access proxy on every request, validated
   against the proxy's published keys. Both checks must pass; every failure is a bare 404 with
   no body, so the console is indistinguishable from a host that serves nothing.

Assertion configuration keys (all required when the block is used):

| Key | Meaning |
|---|---|
| `OperatorConsole:Access:ProxyAssertion:Header` | Request header carrying the JWT |
| `OperatorConsole:Access:ProxyAssertion:JwksUrl` | HTTPS URL of the proxy's JWKS document |
| `OperatorConsole:Access:ProxyAssertion:Issuer` | Expected `iss` |
| `OperatorConsole:Access:ProxyAssertion:Audience` | Expected `aud` |
| `OperatorConsole:Access:ProxyAssertion:Algorithms` | Allowed `alg` list, e.g. `RS256` or `ES256` |
| `OperatorConsole:Access:ProxyAssertion:EmailClaim` | Claim carrying the operator's email (default `email`) |

Keys are cached for one hour; an unknown `kid` triggers at most one refetch per minute.
The asserted email is bound at sign-in (a mismatch fails as `invalid_credentials`,
indistinguishable from a wrong password) and on every operator action (a mismatch is
`operator_forbidden`): a stolen or misdirected assertion for another person cannot act.

## Option A — Cloudflare Tunnel + Access (recommended)

1. Create a Cloudflare Tunnel (`cloudflared`), route a hostname such as
   `ops-internal.example.com` to the operator-plane web server. No public ingress: the tunnel
   is the only network path.
2. In Zero Trust → Access → Applications, protect the hostname with an Access application.
   Restrict to the operator group; require whatever posture signals your organisation mandates.
3. Configure the API:
   - `Header` = `Cf-Access-Jwt-Assertion`
   - `JwksUrl` = `https://<your-team-name>.cloudflareaccess.com/cdn-cgi/access/certs`
   - `Issuer` = `https://<your-team-name>.cloudflareaccess.com`
   - `Audience` = the application Audience (AUD) tag shown on the Access application
   - `Algorithms` = `RS256`
   - `EmailClaim` = `email` (default)
4. `AllowedNetworks`: the loopback/connector addresses `cloudflared` connects from
   (typically `127.0.0.1/32` and `::1/128` when co-located).
5. The Access session lifetime governs how often people re-authenticate at the proxy;
   Athera's own session, MFA and step-up rules apply unchanged on top.

## Option B — Google Identity-Aware Proxy

1. Place the operator plane behind IAP (HTTPS load balancer or App Engine / Cloud Run with IAP).
2. Configure the API:
   - `Header` = `X-Goog-IAP-JWT-Assertion`
   - `JwksUrl` = `https://www.gstatic.com/iap/verify/public_key-jwk`
   - `Issuer` = `https://cloud.google.com/iap`
   - `Audience` = the IAP audience for the resource,
     `/projects/<number>/global/backendServices/<id>` (or the app-engine variant)
   - `Algorithms` = `ES256`
   - `EmailClaim` = `email` (default)
3. `AllowedNetworks`: the Google front-end addresses only if they connect directly; otherwise
   the load balancer is the connector and must be a local peer — prefer co-location.

## Option C — Tailscale / allowlist-only

Where the console is reachable only over a tailnet or a private network segment, the proxy
assertion may be omitted **only** when the organisation accepts network presence as the access
boundary: set `AllowedNetworks` to the tailnet or segment CIDRs and leave `ProxyAssertion`
empty. Startup still requires the non-empty network list outside Development/Testing.
Prefer Options A or B: the assertion binds the individual identity, the network does not.

## Hosting checklist

- [ ] Operator plane has its own hostname, never linked or published; the web responses already carry `X-Robots-Tag: noindex` and `Cache-Control: no-store`.
- [ ] `Athera:Plane=Operator` and `ConnectionStrings:Operator` are set only on the operator deployment; the customer plane must not hold the operator credential (startup refuses otherwise).
- [ ] `OperatorConsole:BaseUrl` is the exact external origin of the console (https in production).
- [ ] `AllowedNetworks` contains only the connector's addresses; the application reads the raw peer, never forwarded headers.
- [ ] Assertion block complete: header, JWKS URL, issuer, audience, algorithms. Verify a startup probe passes and an unproxied direct hit is a bare 404.
- [ ] TLS terminates at or before the connector; the peer address the API sees is the connector's.
- [ ] First operator provisioned with `--create-operator`; the one-time setup link is handed over a secure channel and never written to logs.
- [ ] MFA enrolment is mandatory for every operator before console use; the console enforces it.
