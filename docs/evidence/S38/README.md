# S38 — Tax periods and statutory reports (in progress)

**Partial checkpoint; not ready for acceptance or release.** `7c2cc6a` added the tax-account manual-journal restriction and sample-only demo labels. `9ca463b` adds the immutable tax configuration snapshot, maker-checker decision API, and PostgreSQL exclusion constraint for explicitly dated versions. The Finance form now collects the end date and a user-defined evidence document type; checkers can review and decide other makers' proposals.

### Manual journal control checkpoint (`7c2cc6a`)

- `dotnet test Orphac.Athera.sln`: 145 unit and 217 PostgreSQL integration tests passed, 0 failed.
- Focused M43 migration/RLS and tax-control tests: 2 passed, 0 failed.
- `dotnet ef migrations has-pending-model-changes --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api`: no model changes.

### Tax approval checkpoint

| Check | Result |
|---|---|
| PostgreSQL integration, filter `S04_API_04\|S19\|S22` | [14 passed](approval-postgres.log), including step-up, four-eyes, inclusive overlap, legacy OD-07 attestation, runtime immutability and manual journal protection |
| Full web suite | [118 passed](approval-web-tests.log) |
| Generated contract, typecheck, EF model drift | [API consistency](approval-api-check.log), [typecheck](approval-typecheck.log) and [EF drift](approval-ef-model-drift.log) exited 0 |
| Web lint | [0 errors, 1 pre-existing S21 warning](approval-lint.log) |

Still outstanding: safely replacing open-ended versions without editing the old snapshots, resolving all current transaction flows to the approved version by transaction date, carrying the evidence type into posting/reporting, independently controlled calendars, statutory registers, evidence completeness, exports, S38 Chromium and visual checks, and the full per-slice gate. A fresh M45 migration was tested, but upgrade from a database that already has overlapping dates is deliberately rejected and needs audited remediation before rollout. No S38 web build or visual review was performed for this checkpoint. Filing remains manual; nothing is marked filed. OD-07 advisor verification, full self-review and Product Owner acceptance remain pending.
