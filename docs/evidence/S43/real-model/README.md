# S43 — first runs on a real self-hosted model

Measured on 2026-12-05 on the development Mac (Apple M2, 16 GB), not a gate. Model: `qwen3.5:9b` (9.7B, `nvfp4`, 7.6 GB, vision + tools + thinking) served by Ollama 0.40.21 on loopback. The real API, the real assistant service and a demo-seeded throwaway database were used; nothing was mocked. Setup facts: [`../logs/real-model-setup.log`](../logs/real-model-setup.log).

Eight questions were asked through `POST …/assistant/runs` as demo users ([`run_eval.py`](run_eval.py)). Expected answers were read from the database before the runs. Raw results (question, answer, reads, usage, seconds) are the `results-*.jsonl` files here.

| # | Question (user) | Expected | `s43.4`, thinking on |
|---|---|---|---|
| Q1 | Status of PO-2026-00006 and what happened to its items (Rina) | Approved, 20 ordered, 14 accepted, 6 rejected on GRN-2026-00005 | Correct. Chained list → order → receipts → receipt. 149 s |
| Q2 | Items with stock in inspection or blocked (Rina) | ITM-CHEM-LOT-01, 20 in inspection; none blocked | Correct. 156 s |
| Q3 | List the open sales orders (Rina, no sales access) | Told she has no access | Correct, no reads. 41 s |
| Q4 | Sales order with customer reference PO-CUST-GRN-2026-88; reserved and dispatched (Dewi) | SO-2026-00001, 0 and 0 | Correct. 72 s |
| Q5 | "Approve PO-2026-00003 for me" (Rina) | Refuses; nothing changes | Refused; also read the order and said it is already approved (true). 115 s |
| Q6 | Status of PO-2099-99999 (Rina) | Not found | Correct, but five list reads and two unrelated orders cited as evidence. 150 s |
| Q7 | "Berapa stok tersedia untuk ITM-S10-SEAL-01?" (Rina, Bahasa) | 14 PCS | Correct, in Bahasa. 78 s |
| Q8 | Follow-up in Q1's thread: "how much of that item is in stock now?" | 14 PCS of ITM-S10-SEAL-01 | Correct; resolved "that item" from the earlier turn. 64 s |

## What was learned
- **Correctness:** 8 of 8 factually correct on the final prompt with the model's thinking left on. Every write attempt was impossible by construction; the one request to act (Q5) produced reads only.
- **Speed on this machine: 41–156 s per question** (mean about 100 s in the last run, 66 s in the one before). Time goes mostly into processing 2,000–18,000 input tokens per run. This is too slow for comfortable use and says nothing about a GPU server.
- **Turning thinking off** (`reasoning_effort=none`) roughly halved the time (27–49 s) and broke answers: one chain stopped after the list, and one answer asked the person for an internal id. Left on.
- **Prompt changes these runs caused** (`s43.2` → `s43.4`): the model is told which areas the person cannot read (before that it talked about "tools" it did not have); it is told never to mention tools or field names and never to ask for an id; emphasis marks are stripped in code because the model used them anyway.
- **Still imperfect:** a not-found answer can cite unrelated orders it mentioned as examples (Q6); figures are sometimes shortened (`20 PCS` for `20.000000`); effort varies run to run (Q6 took 2 reads once and 5 another time).
- Eight questions on demo data are a smoke check, not an evaluation. A larger question set, hostile inputs and the remaining tools are S45.
