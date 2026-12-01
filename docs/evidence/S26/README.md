# Evidence Packet — Slice S26: Recurring Journals, Allocations & Statistical Accounts

- **Base commit:** `1676da4` (S25 state log).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (Tier T2) | **Product Owner Acceptance:** `PENDING`
- **Design:** [S26-design.md](../../design/slices/S26-design.md)

## What S26 delivers

- **Non-monetary statistical ledger (`gl.statistical_accounts`, `gl.statistical_entries`, forced RLS).** Physically isolated from `gl.journal_lines` and `gl.period_account_balances` so statistical drivers (e.g. `HEADCOUNT`, `SQM`) never enter Trial Balance, P&L, Balance Sheet, or close checks.
- **Recurring journal templates (`gl.recurring_journal_templates`, `..._lines`, `..._runs`, forced RLS).** Balanced monthly/quarterly templates that submit standard S19 `JournalRequest`s through `JournalRequestCoordinator.SubmitStandardAsync` (never bypassing four-eyes approval), idempotent per `(template_id, period_id)`.
- **Allocation schedules (`gl.allocation_schedules`, `..._targets`, `..._runs`, forced RLS).** Fixed-percentage (`100%`) and statistical-weight distributions with exact cent conservation, submitting balanced dimensional S19 `JournalRequest`s (idempotent per `(schedule_id, period_id)`).
- **Migration:** `20261201133351_M31_RecurringAllocationsStatistical` (8 new tables in `gl` schema with forced RLS; insert-only runtime privileges on `statistical_entries`, `recurring_journal_runs`, and `allocation_runs`).
- **API & Web:** `GET/POST /finance/statistical-accounts`, `/statistical-entries`, `/recurring-templates` (+ `/run`), `/allocations` (+ `/run`); `RecurringAllocationsPanel` mounted on Finance page.

## Verification (Tier T2)

| Check | Command | Result |
|---|---|---|
| .NET build & EF drift | `dotnet build Orphac.Athera.sln` + `ef migrations has-pending-model-changes` | PASS (0 warnings, 0 errors, no drift) |
| S26 unit + PG tests | `dotnet test --filter S26` | PASS: 2/2 unit, 1/1 real PG (statistical isolation from TB, recurring S19 four-eyes + replay, 3:1 statistical allocation verified in dimensional P&L, RLS negative on all 8 tables, M31 round-trip) |
| OpenAPI + Web checks | `--export-openapi`, `api:generate`, `api:check`, `typecheck`, `lint`, `vitest --maxWorkers=2`, `next build` | PASS (28 files, 101/101 Vitest) |

## Manual UAT script

1. Create statistical account `HC` (`PEOPLE`) and post period entries for `SALES` (3) and `OPS` (1); verify Trial Balance stays unchanged.
2. Create a monthly recurring template for Shared Rent (`1,000,000`) and click **Jalankan** -> confirm an S19 pending `JournalRequest` appears and requires independent approval.
3. Create a `STATISTICAL` allocation schedule driven by `HC`, run it for the period, approve independently, and verify Reports grouped by Department shows `SALES = 750,000` and `OPS = 250,000`.

## Deferred

- Full `.NET` + full Chromium E2E runs at Stage 2 boundary (after S27) per `ATH-POST-MVP-DELIVERY-PLAN.md`.
