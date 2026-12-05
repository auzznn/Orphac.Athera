# S44 — document intake on the real model (service half, before the web work)

2026-12-05, development Mac (Apple M2, 16 GB), `qwen3.5:9b` via Ollama, real API and service, demo-seeded throwaway database, signed in as Dewi (Sales Officer). Measured, not a gate; one synthetic purchase order in two forms. Raw outputs: [`intake-digital.txt`](intake-digital.txt), [`intake-scanned.txt`](intake-scanned.txt).

| Input | Path | Total time | Proposal |
|---|---|---|---|
| Digital PDF (text layer) | text → model | 52 s | Customer resolved; 3 of 3 lines with the right item, unit, quantity (12, 40, 3) and unit price (95000, 82500, 600000); delivery date 2026-12-19; terms 30 days; one line flagged "matched by description"; no warnings |
| Scanned PDF (image only, skewed, noisy) | image → same model | 76 s | Identical proposal |

What the real model changed in the build, in order:
1. Every document first came out "unreadable": the model writes some values as JSON numbers (`"lineNumber": 1`). Numbers are now kept as the exact text the model wrote and coerced to strings.
2. Told to copy and not translate, the model stopped converting dates and payment terms and gave `Rp` as the currency. Those three are now copied as printed and interpreted by code.
3. `95.000 × 12 = 1.140.000` is true under both readings of the dots, so arithmetic cannot decide. The parser uses evidence from the whole document (a figure such as `1.140.000` proves the dot groups thousands) and leaves a figure empty when there is no such evidence.
4. The wording step, with thinking on, spent its whole budget thinking and a correct proposal was lost with a 503 after 220 s. Wording for a file now runs without tools and without thinking, capped at 60 s, and a fixed sentence replaces it when it fails; the proposal no longer depends on it.

Not yet measured: multi-page documents, handwriting, stamps, low-quality phone photos, documents in other layouts. Ollama reported a 4,096-token context for this model at its defaults; question runs with long tool results may be truncated silently, to be set explicitly and measured in S45. A separate OCR model was not needed for this sample and is not installed; `ATHERA_ASSISTANT_OCR_MODEL_BASE_URL` / `_NAME` switch it in.
