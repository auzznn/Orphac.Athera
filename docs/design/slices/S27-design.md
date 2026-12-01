# S27 — Budgets & Budget-vs-Actual Reporting

Status: CODE_COMPLETE (Stage 2 boundary gate passed; PO acceptance pending). Depends on: S20 (fiscal years/periods), S23 (dimensions). Tier: T2 + Stage 2 Boundary Gate.

## Problem

Management needs versioned annual budgets (Original, Revised, Forecast) broken down by account, monthly period (1..12), and optional dimensions (`DEPARTMENT`, `BRANCH`, `PROJECT`), compared against posted GL actuals without ever creating ledger postings.

## Design

### Schema (`M32_Budgets`, forced RLS on both tables in `gl` schema)
- `gl.budget_versions`:
  - `budget_version_id`, `tenant_id`, `legal_entity_id`, `fiscal_year`, `code` (unique per tenant/entity/year), `name`, `category` (`ORIGINAL` | `REVISED` | `FORECAST`), `status` (`DRAFT` | `LOCKED`), `created_by_user_id`, `created_at_utc`, `updated_at_utc`, `version`.
- `gl.budget_lines`:
  - `budget_line_id`, `tenant_id`, `legal_entity_id`, `budget_version_id`, `account_id`, `period_number` (`1..12`), `department_id`, `branch_id`, `project_id`, `amount` (`numeric(18,2)`), `notes`.
  - Editable via replace-lines while `status == DRAFT`; refused (`409 budget_version_locked`) once locked.
  - **Invariant:** Budgets NEVER post to `gl.journal_entries` or `gl.journal_lines`.

### Reporting (`BudgetService.BuildBudgetVsActualAsync`)
- Evaluates a `budgetVersionId` across `fromPeriodNumber..toPeriodNumber` (default `1..12`) with optional `departmentId`, `branchId`, `projectId` filters.
- Sums budget lines and compares against actual posted `gl.journal_lines` in that fiscal year's periods (excluding `GL_YEAR_END`).
- Natural sign per account type (Revenue = Cr - Dr; Expense = Dr - Cr); favorable variance positive (Revenue: `Actual - Budget`; Expense: `Budget - Actual`), plus percentage variance (`null` when budget is `0`) and Net Income summary.

### API & Web
- `GET/POST /finance/budgets`, `PUT /finance/budgets/{id}/lines`, `POST /finance/budgets/{id}/lock`
- `GET /reports/budget-vs-actual`
- Web: `BudgetVsActualPanel.tsx` mounted on Reports page (select budget version, filter period range & department, inspect Budget vs Actual variance table).

## Tests (Tier T2 + Full Stage 2 Boundary Gate)
- Unit: budget version lifecycle/locking, variance math (favorable/unfavorable for revenue & expense, zero-budget percent).
- PostgreSQL integration: create/edit/lock budget version, verify zero GL journals created, Budget-vs-Actual accuracy unfiltered & department-filtered, RLS negative on both tables, M32 down/up round-trip.
- Web checks (`api:check`, `typecheck`, `lint`, Vitest, `next build`).
- **Stage 2 Boundary Gate (sequential):** full `dotnet test Orphac.Athera.sln` + full Chromium E2E `scripts/dev/e2e-fresh-db.sh`.
