# S50 evidence — Operator roles and team management

Verification of `docs/design/slices/S50-design.md` (committed dda653c), Owner-approved defaults OD-36/OD-37. Nothing in this slice is committed yet.

## Verification chain (rework round, after lead review)

| Check | Result | Log |
|---|---|---|
| `dotnet build` (full solution) | 0 warnings, 0 errors | `dotnet-build.log` |
| `dotnet test` filter `S50\|S46\|S49` (real PostgreSQL, real roles; S46 includes the exact allow-list sweep) | **32 passed, 0 failed** (4m16s) | `dotnet-test-targeted.log` |
| `dotnet test --filter S50` alone | **15 passed, 0 failed** (13 original + 2 new hardening tests) | `dotnet-test-s50-only.log` |
| Web typecheck (`tsc --noEmit`) | 0 errors | — |
| Web lint | 0 errors, 1 pre-existing warning (s21 `lockAp`, untouched) | `npm-lint.log` |
| Vitest | **243/243 in 46 files** (8 team + 2 new role-hiding tests) | `npm-test.log` |
| Web production build | exit 0 | `npm-build.log` |
| Fresh-DB Chromium E2E s50 spec (screenshots retaken) | **1 passed** (39.9s run) | `e2e-fresh-s50-final.log` |
| Fresh-DB Chromium E2E s50 spec with the browser promotion flow | **2 passed** (1.4m) | `e2e-s50-promotion.log` |
| Fresh-DB Chromium E2E full run, ALL specs | **67 passed, 1 failed (pre-existing s44), 1 skipped (s02-dev-console)** (8.2m) | `e2e-fresh-full.log` |
| Fresh-DB Chromium E2E `s02-dev-console` standalone (exclusive dev-console flag) | **1 passed** (13.8s) | `e2e-s02-dev-console.log` |

## Rework-round findings (lead review) and resolutions

1. **M61 hardened in place** (uncommitted migration, Down kept symmetric): `EXPIRED` added to `ck_sar_status`; the insert policy now requires the requester to be the acting operator with an undecided PENDING row (a super admin can no longer forge another operator as requester or insert a pre-approved row); the update policy restricts decisions to PENDING rows with `decided_by` = actor, plus the narrow actorless EXPIRED transition; the promotion trigger additionally requires `expires_at_utc > decided_at_utc`.
2. **Expired-request bug fixed**: an expired request previously stayed PENDING forever and the partial unique index then blocked every new request for that target with 409. The create-request transaction now sweeps expired rows to EXPIRED under the roster lock before inserting; the roster GET lists only unexpired PENDING rows. Covered by `ExpiredRequest_IsSweptAndANewRequestSucceeds` (old row EXPIRED, new request 201).
3. Dead `catch (PostgresException InsufficientPrivilege)` in the roster GET removed — RLS filters rows rather than raising, and a raise inside the transaction would have poisoned the commit anyway.
4. New DB-level tests under `athera_operator` with an active super-admin actor: forged requester denied (42501), pre-approved insert denied, `decided_by` reassignment to another operator denied, direct approval of an expired request + same-transaction promotion raises in the trigger.
5. ADR corrected: honest statement that a `RequireOperatorRole` defect would let Sales/Support cross-act and the database would not stop it (S47–S49 policies check only for an active operator); the CLI is documented as bootstrap for the first operator, for a second super admin when only one exists, and as break-glass; items 1b–1d described.
6. **Evidence screenshots retaken**: the original `team-desktop.png` showed "Memuat…" because it was captured before rows rendered — the spec now waits for a roster row. `team-mobile.png` previously clipped a horizontally scrolling table; the roster now renders stacked cards below `md` (role, status, MFA, last sign-in and the row actions all reachable without horizontal scroll — asserted in the spec), matching the mobile information hierarchy of the other operator pages.
7. **Vitest hiding coverage added**: UserActions hidden for SALES / shown for SUPPORT; partner mutation controls (lifecycle, profile, subscription) hidden for SUPPORT / shown for SALES.

## Failure history (honest, rework round)

1. The role-hiding wiring from the first round had silently broken the s46–s49 Vitest files: they never mocked `fetchCurrentUser`, so the role hook resolved to null and every role-gated control disappeared — standalone runs of those files failed. The first round's "241/241" log is therefore not reproducible as evidence for the final state and is superseded by `npm-test.log` (243/243) in this round. Fixed by mocking `fetchCurrentUser` in each affected file.
2. First rework E2E attempt: strict-mode violation — the mobile cards duplicate roster text in the DOM (the desktop table is only hidden by media query), so `getByText` matched two elements; the spec now uses `.first()`/list scoping. Second attempt: the role-label regex matched the hidden desktop table cell first; scoped to the mobile `li` cards. Third attempt passed. The mobile assertions now prove role, status and the row actions are visible without horizontal scrolling at 390px.
3. Full-suite Vitest runs executed concurrently with the parallel `dotnet test` matrix flaked on async timeouts (CPU starvation). On an idle machine the full suite passes deterministically; `asyncUtilTimeout` was raised to 4s in the shared setup as insurance.
4. First rework `dotnet test --filter S50` run: one failure in the new test — seeding a second PENDING request for the same target collided with the partial unique index (test-setup bug); fixed by seeding the expired request against a separate target operator.

## First-round failure history (kept for the record)

1. First S50 run (10/13): `CreateOperator` 500 — root cause: M57 grants column-level SELECT on `identity.asp_net_users` including `NormalizedEmail` but not `NormalizedUserName`; the exists-check used the ungranted column. Fixed to `NormalizedEmail` (UserName = email in this system).
2. First S50 run: promotion trigger did not fire — inside SECURITY DEFINER `current_user` is the function owner, so `current_user = 'athera_operator'` was never true. Fixed to `session_user`. The DB-level test proves a direct SUPER_ADMIN update raises.
3. Test-setup bugs fixed: missing `token_id` in the token seed INSERT; disabled-operator assertion corrected to 401 (sessions revoked → unauthenticated, correct behavior); retired sessions excluded from the live-session count.
4. First-round targeted matrix run: 86 passed, 7 failed — 6 with `NpgsqlException: The operation has timed out` under parallel database-creation load plus one downstream 500, all in pre-existing tests; rerun of exactly those 7 passed 7/7. Load flakes, not regressions.
5. E2E first run: the s50 spec's step-up helper matched the mutation dialog instead of the global re-verification dialog. Fixed; rerun passed.

## Browser promotion flow (third round, closing the first-round deviation)

The s50 spec now covers the full two-super-admin approval in real browsers:

- Super admin A (the CLI-provisioned sandbox operator) creates Sales operator X through the UI and requests super admin with a reason.
- A sees the pending request with only Cancel — the Approve button count on the requester’s own request is asserted as zero (`team-pending-request-desktop.png`).
- Second super admin B — created by the extended `scripts/dev/e2e-fresh-db.sh` through the deployment CLI with `--role SUPER_ADMIN` (setup link redeemed in a separate browser context, password + TOTP enrolment with per-account cached keys in `apps/web/e2e/operator-account.ts`) — signs in, sees the pending request and approves with step-up and a reason. X’s roster role becomes Super admin and the request leaves the pending list (`team-promotion-approved-desktop.png`).
- Sales reader C (`--role SALES`, same provisioning) sees the roster read-only: no Add operator, no row actions, no Approve (`team-sales-readonly-desktop.png`).

## Full-run classification (Part B)

| Outcome | Count | Detail |
|---|---|---|
| Passed | 67 | includes all s46–s50 operator specs and the new promotion test |
| Failed | 1 | `s44-assistant-intake` — pre-existing, unrelated to S46–S50: identical signature (`#so-line-item-1` never renders, `scrollIntoViewIfNeeded` timeout) to the failure already proven at pre-operator commit `443dc7e` in the S49 gate (`docs/evidence/S49/e2e-s44-preoperator-worktree-proof.log`); not fixed per instructions |
| Skipped | 1 | `s02-dev-console` — mutually exclusive dev-console flag in the full run; passes standalone (1 passed, `e2e-s02-dev-console.log`) |

## Deviations from the spec

- None remaining for the approval flow: the two-super-admin promotion is covered end to end in the browser (see above). The concurrency races (parallel demotions, double-approve) remain integration-level evidence only, since they cannot be driven deterministically through a browser.
- Append-only enforcement and role constants live in `OperatorRoles` (single source used by every endpoint filter).

## Notes
- No EXPIRED status label exists in the frontend because the roster only ever lists unexpired PENDING requests; decided/expired rows are visible in the activity log, not the team page.
- Verification ports 3210/5210/5310/5330 confirmed free after the runs; the user's servers on 3200/5200/5300 were never touched.
- Raw setup tokens in logs scrubbed as `#token=REDACTED`.
- Scratch database `athera_s50dbg` (CLI verification artifact) remains in the container; drop if unwanted.

## Screenshots
- `team-desktop.png` — roster rows fully rendered with roles/statuses/actions (retaken after row render)
- `team-add-receipt-desktop.png` — once-only masked setup-link receipt
- `team-mobile.png` — 390px stacked cards: role, status, MFA, last sign-in and row actions reachable without horizontal scroll
- `team-pending-request-desktop.png` — requester A sees their own pending request with Cancel only, no Approve
- `team-promotion-approved-desktop.png` — second super admin B's roster after approval: X is Super admin, no pending requests
- `team-sales-readonly-desktop.png` — Sales operator C: read-only roster, no Add operator, no action column
