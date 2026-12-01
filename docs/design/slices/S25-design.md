# S25 — Inventory Adjustments, Stock Counts & In-Transit Transfers

Status: CODE_COMPLETE (T1 engineering pass; PO acceptance pending). Rulings: ATH-CR-017 OD-04 and OD-10. Tier: T1 (FINANCIAL CRITICAL).

## Problem

Inventory movements currently exist only for procurement receipt acceptance, sales dispatch, supplier returns, and intra-warehouse putaway. Real operations require four-eyes approved quantity/value adjustments, zero-cost bonus-goods receipts (OD-04), physical stock count variance posting, and inter-warehouse transfer orders tracked on an `INVENTORY_IN_TRANSIT` control account.

## Design

### New GL Control Mapping (`GlMappingPurposes`)
- `INVENTORY_IN_TRANSIT` (Asset, control account — blocked from manual journals in `GlPostingKernel`, reconciled in `AccountingReportsService` against open `DISPATCHED` transfer orders when mapped).

### Persistence (`M30_InventoryAdjustmentsCountsTransfers`, forced RLS)
- Extend `ck_stock_movements_type` and `ck_valuation_entries_type` / `ck_valuation_entries_values` with `INVENTORY_ADJUSTMENT`, `STOCK_COUNT_VARIANCE`, `BONUS_GOODS_RECEIPT`, `TRANSFER_DISPATCH`, `TRANSFER_RECEIPT`.
- `inventory.inventory_adjustments` (forced RLS): kinds `QTY_INCREASE`, `QTY_DECREASE`, `VALUE_ADJUSTMENT`, `BONUS_GOODS`; lifecycle `SUBMITTED -> POSTED` with four-eyes + step-up; atomic stock position, location balance, valuation pool, movement, valuation entry, and GL posting (no GL entry for zero-cost `BONUS_GOODS`).
- `inventory.stock_counts` (forced RLS): physical count sheet (`counted_quantity` vs locked on-hand quantity at approval); four-eyes + step-up posts `STOCK_COUNT_VARIANCE` atomically (zero variance closes without GL).
- `inventory.inventory_transfer_orders` (forced RLS): inter-warehouse (`from_warehouse_id != to_warehouse_id`); lifecycle `SUBMITTED -> DISPATCHED -> RECEIVED`:
  - Dispatch: deducts source stock + valuation pool at moving-average cost, posts Dr `INVENTORY_IN_TRANSIT` / Cr `INVENTORY_ASSET`.
  - Receive: receives destination stock + valuation pool at exact `dispatched_carrying_amount`, posts Dr `INVENTORY_ASSET` / Cr `INVENTORY_IN_TRANSIT`.

### Invariants
- Negative stock strictly forbidden (OD-10): decreases, shortages, and dispatches exceeding available unreserved stock fail `409 od10_insufficient_available_stock`.
- Carrying value remains authoritative and strictly positive (OD-04): value write-downs cannot drive carrying value `<= 0`; bonus goods dilute unit cost without altering carrying value.
- All GL postings pass through `GlPostingKernel` with per-document idempotency keys (`inv:adj:{id}`, `inv:cnt:{id}`, `inv:xfer-out:{id}`, `inv:xfer-in:{id}`).
- Four-eyes + step-up enforced on adjustment approval, count approval, and transfer receipt.

### API & Web
- Endpoints under `/api/workspaces/{tenantId}/entities/{entityId}/inventory/...` (`InventoryOperationsEndpoints.cs`):
  - `GET/POST /inventory/adjustments`, `POST /inventory/adjustments/{id}/approve` (step-up).
  - `GET/POST /inventory/counts`, `POST /inventory/counts/{id}/approve` (step-up).
  - `GET/POST /inventory/transfer-orders`, `POST /inventory/transfer-orders/{id}/dispatch`, `POST /inventory/transfer-orders/{id}/receive` (step-up).
- Web: `InventoryOperationsPanel.tsx` mounted on Inventory page (shows adjustments, stock counts, and inter-warehouse transfers with approve/dispatch/receive controls).

## Tests (Tier T1)
- Unit: `ValuationPool.ApplyBonusGoodsReceipt` & `ApplyValueAdjustment` math/guards, model four-eyes & state transitions.
- PostgreSQL integration: qty increase/decrease, negative-stock rejection, value write-down, bonus-goods unit-cost dilution, stock count shortage & overage, inter-warehouse transfer dispatch -> `INVENTORY_IN_TRANSIT` reconciliation ties -> receive -> reconciliation ties at 0, idempotency replay, self-approval 403, RLS negative on all 3 new tables, M30 down/up round-trip.
- Neighbor PG regression: `S07|S08|S13|S16`.
- Web checks + Vitest + focused Chromium E2E (`s08-stock-locations-quality.spec.ts`).
