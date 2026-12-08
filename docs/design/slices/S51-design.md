# S51 — Separate, hidden operator console

**Status: CODE_COMPLETE; ENGINEERING_PASS; Owner acceptance PENDING.** Instruction: session of 2026-12-08 ("go with industry leader ways, specifically hide from the internet"; Google Workspace later; hosting undecided). Recorded in `ATH-CR-019` §10 (unsigned). Depends on S46–S50.

## Why
Today the customer app and the operator console share one web origin, one API process, one cookie and one session store. The operator gate holds, but four exposures remain:
1. A script-injection bug anywhere in the customer app runs on the console's origin.
2. Operator routes and sign-in are reachable from the internet.
3. One process holds both database credentials.
4. Sessions are not bound to a plane.

Industry practice is different. Internal tools run on a separate origin and are reachable only through an identity-aware access proxy (Google BeyondCorp Access Proxy, Google IAP, Cloudflare Access). The app verifies the proxy's signed assertion, so it refuses any request that bypasses the proxy.

## Outcome
Two deployments of the same code:

| | Customer plane | Operator plane |
|---|---|---|
| Web origin (prod example) | `app.athera…` (public) | `ops.athera…` (never public) |
| Local dev | web 3200 / API 5200 | web 3300 / API 5400 |
| API routes mapped | everything except `/api/operator/*` | health, auth/MFA/step-up/passkey, account setup, `/api/operator/*` only |
| DB credentials | Migrator (CLI) + Runtime | Runtime (auth only) + Operator |
| Who can sign in | non-operators | operators only |
| Cookies | `athera.session`, `athera.csrf`, `athera.mfa-pending` | `athera.ops.session`, `athera.ops.csrf`, `athera.ops.mfa-pending` |

## Design

### 1. Plane switch (API)
- `Athera:Plane` = `Customer` (default) or `Operator`, read once at startup. `OperatorConsole:Enabled` is removed; `Plane=Operator` replaces it.
- Startup refuses a Customer plane that has `ConnectionStrings:Operator` set.
- Program.cs maps endpoint groups by plane:
  - **Operator plane:** `MapHealthAndAuthEndpoints`, `MapSecurityAuthEndpoints`, `MapAccountCredentialEndpoints`, `MapAccountSetupEndpoints` and the four operator groups. No business, assistant, documents or dev-console routes.
  - **Customer plane:** everything it maps today, minus the operator groups.
- OpenAPI export keeps mapping both, so the contract and generated client stay complete.

### 2. Plane-bound sessions
- **M62_SessionPlane:** `identity.user_sessions.plane text NOT NULL DEFAULT 'CUSTOMER' CHECK (plane IN ('CUSTOMER','OPERATOR'))`. Existing rows stay `CUSTOMER`, so current operator sessions stop working and operators sign in again on the new plane.
- The ticket store writes the instance's plane on create. Session validation rejects a row whose plane differs from the instance's (treated as no session → 401), so a cookie replayed across planes is useless even if the names collided.
- Cookie names per plane as in the table.

### 3. Who may sign in where
- **Password, TOTP and recovery sign-in:**
  - Operator plane: the account must be an ACTIVE operator.
  - Customer plane: the account must not be an operator.
  - Either failure returns the same `invalid_credentials` response as a wrong password, so nothing leaks about which accounts exist.
- **Account setup and reset redemption:** a token whose subject is an operator redeems only on the Operator plane, and any other token only on the Customer plane. Otherwise the response is the uniform `setup_link_invalid`.
- **Setup link base URL:**
  - Operator subjects (console add-operator, CLI) use the new `OperatorConsole:BaseUrl`.
  - Customer subjects (partner first admin, recovery admin, S49 reset) keep `OperatorConsole:CustomerAppBaseUrl`.
  - Both are absolute; https outside loopback in Development or Testing.

### 4. Hidden from the internet (operator plane only)
`OperatorAccessGate` middleware runs first on the Operator plane, before routing, auth and static files, and applies to every request including health. Two independent checks:

- **Network allowlist:**
  - `OperatorConsole:Access:AllowedNetworks` holds CIDR entries.
  - The check uses the raw connection remote address. `X-Forwarded-For` is never trusted.
  - Behind a tunnel or proxy, the allowed network is the connector's own address (e.g. `127.0.0.1/32` when cloudflared runs on the same host).
- **Proxy assertion** (`OperatorConsole:Access:ProxyAssertion`):
  - Config: `Header`, `JwksUrl`, `Issuer`, `Audience`, `Algorithms`, `EmailClaim` (default `email`).
  - One generic JWT check covers Cloudflare Access (`Cf-Access-Jwt-Assertion`, RS256, `https://<team>.cloudflareaccess.com/cdn-cgi/access/certs`) and Google IAP (`x-goog-iap-jwt-assertion`, ES256, `https://www.gstatic.com/iap/verify/public_key-jwk`).
  - It validates the signature by `kid` against cached JWKS, refreshing on an unknown `kid`, plus issuer, audience, `exp`/`nbf` with 60 s skew, and `alg` within the configured list.
  - **Email binding:** when the request carries a signed-in operator session, the asserted email must equal that operator's email, case-insensitively. Password sign-in also requires the asserted email to match the login email.
  - The effect: a stolen Athera password or session is useless without the person's own access-proxy identity. That identity becomes their Google Workspace account once Workspace is connected as the proxy's sign-in provider, with no Athera code change.
- **Failure:** a bare 404 with no body, logged without header values. The console shows nothing to an unauthenticated network.
- **Fail closed at startup:**
  - Operator plane outside Development/Testing refuses to start unless `ProxyAssertion` is configured (complete) and `AllowedNetworks` is non-empty.
  - In Development, `AllowedNetworks` defaults to loopback and `ProxyAssertion` is optional.
- The JWT check uses `Microsoft.IdentityModel.JsonWebTokens` and `Microsoft.IdentityModel.Tokens` (Microsoft, already used by ASP.NET Core auth; added as a direct reference at a version at least 7 days old).

### 5. Web (one codebase, two deployments)
- Runtime env `ATHERA_PLANE=customer|operator`. It is read server-side in the Next proxy file, not at build time, so one build serves both.
- **Customer plane:** `/operator/*` returns 404.
- **Operator plane:** only `/operator/*`, `/login`, `/setup-account`, the MFA/passkey setup pages and framework assets are served; everything else returns 404 and `/` redirects to `/operator`. Login copy says "Orphac operator console".
- **Upstream:** `ATHERA_API_UPSTREAM` per deployment. The operator web talks only to the operator API.
- **Security headers on both planes:**
  - `Content-Security-Policy` (strict `default-src 'self'`; scripts by nonce if Next requires it; `frame-ancestors 'none'`);
  - `X-Content-Type-Options: nosniff`;
  - `Referrer-Policy: same-origin`.
  - The operator plane also sends `Cache-Control: no-store` on pages and `X-Robots-Tag: noindex`.
- Read the Next 16 docs in `apps/web/node_modules/next/dist/docs/` for the proxy file and CSP/nonce guidance before writing it.

### 6. Local dev and E2E
- `scripts/dev/up.sh` starts the customer plane only: 3200/5200, no operator credential.
- New `scripts/dev/up-operator.sh` starts the operator plane: web 3300, API 5400, loopback allowlist. It also prints how to create an operator with `--create-operator` (Migrator credential, CLI only).
- `scripts/dev/e2e-fresh-db.sh --operator-console` starts both planes on verification ports. Operator E2E specs use the ops base URL; customer-side assertions (seat limit, reset redemption, first-admin setup) use the customer base URL.

### 7. Deployment guidance (documented, not executed)
New `docs/operations/ATH-OPS-OPERATOR-ACCESS-001.md`:
- **Recommended, host-agnostic:** Cloudflare Tunnel plus Cloudflare Access in front of `ops.athera…`. cloudflared opens outbound-only connections, so the operator host has no inbound port. Access policy: Orphac staff emails; Google Workspace as sign-in provider once Orphac adopts it. The Free plan covers up to 50 users (Cloudflare pricing page, checked 2026-12-08).
- **Alternatives:** Google IAP if hosting lands on Google Cloud; a private network (Tailscale/WireGuard) plus allowlist on a VPS.
- **Hosting checklist:**
  - operator instance on a separate host or container, bound to a private interface;
  - firewall denies inbound;
  - separate secrets;
  - the Operator DB credential exists only there.
- Creating any provider account, DNS or tunnel is an Owner action and is not done here.

## Tests
- **Integration (real PG):**
  - Customer plane: `/api/operator/*` → 404.
  - Operator plane: business routes → 404.
  - Cross-plane session replay → 401 both ways.
  - Operator password sign-in on the Customer plane, and a customer on the Operator plane → `invalid_credentials`.
  - Setup tokens refuse to redeem on the wrong plane.
  - Setup links use the right base URL.
  - Startup guards: Customer plane with an Operator connection string; Operator plane outside Development without access config.
  - M62 down/up/up.
- **Unit (`OperatorAccessGate`, local test JWKS):**
  - CIDR allow and deny; `X-Forwarded-For` ignored;
  - assertion missing, bad signature, wrong `aud`/`iss`, expired or not yet valid, `alg` not allowed, unknown `kid` → refresh;
  - email mismatch with the session and with the login email;
  - 404 with no body.
- **Vitest:** proxy routing per plane; CSP header present.
- **Chromium (fresh DB, both planes):**
  - the S46–S50 operator specs pass against the ops origin;
  - an ops cookie does not grant access on the customer origin and vice versa;
  - the customer origin returns 404 for `/operator`;
  - the first-admin setup link opens on the customer origin.
- Rerun the targeted S46–S50 and S01/S02 auth suites; full gate once at the end.

## Owner-only decisions
- **OD-38: phishing-resistant sign-in for operators.** Require a passkey for operator sessions. Today passkeys serve only for step-up and authenticator codes are accepted. Default: not in S51; it arrives with Google Workspace through the proxy's sign-in policy (security keys).
- **OD-39:** choice of access proxy and hosting. Undecided; Cloudflare Access recommended because it does not depend on the host.

## Implementation plan
Ordered so each step builds and its tests pass before the next. The integration-test fixture move (step 6) is the largest piece of work.

| # | Step | Main files | Done when |
|---|---|---|---|
| 1 | **Plane switch.** New `Security/AtheraPlane.cs` (enum, `IsOperator`, read from `Athera:Plane`). Program.cs maps endpoint groups by plane (lines ~345–405) and replaces `OperatorConsole:Enabled`. Startup guards: Customer plane plus `ConnectionStrings:Operator` → throw; Operator plane plus missing Operator connection → throw. OpenAPI export maps both. | `Program.cs`, `AtheraPlane.cs`, `appsettings*.json` | Customer host returns 404 on `/api/operator/partners`; Operator host returns 404 on `/api/finance/...`; OpenAPI diff empty |
| 2 | **Plane-bound sessions.** M62 adds `user_sessions.plane`. `PostgresTicketStore.StoreAsync`/`StoreRotatedHandleAsync` write the instance plane; rotation copies it. `OnValidatePrincipal` (Program.cs ~152) rejects plane mismatch. Cookie names per plane (Program.cs 139/212/285); web layouts read the plane-specific cookie name (`(shell)/layout.tsx`, `(operator)/layout.tsx`). | `PostgresTicketStore.cs`, `SessionRotation.cs`, `Program.cs`, M62, two layouts | Cross-plane replay → 401; M62 down/up/up |
| 3 | **Sign-in and setup rules.**<br>- Login (`HealthAndAuthEndpoints` `/api/auth/login`) and `/api/auth/mfa/challenge` refuse wrong-plane accounts with the existing `invalid_credentials` response.<br>- `AccountSetupEndpoints` refuses a wrong-plane token subject with `setup_link_invalid`, before claiming the token, so it is not consumed.<br>- `BuildSetupLink(configuration, token, forOperator)`: operator subjects use `OperatorConsole:BaseUrl` (CLI create-operator, team create, team setup-link); customer subjects use `CustomerAppBaseUrl` (partner create, add admin, S49 reset).<br>- `/api/auth/me` on the Customer plane always reports `isOperator=false`, `operatorRole=null`. | `HealthAndAuthEndpoints.cs`, `SecurityAuthEndpoints.cs`, `AccountSetupEndpoints.cs`, `OperatorConsoleMutationEndpoints.cs`, `OperatorTeamEndpoints.cs`, `OperatorConsoleUserActionEndpoints.cs`, `Program.cs` CLI | Integration tests in section Tests pass |
| 4 | **Access gate.**<br>- `Security/OperatorAccessGate.cs` middleware plus `OperatorAccessOptions` (bound from `OperatorConsole:Access`) and a `JwksCache` singleton: `IHttpClientFactory`, 1 h TTL, refetch on unknown `kid` at most once per minute.<br>- Registered first in the pipeline on the Operator plane only.<br>- Email binding:<br>&nbsp;&nbsp;- the gate stores the asserted email in `HttpContext.Items`;<br>&nbsp;&nbsp;- `OperatorGate.RequireOperator` compares it with the operator's email, mismatch → 403 `operator_forbidden`;<br>&nbsp;&nbsp;- login compares it with the submitted email.<br>- Startup guard outside Development/Testing.<br>- Add `Microsoft.IdentityModel.JsonWebTokens` at a version at least 7 days old, matching the major version already in the shared framework. | new files, `Program.cs`, `OperatorGate.cs`, `HealthAndAuthEndpoints.cs`, API csproj | Unit tests in section Tests pass |
| 5 | **Web plane routing and headers.**<br>- `apps/web/src/proxy.ts` (Next 16 proxy file; read `node_modules/next/dist/docs/` first) reads runtime `ATHERA_PLANE`: 404 for the other plane's routes, `/` → `/operator` on the Operator plane.<br>- CSP with a per-request nonce, `frame-ancestors 'none'`, nosniff, `Referrer-Policy: same-origin`; on the Operator plane also `no-store` and `X-Robots-Tag: noindex`. Dev mode adds only what `next dev` needs (`'unsafe-eval'`).<br>- Login and setup pages show plane-specific copy.<br>- Passkey origin and allowed origins are per-instance config (`Security:Passkeys:Origin`, allowed origins); no code change expected, only config. | `proxy.ts`, login/setup page copy, `operatorMessages.ts` | Vitest routing and header tests; no CSP violations in the browser console during E2E |
| 6 | **Integration fixture.**<br>- `PlaneHosts` test helper: two `WebApplicationFactory<Program>` instances (Customer, Operator) over the same `PostgresTestDatabaseFixture` database. The Operator host has a loopback allowlist and test JWKS settings when asserted.<br>- Port S46–S50 suites: operator calls go to the Operator host, customer calls (invitations, seat limits, reset redemption, Activity) to the Customer host.<br>- New `S51PlaneSeparationPostgresTests`. | `tests/Orphac.Athera.IntegrationTests/*` | Targeted S46–S51 + S01/S02/Auth green |
| 7 | **Dev and E2E wiring.**<br>- `up.sh`: Customer plane only; its operator env is removed.<br>- New `up-operator.sh`: web 3300 / API 5400, Operator plane, loopback allowlist, no Migrator credential at runtime.<br>- `e2e-fresh-db.sh --operator-console` exports both planes' ports.<br>- `playwright.config.ts` adds a second API and web `webServer` when `ATHERA_OPERATOR_CONSOLE_E2E=1` and exposes `OPS_BASE_URL`.<br>- S46–S50 specs use `OPS_BASE_URL` for console steps and the default `baseURL` for customer steps.<br>- New `s51-plane-separation.spec.ts`. | scripts, `playwright.config.ts`, `e2e/operator-account.ts`, S46–S50 specs | Fresh-DB Chromium S46–S51 green |
| 8 | **Docs.**<br>- `docs/operations/ATH-OPS-OPERATOR-ACCESS-001.md`: Cloudflare Tunnel + Access setup steps and the IAP/Tailscale alternatives; exact config keys for each; checklist.<br>- ADR: replace "same binary; routes exist only when Enabled" with the plane model.<br>- `PRODUCT.md` console paragraph; S50 UAT access instructions updated to the two-plane local setup.<br>- `docs/evidence/S51/`. | docs | Reviewed |
| 9 | **Gate.**<br>- Full `dotnet test`.<br>- Web typecheck/lint/Vitest/build.<br>- Full fresh-DB Chromium (known baseline: `s44-assistant-intake` pre-existing failure, `s02-dev-console` separate run). | — | Evidence README with counts |

### Risks to watch
- **CSP nonces force dynamic rendering** of every page. Most of the app is already per-request (session cookie checks in layouts); measure build output and note any page that switches from static.
- **Cookie-name references** outside the two layouts (tests, E2E helpers). Grep for `athera.session`, `athera.csrf` and `athera.mfa-pending` before changing names.
- **Passkeys are bound to their origin.** A passkey registered on `app.` never works on `ops.`, which is intended. E2E operator accounts must register any passkey on the ops origin.
- **Current operator sessions die at M62.** This affects development only; the setup guide says to sign in again.
- **The S46–S50 integration suites run long already.** Moving them onto two hosts must not double DB seeding; seed once per class and share the database between both hosts.
