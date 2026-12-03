# Stage 4 completion handover

December 2, 2026. S31 and S32 are code complete and passed engineering verification on the local branch. Product Owner acceptance and production rollout are pending.

| Slice | Delivered |
|---|---|
| S31 FIFO costing | Item method lock at the first valued posting, FIFO receipt layers and immutable activity, receipt-linked supplier returns and invoice differences, and preservation of layer provenance in transit. |
| S32 Standard and landed cost | Effective-dated standard costs with independent approval, purchase variance and on-hand and in-transit revaluation, a variance review gate in period close, and approved receipt-linked landed cost allocations and corrections. |

The tested application source is `21944d9`. The costing implementation, tests, and evidence are in local commits. Migrations M36, M36B, M36C, and M37 cover the costing controls. The empty-schema downgrade and upgrade were tested. Downgrade guards protect existing costing and review records.

## Stage 4 verification

- Full .NET passed 132 unit and 198 PostgreSQL integration cases, including the performance test. [Test log](../evidence/S32/stage4-dotnet.log)
- Full Chromium on fresh PostgreSQL passed 45 cases after .NET completed. The optional local developer-console case was skipped by configuration. [Browser log](../evidence/S32/stage4-chromium.log)
- The OpenAPI contract, type check, 104 web tests, Next.js production build, and EF model check passed. [Web checks](../evidence/S32/web-checks.log) · [Build](../evidence/S32/web-build.log) · [EF model check](../evidence/S32/ef-model-drift.log)
- The accounting decisions and manual verification steps are available for review. [Delegated rulings](../decisions/ATH-CR-017-delegated-accounting-rulings.md#8-stage-4-clarification--2026-12-02) · [Accounting UAT](../evidence/S32/UAT.md)

The private development preview was refreshed with the verified build. A Chromium demo sign-in and both Stage 4 costing reads passed through an HTTPS proxy using the preview hostname. [Preview check](../evidence/S32/preview-smoke.log)

## Resume at Stage 5

The next slice is S33 Fixed Assets under Stage 5 Assets and Recognition. Use OD-20 and the roadmap to scope asset registration, depreciation, disposal and impairment. S34 follows with revenue and expense recognition. [Roadmap](../product/ATH-POST-MVP-SLICES-002.md#stage-5---assets-and-recognition)
