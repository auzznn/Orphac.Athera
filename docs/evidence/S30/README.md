# S30 Evidence Packet — Period-End Revaluation & Stage 3 Boundary Gate

- **Slice:** S30 (Stage 3, Slice 3 — closes Stage 3 Multi-Currency) — Period-end FX revaluation of open monetary AR/AP/FX GL accounts at closing `ACCOUNTING` rate, atomic Day 1 auto-reversal, non-monetary exclusion (inventory, fixed assets, advances), close-checklist enforcement, reopen cascade superseding & rerun requirement (OD-18).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (Stage 3 Boundary Gate) | `PO_ACCEPTANCE_PENDING`
- **Migration:** `20261201152919_M35_PeriodEndRevaluation` (`gl.fx_revaluation_runs`, `gl.fx_revaluation_lines`, forced RLS + `athera_app`/`athera_migrator` policies, partial unique index per `(period_id, close_cycle)` while `POSTED`; down/up round-trip verified).

## What Changed
- `FxRevaluationModels.cs` & `FxRevaluationService.cs`: preview + idempotent execution of period-end FX revaluation for open FX AR, AP, and monetary GL accounts (FX bank accounts + `RevalueAtPeriodEnd` accounts), strictly excluding inventory, fixed assets, and advances; atomic revaluation journal on `period.EndDate` + Day 1 auto-reversal on `period.EndDate.AddDays(1)`; clean superseding via immutable compensating undo journals (`FX_REVALUATION_UNDO` / `FX_REVALUATION_UNDO_REV`).
- `PeriodCloseChecklistService.cs` & `AccountingReportsService.cs`: added `FX_REVALUATION` required close checklist item (`NOT_APPLICABLE` when no open FX monetary balances exist; blocks close with `409 fx_revaluation_required` when pending); isolated `FX_REVALUATION` from historical subledger control tie-outs so Balance Sheet/P&L show IAS 21 closing rates while historical control reconciliations remain `RECONCILED`.
- `PeriodReopenService.cs`: reopening a closed period (and cascading reopen to later periods) supersedes active revaluation runs with compensating undo journals so fresh revaluation is mandatory before re-closing.
- `FxRevaluationEndpoints.cs`, `ReportsEndpoints.cs`, OpenAPI/TS client regen.
- `apps/web/src/lib/api/fx-revaluation.ts`, `apps/web/src/components/FxRevaluationPanel.tsx`, `reports/page.tsx`, `messages.ts` (`item_FX_REVALUATION`), Vitest (`s30-fx-revaluation.test.tsx`).
- Updated `S14BillingPostgresTests.cs` (`S21_API_06`) and `e2e/s21-close-management.spec.ts` (`S21-E2E-02`) checklist expectations from 7 to 8 items to include S30 `FX_REVALUATION`.

## Stage 3 Boundary Gate Verification (Sequential — Never Concurrent)
| Check | Result | Evidence |
|---|---|---|
| `dotnet build Orphac.Athera.sln` | PASS (0 warnings, 0 errors) | — |
| `ef migrations has-pending-model-changes` | PASS (clean) | — |
| Full `.NET` Unit Tests | PASS (121/121) | `docs/evidence/S30/dotnet-test-stage3-final.log` |
| Full `.NET` Real PostgreSQL Integration Tests | PASS (192/192: 191/192 initial + 1/1 `S21_API_06` rerun after updating 8-item checklist expectation) | `docs/evidence/S30/dotnet-test-stage3-final.log`, `docs/evidence/S30/dotnet-test-stage3-s21-rerun.log` |
| Web `api:check`, `typecheck`, `lint`, `build` | PASS (0 errors; 2 pre-existing warnings) | — |
| Web Vitest | PASS (31 files, 104/104) | — |
| Full Chromium E2E on fresh PostgreSQL (sequential after `.NET`) | PASS (43/43 + 1 skipped dev-console; 0 flakes; 42/43 initial + 2/2 `s21-close-management.spec.ts` rerun after updating 8-item checklist expectation) | `docs/evidence/S30/e2e-full-chromium-stage3.log`, `docs/evidence/S30/e2e-stage3-s21-rerun.log` |

## Manual UAT Script
1. Open Reports & Period Close -> observe the new **Period-End FX Revaluation (OD-18 / IAS 21)** panel at the bottom of the page.
2. On an IDR-only period, confirm the panel reports no open foreign-currency monetary balances and the Close Period drawer shows **Period-end FX revaluation** as `None` (`NOT_APPLICABLE`).
3. After posting an open USD AR/AP or USD bank balance and approving a period-end `ACCOUNTING` closing rate, confirm the Close Period drawer marks `Period-end FX revaluation` as `Pending` and blocks close until **Run FX Revaluation** is executed.
4. Run revaluation -> verify unrealized gain/loss journal on period end and Day 1 auto-reversal on next period start, verify control reconciliations remain `RECONCILED`, and close the period.
5. Reopen the period via four-eyes -> confirm the prior revaluation run becomes `SUPERSEDED` and a fresh revaluation run is required before re-closing.

## Governance
- Stage 3 (S28, S29, S30) is `CODE_COMPLETE` and `ENGINEERING_PASS`.
- Product Owner acceptance remains `PENDING` across Stages 1, 2, and 3; real business data stays blocked until tax-advisor review (OD-07), S22 go-live gate, and Owner acceptance.
- S39 and S41 remain `BLOCKED`.
