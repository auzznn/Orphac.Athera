# S38 — Tax periods and statutory reports

### PR #8 follow-up

Real PostgreSQL regressions cover the approved withholding cutover, zero-VAT supplier credit rows and exact posted base reversals, output VAT rounding at a half-cent boundary, remaining creditable invoice quantity, and evidence filtering on a zero-tax credit of a taxable invoice. The focused S09/S10/S14/S38 solution run reported 17 unit and 32 PostgreSQL tests passed, zero failures; EF reported no model drift.

M48A stores the taxable base on newly posted output documents. Pre-M48A documents remain immutable and continue to use the legacy report calculation where no snapshot exists.

**Engineering gate passed. Product Owner acceptance and release remain pending.** `7c2cc6a` added the tax-account manual-journal restriction and sample-only demo labels. `9ca463b` adds the immutable tax configuration snapshot, maker-checker decision API, and PostgreSQL exclusion constraint for explicitly dated versions. The Finance form now collects the end date and a user-defined evidence document type; checkers can review and decide other makers' proposals.

### Manual journal control checkpoint (`7c2cc6a`)

- `dotnet test Orphac.Athera.sln`: 145 unit and 217 PostgreSQL integration tests passed, 0 failed.
- Focused M43 migration/RLS and tax-control tests: 2 passed, 0 failed.
- `dotnet ef migrations has-pending-model-changes --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api`: no model changes.

### Tax approval checkpoint

| Check | Result |
|---|---|
| PostgreSQL integration, filter `S04_API_04\|S19\|S22` | [14 passed](approval-postgres.log), including step-up, four-eyes, inclusive overlap, legacy OD-07 attestation, runtime immutability and manual journal protection |
| Full web suite | [118 passed](approval-web-tests.log) |
| Generated contract, typecheck, EF model drift | [API consistency](approval-api-check.log), [typecheck](approval-typecheck.log) and [EF drift](approval-ef-model-drift.log) exited 0 |
| Web lint | [0 errors, 1 pre-existing S21 warning](approval-lint.log) |

### Part (a) — effective version selection and rollover

- Focused PostgreSQL integration (S04 tax, S06, S09 operational AP, S12, S14, S19): `Failed: 0, Passed: 32, Skipped: 0`. Covers selection at the cutover, legacy-date selection, pending proposal exclusion, audited supersession, billing's posted version retention, and rejection of a retroactive cutover across a posted invoice.
- Finance component suite: `Test Files 1 passed (1); Tests 19 passed (19)`. Typecheck, generated API consistency and EF model drift checks exited 0.
- PostgreSQL race test queues real approval and invoice posting requests on the tax-version lock in both orders: `Failed: 0, Passed: 2, Skipped: 0`. Posting-first pins the predecessor across the invoice, lines and GL and rejects the invalidating approval. Approval-first rejects the stale draft and posts a recreated draft with only the successor.

### Part (b) — posting evidence snapshots

- Focused PostgreSQL integration (S04 tax, S09 AP, S10 returns, S14 billing): `Failed: 0, Passed: 18, Skipped: 0`. Covers separate evidence types/references for AP tax roles and missing AP evidence without misclassifying it as supplied.
- Billing component suite: `Test Files 1 passed (1); Tests 3 passed (3)`. Typecheck, generated API consistency and EF model drift checks exited 0.

### Part (c) — independent tax calendars

- Focused PostgreSQL S38/AP/returns: `Failed: 0, Passed: 13, Skipped: 0`. The calendar regression separately passed after adding the M48 downgrade/reapply and forced-RLS assertions: `Failed: 0, Passed: 1, Skipped: 0`.
- Finance component suite: `Test Files 1 passed (1); Tests 20 passed (20)`. Typecheck and generated API consistency exited 0. EF reported `No changes have been made to the model since the last migration.`
- Fresh Chromium on isolated ports 5257/3257: `1 passed (18.4s)`, covering maker proposal, independent recent-auth approval, lock and reopen. The initial run picked up an older web build; rebuilding into the supported isolated Next output directory resolved it. Formal visual review remains due in part (e).

### Part (d) — statutory registers, evidence and export

- Focused .NET: `Failed: 0, Passed: 1, Skipped: 0` unit and `Failed: 0, Passed: 4, Skipped: 0` PostgreSQL. These checks exercise exact spreadsheet-safe CSV text, output-credit and input-reversal signs, AP evidence snapshots, source/journal IDs, paging, complete export, and access denial.
- Finance components: `Test Files 1 passed (1); Tests 21 passed (21)`. Typecheck and generated API consistency exited 0.
- Fresh Chromium report and download: `1 passed (12.0s)` after changing the test to locate the register by its combobox role and accessible name. The calendar scenario passed in the preceding run.

### Part (e) — slice gate at `d76b057`

| Check | Evidence |
|---|---|
| Full .NET solution | [146 unit and 221 PostgreSQL integration tests passed](final-solution.log), none skipped. |
| Full Chromium on fresh PostgreSQL | [52 passed, 1 skipped](chromium.log). The skipped test is the opt-in local development console. The test used isolated ports 5257/3257 without restarting shared servers. |
| Visual review | [Desktop PPN output register](tax-register-desktop.png): date filters, positive invoice and negative credit, evidence column and CSV action. [390px mobile locked period](tax-period-locked-mobile.png): period code, date range, locked status and decision reason. Screenshots captured during the Chromium checks. |
| Web | [120 tests passed](web-tests.log) · [typecheck](typecheck.log) · [production build](web-build.log) · [lint](lint.log) (0 errors, 1 existing S21 warning). |
| Contract and model | [Generated API consistency](api-check.log) · [EF model drift](final-ef-model-drift.log): no pending changes. |
| Focused PostgreSQL | [Version race, both lock orders](version-race.log) · [calendar M48 round trip and runtime RLS](calendar-roundtrip.log) · [register reconciliation and CSV](register-tests.log). |

[Product Owner acceptance script](UAT.md). An upgrade from a database that already has overlapping dates is deliberately rejected and needs audited remediation before rollout. An M46 downgrade after version rollover likewise requires audited remediation before reintroducing the older exclusion constraint. Filing remains manual; nothing is marked filed. OD-07 advisor verification and Product Owner acceptance remain separate from engineering verification.

### PR #8 review follow-up (round 2)

- A withholding cutover returns the same bill to pending independently approved revision, rather than reserving an invoice number on a bill that can never post. The focused PostgreSQL rerun passed after giving the new approval its own source-revision ID.
- A final supplier credit deducts the input base actually reversed by prior credits. The regression seeds a legacy partial reversal of 1.65 on a posted base of 3.00; the final reversal is 1.35.
- The PPN output register uses its legacy calculation for both an invoice without a base snapshot and its linked credits. The migration round-trip fixture exercises a full credit at a half-cent boundary without rewriting a posted invoice.
- The reported zero-tax evidence omission already has a PostgreSQL regression at the reviewed revision: no reference is rejected, and the zero-tax credit with a reference is included in the SUPPLIED filter.

Focused review checks: 17 unit tests passed; 33 of 34 PostgreSQL tests passed initially. The sole failing PostgreSQL case was the withholding reapproval revision, which passed its isolated rerun after the source-revision ID fix. No full gate or browser check was repeated for this review.

Independent PostgreSQL rerun at `3687fa0` (S09/S10/S14/S38): `Passed!  - Failed:     0, Passed:    34, Skipped:     0, Total:    34`.

### PR #8 review follow-up (round 3)

- Rejection of a withholding reapproval no longer blocks resubmission: each bill submission gets its own source revision ID. PostgreSQL coverage follows rejection through resubmission, independent approval, and posting.
- The register always uses a posted output base when present. New split credits reserve the still-unreversed base, and the final credit posts the remainder. For a legacy invoice without a snapshot, posting and the register share the legacy fallback. At the tested half-cent boundary, the legacy invoice reports 0.51 and the two posted credits reverse 0.05 and 0.46. This does not rewrite historical snapshots or change posted VAT.
- Focused solution run (S09/S14/S38): `Passed!  - Failed:     0, Passed:    10` unit; `Passed!  - Failed:     0, Passed:    31` PostgreSQL.

### PR #8 review follow-up (round 4)

- On `c5dc85a`, a 25%/75% legacy invoice split at a half-cent boundary offset the base but left VAT of `0.01`. The final credit now reverses the posted VAT remainder on each original line; earlier installments use cumulative rounding to limit drift. The PostgreSQL regression checks exact net zero for both register totals and a final credit within one cent of base times the pinned rate.
- Focused solution run (S14/S38): `Passed!  - Failed:     0, Passed:     3, Skipped:     0` unit; `Passed!  - Failed:     0, Passed:    22, Skipped:     0` PostgreSQL.

### PR #8 review follow-up (round 5)

- On `d9e2a20`, a 25%/25%/50% credit split rejected its final credit at `3.57` against `3.56` open; a 20%/20%/60% split posted but left `0.01` open. Both PostgreSQL tests now verify zero open receivable and exact offsets for subtotal, taxable base and VAT.
- Focused solution run (S14/S38): `Passed!  - Failed:     0, Passed:     3, Skipped:     0` unit; `Passed!  - Failed:     0, Passed:    24, Skipped:     0` PostgreSQL.
