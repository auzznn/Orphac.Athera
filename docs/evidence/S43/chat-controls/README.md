# Ask Athera D1–D6 engineering evidence

The follow-up uses the local Athera stack, PostgreSQL with the runtime application role, and the scripted self-hosted-model fixture. The browser tests exercise the same SSE path as the panel in a production web build.

- [Conversation controls design](../../../design/slices/S43-chat-ux-design.md)
- [Product Owner walkthrough](UAT.md)
- [Desktop activity and saved feedback](screenshots/activity-feedback-desktop.png)
- [Streaming and Stop in dark mode](screenshots/streaming-stop-dark.png)
- [Mobile version selector, lists and table](screenshots/formatted-original-mobile.png)

The screenshots were reviewed at 1440px desktop and 390px mobile. The browser check verifies the mobile panel fits its viewport. The focused database tests verify actor isolation, the activity order, cancelled-run evidence, immutable feedback and the history passed into an edited branch.

## Verification

- [Full .NET regression](logs/dotnet-suite.log) passed 177 unit and 283 PostgreSQL integration tests before the activity disclosure changed from counts to ordered steps.
- [Final S43 PostgreSQL gate](logs/postgres-s43.log) passed all 17 tests with the ordered steps and timing contract.
- [Assistant service gate](logs/assistant-service.log) passed Ruff, Pyright and 122 tests.
- [Final web gate](logs/web.log) passed code generation, type checking, production build, 205 tests and the production dependency audit. Lint reported the existing unused `lockAp` in S21.
- [Full fresh-database Chromium gate](logs/chromium-full.log) passed 62 tests with the opt-in development-console test skipped.
- [Focused Chromium run](logs/chromium-controls.log) passed the end-to-end assistant controls flow.
- The first full Chromium run exposed a browser-abort regression during S06 approval. The proxy now forwards browser aborts only on the assistant streaming route, and the S06 approval and receiving flow passes on the rerun.

The populated M56 rollback rehearsal used a disposable clone. M55 represents a stopped run as `FAILED` with error code `cancelled`. The branch, cancellation and rating audit events survived the rollback and reapplication. The re-added branch column is empty for runs created before reapplication. [Migration log](logs/migration.log)

Product Owner acceptance is pending.
