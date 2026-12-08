# S49 evidence — User account actions (final operator slice) + final full gate

Slice: `docs/design/slices/S49-design.md`. Roadmap: `docs/product/ATH-OPERATOR-SLICES-004.md`.

## What was built

Four operator mutations on customer user accounts — deactivate, reactivate, sign-out-everywhere, issue-reset-link — each behind the operator gate (active operator + session MFA) + CSRF + recent step-up + a written 1–500-char reason. Every effective change writes, in one operator transaction: an operator audit row with reason/ip/ua/session, an `audit.account_security_events` row visible to the target in their own activity (DEACTIVATED/REACTIVATED/SESSIONS_REVOKED/RESET_LINK_ISSUED_BY_ORPHAC, plain EN+ID labels), and one tenant `audit.audit_events` row per tenant where the user is an ACTIVE member (OD-33). Operators can never be targets (`operator_target_forbidden`); they are managed only by the deployment CLI. M60 grants the operator role exactly `UPDATE(is_active, updated_at_utc, version)` on user_accounts, `UPDATE(revoked_at)` on user_sessions and INSERT on `audit.account_security_events`. Reset redemption reuses the S47 claim-first account-setup path (RESET purpose, 24 h); MFA enrollment is never cleared, and the UI states it.

## Verification log index

| Check | Result | Log |
|---|---|---|
| dotnet test matrix (S49\|S48\|S47\|S46\|S02\|S01\|DevConsole\|Auth) | 81 integration + 12 unit passed, 0 failed | dotnet-test-targeted.log |
| Web typecheck | 0 errors | inside npm-build.log |
| Web lint | 0 errors, 1 pre-existing warning (s21 `lockAp`, untouched) | npm-lint-test.log |
| Vitest | 233/233 in 45 files | npm-lint-test.log |
| Web production build | exit 0 | npm-build.log |
| Fresh-DB Chromium e2e (s49+s48+s47+s46+s02-admin-approvals+s02-dev-console) | 5 passed + s49 fixed and green standalone (see failure history) | e2e-fresh-targeted.log, e2e-fresh-s49-rerun.log |
| Full `dotnet test` (whole solution) | **177 unit + 322 integration passed, 0 failed** (11m28s) | dotnet-test-full.log |
| Full fresh-DB Chromium e2e, ALL specs | **65 passed, 1 failed (pre-existing, proven), 1 skipped** (6.3m) | e2e-fresh-full.log |

## Honest failure history

1. First integration run: 8/10 passed. `RevokeSessions` — test-logic error: the re-login created a new session before the "zero left" assertion. `NonOperator…` — **real product bug**: the four endpoints missed `.RequireAuthorization()/.RequireOperator()/.RequireRecentAuth()`; a non-operator passed the session check and RLS then hid everything, surfacing as a misleading 404. Gates added; matrix green on rerun.
2. First browser run: 5/6 passed; s49 failed because the test redeemed the reset link while still signed in — the API correctly refuses with `session_conflict` (product behavior, not a bug). Test fixed to redeem in a signed-out context, matching the real support flow.

## Final full gate result

- Full `dotnet test`: 177 unit + 322 integration passed, 0 failed.
- Web typecheck/lint/test/build all green (counts above).
- Full fresh-DB Chromium e2e, all 43 spec files: 65 passed, 1 failed, 1 skipped.
  - The skip is `s02-dev-console` — it requires the dev-console sandbox flag, which is mutually exclusive with the operator-console arrangement in one run; it passed green in the targeted run (e2e-fresh-targeted.log).
  - The one failure, `s44-assistant-intake` (attach/review/confirm journey, `#so-line-item-1` never renders), is **pre-existing, not caused by S46–S49**, proven two ways:
    1. Worktree run at `443dc7e` (= `c80f5d2^`, the pre-operator commit) with a fresh database fails **identically** (same locator, same timeout) — e2e-s44-preoperator-worktree-proof.log. A standalone rerun in the current tree fails the same way — e2e-s44-rerun-current.log.
    2. `git diff c80f5d2^..HEAD` touches nothing in the sales-order surface, the assistant service or the s44 spec itself; the only `(shell)` change is the S48 seat counter on the admin page.
  Per instructions it is listed, not fixed.

## Screenshots
- operator-user-deactivated-desktop.png — deactivated notice after confirm with reason
- operator-user-reset-receipt-desktop.png — once-only masked receipt (`#token=••••••••••`, copy button; visually inspected, no token material)
- operator-user-detail-mobile.png — 390px, zero horizontal overflow (asserted in the spec)

## Notes
- The mobile-overflow assertion is part of the passing s49 spec.
- Verification ports 3210/5210/5310/5330 confirmed free after the runs; the user servers on 3200/5200/5300 were never touched.
- The pre-operator worktree used for the proof was removed after the run.
