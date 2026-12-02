# Stage 3 Complete Handover — Current State & Stage 4 Resume Anchor

- **Date:** 2026-12-01
- **Branch / HEAD:** `main` at `c37096d` (before this handover commit) — working tree clean, nothing pushed externally.
- **Latest Migration:** `20261201152919_M35_PeriodEndRevaluation` (EF model drift clean; 0 warnings, 0 errors).
- **Authoritative Roadmap & Delivery Rules:**
  - `docs/product/ATH-POST-MVP-SLICES-002.md` (S19–S42)
  - `docs/decisions/ATH-CR-017-delegated-accounting-rulings.md` (OD-01..OD-25 delegated rulings)
  - `docs/handover/ATH-POST-MVP-DELIVERY-PLAN.md` (T1/T2/T3 testing tiers & stage boundary gates)
  - `docs/implementation/WORKSTREAM-STATE.md` (slice status ledger)
  - `AGENTS.md` (12 non-negotiable invariants)

---

## 1. Where We Are Right Now

**Stages 0, 1, 2, and 3 are 100% CODE_COMPLETE and ENGINEERING_PASS.** Every slice from S00 through S30 is committed locally with design docs, real PostgreSQL tests, forced RLS, migration round-trips, and evidence packets.

| Stage | Slices | Status | Boundary Gate | Latest Commit(s) |
|---|---|---|---|---|
| MVP (S00–S18) | Core ERP, P2P, O2C, Inventory, AP/AR, Cash, Tax, Reports, Docs | `CODE_COMPLETE` / `ENGINEERING_PASS` (`S18` release gate blocked on CR-015/PO) | Passed | `f6de2aa` (+ M19–M21 `aee37c4`) |
| Stage 0 | G0.1–G0.3 Governance (`ATH-CR-015`, `ATH-CR-016`, `ATH-CR-017`) | `DONE` | — | — |
| Stage 1 — Ledger Hardening | S19 Controlled manual journals (`e7bf9f1`), S20 Fiscal years & period balances (`4d092b9`), S21 Close management (`8022523`), S22 Opening balances & go-live gate (`c927e28`) | `CODE_COMPLETE` / `ENGINEERING_PASS` | Stage 1 Gate PASS | `87eae23` |
| Stage 2 — Single-Entity Completeness | S23 Dimensions (`1277f1d`, M28), S24 AP/AR completeness (`835d7f5`, M29), S25 Inventory ops & in-transit (`cd32086`, M30), S26 Recurring/allocations/statistical (`92c9599`, M31), S27 Budgets (`7a8cae1`, M32) | `CODE_COMPLETE` / `ENGINEERING_PASS` | Stage 2 Gate PASS | `6953efa` |
| **Stage 3 — Multi-Currency** | **S28 Currency foundation (`2533284`, M33), S29 Foreign-currency AP/AR/bank (`400dc28`, M34), S30 Period-end FX revaluation (`d0bf4ef`, M35)** | **`CODE_COMPLETE` / `ENGINEERING_PASS`** | **Stage 3 Gate PASS** | **`c37096d`** |
| **Next: Stage 4 — Costing Methods** | S31 Layered costing (FIFO/lot/specific; no LIFO per OD-19), S32 Standard cost & landed cost | **NOT STARTED** | Pending after S32 | — |
| Stage 5 — Assets & Recognition | S33 Fixed assets (cost model only, OD-20), S34 Revenue & expense recognition (OD-21) | NOT STARTED | Pending after S34 | — |
| Stage 6 — Multi-Entity & Multi-Book | S35 Entity hierarchy & intercompany, S36 Consolidation & elimination (OD-22), S37 Adjustment-only books (OD-23) | NOT STARTED | Pending after S37 | — |
| Stage 7 — Tax & Statutory | S38 Tax periods & registers (OD-24), S39 Filing integration (**OWNER-GATED / BLOCKED**) | NOT STARTED / BLOCKED | Pending after S38 | — |
| Stage 8 — Banking | S40 Statement formats & matching rules (OD-25), S41 Bank connectivity (**OWNER-GATED / BLOCKED**) | NOT STARTED / BLOCKED | Pending after S40 | — |
| Stage 9 — Release Gate 2 | S42 Cross-feature UAT, S18-to-latest upgrade verification, performance targets, unsigned PO dossier | NOT STARTED | Final release gate | — |

---

## 2. Stage 3 Deliverables & Final Verified Baseline (`c37096d`)

### What Stage 3 Added
- **S28 (`M33_CurrencyFoundation`, `2533284`):**
  - `gl.currencies` & `gl.exchange_rates` (forced RLS, `ACCOUNTING` BI middle rate + `TAX` KMK statutory rate, four-eyes approval constraint, no auto external fetch per OD-18).
  - `platform.legal_entities`: `SetFunctionalCurrency` + PG trigger `trg_legal_entity_functional_currency_immutable` blocking changes after the first posted journal.
  - Additive FX columns on `gl.journal_entries`, `gl.journal_lines`, `gl.journal_request_lines`, `gl.accounts` (`currency_code`, `revalue_at_period_end`).
  - `GlPostingHash` & `JournalRequestPayloadHash` v3 (v1 and v2 hashes preserved bit-for-bit); functional-currency balancing in `GlPostingKernel`; 4 FX GL mapping purposes (`FX_REALIZED_GAIN/LOSS`, `FX_UNREALIZED_GAIN/LOSS`).
  - `CurrencyEndpoints.cs` + `CurrencyRatesPanel.tsx` on Finance COA tab + `s28-currencies.spec.ts`.
- **S29 (`M34_ForeignCurrencySubledgers`, `400dc28`):**
  - Relaxed 14 hardcoded `currency_code = 'IDR'` check constraints to ISO-3 (`currency_code ~ '^[A-Z]{3}$'`), added `WIRE_SWIFT_FX` payment method, and added functional-carrying & exchange-rate columns across Procurement, GL GRNI, AP, Cash, Billing, and AR with trigger-safe migration backfill (`DISABLE/ENABLE TRIGGER USER` inside migrator tx).
  - FX PO -> valued acceptance (inventory valued in functional currency at receipt rate; GRNI carries FX metadata) -> FX supplier bills (KMK `TAX` rate + GRNI-to-bill realized FX) -> FX bank accounts & payment release/bank match realized FX (with final-settlement functional dust sweep) -> FX SO/invoices/receipts/allocations realized FX + reversal cascade.
  - Control reconciliations (`AR_TRADE_CONTROL`, `AP_TRADE_CONTROL`, `BANK_OUTBOUND_CLEARING`) reconcile against functional subledger carrying balances.
- **S30 (`M35_PeriodEndRevaluation`, `d0bf4ef`):**
  - `gl.fx_revaluation_runs` & `gl.fx_revaluation_lines` (forced RLS, partial unique index per `(period_id, close_cycle)` while `POSTED`).
  - `FxRevaluationService` preview + idempotent run for open FX AR, AP, and monetary GL accounts (strictly excluding non-monetary inventory, fixed assets, and advances per OD-18); atomic period-end revaluation journal + Day 1 next-period auto-reversal.
  - `PeriodCloseChecklistService` & `AccountingReportsService`: 8-item ordered close checklist adding `FX_REVALUATION` (`NOT_APPLICABLE` on IDR-only periods; `409 fx_revaluation_required` when pending); historical subledger tie-out isolates `FX_REVALUATION` so Balance Sheet/P&L reflect closing rates while control reconciliations remain `RECONCILED`.
  - `PeriodReopenService`: reopening cascades and supersedes prior revaluation runs via immutable compensating undo journals (`FX_REVALUATION_UNDO` / `FX_REVALUATION_UNDO_REV`), requiring fresh revaluation before re-closing.
  - `FxRevaluationEndpoints.cs` + `FxRevaluationPanel.tsx` on Reports page.

### Verified Stage 3 Boundary Gate Results (Sequential)
- `dotnet build Orphac.Athera.sln`: **0 warnings, 0 errors**.
- `dotnet ef migrations has-pending-model-changes`: **clean**.
- `.NET` Unit Tests: **121/121 PASS** (`docs/evidence/S30/dotnet-test-stage3-final.log`).
- `.NET` Real PostgreSQL Integration Tests: **192/192 PASS** (191/192 initial + 1/1 `S21_API_06` rerun after updating checklist assertion to 8 items; logs in `docs/evidence/S30/`).
- Web: `api:check`, `typecheck`, `lint` (0 errors; 2 pre-existing unused-var warnings in `s21-close-management.spec.ts` and `client.ts`), `next build` PASS; Vitest **31 files, 104/104 PASS**.
- Full Chromium E2E on fresh PostgreSQL (`scripts/dev/e2e-fresh-db.sh --project=chromium`, run sequentially after `.NET`): **43/43 PASS, 1 skipped dev-console, 0 flakes** (42/43 initial + 2/2 `s21-close-management.spec.ts` rerun after updating 7->8 checklist count; logs in `docs/evidence/S30/`).

---

## 3. Critical Engineering Notes & Gotchas for Resuming

1. **Migration backfill on immutable tables:** Tables such as `billing.customer_invoices`, `ap.supplier_bills`, `ap.supplier_payments`, `ap.payment_allocations`, and `ar.customer_receipts` have `BEFORE UPDATE` immutability triggers. Any migration that backfills columns on posted rows must bracket the `UPDATE` with `ALTER TABLE ... DISABLE TRIGGER USER;` / `ENABLE TRIGGER USER;` inside the migrator transaction (precedent: `M34_ForeignCurrencySubledgers.cs`).
2. **Deferred GL constraint trigger:** `gl.enforce_journal_entry_integrity` is `DEFERRABLE INITIALLY DEFERRED`. In integration tests, never post journals into a period and close that same period inside one SQL transaction — commit the posting transaction before closing.
3. **Web CSRF tokens:** New API wrappers under `apps/web/src/lib/api/` must use `ensureCsrfToken()` imported from `@/lib/api/client` and send header `"X-CSRF-Token"`. Do not read the CSRF cookie directly from `document.cookie`.
4. **Product copy guardrail:** `apps/web/src/__tests__/product-copy.test.ts` fails if any string in `apps/web/src/lib/i18n/messages.ts` contains engineering decision identifiers (`OD-xx`, `CR-xxx`, etc.). Keep user-facing i18n strings clean.
5. **OpenAPI export command:** Always pass an absolute path (ContentRoot is `src/Orphac.Athera.Api`):
   ```bash
   dotnet run --project src/Orphac.Athera.Api --no-build -- --export-openapi /Users/Shared/Workspace/orphac/Orphac.Athera/docs/contracts/openapi.v1.json
   npm --prefix apps/web run api:generate
   ```
6. **Sequential verification:** Never run `.NET` integration tests and Playwright E2E concurrently (causes machine-load timeouts/flakes).
7. **Rebuild Next before E2E:** `scripts/dev/e2e-fresh-db.sh` serves the built `.next` bundle via `next start`; always run `npm --prefix apps/web run build` after frontend edits before running Playwright.
8. **PostgreSQL test fixture & local env:**
   - Docker container `athera-greenfield-pg` on `127.0.0.1:55433`, roles `athera_migrator` and low-privilege `athera_app`.
   - `athera_dev` is behind recent migrations (M25–M35); `scripts/dev/up.sh` applies them on next start.
   - `PostgresTestDatabaseFixture.cs` uses `CommandTimeout = 180` and `DROP DATABASE ... WITH (FORCE)`.
   - Never run `dotnet ef migrations remove` on M22 or earlier (stripped designer snapshots).

---

## 4. Open Governance (Do Not Overstate)

- **Product Owner acceptance:** `PENDING` across all slices S00–S30. Recommended to batch Owner acceptance reviews per stage.
- **Tax-advisor review (OD-07):** External tax-advisor review of statutory tax codes remains `PENDING`.
- **Real business data:** Remains **BLOCKED** until S22 go-live gate, external tax-advisor review, and Owner acceptance are signed.
- **Blocked slices:** **S39** (tax filing integration) and **S41** (bank connectivity) remain **BLOCKED** pending separate Owner CRs naming providers.
- **Standing process constraints:** No subagents (inline execution), no external pushes without explicit instruction, never bypass RLS/four-eyes/immutability/real-PostgreSQL verification.

---

## 5. Immediate Next Step — Stage 4: Costing Methods (S31 & S32)

Start Stage 4 sequentially under `ATH-POST-MVP-DELIVERY-PLAN.md` (both S31 and S32 are **T1 FINANCIAL CRITICAL**):

1. **S31 — Layered Costing (`M36_*`, T1):**
   - Per OD-19 (`ATH-CR-017`): moving average (default), **FIFO**, **lot**, and **specific** costing; **LIFO is explicitly NOT built** (IAS 2 & Indonesian tax law).
   - Costing method configured per `Item`, **immutable after the item's first valued movement** (domain + DB trigger).
   - Cost layers table (`inventory.cost_layers` + `inventory.cost_layer_consumptions`, forced RLS) created on valued receipts/adjustments and consumed deterministically by method on issues/dispatches/transfers/returns.
   - Define DEC-P2P-013 price-difference apportionment cleanly per costing method (remaining layer coverage vs P&L).
   - Neighbor PG regression filter: `S07|S08|S09|S10|S13|S25|S29`.
2. **S32 — Standard Cost & Landed Cost (`M37_*`, T1 + Stage 4 Boundary Gate):**
   - Standard cost versions per item/entity, purchase price variance at receipt, revaluation journal on standard cost change, mandatory variance review at period close (OD-19).
   - Landed cost allocation (freight/customs/insurance from supplier bills or landed-cost vouchers) allocated by quantity, value, or weight into inventory layers/pools and GL atomically.
   - Close Stage 4 with the **Full Stage 4 Boundary Gate**: sequential full `dotnet test Orphac.Athera.sln`, then full Chromium E2E (`scripts/dev/e2e-fresh-db.sh`).

### Quick Resume Checklist
1. Read this handover (`docs/handover/STAGE3-COMPLETE-HANDOVER.md`) and `docs/handover/ATH-POST-MVP-DELIVERY-PLAN.md`.
2. Inspect `src/Orphac.Athera.Modules/Inventory/InventoryModels.cs`, `InventoryValuationService.cs`, `InventoryOperationsService.cs`, and `Catalog/CatalogModels.cs`.
3. Create Stage 4 plan (or start `docs/design/slices/S31-design.md` directly on user instruction).
