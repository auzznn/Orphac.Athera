# S36 — Consolidation and elimination

Implementation: `c0b3c79c667336fb307eb3e6d6409540b153ba8f`. [Design](../../design/slices/S36-design.md) · [Delegated rulings](../../decisions/ATH-CR-017-delegated-accounting-rulings.md#11-s36-group-consolidation) · [Owner UAT](UAT.md). Product Owner acceptance and production rollout remain pending.

| Check | Evidence |
|---|---|
| .NET | Unit suite: `Passed: 141` in the captured backend run. [Focused PostgreSQL log](focused-postgres.log) records `Passed: 2`. A separate full-solution run was started while the shared checkout was under concurrent test use but did not produce a complete captured result; the Stage 6 full regression gate remains due after S37. |
| Focused PostgreSQL | [S36 log](focused-postgres.log): real migration round-trip, tenant RLS and missing context, runtime immutability, entity authorization, four-eyes, replay, stale sources, and no entity-ledger postings. |
| Model and contract | [EF model drift](ef-model-drift.log) · [OpenAPI export and generated client](openapi-export.log) |
| Web | [Contract, lint, typecheck, and Vitest](web-checks.log) · [Production build](web-build.log). Lint has the existing S21 E2E unused-variable warning. |
| Chromium | [Fresh PostgreSQL prepare, review, step-up and publication](chromium.log) · [Desktop](published-desktop.png) · [390px mobile](published-mobile.png). The disposable browser fixture exercises the workflow with a zero-balance root; the PostgreSQL and unit tests exercise nonzero consolidated amounts and eliminations. The full Chromium regression gate remains due after S37. |

The calculation uses full consolidation of a fixed controlled group, proportionate net-assets NCI, closing/average/historical translation, and a separate OCI translation reserve. Acquisition cancellation requires evidenced investment and subsidiary equity amounts and cannot exceed the translated source balances. Reciprocal mismatches and ambiguous shared controls block preparation. Entity journals are never changed by consolidation. Changes of control within source history, fair-value acquisition accounting, equity-method investments, and inferred trade or tax adjustments are not supported. Use this workflow only for source history that represents the supported control basis.

Ponytail and Impeccable were unavailable. The fallback review covered authorization and register pagination, journal-layer separation, decimal serialization and reconciliation, validation, Finance terminology and responsive layout.
