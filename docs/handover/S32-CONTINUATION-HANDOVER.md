# S32 continuation handover

December 2, 2026. Stage 4 code is in verification. The Product Owner acceptance is pending.

- S31 covers FIFO layer valuation, receipt-linked returns and bill differences, in-transit traceability, and the item method lock. The focused in-transit purchasing test passed.
- S32 covers effective-dated standard cost, an independent prepare and approve workflow, receipt and supplier invoice variance, on-hand and in-transit revaluation, and variance evidence at period close. It also covers receipt-linked landed cost allocations, independent approval, balances in transit, and linked corrections.
- The finance inventory-costing tab gives an approver access to standard-cost and landed-cost records. Catalog supports method selection and standard-cost preparation. Inventory exposes landed-cost preparation and inspection.
- M37 adds tenant-scoped storage, evidence immutability, a variance marker on journal lines, and deferred receipt backing checks. The receipt check ties actual cost to the accrual and carrying amount to the ledger when a standard variance is present.

Complete the local Stage 4 gate in the delivery plan. Run the full .NET suite and then full Chromium against a fresh PostgreSQL database. Update the evidence packets and state ledger based on the results. Use the [accounting UAT](../evidence/S32/UAT.md) for manual review.
