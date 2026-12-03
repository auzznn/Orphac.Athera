# S31 evidence — FIFO costing

Code complete. Engineering verification passed. Product Owner acceptance is pending.

The foundation covers deterministic layer consumption, four-decimal carrying value, final-layer residuals, receipt coverage on partial and equal-price bills, carrying-value floors for negative differences, and a pool reconciliation check. PostgreSQL stores receipt-linked balances and append-only layer activity. The tests use synthetic data and the restricted runtime role.

Evidence:

- [Focused .NET tests](fifo-foundation-tests.log)
- [S07, S08, S09, S10, S13, S25 and S29 PostgreSQL regressions](fifo-foundation-neighbor-regressions.log)
- [PostgreSQL pool locking and tenant isolation](fifo-pool-lock-tests.log)
- [Posting integration and adjacent PostgreSQL cases](posting-integration-tests.log)
- [FIFO in-transit bill and receipt tests](fifo-transit-tests.log)
- [FIFO selection in Chromium](catalog-e2e.log) and [screenshot](catalog-fifo.png)
- [EF model drift check](ef-model-drift.log)
- [Continuation handover](../../handover/S31-CONTINUATION-HANDOVER.md)

The [accounting UAT](../S32/UAT.md) covers the FIFO receipt-to-bill path. The full .NET and Chromium results are recorded in the [Stage 4 evidence](../S32/README.md).
