# Evidence Packet — Slice S21: Close Management

- **Base commit:** `700dea3` (S20 state update). S21 was tested on that base plus only the S21 changes.
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` | **Product Owner Acceptance:** `PENDING`
- **Design:** [S21-design.md](../../design/slices/S21-design.md)
- **Rulings:** [ATH-CR-017](../../decisions/ATH-CR-017-delegated-accounting-rulings.md), OD-13, OD-16 and OD-21 (delegated, not signed by the Owner)

## What S21 delivers

- **One close gate.** `POST /finance/periods/{id}/close` and `POST /reports/periods/{id}/close` both run the same gate (ordered close, projection, trial balance, control reconciliations, dispatched-uninvoiced). The client can no longer bypass control variances; the `blockOnVariance` request field is removed.
- **Ordered close.** A period closes only when every earlier period is CLOSED or LOCKED, else `409 prior_period_not_closed` naming the open periods.
- **Soft locks.** OPEN periods carry Lock A/P, Lock A/R and Lock All switches (`finance.config.manage`). The posting kernel refuses a posting in a locked area with `409 period_soft_locked` unless the acting user's entity scope holds `finance.period.lock.override`; an override posts and is audit-logged as `GL_SOFT_LOCK_OVERRIDDEN`. Lock A/P covers `ACCOUNTS_PAYABLE`/`AP_CASH`, Lock A/R covers `BILLING`/`RECEIVABLES`, a reversal takes the area of the journal it reverses, `GL_YEAR_END` is exempt.
- **Close checklist.** `GET /reports/periods/{id}/checklist` returns the ordered items (prior periods, optional area locks, dispatched-uninvoiced, projection, trial balance, reconciliations) with per-item status, and the close drawer renders them in order and disables submit until all required items pass.
- **Dispatched-but-uninvoiced (OD-21).** Shipment lines dispatched but not fully invoiced by period end are listed with quantities and COGS. Close is blocked with `409 dispatched_uninvoiced_unacknowledged` until a user acknowledges the current list with a written note. The acknowledgement is insert-only evidence keyed to the close cycle: it stops counting when the list changes (hash mismatch) or the period is reopened.
- **Four-eyes reopen (OD-16).** Reopening a period or a fiscal year is now a request with a mandatory reason (`POST .../reopen` returns 201). A different user holding `finance.period.approve` decides it after step-up; the requester cannot decide their own request and cannot approve without the permission. Approval reopens the target and cascades to every later CLOSED period, each with its own REOPENED close review; a later LOCKED period blocks the reopen entirely (`later_period_locked`). Reject and cancel paths keep the period closed. LOCKED periods can never be reopened.
- **Gapless audit numbering (OD-13).** At every period close, the period's journals receive gapless audit numbers per entity and fiscal year in `gl.journal_audit_numbers` (insert-only for the runtime role, unique per year). Re-closing after a reopen continues the same year sequence; the next year restarts at 1. Periods closed before S21 are backfilled by the migration. Journal detail shows the audit number once assigned.

## Automated verification

| Check | Command | Result | Evidence |
|---|---|---|---|
| .NET build | `dotnet build Orphac.Athera.sln` | PASS, 0 errors | build output |
| EF model drift | `dotnet ef migrations has-pending-model-changes --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api --no-build` | PASS, no pending changes | command output |
| S21 tests | `dotnet test Orphac.Athera.sln --no-build --filter "FullyQualifiedName~S21"` | PASS: unit 9/9, PostgreSQL integration 7/7 | focused run |
| Moved older tests | S04/S16/S18/S19/S20 filtered run | PASS 25/25 after updates | filtered run |
| Full .NET suite | `dotnet test Orphac.Athera.sln` | see [dotnet-test-final.log](dotnet-test-final.log) | [dotnet-test-final.log](dotnet-test-final.log) |
| OpenAPI export | `--export-openapi docs/contracts/openapi.v1.json` | PASS | [openapi-export.log](openapi-export.log) |
| Web checks | `npm run api:check`, `typecheck`, `lint`, `test`, `build` | PASS; Vitest 23 files, 95/95 | [web-checks.log](web-checks.log) |
| Focused Chromium E2E | `scripts/dev/e2e-fresh-db.sh s16-reports-period-close.spec.ts s20-fiscal-years.spec.ts s21-close-management.spec.ts` | PASS 5/5 | [e2e-focused.log](e2e-focused.log) |
| Full Chromium E2E | `scripts/dev/e2e-fresh-db.sh` | see [e2e-full-chromium.log](e2e-full-chromium.log) | [e2e-full-chromium.log](e2e-full-chromium.log) |

`e2e-fresh-db.sh` creates a separate retained `athera_e2e_*` database; `athera_dev` is not touched.

Two honest notes on coverage:

- The first focused E2E run exposed that approval decisions require explicit step-up (sudo) even right after sign-in; the specs now complete the step-up dialog and pass. It also proved the demo close of 2026-11 passes the full gate in a database shared with the S13/S14 specs.
- The first full .NET run (282/282) ran before two additive-only changes: the `finance.period.approve` grant for the demo user Siti and the `finance.period.approve` addition to the `ENTITY_APPROVER` role template. The final full run covers the final code.
- A first full Chromium attempt ran while the 13-minute .NET suite was still running on the same machine; `S02-E2E-01` timed out inside the step-up helper with the session back at sign-in, exactly the heavy-load failure mode already recorded in the state log for an earlier run. The spec passes in isolation, and the final full Chromium run was repeated without concurrent load ([first attempt log](e2e-full-chromium-under-load.log)).

## PostgreSQL tests

| Test | Covers |
|---|---|
| `S21_API_01` | Both close endpoints run the same gate; February refuses while January open (`prior_period_not_closed`); hard-lock of an OPEN period refused; control variance blocks close with no client bypass; close succeeds after the variance is reversed |
| `S21_API_02` | Audit numbers gapless across two periods of one year, continue after reopen/re-close, restart at 1 in the next year, journal detail exposes them; runtime role cannot UPDATE/DELETE audit numbers or close tasks |
| `S21_API_03` | Reopen: reason required, permission denied, open target refused, reject with mandatory note keeps period closed, step-up enforced, self-approval 403, requester-only cancel, approval cascades to later periods with REOPENED reviews and bumps close cycles, later LOCKED period blocks |
| `S21_API_04` | Fiscal-year reopen request cascades into the next year's closed periods; closing journal reversed |
| `S21_API_05` | Soft locks per area incl. reversal area; other areas and periods unaffected; override posts and is audited; Lock All blocks AP and manual journals; soft locks refused on closed periods |
| `S21_API_06` (in S14 class) | Dispatched-uninvoiced: checklist lists the line, close blocked, note required, acknowledgement completes the item, partial invoicing invalidates the acknowledgement (`changed_since_acknowledgement`), re-acknowledgement unblocks close |
| `S21_PG_07` | M25 down/up round trip: audit numbers backfilled for already-closed periods, RLS forced on both new tables |

## Migration

- `20261130162516_M25_CloseManagement`: period soft-lock columns + `reopen_count`, `gl.period_close_tasks` and `gl.journal_audit_numbers` (both insert-only for `athera_app`, RLS forced), backfill of audit numbers for periods closed before S21.
- `athera_dev` has not been migrated by this slice; `scripts/dev/up.sh` applies M25 on next start. Pre-existing CLOSED periods there get their audit numbers from the backfill.

## Permissions

- New: `finance.period.approve` (decide reopen requests; auto-sensitive as `finance.*`) and `finance.period.lock.override` (soft-lock override). Neither is in a role template except `finance.period.approve` in `ENTITY_APPROVER`; the override is deliberately grant-by-approval only.
- Demo: Budi (controller) holds both; Siti holds `finance.period.approve` so the demo can show the four-eyes flow in both directions.

## Screenshots

- [Close drawer with ordered checklist, blocked submit (desktop)](screenshots/s21-close-checklist-desktop.png) — also shows the approved reopen requests and the cascade note on 2026-10
- [Close checklist (mobile 390px)](screenshots/s21-close-checklist-mobile.png)
- [Soft locks set on 2026-11](screenshots/s21-soft-locks-set-desktop.png)
- [Soft locks restored](screenshots/s21-soft-locks-restored-desktop.png)
- S16 evidence has the four-eyes reopen flow: [pending](../../evidence/S16/screenshots/04b-reopen-request-pending-desktop.png), [approved](../../evidence/S16/screenshots/04c-reopen-request-approved-desktop.png)

## Manual UAT script

1. Sign in as `budi.santoso@demo.athera.local`, open Finance for NUSA-JKT, tab **Periode Fiskal & Pajak**.
   - Expected: each OPEN period row shows "Kunci lunak" with Kunci A/R, Kunci A/P and Kunci semua; CLOSED rows offer only "Kunci permanen".
2. Toggle **Kunci semua** on 2026-11, then try to submit a manual journal dated in November (as a preparer).
   - Expected: refused; the message says the period is locked for this area. Toggle the lock off again.
3. Open Reports, tab **Rekonsiliasi & Tutup Buku**, choose **Tutup Periode** on 2026-11.
   - Expected: the close drawer lists the checklist in order with per-item status; if any required item is unmet the submit button stays disabled and red text says why. If dispatched-uninvoiced lines exist they are listed with quantities and can be acknowledged with a note.
4. Close the period, then choose **Buka Kembali** on the same row and submit a reason.
   - Expected: success message says the request waits for approval; the "Permintaan buka kembali" section shows it as "Menunggu persetujuan" with the affected periods.
5. In a second browser, sign in as `siti.rahayu@demo.athera.local`, open Reports, write a decision note and choose **Setujui & buka kembali**.
   - Expected: identity re-verification is requested the first time; after retry the request shows "Disetujui" and 2026-11 is open again. Budi cannot approve his own request (no approve button on his own row).
6. Choose **Tolak** on another request without a note.
   - Expected: an error says a decision note is required.

## Deferred / known limits

- Lock order is not separately enforced; a LOCKED period instead freezes reopening of everything before it (deliberate, see design).
- Manual checklist tasks beyond dispatched-uninvoiced (e.g. bank reconciliation sign-off) are not part of S21; the insert-only task table is ready for them.
- Indonesian tax review and filing remain blocked as ruled in ATH-CR-017.
