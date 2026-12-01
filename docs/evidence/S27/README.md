# Evidence Packet — Slice S27: Budgets & Stage 2 Boundary Gate

- **Base commit:** `488a673` (S26 state log).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (Stage 2 boundary gate passed) | **Product Owner Acceptance:** `PENDING`
- **Design:** [S27-design.md](../../design/slices/S27-design.md)

## What S27 delivers

- **Versioned non-posting budgets (`gl.budget_versions`, `gl.budget_lines`, forced RLS).** Supports `ORIGINAL`, `REVISED`, and `FORECAST` categories per fiscal year, account, monthly period (`1..12`), and optional S23 dimensions (`department_id`, `branch_id`, `project_id`). Locking a version (`POST /finance/budgets/{id}/lock`) blocks subsequent edits (`409 budget_version_locked`). Budgets never create GL journals.
- **Budget-vs-Actual reporting (`GET /reports/budget-vs-actual`).** Compares budgeted amounts against posted GL actuals (excluding `GL_YEAR_END`) over any period range (`1..12`) with optional `departmentId`, `branchId`, `projectId` filters; computes favorable variance and percentage per Revenue/Expense account and Net Income summary.
- **Migration:** `20261201133904_M32_Budgets` (forced RLS on `gl.budget_versions` and `gl.budget_lines`).
- **Web UI:** `BudgetVsActualPanel` mounted on Reports page (wired to Reports department filter).
- **E2E reliability fix:** fixed a pre-existing race in `apps/web/e2e/s02-admin-approvals.spec.ts` where clicking `Process Outbox Queue` did not await `/outbox/dispatch` and reload before step-up rotated the session cookie (which previously triggered M21 retired-handle sign-out).

## Verification (Stage 2 Boundary Gate — S23–S27)

| Check | Command | Result | Evidence |
|---|---|---|---|
| .NET build & EF drift | `dotnet build Orphac.Athera.sln` + `ef migrations has-pending-model-changes` | PASS (0 warnings, 0 errors, no drift) | build output |
| S27 unit + PG tests | `dotnet test --filter S27` | PASS: 1/1 unit, 1/1 real PG (lock guard, zero GL invariant, unfiltered & department-filtered BvA, RLS negative, M32 round-trip) | focused run |
| Full .NET suite | `dotnet test Orphac.Athera.sln --no-build -- xunit.maxParallelThreads=4` + `S12_PG_03` rerun | PASS: 116/116 unit; 188/189 initial + 1/1 `S12_PG_03` rerun = 189/189 PG (0 assertion failures) | [dotnet-test-stage2-final.log](dotnet-test-stage2-final.log), [dotnet-test-stage2-s12-rerun.log](dotnet-test-stage2-s12-rerun.log) |
| OpenAPI + Web checks | `--export-openapi`, `api:generate`, `api:check`, `typecheck`, `lint`, `vitest --maxWorkers=2`, `next build` | PASS (29 files, 102/102 Vitest) | command output |
| Full Chromium E2E | `scripts/dev/e2e-fresh-db.sh` (sequential after `.NET`) + `s07` & `s02` reruns | PASS: 40/42 initial + `s07` (1/1, 7.8s) + `s02` (2/2, 10.8s after race fix) = 42 passed, 1 skipped dev-console | [e2e-full-chromium-stage2.log](e2e-full-chromium-stage2.log), [e2e-stage2-rerun.log](e2e-stage2-rerun.log), [e2e-stage2-s02-fix.log](e2e-stage2-s02-fix.log) |

Honest verification notes:
1. In the full `.NET` run, `S12_PG_03` hit one transient PostgreSQL connect timeout inside `PostgresTestDatabaseFixture.DisposeAsync()` after all test assertions succeeded; it passed cleanly on isolated rerun (20s).
2. In the full Chromium run, `s07-valued-acceptance-inventory.spec.ts` timed out waiting on session check (`Memeriksa sesi aktif...`) and passed in 7.8s on rerun; `s02-admin-approvals.spec.ts` exposed the outbox-dispatch/step-up race above and passed 2/2 in 10.8s once the wait was added.

## Manual UAT script

1. Create a FY2026 `ORIGINAL` budget version via `POST /finance/budgets`, populate Revenue and Expense lines by period and Department via `PUT /finance/budgets/{id}/lines`, and lock it via `POST /finance/budgets/{id}/lock`. Confirm zero GL journal entries were created and further edits return `409 budget_version_locked`.
2. Open **Laporan & Tutup Buku** -> **Anggaran vs Realisasi (Budget vs Actual)**, select the locked budget version, and verify Revenue/Expense budget, actual, variance, and Net Income variance update when filtering by Department.

## Deferred

- Product Owner acceptance remains `PENDING` across Stage 1 (S19–S22) and Stage 2 (S23–S27).
- Stage 3 (S28–S30 multi-currency) is next on the roadmap.
