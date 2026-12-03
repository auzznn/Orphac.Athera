# S31 continuation handover

December 2, 2026. This records the earlier S31 checkpoint. See the [Stage 4 completion handover](STAGE4-COMPLETE-HANDOVER.md) for the verified state.

## Accounting ruling

Moving average remains the default and historical valuation basis. FIFO is the additional approved basis. Lot and unit identification remain traceability controls. Receipt-sourced FIFO invoice differences capitalize only eligible open receipt stock. The detailed decision is in ATH-CR-017 section 8.

## Checkpoint

- FIFO arithmetic and the locked layer book are in `src/Orphac.Athera.Modules/Inventory/FifoCosting.cs`, `FifoCostLayer.cs`, and `FifoLayerBook.cs`.
- Migration `20261202014234_M36_FifoCostLayerStorage` adds tenant-scoped projection and append-only activity tables, validates the receipt link, and protects populated layers from downgrade. Existing valuation entries and pools retain their historical basis.
- The test harness posts a real, approved stock receipt under `athera_app` and writes its layer in the same PostgreSQL transaction. The operational posting routes still require S31 wiring. FIFO selection is pending the remaining work below.

## Resume S31

1. Add the costing method to Catalog and serialize method selection and the first valued posting on the item row across entities. Backfill the method lock from immutable valuation history. Load the correct layer book after acquiring the item method and valuation pool locks. Add Catalog policy display and selection.
2. Wire receipt and opening balance posts, adjustments, stock counts, operational issues and sales dispatch into the same booked valuation. Current positive-money journal and storage checks need a scoped quantity-only path for zero-cost FIFO issues.
3. Wire receipt-linked supplier returns and three-way bill matching to the originating valuation entry. Reuse the same projection for previews and live posting. Record coverage even on equal-price bills. Preserve the source, ages, cost, and billable coverage of layers between transfer dispatch and receipt, including amounts booked to Inventory In Transit. Complete audited value-adjustment handling and dated-entry validation.
4. Verify ledger and subledger equality, concurrent issue and method locking, source replay, cross-entity and cross-tenant denial, and focused browser flows. Apply the S31 T1 gate in the delivery plan. Use the [S32 design draft](../design/slices/S32-design.md) after S31 passes.

Product Owner acceptance remains pending.

## Posting integration checkpoint

The Catalog API and screen now support FIFO selection with both Catalog and Finance configuration permission. PostgreSQL locks the method on the first valued entry and backfills the lock for previously valued items. Migration `20261202020029_M36B_FifoPosting` contains these controls and the posting schema changes.

Receipt and opening posts, quantity and value adjustments, stock counts, operational issues, sales dispatch, both transfer legs, receipt-linked supplier returns, and three-way matched invoice posting now have FIFO paths. Transfer receipt restores original layer provenance. Journal postings use the locked layer value. Quantity-only movements validate the open period and soft-lock permissions without creating a zero-value journal.

The focused S31 and neighboring PostgreSQL runs passed paid and zero-cost FIFO issues and both methods in the purchasing-to-payables flow. A subsequent run verified the matched-bill split across on-hand, in-transit and issued units and the adjusted carrying value upon transfer receipt. Evidence is in the [S31 packet](../evidence/S31/README.md). The final Stage 4 gate is tracked with [S32](../design/slices/S32-design.md).
