# S37 — Multi-book

Implementation: `91de2ad`, `8f109b1`, `e40baae`. [Design](../../design/slices/S37-design.md) · [Delegated rulings](../../decisions/ATH-CR-017-delegated-accounting-rulings.md#12-s37-multi-book) · [Owner UAT](UAT.md). Product Owner acceptance and production rollout are pending. **Stage 6 gate blocked:** full Chromium did not pass.

An open adjustment-book period can receive balanced fiscal corrections after the commercial period closes. New financial periods automatically get adjustment-book periods. Closing and reopening a book period is audited and does not change another book. Posted journals can only be corrected by a linked reversal. Commercial registers, balances and downstream commercial totals exclude adjustment-book journals.

| Check | Evidence |
|---|---|
| Full .NET solution | [Solution log](solution.log): 145 unit and 215 PostgreSQL integration tests passed |
| Focused PostgreSQL | [S37 log](focused-postgres.log): 2 passed, covering independent period status, automatic period creation, linked reversal, audit, commercial isolation, M42 downgrade/reapply, and forced RLS under the unprivileged runtime role |
| Model and contract | [EF model drift](ef-model-drift.log) · [OpenAPI export](openapi-export.log) · [Generated-client consistency](api-check.log) |
| Web | [Vitest](web-tests.log): 113 passed · [Typecheck](typecheck.log) · [Lint](lint.log) · [Production build](web-build.log). Lint reports the existing S21 E2E unused-variable warning. |
| Full Chromium | [Initial run](chromium-initial.log): 48 passed, 2 failed, 1 skipped. [Later fiscal year attempt](chromium-fixture-attempt.log): 49 passed, 1 failed, 1 skipped. [Year-only cleanup attempt](chromium-cascade-attempt.log): 49 passed, 1 failed, 1 skipped. [Latest cleanup attempt](chromium.log): 48 passed, 2 failed, 1 skipped. S37 passed in all runs. [Desktop close](closed-period-desktop.png) · [390px mobile journal](adjustment-mobile.png). |

The solution and Chromium gates used a detached worktree and isolated Chromium API/web ports (5257/3257), without restarting the shared application servers. The initial browser run found a missing Finance page authorization guard; the existing S04 browser test passed after the fix. A shared fixture collision remains: S20 reopens the 2025 fiscal year, cascading into the closed October 2026 period used by S36. The year-only cleanup left October open, as verified on the disposable database and in its audit trail. The last cleanup attempt timed out because its row name selector was anchored to the desktop accessible name while the test was at the mobile viewport. The unsuccessful S20 fixture edits were reverted. The next step is to restore both periods in the S20 browser scenario using a mobile-safe row locator, then rerun full Chromium. The S37 screenshots were visually checked for desktop status and reason and the mobile book, precision, and journal request.

Ponytail and Impeccable were unavailable; the fallback review checked authorization, register pagination, historical dimension behavior, four-decimal posting, and commercial report isolation.

Full parallel books, alternate charts and currencies, separate subledgers, and tax or statutory treatment are outside S37.
