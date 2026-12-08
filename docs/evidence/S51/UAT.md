# S51 UAT — Separate, hidden operator console

## Scope
Plane separation: `Athera:Plane` (Customer default | Operator), plane-bound sessions and cookies, wrong-plane sign-in/setup rules, the operator access gate (network allowlist + signed proxy assertion), web plane routing with CSP nonces, scripts and Playwright two-plane wiring.

## What was verified
1. Startup guards on real configuration:
   - Customer plane + `ConnectionStrings:Operator` set → startup refuses (also proven live by the first E2E run below, which failed exactly on this guard when the variable leaked into the customer webServer).
   - Operator plane without the Operator connection → startup refuses.
   - Operator plane in Production without complete ProxyAssertion and non-empty AllowedNetworks → startup refuses (integration test).
2. Route separation: customer host returns 404 for `/api/operator/*`; operator host serves only health, the auth family and the operator routes. Browser evidence in `s51-plane-separation.spec.ts` (both directions).
3. Plane-bound sessions (M62): plane written at issuance, copied on rotation, mismatch validates as 401. Cookie names differ per plane (`athera.ops.session`, `athera.ops.csrf`, `athera.ops.mfa-pending`); web layouts pick the cookie by `ATHERA_PLANE`.
4. Wrong-plane sign-in: operators cannot sign in on the customer plane; only ACTIVE operators sign in on the operator plane; every wrong-plane failure is the uniform `invalid_credentials` with the same shape as a wrong password. Wrong-plane setup tokens are `setup_link_invalid` and are NOT consumed.
5. `BuildSetupLink` uses `OperatorConsole:BaseUrl` for operator subjects (CLI `--create-operator`, team create, team setup-link), `OperatorConsole:CustomerAppBaseUrl`/`CustomerAppBaseUrl` for customer subjects. CLI exits 1 with clear stderr when the base URL is missing.
6. `/api/auth/me` on the customer plane reports `isOperator=false`, `operatorRole=null`.
7. OperatorAccessGate unit tests (local RSA + EC keys, fake JWKS handler): null remote IP → 404, loopback default CIDRs, v4/v6 CIDR matching, valid RSA/EC assertions accepted, wrong issuer/audience/expiry/algorithm rejected, unknown-kid refetch capped at once per minute, missing header → 404. The gate never trusts X-Forwarded-For; failures are bare 404 with no body.
8. Email binding: when the proxy assertion is configured, sign-in compares the asserted email with the submitted email (mismatch → invalid_credentials) and `RequireOperator` compares it with the operator's email (mismatch → 403 operator_forbidden).
9. Web plane routing (`apps/web/src/proxy.ts`): customer plane 404s `/operator/*`; operator plane serves only `/operator/*`, auth/setup/MFA/passkey pages and framework assets, redirects `/` → `/operator`, 404s other customer pages. Both planes send a per-request CSP nonce, frame-ancestors 'none', nosniff, Referrer-Policy; the operator plane adds `Cache-Control: no-store` and `X-Robots-Tag: noindex`. One build serves both planes (runtime `ATHERA_PLANE`); `/login` is deliberately dynamic so the plane copy is not baked at build time.
10. Operator login copy differs per plane (EN+ID, `operatorHeading`/`operatorSubtitle`).
11. Scripts: `up.sh` customer-plane only; `up-operator.sh` new (web 3300 / API 5400, loopback allowlist, port-busy refusal, CLI instructions without secrets); `e2e-fresh-db.sh --operator-console` provisions both planes plus the S50 extra operators without printing raw setup tokens.
12. S46–S50 integration suites ported to plane factories and green; new `S51PlaneSeparationPostgresTests` green.

## Known limitations
- In Development/Testing the gate allows operation without a proxy assertion and defaults the network list to loopback; production refuses to start without both. There is no production deployment yet, so the production startup path is verified by test, not in a live deployment.
- The TestServer transport reports a null remote IP; a test-only startup filter pins loopback in the operator-plane factory. Real Kestrel always reports the socket peer.
