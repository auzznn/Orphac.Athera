# S42 — Cross-feature UAT, upgrade and release readiness

S42 is a verification and acceptance slice, not a new posting path. The [post-MVP roadmap](../../product/ATH-POST-MVP-SLICES-002.md) and the [S18](S18-design.md) and [S22](S22-design.md) gates are the precedents. No live data, statutory filing, provider connection, production deployment, or Owner signature is part of this slice.

| Gate | Evidence required |
|---|---|
| Upgrade | On PostgreSQL 18, migrate a fresh database to the S18 M17 revision, seed a historical ledger spanning entities and tenants, then apply every later migration as `athera_migrator`. Compare exact trial balances by tenant/entity/period/account in functional currency, check balance and immutable journal lineage, audit forced RLS, and read through the non-owner, non-bypass `athera_app` role both with and without a transaction-local tenant. |
| Cross-feature close | Use existing scoped APIs and screens: post an intercompany pair, close both commercial periods, publish consolidated results with an independent checker, post a correction in the adjustment book without modifying the commercial close, lock the tax calendar independently, and reconcile a bank statement to its closing balance and freeze it. Preserve actor, entity, period, currency, book, journal and audit references. |
| Performance | PostgreSQL 18 synthetic local baseline, not a production SLA. Use the S18 harness with 2,000 seeded postings and explicit report-period bounds. After three warm-ups, measure 40 period-balance report reads (p95 < 2,000 ms) and 40 journal approval/posting decisions (p95 < 3,000 ms). Report observed min/median/p95/max and volumes; no production throughput or concurrency claim. |
| Release evidence | Fresh isolated PostgreSQL gate: full .NET and PostgreSQL tests, full web tests, typecheck, lint, generated API consistency, production build, EF drift and full Chromium, with desktop and 390px screenshots. An unsigned dossier records each slice's engineering and Owner status separately. |

General Ledger owns period and journal integrity; Consolidation owns run evidence and elimination; Tax owns the independent calendar; Cash owns reconciled statement evidence. S42 uses each existing workflow and its own four-eyes/step-up requirements rather than coordinating postings outside their modules.

Engineering results do not attest OD-07 or satisfy the production S22 go-live checklist. S39 and S41 are explicitly excluded pending signed provider change requests; MT940/CAMT.053 remain deferred. Any missing evidence is a gate limitation, not an implicit pass.
