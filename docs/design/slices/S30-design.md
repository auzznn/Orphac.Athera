# S30 — Period-End Revaluation (Stage 3, Slice 3 + Stage 3 Boundary Gate)

Status: **CODE_COMPLETE / ENGINEERING_PASS (Stage 3 Boundary Gate)** | Migration: `M35_PeriodEndRevaluation` | Verification tier: **T1 FINANCIAL CRITICAL + Full Stage 3 Boundary Gate** | Delegated ruling: `ATH-CR-017` (OD-18)

## Purpose
Implement IAS 21 / OD-18 period-end foreign-currency revaluation of open monetary items (open FX AR receivables, open FX AP payables, and FX monetary GL accounts such as FX bank accounts) at the approved closing `ACCOUNTING` rate, with atomic Day 1 auto-reversal in the next open period, idempotent execution per period and close cycle, mandatory close-checklist enforcement, and automatic superseding/rerun requirement on period reopen cascade.

## Accounting & Control Design (OD-18)
1. **Included monetary items:**
   - Open foreign-currency `CustomerReceivable` rows (`InvoiceDate <= period.EndDate`, `OpenAmount > 0`).
   - Open foreign-currency `PayableItem` rows (`PostingDate <= period.EndDate`, `RemainingOpenAmount > 0`).
   - Foreign-currency monetary GL accounts (`BankAccount` GL accounts with `CurrencyCode != functional`, plus `GlAccount` flagged `RevalueAtPeriodEnd = true`).
2. **Excluded non-monetary items (OD-18):**
   - Inventory (`INVENTORY_ASSET`, `INVENTORY_IN_TRANSIT`), Fixed Assets, Supplier Advances (`SUPPLIER_ADVANCES`), Customer Advances (`CUSTOMER_ADVANCES`), and GRNI (`GRNI_CLEARING`) are strictly excluded and never revalued.
3. **Atomic Revaluation + Day 1 Auto-Reversal:**
   - Revaluation journal posts on `period.EndDate` with `SourceModule = FX_REVALUATION`, balancing unrealized adjustments against `FX_UNREALIZED_GAIN` / `FX_UNREALIZED_LOSS`.
   - Auto-reversal journal posts atomically on `period.EndDate.AddDays(1)` in the next open calendar period (`EntryKind = REVERSAL`, `ReversalOfJournalId = revalJournalId`, `SourceModule = FX_REVALUATION`), returning subledger carrying accounts to historical rate on Day 1.
   - Zero-delta revaluation still records a `POSTED` run (null journal IDs) so the close checklist completes.
4. **Control Account Reconciliation Separation (`AccountingReportsService`):**
   - Trial Balance, Balance Sheet, and P&L include `FX_REVALUATION` postings so period-end financial statements reflect closing rates.
   - Historical subledger control tie-outs (`AR_TRADE_CONTROL`, `AP_TRADE_CONTROL`) isolate `FX_REVALUATION` adjustments so historical GL == historical subledger (`RECONCILED`) while disclosing the period-end FX revaluation adjustment.
5. **Close Checklist & Reopen Cascade:**
   - `PeriodCloseChecklistService` adds required item `FX_REVALUATION`: `NOT_APPLICABLE` when no open FX monetary balances exist (zero impact on IDR-only periods/tests), `DONE` when a `POSTED` run matches `(periodId, closeCycle = period.ReopenCount, snapshotHash)`, otherwise `PENDING` (blocks `ClosePeriodAsync` with `409 fx_revaluation_required`).
   - `PeriodReopenService` supersedes any active `POSTED` revaluation run in reopened and cascaded later periods by posting immutable compensating undo journals (`FX_REVALUATION_UNDO` / `FX_REVALUATION_UNDO_REV`) and marking the run `SUPERSEDED`, forcing a clean rerun before those periods can re-close.

## Schema (`M35_PeriodEndRevaluation`, `gl` schema, forced RLS)
- `gl.fx_revaluation_runs`: `(tenant_id, legal_entity_id, run_id)` AK, `period_id`, `close_cycle`, `revaluation_date`, `reversal_date`, `status` (`POSTED`|`SUPERSEDED`), `snapshot_hash`, `revaluation_journal_id`, `reversal_journal_id`, `undo_revaluation_journal_id`, `undo_reversal_journal_id`, `total_unrealized_gain`, `total_unrealized_loss`, `net_unrealized_amount`, `idempotency_key`, actor/timestamps. Partial unique index on `(tenant_id, legal_entity_id, period_id, close_cycle) WHERE status = 'POSTED'`.
- `gl.fx_revaluation_lines`: `(tenant_id, legal_entity_id, line_id)`, FK to `fx_revaluation_runs`, `item_category` (`AR_RECEIVABLE`|`AP_PAYABLE`|`MONETARY_ACCOUNT`), `account_id`, `source_document_id`, `partner_id`, `currency_code`, `foreign_open_amount`, `historical_functional_amount`, `closing_rate`, `revalued_functional_amount`, `unrealized_delta_amount`.

## Verification (T1 + Stage 3 Boundary Gate)
- Unit: `S30FxRevaluationUnitTests.cs` (delta math for AR/AP/monetary accounts, snapshot hash determinism, non-monetary exclusion).
- Real PostgreSQL: `S30FxRevaluationPostgresTests.cs` (AR/AP/FX bank revaluation, Day 1 reversal, non-monetary inventory/advances excluded, idempotent replay, close blocked until revalued -> succeeds with `RECONCILED` control tie-out, reopen cascades & supersedes revaluation requiring rerun before re-close, RLS negative with `athera_app`, M35 down/up round-trip).
- Web: `api:check`, `typecheck`, `lint`, Vitest (`s30-fx-revaluation.test.tsx`), `build`, focused Chromium E2E (`s30-fx-revaluation.spec.ts`).
- **Full Stage 3 Boundary Gate (sequential):** full `dotnet test Orphac.Athera.sln`, then full Chromium E2E (`scripts/dev/e2e-fresh-db.sh`).

## Governance
- Delegated policy OD-18; Product Owner acceptance remains `PENDING`.
