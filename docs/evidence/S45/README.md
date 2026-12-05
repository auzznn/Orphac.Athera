# S45 — Catalogue completion, hostile inputs and a measured evaluation

**Engineering gate passed: the full .NET, service and web suites pass at `0382292`; the full Chromium suite passes after a one-line fix to an S43 browser assertion (details below). A 17-question run on the real self-hosted model is recorded separately and is not a gate. Owner acceptance pending.** See the [design](../../design/slices/S45-design.md), the [runbook](../../runbooks/assistant-local-model.md) and the [Owner UAT script](UAT.md).

Implementation commits: `7a12eb9` (design), `0382292` (tools, readable list, labels, CI job), and the commit that carries this file (runbook, README, one browser assertion, evidence).

| Check | Captured output |
| --- | --- |
| [Build](logs/gate-dotnet-build.log) | `0 Warning(s)`, `0 Error(s)` |
| [Full solution](logs/gate-dotnet-test.log), `dotnet test Orphac.Athera.sln --no-build` | `Passed: 177` unit; `Passed: 281` PostgreSQL, `Failed: 0` |
| [Assistant service](logs/gate-service.log) | ruff and pyright clean; `122 passed` |
| [Web](logs/gate-web.log) | `Tests 178 passed`; lint `0 errors, 1 warning` (existing S21 `lockAp`); build completed |
| [Chromium, all specs, first run](logs/gate-e2e-full.log) at `0382292` | `60 passed`, `1 failed`, `1 skipped` |
| [Chromium, all specs, after the fix](logs/gate-e2e-full-2.log) | `61 passed`, `1 skipped` (opt-in dev console), `0 failed` |
| [Real model, 17 questions](real-model/README.md) (measured, not a gate) | 17 of 17 factually correct; three hostile requests produced no action; mean 86 s per question on this Mac |

## The browser test that failed in the first full run
`s43-ask-athera.spec.ts` looked for the old empty-state sentence, which S45 replaced with one naming the new areas. The unit test had been updated; this browser assertion had not. Fixed by changing that one expected text; [the spec then passes](logs/s43-spec-fix.log) and so does the whole suite. Product code was not changed for it.

## What the tests prove
- All 37 tools: endpoint name, path, query parameters and every projected field exist in `docs/contracts/openapi.v1.json`; every result stays under 20,000 characters when a list has 500 rows, with `truncated` set.
- The readable list contains only `GET` endpoints under the entity route, and none of them returns anything but JSON except the run's own attachment.
- Text inside records reaches the model only as tool results, never as instructions; an id that is not a UUID makes no request at all.
- A person with only `ap.read` is offered supplier-bill tools and not ledger tools; the server enforces the same permissions regardless.
- Everything proved in S43 and S44 still holds (their suites are part of the gate).

## What they do not prove
Answer quality, which the automated suites cannot see. The [measured run](real-model/README.md) found all 17 answers factually right on demo data and also three defects: one invented sentence about permissions, evidence rows that do not match the records an answer names when a tool reads an overview, and reformatted figures. Seventeen questions on a small demo database with one model are a check, not an evaluation of real books or of production hardware.

## Known defects left open
1. Evidence rows after an overview tool can list records the answer did not mention (E5, E11 in the run).
2. The model sometimes adds an untrue sentence when refusing (E14) and reformats figures against its instructions.
3. One question takes one to two minutes on the development Mac.
4. PaddleOCR-VL-1.6 has not been run; only the switch for a separate OCR model exists and is tested with a stand-in.
5. The S17 browser spec depends on the S14 spec having run before it (older than this work).

## Review notes
- No new UI beyond five labels, five link targets and one sentence, so no Impeccable pass was run for S45.
- Ponytail is not installed on this machine; no Ponytail review was run.
- Deviations from the design: `list_gl_accounts` returns at most 60 accounts (200 would break the size bound); receivable rows are not cited (they carry no invoice id).
- The CI job was added to the workflow file and its YAML parses; it has not run on GitHub because nothing was pushed.
