# S38 — Tax periods and statutory reports (in progress)

This branch contains only the tax-account manual-journal restriction (application validation and deferred PostgreSQL trigger), a migration round-trip/low-privilege test, a design draft and a clearly labelled sample-only demo configuration. It is **not** a complete S38 implementation and has no engineering or Product Owner acceptance.

Verification performed before this packet was written:

- `dotnet test Orphac.Athera.sln`: 145 unit and 217 PostgreSQL integration tests passed, 0 failed.
- Focused M43 migration/RLS and tax-control tests: 2 passed, 0 failed.
- `dotnet ef migrations has-pending-model-changes --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api`: no model changes.

These checks do not exercise the still-missing configuration approval, versioning, tax-period locks, registers, evidence reports, exports or UI. No S38 Chromium test, visual verification, client regeneration or web build has been performed. Filing remains manual and is never represented as completed. OD-07 tax-advisor verification, full self-review and Product Owner acceptance are pending.
