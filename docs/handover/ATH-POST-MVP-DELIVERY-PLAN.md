# Post-MVP Delivery Plan — S22 completion through S42 (2026-11-30)

Owner directive: faster delivery, do not over-test. Matches ATH-CR-017 delegated rulings and session decisions. This plan amends per-slice verification rigor, not the invariants in `AGENTS.md` — the twelve invariants are untouchable.

## Verification tiers (replaces uniform full-suite-per-slice)

| Tier | Applies to | Required before commit |
|---|---|---|
| T1 FINANCIAL CRITICAL (posting paths, kernel, money math, costing, FX, cutover): S22, S24, S25, S28–S33 | Build + EF drift + slice PG tests on real PostgreSQL (happy, hostile, idempotency/replay, RLS negative, migration round trip) + targeted regression filter of neighbors + web typecheck/vitest for touched pages + focused e2e of new flow |
| T2 Financial (recognition, budgets, allocations, tax registers, bank matching): S26, S27, S34, S38, S40 | Same minus neighbor regression filter; e2e optional per judgment |
| T3 Structural/reporting (dimensions, consolidation, multi-book, entity hierarchy): S23, S35–S37 | Slice PG tests + build + drift; e2e only when UI-heavy |

**Cut vs. before:** full `dotnet test` (13+ min) and full Chromium per slice are no longer run per slice. They run once per **stage boundary** (after S22/S27/S30/S32/S34/S37/S38–S41/S42) and must be green before the next stage starts. Screenshot evidence only for new/changed UI. Evidence packets slimmed to: what changed, verification table, UAT script, deferred items.

**Never cut:** real PostgreSQL for anything touching postings/RLS (no InMemory/SQLite), migration round-trip, RLS negative test for new tables, four-eyes/step-up enforcement tests, idempotency tests for posting paths. If a stage-boundary full run fails, fix before continuing — no debt carryover.

## Sequencing for speed

1. Finish S22 per design-doc continuation state. Within it: implement AR+AP together (same shape), then INVENTORY+GRNI together (same valuation internals), endpoints once for all areas, one combined test file, one web tab.
2. Stage 2 in roadmap order; S23 dimensions first because S24/S27 carry them.
3. Stage 3 (S28–S30) strictly sequential — line-shape change is invasive.
4. Stages 4–6 sequential as per roadmap dependencies; S39/S41 stay blocked.
5. Batch the web client regen: endpoints for a whole slice land before one `api:check` regen, not per endpoint.

## Context/session discipline (proven this session)

- Design doc first, with continuation-state section updated at every stop — it is the resume anchor.
- Checkpoint commits whenever a session nears exhaustion (precedent `4c909c3`); honest `wip` messages, no fake completion claims. Never lose work to a session boundary.
- Handover doc per active slice in `docs/handover/`.
- No subagents (standing Owner instruction) — everything inline.
- Never run e2e concurrently with the .NET suite (load flakes recorded twice).

## Risk accepted (Owner-visible)

- Bugs in slices outside the focused tests may surface late, at stage boundaries — worse for cross-slice regressions, which is exactly what the boundary gates catch.
- PO acceptance remains pending for everything; faster delivery widens the unaccepted surface. Recommend acceptance review at each stage boundary rather than per slice.

## Decisions already locked (do not re-litigate)

No LIFO (IAS 2/Indonesian tax), no upward asset revaluation, adjustment-only books not full parallel books, S39/S41 blocked pending provider CRs, posted records immutable, no Quick Close, negative inventory forbidden, opening equity 3300 control account, entities provision LIVE by default, cutover entities explicit, tax advisor review external with internal attestation (OD-07), real business data unblocks only when the S22 gate passes + tax review + Owner acceptance.
