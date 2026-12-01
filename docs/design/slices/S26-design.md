# S26 — Recurring Journals, Allocations & Statistical Accounts

Status: CODE_COMPLETE (T2 engineering pass; PO acceptance pending). Depends on: S19 (four-eyes manual journals), S23 (dimensions). Tier: T2 (Financial).

## Problem

Finance teams need scheduled recurring journal templates (rent, accruals, monthly reclassifications), overhead cost allocations driven by fixed percentages or non-monetary drivers (headcount, square meters), and a statistical ledger that never pollutes monetary Trial Balance, P&L, or Balance Sheet totals.

## Design

### Schema (`M31_RecurringAllocationsStatistical`, forced RLS on all 8 tables in `gl` schema)
- `gl.statistical_accounts` + `gl.statistical_entries` (append-only for `athera_app`): non-monetary accounts (`HEADCOUNT`, `SQM`, `HOURS`, etc.) with per-period dimensional quantities (`department_id`, `branch_id`, `project_id`). Physically isolated from `gl.journal_lines` and `gl.period_account_balances` so statistical entries can never enter Trial Balance or period close checks.
- `gl.recurring_journal_templates` + `gl.recurring_journal_template_lines` + `gl.recurring_journal_runs`:
  - Cadence `MONTHLY` | `QUARTERLY`, `next_run_date`, `status` (`ACTIVE` | `PAUSED`), balanced template lines carrying optional S23 dimensions.
  - Running for a period (or running due templates) creates a standard S19 `JournalRequest` via `JournalRequestCoordinator.SubmitStandardAsync`, ensuring every recurring journal goes through four-eyes approval and never auto-posts without independent sign-off.
  - Unique `(tenant_id, legal_entity_id, template_id, period_id)` on `gl.recurring_journal_runs` guarantees idempotency.
- `gl.allocation_schedules` + `gl.allocation_schedule_targets` + `gl.allocation_runs`:
  - Modes: `FIXED_PERCENT` (target percentages sum to `100.00%`) or `STATISTICAL` (weights derived from `gl.statistical_entries` for the schedule's `statistical_account_id` in the target period grouped by `target_department_id`).
  - Reads source account period net activity (excluding `GL_YEAR_END`), allocates exact IDR cents with residual absorption on the last target, and submits a balanced S19 `JournalRequest` (idempotent per `(schedule_id, period_id)`).

### API & Web
- Endpoints under `/api/workspaces/{tenantId}/entities/{entityId}/finance/...` (`RecurringAllocationEndpoints.cs`):
  - Statistical: `GET/POST /finance/statistical-accounts`, `GET/POST /finance/statistical-entries`.
  - Recurring: `GET/POST /finance/recurring-templates`, `POST /finance/recurring-templates/{id}/run`, `POST /finance/recurring-templates/run-due`.
  - Allocations: `GET/POST /finance/allocations`, `POST /finance/allocations/{id}/run`.
- Web: `RecurringAllocationsPanel.tsx` mounted in Finance under Journals tab (showing templates, schedules, statistical accounts, and one-click run-for-period actions).

## Tests (Tier T2)
- Unit: fixed-percentage & statistical-weight distribution math (exact cent conservation), template balance check, cadence advancement.
- PostgreSQL integration: statistical accounts + entries excluded from Trial Balance; recurring template run generates S19 pending request, idempotent replay returns same request, four-eyes approval posts; fixed-percent and statistical-weight allocations generate balanced S19 requests with exact dimensional amounts; RLS negative on all 8 tables; M31 down/up round-trip.
- Web checks + Vitest.
