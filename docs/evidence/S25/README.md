# Evidence Packet — Slice S25: Inventory Adjustments, Counts & In-Transit Transfers

- **Base commit:** `5ee51b8` (S24 state log).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (Tier T1) | **Product Owner Acceptance:** `PENDING`
- **Design:** [S25-design.md](../../design/slices/S25-design.md)
- **Rulings:** [ATH-CR-017](../../decisions/ATH-CR-017-delegated-accounting-rulings.md) OD-04 and OD-10 (delegated, not signed by the Owner)

## What S25 delivers

- **New GL control mapping.** `INVENTORY_IN_TRANSIT` (Asset control account — blocked from manual journals in `GlPostingKernel`, reconciled in `AccountingReportsService` against open `DISPATCHED` transfer orders when mapped).
- **Inventory adjustments (`inventory.inventory_adjustments`, forced RLS).** `QTY_INCREASE`, `QTY_DECREASE`, `VALUE_ADJUSTMENT`, and OD-04 zero-cost `BONUS_GOODS` receipts (dilutes moving-average unit cost without changing carrying value). Four-eyes + step-up approval posts stock, moving-average pool, movement, valuation entry, and GL atomically; negative stock strictly blocked (OD-10).
- **Physical stock counts (`inventory.stock_counts`, forced RLS).** Four-eyes + step-up approval computes variance against locked live on-hand stock and posts `STOCK_COUNT_VARIANCE` atomically (zero variance closes cleanly without GL).
- **Inter-warehouse transfer orders (`inventory.inventory_transfer_orders`, forced RLS).** Distinct warehouses (`from_warehouse_id != to_warehouse_id`); dispatch posts Dr `INVENTORY_IN_TRANSIT` / Cr `INVENTORY_ASSET`; four-eyes + step-up receipt posts Dr `INVENTORY_ASSET` / Cr `INVENTORY_IN_TRANSIT` at exact dispatched carrying value.
- **Migration:** `20261201132127_M30_InventoryAdjustmentsCountsTransfers` (forced RLS on all 3 new tables; updated movement/valuation type constraints).
- **API & Web:** `GET/POST /inventory/adjustments`, `/counts`, `/transfer-orders` + approve/dispatch/receive; `InventoryOperationsPanel` mounted on Inventory page.

## Verification (Tier T1)

| Check | Command | Result |
|---|---|---|
| .NET build & EF drift | `dotnet build Orphac.Athera.sln` + `ef migrations has-pending-model-changes` | PASS (0 warnings, 0 errors, no drift) |
| S25 unit + PG tests | `dotnet test --filter S25` | PASS: 2/2 unit, 1/1 full real PG (adjustments, bonus goods, value write-down, OD-10 block, stock count, in-transit transfer + reconciliation, RLS negative, M30 round-trip) |
| T1 neighbor PG regression | `dotnet test --filter "S07|S08|S13|S16"` | PASS: 17/17 real PG |
| OpenAPI + Web checks | `--export-openapi`, `api:generate`, `api:check`, `typecheck`, `lint`, `vitest --maxWorkers=2`, `next build` | PASS (27 files, 100/100 Vitest) |
| Focused Chromium E2E | `scripts/dev/e2e-fresh-db.sh e2e/s08-stock-locations-quality.spec.ts` | PASS: 2/2 |

## Manual UAT script

1. Map `INVENTORY_IN_TRANSIT` to an asset control account; confirm manual journal to it is refused.
2. Submit a `QTY_INCREASE` and an OD-04 `BONUS_GOODS` adjustment, approve with independent user + step-up, and confirm moving-average unit cost dilutes while carrying value holds.
3. Submit a `VALUE_ADJUSTMENT` write-down and a `StockCount` shortage; approve independently and confirm GL `INVENTORY_ASSET` ties to valuation pool.
4. Create an inter-warehouse transfer order, dispatch it, confirm `INVENTORY_IN_TRANSIT` reconciles in Reports, then receive it independently and confirm `INVENTORY_IN_TRANSIT` clears to 0.

## Deferred

- Full `.NET` + full Chromium E2E runs at Stage 2 boundary (after S27) per `ATH-POST-MVP-DELIVERY-PLAN.md`.
