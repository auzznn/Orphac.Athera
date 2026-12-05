# S44 — can the main model read a customer purchase order? (measured before design)

2026-12-05, development Mac (Apple M2, 16 GB), `qwen3.5:9b` via Ollama 0.40.21, one synthetic one-page purchase order ([`make_po.py`](make_po.py), [`extract_test.py`](extract_test.py)). Not a gate; one document, one model, one machine.

| Input | Thinking | Time | Result |
|---|---|---|---|
| Scan, 150 dpi, 1.4° skew, blur, noise | on (default) | 318 s | No output: the 3,000-token budget was spent on thinking |
| Same scan | off | 27 s | Every header field, all 3 lines and the totals correct |
| Rough scan: 96 dpi grey, 3.2° skew, more blur and noise, JPEG q35 | off | 44 s | All figures, codes and dates correct; one description altered ("Katup industri-PN16 50mm") |
| Text layer of the digital PDF, no image | off | 43 s | All correct |

Consequences for the design:
- Extraction runs with the model's thinking off. On this evidence the main model is good enough to read the document, so no separate OCR model is installed. A separate OCR endpoint (for example PaddleOCR-VL-1.6, which serves an OpenAI-compatible API) stays a configuration option, as the Owner asked, for when real documents prove harder than this sample.
- The model copied numerals as printed (`95.000`, `1.140.000`) even when told to normalise them. Read naively, `95.000` is ninety-five. Numbers are therefore parsed by code, with quantity × unit price = amount as the check; a figure that cannot be confirmed is left empty and flagged for the person, never guessed.
