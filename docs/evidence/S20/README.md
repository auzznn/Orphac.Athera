# Evidence Packet — Slice S20: Fiscal Years, Period Balances and Statements

- **Base commit:** `e7bf9f1` (S19). S20 was tested on that base plus only the S20 changes; the commit that records them is listed in `WORKSTREAM-STATE.md`.
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` | **Product Owner Acceptance:** `PENDING`
- **Design:** [S20-design.md](../../design/slices/S20-design.md)
- **Rulings:** [ATH-CR-017](../../decisions/ATH-CR-017-delegated-accounting-rulings.md), OD-13 and OD-15 (delegated, not signed by the Owner)

## What S20 delivers

- **Fiscal years.** A fiscal year is the calendar year: periods 1–12 are the calendar months and period 13 is an adjustment period dated 31 December. Period shape is enforced in the domain. "Create fiscal year" creates the 13 periods.
- **Year-end close.** Closing a year posts one `GL_YEAR_END` journal in period 13 that zeroes every revenue and expense account into the account mapped `RETAINED_EARNINGS`, then closes period 13, in one transaction, after step-up. Blockers (missing periods, open periods 1–12, adjustment period not open, prior year not closed, Retained Earnings unmapped) are listed as text.
- **Reopen.** Needs a reason and step-up; reverses the closing journal and reopens period 13. Blocked when period 13 is locked or the next year is closed. Periods of a closed year cannot be reopened one by one.
- **Period-balance projection.** `gl.period_account_balances` is written by a database trigger in the posting transaction, is read-only for the runtime role, is backfilled by the migration, and is checked against journal lines before any period close.
- **Statements.** Reports take a from/to period range inside one fiscal year (YTD shortcut). P&L excludes the closing journal. The balance sheet splits current-year earnings from prior years not yet closed. A new indirect cash flow statement reconciles to the change in cash.
- **Retained Earnings is a protected account.** Manual journals cannot post to it (kernel and database trigger).
- **Adjustment-period manual journals.** A journal request can target period 13 (31 December) while December is closed.

## Automated verification

| Check | Command | Result | Evidence |
|---|---|---|---|
| .NET build | `dotnet build Orphac.Athera.sln` | PASS, 0 warnings / 0 errors | [dotnet-build.log](dotnet-build.log) |
| EF model drift | `dotnet ef migrations has-pending-model-changes --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api --no-build` | PASS, no pending changes | [ef-pending-model-changes.log](ef-pending-model-changes.log) |
| S20 tests | `dotnet test Orphac.Athera.sln --no-build --filter "FullyQualifiedName~S20"` | PASS: unit 10/10, PostgreSQL integration 7/7 | [focused-test.log](focused-test.log) |
| Full .NET suite | `dotnet test Orphac.Athera.sln --no-build` | PASS on the final code: unit 95/95, integration 171/171 (includes `S18_PERF_01`, which failed before S20) | [dotnet-test-full.log](dotnet-test-full.log) |
| OpenAPI export | `dotnet run --no-build --project src/Orphac.Athera.Api --no-launch-profile -- --export-openapi <abs path>/docs/contracts/openapi.v1.json` | PASS | [openapi-export.log](openapi-export.log) |
| Web checks | `npm run api:check`, `typecheck`, `lint`, `test`, `build` | PASS; Vitest 23 files, 92/92 | [web-checks.log](web-checks.log) |
| Focused Chromium E2E | `scripts/dev/e2e-fresh-db.sh e2e/s20-fiscal-years.spec.ts e2e/s16-reports-period-close.spec.ts e2e/s04-finance-gl.spec.ts` | PASS 5/5 | [e2e-focused.log](e2e-focused.log) |
| Full Chromium E2E | `scripts/dev/e2e-fresh-db.sh` | PASS on the final code: 39 passed, 1 skipped (dev-console spec, not enabled by this harness) | [e2e-full-chromium.log](e2e-full-chromium.log) |

The first full Chromium run had one failure, `S06-E2E-01`, which expected the receiving heading from before the committed copy change. The spec now matches the current heading; [e2e-s06-fix.log](e2e-s06-fix.log) shows S06 2/2.

`e2e-fresh-db.sh` creates a separate retained `athera_e2e_*` database; `athera_dev` is not touched.

## PostgreSQL tests (`S20FiscalYearsPostgresTests`)

| Test | Covers |
|---|---|
| `S20_API_01` | 13 periods created, idempotent create, permission denial, cross-tenant read denied, projection equals lines after postings and a reversal, runtime role cannot INSERT/UPDATE/DELETE the projection |
| `S20_API_02` | Range, YTD and single-period P&L, balance-sheet earnings, cash flow reconciliation, invalid range 400, step-up required, blocker 409, full close with closing journal lines, P&L accounts zero after close, Retained Earnings = net income, full-year P&L unchanged, second close 409 |
| `S20_API_03` | Period reopen blocked in a closed year, reason required, permission denied, next year closed 409, reopen reverses the closing journal (`GL_YEAR_END`), re-close posts a new journal, locked period 13 blocks reopen |
| `S20_API_04` | Manual journal on Retained Earnings refused, closed December refuses a 31 Dec request, wrong date for adjustment period 400, adjustment-period request posts to `2026-13`, trigger refuses `GL_YEAR_END` outside period 13 and subledger modules in period 13 |
| `S20_API_05` | Two-year balance sheet with unclosed prior year, cross-year range 400, prior year not closed, Retained Earnings unmapped, tampered projection blocks period close |
| `S20_API_06` | Two concurrent year closes: one 200, one 409, one closing journal |
| `S20_PG_07` | M24 down then up: tables removed, projection backfilled from existing lines, RLS forced |

## Migration

- `20261130150545_M24_FiscalYearsAndPeriodBalances`; raw SQL up and down: [migration-m24-raw-sql.md](migration-m24-raw-sql.md)
- The Down migration restores the M23 body of `gl.enforce_journal_entry_integrity()`.
- `athera_dev` has not been migrated by this slice; `scripts/dev/up.sh` applies M21–M24 on next start.

## Screenshots

- [Fiscal-year blockers (desktop)](screenshots/s20-fiscal-year-blockers-desktop.png)
- [Fiscal year ready to close](screenshots/s20-fiscal-year-ready-desktop.png)
- [Fiscal year closed](screenshots/s20-fiscal-year-closed-desktop.png)
- [Fiscal years (mobile 390px)](screenshots/s20-fiscal-years-mobile.png)
- [Reports: YTD range, P&L, balance sheet and cash flow](screenshots/s20-reports-range-statements-desktop.png)
- [Cash flow](screenshots/s20-cash-flow-desktop.png)

## Manual UAT script

1. Sign in as `budi.santoso@demo.athera.local`, open Finance for NUSA-JKT, tab **Periode Fiskal & Pajak**.
   - Expected: "Tahun Buku" lists 2026 with "1 / 12" and the reasons it cannot close, as text; **Tutup tahun buku** is disabled.
2. Enter 2025 and choose **Buat 13 periode**.
   - Expected: periods 2025-01 to 2025-13 appear; 2025-13 is tagged "Penyesuaian". Repeating does nothing new.
3. Close periods 2025-01 to 2025-12 with **Tutup Periode**, select 2025.
   - Expected: "Siap ditutup".
4. Choose **Tutup tahun buku**.
   - Expected: identity re-verification is requested; after it, retry closes the year; status "Ditutup", "Ditutup oleh Budi Santoso" with time; period 2025-13 is closed.
5. Choose **Buka kembali tahun** without a reason, then with a reason.
   - Expected: without a reason an error explains a reason is required; with one the year is open again and the reason is shown.
6. Open Reports, choose **Tahun berjalan (YTD)**, tab **Laba Rugi & Neraca**.
   - Expected: range `2026-10..2026-11`; balance sheet shows "Laba / (Rugi) Tahun Berjalan"; cash flow shows "Arus kas cocok dengan perubahan saldo kas".
7. As a preparer, submit a manual journal that uses account 3200 Laba Ditahan.
   - Expected: refused with the control-account message.
8. With a full year of postings in a test entity, close the year and check the trial balance for period 13.
   - Expected: revenue and expense accounts end at zero, Laba Ditahan holds the year's net income, the full-year P&L still shows it.

## Known limits

- Journal numbering stays per period (`JRN-YYYY-MM-nnnnn`); gapless per fiscal year (OD-13) is S21.
- Close ordering (prior period first), cascading reopen and independent approval for reopen are S21 (OD-16). S20 only requires periods 1–12 closed and the previous year closed before a year close.
- Cash flow investing section is always zero until fixed assets (S33). Cash is the `CASH_BANK` category; all other balance-sheet accounts except equity are operating.
- Demo data has only 2026-10 to 2026-13, so a full 2026 year close needs periods 1–9 created and closed first.
