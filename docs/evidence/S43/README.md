# S43 — Assistant foundation (Ask Athera)

**Engineering gate passed: S43 checks and the full .NET, service, web and Chromium suites pass (full .NET at `5929627`; service, web and Chromium re-run on the final tree with prompt `s43.4` and the S17 spec fix). First runs on a real self-hosted model are recorded separately and are not a gate. Owner acceptance pending.** See the [design](../../design/slices/S43-design.md), the [change request](../../decisions/ATH-CR-018-ask-athera-assistant.md) (unsigned), the [architecture record](../../architecture/ATH-ADR-ASSISTANT-001.md) and the [Owner UAT script](UAT.md).

Implementation commits: `e801731` (records), `87ae5f9` (API), `6e7a7e3` (service), `5929627` (web, demo persona), then the S17 spec fix and the service refinement to prompt `s43.4` (see `git log` for their SHAs; this file is committed with them).

| Check | Captured output |
| --- | --- |
| [Build](logs/gate-dotnet-build.log), `dotnet build Orphac.Athera.sln` | `0 Warning(s)`, `0 Error(s)` |
| [Full solution](logs/gate-dotnet-test.log), `dotnet test Orphac.Athera.sln --no-build` | `Passed! - Failed: 0, Passed: 177` unit; `Passed! - Failed: 0, Passed: 269` PostgreSQL (11 m 51 s) |
| [S43 PostgreSQL, low-privilege role](logs/api-integration-focused.log) (`S43`, security boundary, S00–S02) | `Passed! - Failed: 0, Passed: 46` at `87ae5f9` |
| EF model drift | `No changes have been made to the model since the last migration.` ([log](logs/api-build.log)) |
| [Assistant service](logs/gate-service.log): `uv sync --locked`, ruff, pyright, pytest | ruff clean; pyright `0 errors`; `23 passed` |
| [API to service, live](logs/service-live-smoke.log) (real API, real service, scripted model, throwaway database) | run `COMPLETED`; reads `GetEntityWorkspaceDetail` and `ListPurchaseOrders` both `ALLOWED`; one cited purchase order |
| [Web](logs/gate-web.log): contract check, lint, typecheck, vitest, build | `Test Files 37 passed`; `Tests 167 passed`; lint `0 errors, 1 warning` (existing S21 `lockAp`); build compiled |
| [Chromium, S43 + touched pages](logs/web-e2e-focused.log) on fresh PostgreSQL | `6 passed` (S43 ×3, S05 ×2, S12 ×1) |
| [Chromium, all specs](logs/gate2-e2e-full.log) on fresh PostgreSQL, final tree | `59 passed`, `1 skipped` (opt-in dev console), `0 failed` |
| [Service](logs/gate2-service.log) and [web](logs/gate2-web.log) re-run, final tree | ruff and pyright clean, `29 passed`; lint, typecheck and build pass |
| [Real model, 8 questions](real-model/README.md) (`qwen3.5:9b` on this Mac; measured, not a gate) | 8 of 8 factually correct on prompt `s43.4`; 41–156 s per question |

## The S17 browser test that failed in the first full run
The first full Chromium run at `5929627` was [58 passed, 1 failed](logs/gate-e2e-full.log): `S17-E2E-01` could not upload a document against a customer invoice. Security fix `85533a0` (2026-12-03, on `main`) made that upload require `sales.manage`, and the spec signed in as Budi, who holds only `sales.read` and `sales.approve` in NUSA-JKT. On the Owner's instruction the test was fixed, not the seed: Dewi (Sales Officer) uploads, Budi does the read-only and mobile checks. No assertion was removed. The spec was not run on a clean checkout of `main`, so "it failed there too" is a reading of the code.

One thing found on the way and left as it is: this spec needs `s14-billing-ar.spec.ts` to have created invoice `INV-2026-00001` first. [Alone it fails for lack of that invoice](logs/s17-spec-fix.log); [with S14 before it](logs/s17-spec-fix-with-s14-prerequisite.log) and in the full suite it passes.

## What the tests prove, and what they do not
Proved on real PostgreSQL with the `athera_app` role:
- a run token is refused for every unsafe method, for endpoints that are not listed, for another entity or tenant, when tampered or expired, after its run ends, when its run does not exist and when `assistant.use` is revoked mid-run;
- a session cookie sent together with a run token does not widen what the request may read; the endpoint's own permission still applies (no `procurement.read`, no purchase orders);
- assistant rows are invisible without tenant context, to another person in the same entity and to another tenant; finished runs cannot be updated; the runtime role cannot delete runs or reads;
- one run at a time per person and entity; a stale run is failed as `abandoned`; service down gives a `FAILED` run and `503`.

Not proved by the automated suites: answer quality. They all use a scripted model. A first check on a real model is in [real-model/README.md](real-model/README.md): eight questions on demo data, all answered correctly on the final prompt, at 41–156 seconds each on this Mac. That is a smoke check on one small model and one machine, not an evaluation; the larger question set and hostile inputs are S45.

## Review notes
- Impeccable: `impeccable context` was run and `operate.md` and `craft-floor.md` were read before the UI work; the surface brief in the design was written from `DESIGN.md` without an interview round and marks its assumptions. Screens reviewed by eye against the "Ask Athera" section: [closed](screenshots/s43-closed-shell-light-1440.png), [empty, Bahasa](screenshots/s43-empty-id-1440.png), [answer with evidence](screenshots/s43-answer-evidence-light-1440.png), [record in context](screenshots/s43-context-chip-1440.png), [sheet at 1280](screenshots/s43-sheet-scrim-1280.png), [390px](screenshots/s43-fullscreen-mobile-390.png), [dark](screenshots/s43-answer-dark-1440.png), [failure, light](screenshots/s43-error-unavailable-light-1440.png), [failure, dark](screenshots/s43-error-unavailable-dark-1440.png). First pass was sent back for a generic sparkle icon, a full-width scope band instead of chips, evidence rows in the wrong order, a missing alert icon and a suppressed focus outline; all corrected. No formal `critique` or `audit` command was run.
- Ponytail: the skill is not installed in any skill directory on this machine, so no Ponytail review was run. Review for minimalism was done by hand: generated tool functions (`exec`) were replaced by explicit typed functions, a 75-name decimal field list was deleted, a test-only package reference was removed from the unit project.
- Known small items left as they are: assistant entry buttons are not unregistered from the provider when unmounted; the run token stays valid for its lifetime if tx2 cannot record the end of a run (the run is then failed as `abandoned` on the person's next question).

## Deviations from the approved plan
- History is sent to the service as question and answer pairs, not stored transcripts, so a library upgrade cannot break old threads.
- A run token stops working when its run ends (the plan accepted it living until expiry).
- `run_reads` records the outcome decided before the read is served instead of the response status; denied attempts are recorded too.
- `GET /threads/{id}` also requires `assistant.use`.
- The HTTP client is `httpx2` (what Pydantic AI 2.75 brings in), not `httpx` + `respx`.
- Demo seed: Siti has `assistant.use` in NUSA-JKT only, to give UAT a prohibited case.
- `PRODUCT.md`, `README.md` and the CI job are updated in S45 as planned, except the two `PRODUCT.md` lines that said nothing was built.
- After the first real-model runs: the prompt went from `s43.2` to `s43.4`, the model is told which areas the person cannot read, answers are stripped of emphasis marks in code, and `ATHERA_ASSISTANT_MODEL_REASONING_EFFORT` was added (left unset; turning thinking off made answers worse).

## Environment
macOS arm64, .NET SDK 10.0.401, Node 26.13.1, Python 3.13 (uv 0.13.7), PostgreSQL 18 in `athera-greenfield-pg` on `127.0.0.1:55433`, Chromium via Playwright. Throwaway databases left for inspection: `athera_s43_smoke_20261204151327_64474`, `athera_s43_smoke_20261204162721_91058`, `athera_e2e_20261204175151_26038`, `athera_e2e_20261204175634_27459` and the two focused-run databases named in their logs.
