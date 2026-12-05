# Orphac Athera

Industry-neutral ERP for Indonesian SMEs. S00-S18 implemented; local synthetic checks passed, real-data release BLOCKED, 0/19 slices accepted. Later slices, including the Ask Athera assistant (S43-S45), are tracked in the workstream state ledger; none is Owner-accepted.

- [Engineering & Operational Handover](docs/handover/ENGINEERING_AND_OPERATIONAL_HANDOVER.md)
- [Workstream State Ledger](docs/implementation/WORKSTREAM-STATE.md)
- [S18 Release Evidence](docs/evidence/S18/README.md)
- [ATH-CR-015 — Live posting paths under open decisions](docs/decisions/ATH-CR-015-live-posting-paths-under-open-decisions.md)
- [S02 local development operator console evidence](docs/evidence/S02/dev-console/README.md)

## Authoritative source order
1. Latest explicit Product Owner decision or signed change request.
2. `reference/ATH-PRD-001-v0.2.md` — reviewed business product scope, updated to the approved greenfield stack.
3. `reference/ATH-BRS-P2P-001-v0.3.md` — P2P rules carried forward; unresolved details must remain blocked.
4. `docs/architecture/ATH-ADR-STACK-001.md`, `ATH-DOMAIN-BOUNDARIES-001.md`, `ATH-DB-FOUNDATION-001.md`, `ATH-POSTGRES-SECURITY-001.md`.
5. `docs/product/ATH-MVP-SLICES-001.md` and specific S00–S18 slice contract.
6. `docs/governance/ATH-PO-GOVERNANCE-001.md`, `docs/product/ATH-OPEN-DECISIONS-001.md`, `AGENTS.md`.

Older SQL Server/Blazor technical artifacts are intentionally **not shipped** to prevent an agent from following obsolete instructions. Their enduring business intent is reflected in the new design contracts.

## Package map
- `AGENTS.md`: persistent engineering rules; requires Ponytail and Impeccable when installed.
- `prompts/00_MASTER_GOAL.md`: one long-horizon prompt to paste.
- `prompts/01_RESUME_SESSION.md`: resume interrupted work from real Git evidence.
- `prompts/02_REQUEST_PO_SIGNOFF.md`: have the agent prepare — but not approve — evidence.
- `docs/implementation/slices/S00_*.md` through `S18_*.md`: 19 scoped design/implementation/test contracts.
- `docs/implementation/GREENFIELD_BOOTSTRAP.md`: initial repo and local execution expectations.
- `docs/architecture/`: greenfield domain, security, database and service boundary standards.
- `docs/design/ATH-UX-001.md`: Impeccable design brief.
- `docs/testing/ATH-TESTING-001.md`: engineering verification criteria.
- `docs/governance/ATH-PO-GOVERNANCE-001.md`: Product Owner authority and signed acceptance rules.
- `reference/`: reviewed PRD/BRS and reusable Word sign-off template.
- `bootstrap/`: optional local-only PostgreSQL Compose and ignore-file starting points.
- `services/assistant/`: Ask Athera's Python service (FastAPI + Pydantic AI). It reads through the API with a per-run read-only token and never writes. Roadmap `docs/product/ATH-AI-SLICES-003.md`, decisions `docs/decisions/ATH-CR-018-ask-athera-assistant.md` (unsigned), architecture `docs/architecture/ATH-ADR-ASSISTANT-001.md`, running a model `docs/runbooks/assistant-local-model.md`.

## Project target
Industry-neutral trading/distribution ERP MVP, with secure multi-tenancy; organization/approval; supplier/customer/item master data; purchasing/dock receiving/valued acceptance; moving-average inventory and GRNI; supplier invoice + AP + payments; sales/fulfillment/customer invoicing/AR; double-entry General Ledger, reconciliation, evidence and UAT.

## Agent orchestration
Engineering decisions on Athera are supported by a **Chief of Staff** Devin agent that coordinates a roster of eight specialist agents, which is still being set up. The agents prepare options, evidence and recommendations; the Product Owner makes the decision. No agent can approve a slice, sign acceptance or authorize production (see [Do not overclaim](#do-not-overclaim)).

| Agent | Supports decisions on |
|---|---|
| **Chief of Staff** | Tracks what is in flight and who is waiting on whom, routes each question to the right specialist, follows it to done and brings the Owner a short decision brief. |
| Product Engineer | Slice design and implementation against the S00–S18 contracts and the architecture ADRs; keeps industry-specific entities out of the ERP core (invariant 12). |
| QA Engineer | Test coverage, real-PostgreSQL integration and E2E runs, failure and hostile-selector cases. |
| Latency Optimizer | API, query and page performance, with measurements before and after a change. |
| Technical Writer | Design notes, evidence packs, handover docs and this README. |
| Security & Tenancy Reviewer | Tenant isolation, RLS, Identity/session and permission checks (invariants 1–3). |
| Finance & Tax Controls Reviewer | Posting, valuation, AP/AR, GL balance and Indonesian tax rules (invariants 4–11). |
| UX Designer | Impeccable UX audits of shell, tables, forms and accessibility. |
| Release & Evidence Auditor | [`WORKSTREAM-STATE.md`](docs/implementation/WORKSTREAM-STATE.md) status honesty and PO sign-off packets prepared, never approved. |

How a decision flows:
1. The Owner raises a question or the Chief of Staff spots one (an open decision, a blocked slice, a review finding).
2. The Chief of Staff hands it to the specialist(s) who own it and tracks the work.
3. Specialists return evidence: code, test logs, measurements or review notes under `docs/`.
4. The Chief of Staff files the brief as a change request `docs/decisions/ATH-CR-<id>.md` (options, recommendation, default-denied behavior, evidence links) and asks the Owner for a ruling, per [ATH-PO-GOVERNANCE-001](docs/governance/ATH-PO-GOVERNANCE-001.md#change-requests).
5. The Owner rules in the CR. Until then only the affected functionality stops, and silence is not approval.

## Do not overclaim
A completed build is not an accepted feature. A passing unit test is not proof of SQL isolation or accounting correctness. Missing tests are BLOCKED, not PASS. No Product Owner approval signature or production authorization may be generated by the agent.
