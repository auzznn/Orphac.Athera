# ATH-AI-SLICES-003 - Ask Athera assistant roadmap (S43-S45)

Version 0.1 | 2026-12-04 | Status: **Engineering proceeds on the Owner's session instruction of 2026-12-04; `ATH-CR-018` records it and is unsigned. Owner acceptance pending per slice.**

## Purpose
Ask Athera is the PRD's P2 `AI Assistant / Collaboration` capability, named in `PRODUCT.md` and specified visually in `DESIGN.md`. It answers questions from the business records a person is allowed to see, shows the records it used, and prepares drafts that a person confirms. It extends `ATH-MVP-SLICES-001` (S00-S18) and `ATH-POST-MVP-SLICES-002` (S19-S42). Athera's invariants stay binding; invariant 13 is added for the assistant.

## Slices
Migration numbers continue from M54.

| Slice | Name | Depends on | Athera outcome | Risk |
|---|---|---|---|---|
| S43 | Assistant foundation | S01, S02, S05-S08, S12-S13 | A person with `assistant.use` asks a question in the Ask Athera panel. A separate Python service chains read tools over purchasing, receiving, stock, sales and fulfilment through a per-run read-only token and answers with linked records. The API stores the run, its transcript and every read. | SECURITY CRITICAL |
| S44 | Document intake | S43, S12, S17 | A person uploads a customer's purchase order (PDF). Our vision model extracts it, the assistant matches customer, items and units, and proposes a draft Sales Order. The person reviews it in the sales-order form and confirms or dismisses. Confirmation creates the draft, links the PDF and stores the evidence in one transaction. | SECURITY + DATA INTEGRITY |
| S45 | Catalogue completion and evaluation | S44 | Read tools for payables, payments, returns, billing, receivables, ledger, periods, budgets and documents. Hostile-input tests. Local-model runbook and a measured question set on a real model. CI job for the service. | Quality |

## Rules that apply to every assistant slice
1. The assistant service has no database, no credentials and no write path. The API is the only writer.
2. Read-only is enforced by the API: a run token is accepted for listed `GET` endpoints, one entity, one actor, one running run.
3. Every draft needs a named person's confirmation under their own permissions, through the normal session and CSRF checks. One confirmation creates one record, once.
4. Money and quantities reach and leave the service as decimal strings. The model never computes totals, tax or valuation; the owning module does.
5. The model is self-hosted. No tenant data is sent to a hosted model API.
6. Text in records and documents is data, never instruction. This is enforced by rules 1-3, not by wording in the prompt.
7. Tests with a scripted model prove permissions, isolation and evidence. They do not prove answer quality; that is measured with a real model and reported as measured.
8. Every new table has forced RLS, composite tenant and entity keys and a negative test with the low-privilege role. Assistant rows are also scoped to the person who created them.
9. Per-slice execution, evidence and status tracking follow `AGENTS.md`.

## Excluded from the original slices
Token streaming, a chat-history home screen, an administrator view of conversations, drafts other than a Sales Order, email inbox integration, scheduled or proactive assistant work, production deployment, any hosted model API, a manufacturing or planning module.

## Open decisions (see `ATH-CR-018` section 4)
OD-26 who receives `assistant.use`; OD-27 retention of transcripts and files; OD-28 production model and hosting; OD-29 administrator access to conversations; OD-30 further action classes. Each has a default-denied or conservative default until the Owner rules.

## Stage exit rule
As in `ATH-POST-MVP-SLICES-002`: each slice CODE_COMPLETE with engineering PASS and evidence under `docs/evidence/Sxx/`; `dotnet test`, the service's `pytest`, and the web and browser suites pass on a fresh PostgreSQL; Owner acceptance stays PENDING until signed.

The Owner’s 2026-12-06 D1–D6 instruction adds streaming and conversation controls as a follow-up to S43. See the [conversation controls design](../design/slices/S43-chat-ux-design.md).
