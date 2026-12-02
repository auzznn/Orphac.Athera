# S37 — Multi-book

Implementation: `91de2ad`, `8f109b1`, `e40baae`. Fixture repair: `c856e13`. Review fixes: `40120a4`, `a12c90a`, `e8d99e1`, `8ced0c8`, `84b8c11`, `e970c59`. [Design](../../design/slices/S37-design.md) · [Delegated rulings](../../decisions/ATH-CR-017-delegated-accounting-rulings.md#12-s37-multi-book) · [Owner UAT](UAT.md). **Stage 6 engineering gate passed.** Product Owner acceptance and production rollout are pending.

An open adjustment-book period can receive balanced fiscal corrections after the commercial period closes. New financial periods automatically get adjustment-book periods. Closing and reopening a book period is audited and does not change another book. Posted journals can only be corrected by a linked reversal. Commercial registers, balances and downstream commercial totals exclude adjustment-book journals.

| Check | Evidence |
|---|---|
| Full .NET solution | [Solution log](solution.log): 145 unit and 215 PostgreSQL integration tests passed |
| Focused PostgreSQL | [S37 log](focused-postgres.log): 2 passed, covering independent period status, automatic period creation, linked reversal, audit, commercial isolation, M42 downgrade/reapply, and forced RLS under the unprivileged runtime role |
| Model and contract | [EF model drift](ef-model-drift.log) · [OpenAPI export](openapi-export.log) · [Generated-client consistency](api-check.log) |
| Web | [Vitest](web-tests.log): 113 passed · [Typecheck](typecheck.log) · [Lint](lint.log) · [Production build](web-build.log). Lint reports the existing S21 E2E unused-variable warning. |
| Full Chromium | [Fixture repair](chromium-fixture-fixed.log): 50 passed, 1 skipped. [Review tip `e970c59`](chromium-review-tip.log): 50 passed, 1 skipped (opt-in development console). Both runs used fresh databases. [Desktop close](closed-period-desktop.png) · [390px mobile journal](adjustment-mobile.png). |
| Review regressions | [PostgreSQL S04/S19/S37](review-postgres.log): 15 passed. [Full web suite](review-web.log): 117 passed. [API check](review-api-check.log), [typecheck](review-typecheck.log), [lint](review-lint.log) and [production build](review-build.log) exited 0; lint retained the pre-existing S21 warning. |

The solution and Chromium gates used a detached worktree and isolated Chromium API/web ports (5257/3257), without restarting the shared application servers. S20 now restores the prior closed state of fiscal year 2025 and October 2026 after demonstrating the reopen cascade. Its exact-text cell locator works at the mobile viewport. S36 checks the source period in its setup and closes it if necessary through the normal Finance close action; the consolidation rule is unchanged. Earlier failed runs are retained in [initial](chromium-initial.log), [later year](chromium-fixture-attempt.log), [year-only cleanup](chromium-cascade-attempt.log) and [desktop-selector cleanup](chromium.log) logs. The S37 screenshots were visually checked for desktop status and reason and the mobile book, precision, and journal request.

Ponytail and Impeccable were unavailable; the fallback review checked authorization, register pagination, historical dimension behavior, four-decimal posting, and commercial report isolation.

Full parallel books, alternate charts and currencies, separate subledgers, and tax or statutory treatment are outside S37.
