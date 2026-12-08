# S51 evidence — Separate, hidden operator console

Slice spec: `docs/design/slices/S51-design.md`. Plane separation per `ATH-CR-019` §10: the operator console is a physically separate deployment of the same binary and web build, plane-bound sessions/cookies, network allowlist + signed proxy assertion in front.

## Package decision
`Microsoft.IdentityModel.JsonWebTokens` **8.23.0** (plus `System.IdentityModel.Tokens.Jwt` 8.23.0 in the unit test project), published **2026-09-18** — ~12 weeks before adoption, far beyond the required 7-day maturity window. Compatible with the ASP.NET Core 10 shared framework (no conflicts in the dependency graph; central package versions in `Directory.Packages.props`).

## Verification results — final gate (after review rework)

| Step | Result | Log |
|---|---|---|
| `dotnet build` (full solution) | 0 warnings, 0 errors | `dotnet-build.log` |
| FULL `dotnet test` (unit + integration) | **188 unit + 343 integration passed, 0 failed** (integration 20m32s) | `dotnet-test-full.log` |
| Web typecheck / lint | 0 errors, 1 pre-existing s21 `lockAp` warning | `npm-typecheck.log`, `npm-lint.log` |
| Vitest | **243/243 in 46 files** | `npm-test.log` |
| Web production build | exit 0 | `npm-build.log` |
| FULL fresh-DB Chromium, all specs, `--operator-console` | **68 passed, 1 failed, 1 skipped** (7.2m) — failure is the proven pre-existing `s44-assistant-intake`; skip is `s02-dev-console` (mutually exclusive flag) | `e2e-fresh-full.log` |
| `s02-dev-console` standalone (`--dev-console`) | **1 passed** (15.9s) | `e2e-s02-dev-console.log` |

### Failure classification (full run)
- `s44-assistant-intake` test 1 — **pre-existing, unrelated, not fixed**. Identical signature to the failure proven at pre-operator commit `443dc7e` in `docs/evidence/S49/e2e-s44-preoperator-worktree-proof.log`: `#so-line-item-1` never renders, `scrollIntoViewIfNeeded` hits the 45 s test timeout. Byte-for-byte the same failure mode; no new proof run needed.
- `s02-dev-console` — skipped in the full run because the dev-console and operator-console flags are mutually exclusive; green standalone.
- **Zero CSP violations or page errors** across all 68 passing specs — enforced by the new auto-fixture guard.

## Review-round rework (lead review of the first implementation)

1. **OperatorAccessGate email binding hardened**: a configured proxy assertion whose JWT carries no (or an empty) email claim is now denied outright (bare 404) — previously it silently disabled the email binding. `EmailClaim` is part of `ProxyAssertionOptions.IsComplete`, and both startup-guard messages list it. The bindings in `OperatorGate` and login are simplified: when the assertion is configured, a missing item is itself a mismatch. New unit test `ValidAssertionWithoutEmailClaim_IsDenied` (valid RSA signature, no email claim → 404, pipeline never runs).
2. **Algorithm allow-list moved into `TokenValidationParameters.ValidAlgorithms`** — validation itself rejects disallowed algorithms instead of a post-validation check of the unvalidated header.
3. **Custom `IPNetwork` struct deleted** in favor of `System.Net.IPNetwork` (.NET 8+, `Parse`/`Contains`). `AllowedNetworks` CIDRs are parsed in the startup guard — a bad entry fails startup with a message naming `OperatorConsole:Access:AllowedNetworks`, never at the first request. IPv4-mapped handling and null-remote-IP → deny unchanged.
4. **CSP hardening and violation guard**:
   - New shared auto-fixture `apps/web/e2e/test-base.ts`: every spec (all 47 rewired to import `test`/`expect` from it) collects console messages matching `/Content Security Policy|Refused to/i` plus `pageerror` events and fails the test on any.
   - `style-src-attr 'unsafe-inline'` added while `style-src` stays nonce-only — covers the dynamic inline style *attributes* in `StarTrail.tsx` and `AskAtheraPanel.tsx` (star positions, viewport min-height); attribute styles cannot execute script.
   - `upgrade-insecure-requests` is emitted only when the request protocol is https.
   - **The guard immediately caught a real root defect** (see failure history): the hand-written theme-bootstrap inline `<script>` in the root layout never received the nonce. Fixed per the Next.js CSP guide by reading `x-nonce` from `headers()` in the now-async root layout and applying it to the script.
5. **Customer-plane account mapping proven**: `OperatorAccount_OnCustomerPlane_GetsNoSessionAtAll` — the wrong-plane login fails with the uniform `invalid_credentials` *and* zero session rows exist for the operator afterwards (nothing to replay). `AuthMe_OnCustomerPlane_NeverClaimsOperator` asserts `isOperator=false`/`operatorRole=null` on the customer-plane `/api/auth/me`.

## Static → dynamic page changes (architectural, deliberate)
Every HTML page renders dynamically: a CSP nonce can only be injected at request-render time, so statically prerendered pages ship scripts without a nonce and never hydrate. `force-dynamic` is exported from the root layout. Only `apple-icon.png`, `icon.svg` remain static (`_not-found` follows the root layout). `/login` additionally needs dynamic rendering because its operator/customer copy is plane-specific and one build serves both planes.

## Failure history (honest, full slice)

### Round 1 (initial implementation)
1. First matrix run 95/96 — startup-guard test flaked under parallel load; green standalone and in the re-run.
2. Vitest `s49-user-actions` race — `getByRole` ran before the role fetch resolved; fixed to `findByRole`.
3. E2E run 1: every spec failed at startup — the customer-plane webServer inherited `ConnectionStrings__Operator` and the startup guard correctly refused to boot; fixed by blanking it in the webServer env.
4. E2E run 2: all operator specs failed — CSP nonces blocked every script on statically prerendered pages; fixed with root-layout `force-dynamic`.
5. E2E run 3: s50 spec helper regex didn't match the English step-up dialog title; s51 asserted the post-layout-redirect URL instead of the raw redirect. Both test bugs, fixed.
6. AppShell hard-depended on `/api/workspaces`, unmapped on the operator plane — operators saw "Unable to verify session"; fixed to skip the fetch for operators (they cannot hold memberships).

### Round 2 (review rework, this gate)
7. **First full-run attempt aborted before tests**: the harness defaulted to the user-facing ports 3200/5200/5300 because the verification-port env vars were not exported; Playwright refused to start (port in use) and nothing user-owned was touched. Rerun discipline corrected — all runs export `ATHERA_WEB_PORT=3210 ATHERA_API_PORT=5210 ATHERA_ASSISTANT_PORT=5310 ATHERA_FAKE_MODEL_PORT=5330 ATHERA_OPS_WEB_PORT=3310 ATHERA_OPS_API_PORT=5410`.
8. **First completed full run: 7 passed / 62 failed** (`e2e-fresh-full-run1-csp-failures.log`, kept as evidence). The new CSP guard did exactly its job: 122 violation hits, all one root cause — the root layout's inline theme-bootstrap `<script>` (constant hash `sha256-aQiEPLPsr6…`) had no nonce because hand-written scripts are not auto-nonced by Next.js (only framework scripts are). The fix (nonce read from `headers()` in the async root layout) was verified by curl inspection — the rendered script tag carries the per-request nonce — before the rerun. Test-side lesson: `next start` serves the *built* `.next`; the first smoke failure after the fix was a stale build, not a bad fix.
9. **Second full run: 68/1/1** as classified above — the remaining failure is the proven pre-existing s44.

## Browser evidence
- `plane-operator-console.png` — operator signed in on the operator plane, console renders.
- `plane-customer-login-refused.png` — the same credentials on the customer plane produce the uniform invalid-credentials error; wrong-plane sign-in is indistinguishable from a wrong password.
Both visually inspected. Console-message scan of the passing run shows zero CSP violations.
