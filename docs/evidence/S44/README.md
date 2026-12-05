# S44 — Document intake: customer purchase order to a draft Sales Order

**Engineering gate passed for `6487884`: S44 checks and the full .NET, service, web and Chromium suites pass. Runs on the real self-hosted model are recorded separately and are not a gate. Owner acceptance pending.** See the [design](../../design/slices/S44-design.md), the [change request](../../decisions/ATH-CR-018-ask-athera-assistant.md) (unsigned) and the [Owner UAT script](UAT.md).

Implementation commits: `728e155` (design, OCR measurement), `0080e24` (API), `273e65a` (service), `6487884` (web).

| Check | Captured output |
| --- | --- |
| [Build](logs/gate-dotnet-build.log) | `0 Warning(s)`, `0 Error(s)` |
| [Full solution](logs/gate-dotnet-test.log), `dotnet test Orphac.Athera.sln --no-build` | `Passed: 177` unit; `Passed: 280` PostgreSQL, `Failed: 0` |
| [S44 PostgreSQL, low-privilege role](logs/api-integration-focused.log) (`S44`, `S43`, S12, S17, security boundary) | `Passed: 37`, of which 11 are S44 |
| EF model drift | no pending model changes ([log](logs/api-build.log)) |
| [Assistant service](logs/gate-service.log) | ruff and pyright clean; `71 passed` |
| [API to service, live, scripted model](logs/service-live-smoke.log) | upload → proposal → confirm `201` → second confirm `409`; one linked business document |
| [Web](logs/gate-web.log) | `Tests 176 passed`; lint `0 errors, 1 warning` (existing S21 `lockAp`); build compiled |
| [Chromium, all specs](logs/gate-e2e-full.log) on fresh PostgreSQL | `61 passed`, `1 skipped` (opt-in dev console), `0 failed` |
| [Real model, digital and scanned sample](real-model/README.md) (measured, not a gate) | identical correct proposal from both; 52 s and 76 s on this Mac |
| [Can the main model read the document?](ocr-check/README.md) (measured before design) | yes with thinking off; nothing in five minutes with thinking on |

## What the tests prove
On real PostgreSQL with the `athera_app` role:
- confirm creates exactly one draft Sales Order, the linked business document with the same SHA-256, the stored confirmed request and the audit event, together; a second confirm and two concurrent confirms leave one order (`409`);
- confirm without `sales.manage` is `403` and creates nothing; an invalid item returns the sales module's own error, and the proposal stays `PENDING` with no order and no document;
- another person or tenant gets `404` on read, confirm, dismiss and file content; a run token cannot upload, confirm or dismiss (`403`, logged) and can fetch only its own run's file;
- attachments and proposals are invisible without tenant context and to other people, cannot be deleted by the runtime role, and a decided proposal cannot be changed;
- a malformed or oversized proposal from the service is dropped and the run still completes.

In the service: the number, date, terms and currency rules as tables; matching by code, by description, and not at all; text, image and separate-OCR page paths; text hidden in the document cannot change the proposal; the proposal survives a failed wording step.

In the browser: Dewi attaches the sample PDF, reviews the prefilled form, saves, and the order exists with the customer's reference; Rina has no attach control and a direct confirm is refused.

## What they do not prove
- How well a real model reads real documents. One synthetic purchase order in two forms was read correctly; multi-page orders, handwriting, stamps, phone photos and other layouts are unmeasured.
- That the person checks the draft. The form marks what is doubtful and links the source; saving is the person's act.
- Speed on production hardware. On this Mac a document takes about one minute.

## Review notes
- Impeccable: `impeccable context` was run and `craft-floor.md` read before the UI work; screens reviewed by eye: [attach](screenshots/s44-attach-chip-1440.png), [draft card](screenshots/s44-draft-card-1440.png), [review form](screenshots/s44-review-form-1440.png), [flagged line](screenshots/s44-review-flagged-line-1440.png), [saved](screenshots/s44-saved-card-1440.png), [390px](screenshots/s44-review-mobile-390.png), [dark](screenshots/s44-draft-card-dark-1440.png). First pass was sent back for a square draft card, a notice placed above the page title instead of the form, unmarked flag text and a clipped placeholder. No formal `critique` or `audit` command was run.
- Ponytail is not installed on this machine; no Ponytail review was run.
- The uploaded PDF is linked to the new order under the existing document category `CONTRACT`; there is no category for a customer's purchase order.

## Deviations from the approved plan
- The model does not build the draft through a deferred tool call. It only reads the page and words the explanation; code parses, matches and builds the proposal. A 9B model could not be trusted to emit ids and amounts, and the real-model runs showed why (see the real-model record).
- The service fetches the file with the run token (logged as a read) instead of receiving it in the request.
- One file per run; one proposal per run.
- No separate OCR model is installed: the main model read the samples correctly. The switch exists (`ATHERA_ASSISTANT_OCR_MODEL_BASE_URL` / `_NAME`) and is covered by a test with a stand-in endpoint; PaddleOCR-VL-1.6 itself has not been run.

## Environment
As S43, plus Ollama 0.40.21 with `qwen3.5:9b` for the measured runs. Throwaway databases left for inspection are named in the logs.
