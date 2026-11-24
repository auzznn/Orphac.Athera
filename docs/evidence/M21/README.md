# M21 session handle rotation: verification and UAT

Source base: `1ed4bf2`. Verification includes the M21 changes and the local web working tree.
This slice extends the M19/M20 schema with two nullable columns on
`identity.user_sessions` and the stock cookie-handler rotation. No production
deployment or owner acceptance.

## Local results

Full-gate results from the complete pre-review change set (throwaway
PostgreSQL 18, tmpfs, durability off):

- `dotnet test Orphac.Athera.sln`: `Orphac.Athera.UnitTests` 79/79;
  `Orphac.Athera.IntegrationTests` 153/153; zero skipped.
- Web in an isolated copy: `api:check`, `eslint`, `next build`
  (Next.js 16.4.6 Turbopack), `tsc --noEmit` all PASS; Vitest 21 files /
  67 tests PASS.
- That gate also surfaced one real defect: a first Chromium run failed once
  when a request already in flight during a step-up rotation blocked on the
  session-row lock and was later classified as retired-handle replay,
  revoking every handle for the user. `RetrieveAsync` now classifies by the
  READ COMMITTED statement snapshot instead — an in-flight request that
  reached PostgreSQL before the retirement committed gets a plain 401;
  only a handle first presented after retirement is classified as replay.

Final targeted re-verification after that fix (fresh throwaway PG,
fresh seeded API DB, unchanged production web build):

- `dotnet test tests/Orphac.Athera.IntegrationTests --filter FullyQualifiedName~SessionRotationTests`:
  6/6 PASS, including `RequestBlockedBehindUncommittedRetirementGets401NotWipe`,
  which holds a real uncommitted retirement, proves the replayed request
  blocked on it via `pg_blocking_pids`, gets 401 with no wipe and no audit,
  then shows the post-commit replay wiping all handles once.
- `npx playwright test -c playwright.m20.config.ts e2e/s02-admin-approvals.spec.ts e2e/m20-account-settings.spec.ts`
  against the disposable seeded stack (loopback API + web): 4/4 PASS, and
  zero `SESSION_REUSE_DETECTED` events were written — the earlier
  false-positive logout did not recur.

See [verification log](verification.log) for the safe summary lines from the
actual command outputs. EF reported no pending model changes; the migration
only adds `retired_at` and `replaced_by_session_id`.

## Rehearsal on synthetic accounts

1. Sign in, step up with the account password. The session cookie value must
   change; the old cookie replayed on another client returns 401 and revokes
   every handle for that account. `SESSION_REUSE_DETECTED` appears once in
   Security Activity. A fresh login afterwards works normally.
2. A lookup already waiting on the database row when rotation commits returns
   401 without revoking other sessions. A delayed tab request first reaching
   the database after retirement still triggers account-wide sign-out.
3. Change password or add/remove a passkey or TOTP on an elevated session:
   a replacement cookie is issued on success; a failed change issues none.
4. Sessions & Devices: revoke "current device" after a step-up — the panel
   re-resolves the live handle instead of using the stale id and returns to
   `/login` only when the revoke actually succeeded.
5. Other sessions remain individually revocable; revoking an unrelated
   user's sessions never touches yours.

Use local test material only. Never attach cookies, protected tickets,
security stamps, or seeded credentials to a support ticket.

## Final full-suite run: `aee37c4` (2026-11-24 UTC)

Detached `git worktree add --detach /tmp/athera-m21-verify aee37c4`;
verified HEAD `aee37c4b04556003554780dfae04489fe73401c6` and clean Git
status before setup and after the run. The test process used a fresh
PostgreSQL 18.3 instance on loopback, not the development database.
Dependencies came from the checkout (`npm ci`); no local web edits or
build outputs were copied in.

| Command | Exit | Result |
|---|---:|---|
| `dotnet build Orphac.Athera.sln --configuration Release` | 0 | 0 warnings, 0 errors (.NET SDK 10.0.401) |
| `dotnet test Orphac.Athera.sln --configuration Release --no-build` | 0 | 79/79 unit; 154/154 PostgreSQL integration |
| `npm ci --no-audit --no-fund` (in `apps/web`) | 0 | Clean install (Node 26.13.1, npm 11.20.0) |
| `npm test` (in `apps/web`) | 0 | 67/67 web tests in 21 files |

Both suites ran once, unfiltered, with no retries or skips. The integration
count increased from 153 to 154 because this commit includes
`RequestBlockedBehindUncommittedRetirementGets401NotWipe`.

```text
Passed!  - Failed:     0, Passed:    79, Skipped:     0, Total:    79, Duration: 68 ms - Orphac.Athera.UnitTests.dll (net10.0)
Passed!  - Failed:     0, Passed:   154, Skipped:     0, Total:   154, Duration: 6 m 4 s - Orphac.Athera.IntegrationTests.dll (net10.0)
 Test Files  21 passed (21)
      Tests  67 passed (67)
```

The temporary worktree and test database instance were removed. This is
local test evidence, not a deployment or Owner sign-off. The [M21 cutover
checklist](../../runbooks/LOCAL_AND_STAGING_OPERATIONS_RUNBOOK.md#m21-cutover-no-mixed-versions)
defines the separate post-deploy smoke test.
