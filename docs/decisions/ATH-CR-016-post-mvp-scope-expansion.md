# ATH-CR-016 - Scope Change Request: Post-MVP Accounting Roadmap (S19-S42)

- **Affected documents:** `reference/ATH-PRD-001-v0.2.md` section 5, `docs/product/ATH-MVP-SLICES-001.md`, `AGENTS.md`, `prompts/00_MASTER_GOAL.md`, `docs/governance/ATH-PO-GOVERNANCE-001.md`, `docs/architecture/ATH-DOMAIN-BOUNDARIES-001.md`, `docs/product/ATH-OPEN-DECISIONS-001.md`
- **Proposed roadmap:** `docs/product/ATH-POST-MVP-SLICES-002.md`
- **Raised by:** Engineering, on the Owner's instruction in the session of 2026-11-30
- **Status:** **RULED UNDER DELEGATION 2026-11-30 (Option A; S39 and S41 blocked) - see `ATH-CR-017` section 4. Owner signature below remains blank.**

---

## 1. Question
The Owner instructed that Athera moves past the MVP and that the accounting capabilities excluded so far are now in scope, delivered in stages toward NetSuite feature parity. Under `ATH-PO-GOVERNANCE-001`, new scope is an Owner-only approval and the current authorization covers S00-S18 only. This request asks the Owner to authorize the roadmap in writing and to rule on the limits it touches.

## 2. What changes
- **Exclusions lifted:** multi-currency and revaluation, intercompany transactions and consolidation, multi-book, budgets, revenue recognition, fixed assets, recurring journals and allocations, dimensions, FIFO/LIFO/standard costing and landed cost, tax periods and statutory reporting, bank formats and matching rules.
- **In-scope gaps closed:** manual-journal controls, fiscal years and retained earnings, close ordering and soft locks, opening balances, non-PO bills and advances, inventory adjustments, cash flow statement.
- **Still excluded:** MES/APS, HR/payroll, POS, storefront, AI assistant, custom GL scripting.

## 3. Limits that need an explicit ruling
| Limit today | Source | Roadmap slice |
|---|---|---|
| "Automated statutory tax filing" excluded; no claim that filings are completed | PRD section 5, `AGENTS.md` invariant 11 | S39 |
| "External bank submissions" and "external data transfer" forbidden | Master goal hard limits, `AGENTS.md` escalation list | S41 |
| "Intercompany consolidation out of MVP" | Master goal hard limits | S35-S36 |
| S00-S18 unaccepted (0/19) and release gate blocked on `ATH-CR-015` | `WORKSTREAM-STATE.md` | All; S24 directly extends those posting paths |

## 4. Options
- **Option A - Authorize S19-S42 for design, code, local tests and local commits.** S39 and S41 stay blocked until each has its own signed CR naming the provider and credentials. Production, paid services and real filings remain Owner-only.
- **Option B - Authorize Stage 1 (S19-S22) now; authorize each later stage when the previous one passes.**
- **Option C - Decline; S00-S18 scope stands.**
- **Engineering recommendation:** Option A with the S39/S41 gates, and a ruling on `ATH-CR-015` before S24 starts. Stage 1 corrects defects in the existing ledger and should run first under any option.

## 5. Behavior until signed
Superseded by the delegated ruling: S19-S42 engineering may proceed; S39 and S41 stay blocked.

## 6. Product Owner Sign-Off (Owner Only)
- **Reviewer Name / Role:** `____________________`
- **Approved Option (`A` / `B` / `C` / custom):** `____________________`
- **Rulings on section 3 limits:** `____________________`
- **Date:** `____________________`
- **Signature & Binding Conditions:** `____________________`
