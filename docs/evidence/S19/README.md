# Evidence Packet — Slice S19: Controlled Manual Journals

- **Base commit:** `c5bfb81`
- **Tree:** S19 is **uncommitted** on a working tree that also contains unrelated uncommitted work; no SHA identifies the tested tree.
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` with one unrelated pre-existing full-Chromium failure | **Product Owner Acceptance:** `PENDING`
- **Design:** [S19-design.md](../../design/slices/S19-design.md)
- **Ruling:** [ATH-CR-017](../../decisions/ATH-CR-017-delegated-accounting-rulings.md), OD-14

## What S19 delivers

Manual journals no longer post directly. A preparer submits a standard or reversal journal request; a different user with `finance.journal.approve` decides it after step-up authentication. Approval posts through the GL kernel in one transaction. Manual journals cannot use subledger control accounts, and only `GL_MANUAL` journals can be reversed from the ledger screen. Standard requests can carry an auto-reversal date.

## Automated verification

| Check | Command | Result | Evidence |
|---|---|---|---|
| .NET build | `dotnet build Orphac.Athera.sln` | PASS, 0 warnings / 0 errors | [dotnet-build.log](dotnet-build.log) |
| EF model drift | `dotnet ef migrations has-pending-model-changes --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api` | PASS, no pending changes | [ef-pending-model-changes.log](ef-pending-model-changes.log) |
| Focused .NET tests after final rework | `dotnet test Orphac.Athera.sln --filter "FullyQualifiedName~S19"` | PASS: unit 6/6, integration 5/5. Earlier post-review S19/S04/S16/S18 run also passed: unit 12/12, integration 19/19. | [focused-test.log](focused-test.log) |
| Full .NET suite from handoff 1 | `dotnet test Orphac.Athera.sln` | 248 passed, 1 failed. Sole failure: pre-existing `S18_PERF_01` read p95 2684ms > 2000ms; POST/decision p95 34ms. The same failure exists without S19 per `docs/evidence/maintenance/2026-11-30-snapshot-strip.log`. | [dotnet-test.log](dotnet-test.log) |
| OpenAPI export | API `--export-openapi docs/contracts/openapi.v1.json` | PASS | [openapi-export.log](openapi-export.log) |
| Web baseline before edits | `npm run typecheck`; `npm run lint`; `npm test` | Baseline PASS: typecheck 0, lint 0, Vitest 82/82 | [web-baseline.log](web-baseline.log) |
| Generated client sync | `npm run api:check` | PASS, 0 diff | [web-checks.log](web-checks.log) |
| Web typecheck | `npm run typecheck` | PASS | [web-checks.log](web-checks.log) |
| Web lint | `npm run lint` | PASS | [web-checks.log](web-checks.log) |
| Web unit tests | `npm test` | PASS after final rework: 23 files, 88/88 tests | [web-checks.log](web-checks.log) |
| Web production build | `npm run build` | PASS | [web-checks.log](web-checks.log) |
| Focused Chromium E2E | `scripts/dev/e2e-fresh-db.sh e2e/s04-finance-gl.spec.ts` | PASS after final rework: 2/2 | [e2e-s04.log](e2e-s04.log) |
| Full Chromium E2E | `scripts/dev/e2e-fresh-db.sh` | 36 passed, 1 failed, 1 skipped. Failure is S06 heading copy (`Penerimaan di Dermaga & Penerimaan Stok Bernilai` vs the spec’s older `Penerimaan Dermaga` expectation) in files outside S19 and already carrying unrelated uncommitted edits; not caused by S19. Skip is the dev-console spec because the non-dev-console harness does not enable it. | [e2e-full-chromium.log](e2e-full-chromium.log) |

`e2e-fresh-db.sh` creates a separate retained `athera_e2e_*` database. It does not reset or drop `athera_dev`.

Full-suite note: the full .NET suite and full Chromium suite were last run before the final display-name/journal-label rework. Narrow final-rework verification is the post-rework evidence above.

## Migration evidence

- Exact handwritten/raw migration SQL: [migration-m23-raw-sql.md](migration-m23-raw-sql.md)
- Migration: `20261130131738_M23_ControlledManualJournals`
- The Down migration restores the M04 `gl.enforce_journal_entry_integrity()` body exactly and drops the S19 objects/triggers/policies.

## Web screenshots

- [Composer](screenshots/s19-journal-composer-desktop.png)
- [Pending request](screenshots/s19-pending-request-desktop.png)
- [Approver view](screenshots/s19-approver-view-desktop.png)
- [Approved request with journal link](screenshots/s19-approved-request-desktop.png)
- [Reversal request](screenshots/s19-reversal-request-desktop.png)
- [Mobile request list](screenshots/s19-request-list-mobile.png)

## Manual UAT script

1. Sign in as `siti.rahayu@demo.athera.local` (preparer). Open Finance for NUSA-JKT.
   - Expected: journal composer and “Permintaan jurnal” section are visible.
2. Enter a unique reference, posting date in open period `2026-11`, description, two balanced lines, and optionally an auto-reversal date in the next open period. Choose **Ajukan jurnal**.
   - Expected: request appears as `PENDING`; page states that another person must approve it. No journal is posted yet.
3. While still signed in as the preparer, open the pending request. If the preparer also holds approve permission, read the notice and inspect available actions.
   - Expected: page explains that a preparer cannot approve their own request; server flag does not offer approval.
4. Attempt self-approval through the API or a manipulated client.
   - Expected: `403 four_eyes_violation`; request remains `PENDING`; no journal is created.
5. Sign out and sign in as `budi.santoso@demo.athera.local` (approver). Open the same request and choose **Setujui**.
   - Expected: step-up re-authentication prompt appears.
6. Complete step-up with the account password and retry **Setujui**.
   - Expected: request becomes `APPROVED`; a linked `JRN-YYYY-MM-nnnnn` journal appears in the ledger; preparer/approver display names, decision time and note are shown.
7. Prepare a request using a subledger control account (for example an account flagged control or mapped to AP/AR/GRNI/inventory/bank-outbound-clearing control).
   - Expected: submit fails with the control-account message; no request or journal is created.
8. As the preparer, open the approved manual journal and choose **Ajukan pembalikan** with date and reason.
   - Expected: a reversal request is created as `PENDING`; the journal is not yet reversed.
9. As the approver, approve the reversal request after step-up.
   - Expected: a linked `GL_REVERSAL` journal is posted and the original journal shows as reversed.
10. Repeat step 2 with an auto-reversal date in a period that is open.
    - Expected: approval posts both the standard journal and its automatic reversal atomically; both journal links are visible.
11. Repeat with an auto-reversal date for which no open period exists.
    - Expected: approval fails with the period error and neither journal nor approval state persists.

## Known limits

- Journals posted before S19 with client-chosen modules (`MANUAL_GL`, `FINANCE`) cannot be reversed from the ledger screen. Only demo data exists.
- Remapping a control purpose to a different account is not restricted here; S21/S22 own that.
- Bank and tax accounts remain open to approved manual journals until S38/S40.

## Notes

- `POST /finance/journals` now returns 405 rather than 404 because `GET /finance/journals` remains on the same path; the removed POST operation is absent from OpenAPI.
- The full .NET suite was intentionally not rerun after the three small review fixes; the focused S19/S04/S16/S18 suite was rerun and passed.
