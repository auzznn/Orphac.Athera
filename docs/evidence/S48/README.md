# S48 — Subscription records and seat limits (evidence)

Design: `docs/design/slices/S48-design.md` (includes the OD-31 operator-add-admin exemption). Nothing committed by the agent; UAT script in `UAT.md`.

## What was built
- **M59_SubscriptionTerms**: append-only `operator.subscription_terms` (trigger denies UPDATE/DELETE; FORCE RLS; `athera_operator` SELECT+INSERT behind active-operator policies; zero privileges for `athera_app`, verified 42501) and `platform.tenants.seat_limit int NULL` (NULL = unlimited, all existing tenants stay NULL, column-level `UPDATE(seat_limit)` grant). Down/up/up verified by integration test.
- **`POST /api/operator/partners/{tenantId}/subscription`**: validation (money ≤ 2dp, plan 1–80, status/cycle enums, dates, notes ≤ 2000, reason 1–500), optimistic concurrency on `expectedCurrentVersion` with the unique index backing races (23505 → 409 `concurrency_conflict`), inserts version+1, sets `tenants.seat_limit`, operator audit `SUBSCRIPTION_RECORDED` (full payload), tenant audit on the lowest-code entity whose summary names the plan and seats but never the price.
- **Read side**: partner list gains `subscription` + filter `subscription=none|trial|active|overdue|cancelled`; detail gains `subscription`, `subscriptionHistory` (newest first, recorded-by operator name), `seatsUsed`, `seatLimit`, `pendingInvitationSeats`. `overdue` = ACTIVE and `paid_through` before today's date in Asia/Jakarta from the injected `TimeProvider` (tested at 2026-06-01 17:30 UTC = June 2 Jakarta, when the UTC date is still June 1).
- **Seat enforcement** (tenant plane): one shared `SeatOccupancy` helper — ACTIVE memberships plus PENDING, unexpired invitations whose email is not an ACTIVE member — serialized on a tenant-seat `pg_advisory_xact_lock`. Create-invite blocks at occupancy ≥ limit (409 `seat_limit_reached`), existing-member emails exempt; accept blocks only when it would create a NEW membership at the limit; dev-console user creation same rule as accept; lowering a limit below usage removes nobody but blocks new seats; operator add-admin stays exempt as the OD-31 recovery path.
- **Admin overview** gains `seatLimit`/`seatsUsed`; customer admin page shows "Kursi: X / Y" / "Seats: X / Y" only when limited plus plain-language block copy in EN+ID.
- **Operator UI**: list gains plan, paid-through, Overdue badge (dot icon + text, not colour-only) and the subscription filter; detail gains the subscription section with prefilled record-terms form (reason required, existing step-up pattern), history table, seats X/Y with overage badge.

## Verification results

| Check | Result | Log |
|---|---|---|
| `dotnet build` | 0 warnings, 0 errors | `dotnet-build.log` |
| `dotnet test` filter `S48\|S47\|S46\|S02\|S01\|DevConsole\|Auth` (real PostgreSQL, actual roles) | **72 passed, 0 failed** (2m03s) | `dotnet-test-targeted.log` |
| Web typecheck | 0 errors | (build log runs tsc) |
| Web lint | 0 errors, 1 pre-existing warning (s21 `lockAp`) | `npm-lint.log` |
| Vitest | 226/226 in 44 files | `npm-test.log` |
| Web production build | exit 0 | `npm-build.log` |
| Fresh-disposable-DB Chromium E2E (s48, s47, s46, s02-admin-approvals, s02-dev-console) | **6 passed (45.0s)** | `e2e-fresh.log` |

Fresh E2E database retained for inspection: the run allocates its own `athera_e2e_*` database per invocation (see log header). The operator setup link printed by the CLI during sandbox preparation is redacted in the log; the token was single-use and is already consumed.

Screenshots (visually inspected, no secrets): `operator-subscription-desktop.png` (terms section, 1/1 seats, history), `customer-admin-seats-desktop.png` ("Kursi: 1 / 1" counter), `customer-admin-seat-blocked-desktop.png` (plain-language Indonesian block message), `operator-subscription-mobile.png` (390px, zero horizontal overflow asserted in the test).

## E2E iteration history (kept honest)
1. First run: locator strictness collision — `Catat ketentuan` matched both the section toggle ("Catat ketentuan baru") and the submit button. Fixed with exact-match anchors.
2. Second run: **real product bug** — `recordOperatorSubscription` in the web API client did not send the CSRF token, so the server correctly rejected the mutation with `csrf_validation_failed`. Fixed by following the same `ensureCsrfToken` pattern as the other operator mutations; integration tests had passed because they attach the header directly. This is exactly the class of bug the browser E2E exists to catch.
3. Final run: 6/6 passed.

## Test coverage notes
- `S48SubscriptionPostgresTests.cs` (9 tests): record v1/v2 + audits (tenant audit contains plan/seats, not price), stale-version 409, parallel same-version race (exactly one 201, one 409, exactly 2 rows), validation + gates matrix with zero side effects, append-only enforcement for athera_operator (42501 privilege denial happens before the trigger — both accepted as correct enforcement) and 42501 for athera_app, Jakarta-midnight overdue boundary with fake TimeProvider, subscription filter buckets, seat enforcement matrix (NULL unlimited, invite blocked at limit, member invite exempt, accept blocked when full, second-entity accept allowed when full, lowering keeps members, operator add-admin exempt), parallel accepts with one seat left (exactly one membership), M59 down/up/up.
- `DevConsoleTests.DevConsole_CreateUser_BlockedWhenSeatLimitReached`: dev-console creation works unlimited, blocked at the limit with `seat_limit_reached`, no user row left behind.
- The S46 exact allow-list sweep is updated to the S48 list (adds `operator.subscription_terms:SELECT/INSERT` and `seat_limit` in the tenants UPDATE column set) and passes.
- Vitest `s48-subscription.test.tsx` (6 tests): subscription section rendering, overage badge, overdue badge with text, reason-required + payload shape, customer seat counter shown/hidden, EN+ID block copy present.

## Deviations and notes
- Append-only for the operator role is enforced twice: no UPDATE/DELETE grant exists at all (so 42501 permission-denied fires first) and the trigger. The test accepts either as correct enforcement.
- Parallel record-terms race test issues both requests on one authenticated client — a second sign-in of the same MFA-enabled account hits the MFA challenge, same pattern as S47.
- The operator record-terms response is 201 with `termId`/`version`; no read-your-write token or price is exposed beyond the operator plane.
- E2E first iteration failed on a locator strictness collision (`Catat ketentuan` matched both the section toggle "Catat ketentuan baru" and the submit button); fixed with exact-match anchors. Failure history kept honest here.
