# S32 evidence and Stage 4 boundary

Code complete. Engineering verification passed. Product Owner acceptance is pending.

S32 implements effective-dated standard cost approval, receipt and invoice price variance, revaluation of stock on hand and in transit, and the standard-cost review at period close. Landed cost supports independently approved receipt allocations and linked correction vouchers.

Moving-average landed cost uses pooled on-hand coverage and waits for open transfers to be received where receipt-layer provenance is unavailable. FIFO allocations retain receipt provenance through transfers.

| Verification | Result |
|---|---|
| Full .NET | 132 of 132 unit tests and 198 of 198 PostgreSQL integration tests passed. [Log](stage4-dotnet.log) |
| Full Chromium | 45 passed on fresh PostgreSQL after the .NET run. The optional developer-console case was skipped by configuration. [Log](stage4-chromium.log) |
| Web checks and build | OpenAPI check, type check, 104 unit and component tests, and production build passed. Lint reported two existing unused-variable warnings. [Web checks](web-checks.log) · [Build](web-build.log) |
| Private preview | Stage 4 migrations applied to the development preview after a database backup. Chromium demo sign-in and both costing reads passed through an HTTPS proxy using the preview hostname. [Preview check](preview-smoke.log) |
| Database controls | EF model check was clean. PostgreSQL cases covered empty-schema migration round trip, tenant isolation, posting replay and independent approval. [Model check](ef-model-drift.log) · [Focused tests](focused-postgres-and-unit.log) |

- [Standard cost draft](standard-cost-draft.png) and [landed cost preparation](landed-cost-preparation.png)
- [S32 design](../../design/slices/S32-design.md)
- [Accounting UAT](UAT.md)
- [Stage 4 completion handover](../../handover/STAGE4-COMPLETE-HANDOVER.md)
