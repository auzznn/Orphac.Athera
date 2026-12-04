# ATH-CR-018 - Scope and Architecture Change Request: Ask Athera assistant (S43-S45)

- **Affected documents:** `reference/ATH-PRD-001-v0.2.md` (P2 `AI Assistant / Collaboration`), `PRODUCT.md`, `docs/product/ATH-POST-MVP-SLICES-002.md`, `docs/decisions/ATH-CR-016-post-mvp-scope-expansion.md` ("still excluded: AI assistant"), `docs/architecture/ATH-ADR-STACK-001.md` ("no microservices"), `docs/architecture/ATH-DOMAIN-BOUNDARIES-001.md`, `AGENTS.md`
- **Proposed roadmap:** `docs/product/ATH-AI-SLICES-003.md`
- **Architecture record:** `docs/architecture/ATH-ADR-ASSISTANT-001.md`
- **Raised by:** Engineering, on the Owner's instruction in the session of 2026-12-04
- **Status:** **OWNER INSTRUCTION RECORDED 2026-12-04; engineering proceeds on it. Not signed. The signature block below is blank.**

---

## 1. Question
The Owner instructed, in the session of 2026-12-04, that Athera gets its AI-native part: an assistant that helps users through daily ERP work, chains tool calls to answer questions, runs on our own model, never writes on its own, needs manual human confirmation for every action, saves evidence of what it did, and is built as a separate Python service. The plan for S43-S45 was approved in the same session.

This changes scope (the assistant was excluded from S00-S42), architecture (a second backend service, where the stack decision says one modular monolith) and the domain map (a new Assistant owner). Under `ATH-PO-GOVERNANCE-001` each of those is an Owner decision, so it is recorded here for signature.

## 2. What changes
- **Scope:** S43-S45 add Ask Athera. See the roadmap for the slices.
- **Architecture:** one new service, `services/assistant/` (Python, FastAPI, Pydantic AI). The ASP.NET API stays the only credential authority, the only writer and the only database client.
- **Domain map:** a new Assistant module owns runs, logged reads, attachments, proposals and their decisions. It owns no business source document.
- **Permission:** a new code, `assistant.use`.
- **Rule added to `AGENTS.md`:** invariant 13 (section 3, line 1 below).

## 3. Rulings the Owner gave in the session, and their limits
| # | Ruling | Limit that stays in force |
|---|---|---|
| 1 | The assistant never changes a business record. Anything it prepares is a draft that a named person confirms under their own permissions. | No autonomous action of any kind. A confirmation is one person, one draft, one click on a named button; there is no "confirm all" and no standing approval. |
| 2 | It runs on our own model. | Self-hosted, OpenAI-compatible endpoint only. No hosted model API. No tenant data leaves infrastructure we operate. The service refuses a model host that is not loopback, a private address or an explicitly listed host. |
| 3 | A customer's purchase order becomes a **draft Sales Order** (their PO number goes in `CustomerReference`). | The only write the assistant may propose in S43-S45. Purchase orders, bills, invoices, journals, payments, approvals and master data are not proposable. |
| 4 | Scanned and digital PDFs are read by our own vision model. | Same egress rule as line 2. Extracted values are shown to the person for review; totals and tax are computed by the sales-order module, never by the model. |
| 5 | Evidence is saved for what the assistant did. | Stored by the API in PostgreSQL under forced RLS, append-only: question, transcript, model and prompt version, every read, the uploaded file and its hash, the proposed and the confirmed draft, who decided and when. |

## 4. Decisions still open (default applies until the Owner rules)
| ID | Decision | Default until ruled |
|---|---|---|
| OD-26 | Who receives `assistant.use` | Included in every role template and the demo seed, so every invited member of an entity can use it. An entity admin can revoke it per person. Existing grants are not changed by migration. |
| OD-27 | Retention period for assistant transcripts and uploaded files | Kept without deletion, like other evidence (`ATH-CR-014`, OD-12). No tenant-facing delete. |
| OD-28 | Production model, hardware and hosting | None. Development and tests use a scripted model and a small local model. No production deployment and no paid infrastructure. |
| OD-29 | Whether administrators may read other people's assistant conversations | No. A run is visible only to the person who started it; administrators see the audit event (who, when, how many reads), not the text. |
| OD-30 | Further action classes (other drafts, email intake, scheduled or proactive work) | Not built. Each needs its own change request. |

## 5. Options
- **Option A - Authorize S43-S45 as planned** for design, code, local tests and local commits, with the limits in section 3 and the defaults in section 4.
- **Option B - Authorize S43 only** (questions answered from records, no drafts); decide on document intake after reviewing it.
- **Option C - Decline;** the assistant stays excluded.
- **Engineering recommendation:** Option A. The limits are enforced by the API and the database, not by the model's instructions, so the read-only and confirm-first rules hold even when the model misbehaves.

## 6. Risks the Owner should weigh
- **Answer quality is not guaranteed by tests.** Automated tests use a scripted model and prove permissions, isolation and evidence. How well a real model answers, chains tools and reads scans is measured in S45 and reported as measured.
- **A second service is a second thing to run, patch and secure.** It is kept small: no database, no credentials, loopback only.
- **A new credential type.** The per-run token lets the service read, as the asking person, in one legal entity, only while that run is in progress. If the assistant host were compromised, that is the extent of what it could read.
- **Instructions hidden in documents and record text.** Expected. The controls are structural: the service cannot write, the API accepts only listed reads from it, and a person reviews every draft.
- **Real business data stays blocked** exactly as today (S22 go-live gate, tax-advisor review, Owner acceptance). Nothing here loosens that.

## 7. Behavior until signed
Engineering proceeds with S43-S45 on the session instruction, as it did for `ATH-CR-016`. If the Owner declines or narrows the scope, the assistant is switched off by leaving `Assistant:ServiceUrl` unset; no business behaviour depends on it.

## 8. Product Owner Sign-Off (Owner Only)
- **Reviewer Name / Role:** `____________________`
- **Approved Option (`A` / `B` / `C` / custom):** `____________________`
- **Rulings on OD-26..OD-30:** `____________________`
- **Date:** `____________________`
- **Signature & Binding Conditions:** `____________________`
