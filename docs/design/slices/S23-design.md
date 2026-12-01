# S23 — Dimensions (Department, Branch, Project)

Status: CODE_COMPLETE (T3 engineering pass; PO acceptance pending). Ruling: ATH-CR-017 OD-17 ("Dimensions: Department (mandatory on every revenue and expense line), Branch and Project (optional). Custom segments later."). Tier: T3 (structural/reporting).

## Problem

Profit-and-loss statements currently aggregate only by legal entity and account. Management needs P&L and trial-balance visibility by responsibility unit (`DEPARTMENT`), location/branch (`BRANCH`), and initiative (`PROJECT`), carried consistently from source documents and manual journals onto immutable GL lines.

## Design

### Domain & Schema (M28_Dimensions)
- `gl.dimension_values` (tenant-owned, forced RLS on `tenant_id`):
  - `dimension_value_id` (uuid PK), `tenant_id` (uuid), `dimension_type` (`DEPARTMENT`, `BRANCH`, `PROJECT`), `code` (varchar 32), `name` (varchar 120), `entity_scope` (`ALL_ENTITIES` | `SELECTED_ENTITIES`), `status` (`ACTIVE` | `INACTIVE`), `created_at_utc`, `updated_at_utc`, `version`.
  - Unique `(tenant_id, dimension_type, code)`; alternate key `(tenant_id, dimension_value_id)`.
- `gl.dimension_entity_eligibilities` (forced RLS on `tenant_id`):
  - `eligibility_id` (uuid PK), `tenant_id`, `legal_entity_id`, `dimension_value_id`, `is_eligible`, `updated_at_utc`.
  - Unique `(tenant_id, legal_entity_id, dimension_value_id)`.
  - Evaluator: if `entity_scope == ALL_ENTITIES`, eligible unless an explicit `is_eligible = false` override exists; if `SELECTED_ENTITIES`, eligible only when an explicit `is_eligible = true` row exists.
- `platform.legal_entities`:
  - `require_department_on_pnl` (boolean, default `false` so pre-S23 entities and test fixtures continue functioning without breaking; enabled per entity via `PUT /finance/dimensions/policy`).
- Additive nullable columns `department_id`, `branch_id`, `project_id` on:
  - `gl.journal_lines` (partial indexes on non-null dimension IDs)
  - `gl.journal_request_lines`
  - `procurement.purchase_order_lines`, `ap.supplier_bill_lines`, `sales.sales_order_lines`, `billing.customer_invoice_lines`

### Kernel & Versioned Payload Hash
- `GlJournalLineInput` adds optional `DepartmentId`, `BranchId`, `ProjectId`.
- `GlPostingHash.ComputePayloadHash` and `JournalRequestPayloadHash.Compute` stay byte-identical (v1) when all dimension IDs are null so historical idempotency replays continue to verify; when any line has a dimension, a `|v2` marker and per-line dimension IDs are included in the hash.
- `GlPostingKernel.PostJournalAsync`:
  1. Verifies every referenced dimension exists in tenant, matches its slot's `DimensionType`, is `ACTIVE` (exempting `GL_REVERSAL` and `GL_YEAR_END`), and is eligible for the legal entity (`404 foreign_or_missing_dimension`, `400 dimension_type_mismatch`, `400 dimension_inactive`, `403 dimension_entity_ineligible`).
  2. When `require_department_on_pnl == true` and source module is not `GL_YEAR_END`, `GL_REVERSAL`, or `OPENING_BALANCE`, refuses any Revenue or Expense account line without `DepartmentId` (`400 department_required_on_pnl`).
- `GlPostingKernel.ReverseJournalAsync` copies `DepartmentId`, `BranchId`, `ProjectId` from original lines.

### Reporting
- `AccountingReportsService.BuildSnapshotAsync` accepts optional `departmentId`, `branchId`, `projectId`, and `groupByDimension` (`DEPARTMENT`/`BRANCH`/`PROJECT`).
- Unfiltered queries use the existing fast `gl.period_account_balances` projection untouched.
- Filtered queries aggregate directly from `gl.journal_lines` joined to `gl.journal_entries` and `gl.financial_periods`.
- `groupByDimension` returns per-dimension Revenue, Expense, and Net Income breakdown rows (including an `(Unassigned)` bucket for null values).

### API & Web
- `GET/POST /finance/dimensions`, `PUT /finance/dimensions/{id}`, `PUT /finance/dimensions/policy` (`finance.config.manage`).
- Manual journal request lines and journal detail responses carry optional `departmentId`/`branchId`/`projectId`.
- `GET /reports/overview` accepts optional `departmentId`, `branchId`, `projectId`, `groupByDimension`.
- Web: Finance "Dimensi / Dimensions" panel (manage values, entity eligibility, mandatory-department policy) + optional dimension selectors in Manual Journal lines + Reports dimension filter and breakdown table.

## Tests (Tier T3)
- Unit: versioned hash v1 preservation vs v2 sensitivity, dimension model validation, eligibility evaluator.
- PostgreSQL integration: CRUD & eligibility, mandatory department on P&L enforcement, wrong-type/inactive/ineligible/cross-tenant rejection, reversal propagation, filtered & grouped P&L/TB accuracy, RLS negative on new tables, M28 down/up migration round-trip.
- Web: `api:check`, `typecheck`, `lint`, Vitest, `next build`.
