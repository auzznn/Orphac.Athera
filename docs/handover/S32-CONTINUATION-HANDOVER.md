# S32 continuation handover

December 2, 2026. This records the earlier S32 checkpoint. See the [Stage 4 completion handover](STAGE4-COMPLETE-HANDOVER.md) for the verified state.

- S31 covers FIFO layer valuation, receipt-linked returns and bill differences, in-transit traceability, and the item method lock. The focused in-transit purchasing test passed.
- S32 covers effective-dated standard cost, an independent prepare and approve workflow, receipt and supplier invoice variance, on-hand and in-transit revaluation, and variance evidence at period close. It also covers receipt-linked landed cost allocations, independent approval, balances in transit, and linked corrections.
- The finance inventory-costing tab gives an approver access to standard-cost and landed-cost records. Catalog supports method selection and standard-cost preparation. Inventory exposes landed-cost preparation and inspection.
- M37 adds tenant-scoped storage, evidence immutability, a variance marker on journal lines, and deferred receipt backing checks. The receipt check ties actual cost to the accrual and carrying amount to the ledger when a standard variance is present.

The full .NET and Chromium gates passed. Use the [accounting UAT](../evidence/S32/UAT.md) for manual review.
