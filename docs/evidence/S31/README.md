# S31 evidence — FIFO foundation checkpoint

Status: **IN PROGRESS**. Posting integration is in verification.

The foundation covers deterministic layer consumption, four-decimal carrying value, final-layer residuals, receipt coverage on partial and equal-price bills, carrying-value floors for negative differences, and a pool reconciliation check. PostgreSQL stores receipt-linked balances and append-only layer activity. The tests use synthetic data and the restricted runtime role.

Evidence:

- [Focused .NET tests](fifo-foundation-tests.log)
- [S07, S08, S09, S10, S13, S25 and S29 PostgreSQL regressions](fifo-foundation-neighbor-regressions.log)
- [PostgreSQL pool locking and tenant isolation](fifo-pool-lock-tests.log)
- [Posting integration and adjacent PostgreSQL cases](posting-integration-tests.log)
- [EF model drift check](ef-model-drift.log)
- [Continuation handover](../../handover/S31-CONTINUATION-HANDOVER.md)

The operational FIFO UAT and full S31 T1 and Stage 4 boundary gates are pending.
