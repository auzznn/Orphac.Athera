# ATH-DEC-OPEN-001 - Unresolved product, financial and statutory decisions

Status: Live decision register. The coding agent may propose but **cannot unilaterally approve** a material business policy.

| ID | Decision needing Owner / accountant / operational sign-off | Affected slices | Safe behavior until decided |
|---|---|---|---|
| OD-01 | Purchase overreceipt percentage/value tolerance, unlimited flag approval rights and expiry | S05-S07 | Allow exact approved quantities; record excess as unvalued custody with posting blocked. |
| OD-02 | Four-eyes threshold, actor role matrix, exceptional small-team separation-of-duties policy | S02, S05, S09, S10, S14 | Submitter != approver for sensitive posting; block any scenario lacking an authorized independent decision. |
| OD-03 | Three-way matching PP/DQ/BD tolerances and the small rounding write-off account | S09 | Exact-match posting only; discrepancies visible and blocked. |
| OD-04 | Detailed weighted-average negative/zero pool, partial invoice, valuation floor, chronology and coverage edge behavior | S07, S09 | Never allow unapproved negative inventory or guessing a valuation adjustment; block ambiguous posting. |
| OD-05 | Replacement/return credit and accounting treatment across valued/unvalued, billed/unbilled, paid/unpaid, periods | S10 | Document claims/custody, defer irreversible financial correction unless defined. |
| OD-06 | Qualified point of payment release and evidence required for Dr AP Cr Outbound Clearing | S11 | Draft/file simulation only until release evidence & approval policy specified. Never treat file generation as settlement. |
| OD-07 | Legally accurate Indonesian tax matrix (PPN, 12%/11/12, exempt/non-collected/0-rated, Batam facilities, PPh withholding, recognition moment) | S04, S09, S14 | Effective-dated configurable model and explicit review; no unverified statutory claim or automated filing. |
| OD-08 | Non-PO expense bills, withholding proof/document lifecycle and special invoice cases | S09 | Implement only approved core path; hold excluded cases as labeled not supported. |
| OD-09 | Credit limits, sales discounts, cancellation/revision after fulfillment and customer return policy | S12-S15 | Basic approved-price/positive-quantity workflow; block uncertain accounting/fiscal corrections. |
| OD-10 | Negative stock allowance and reservation priority/allocation policy | S08, S13 | Forbid negative stock and over-reservation by default until explicitly changed. |
| OD-11 | Opening inventory and accounting balance import/reconciliation for production cutover | S16-S18 | Use disposable demo fixtures only; no real migration without signed reconciliation. |
| OD-12 | Data retention, tenant offboarding and tenant-specific recovery operating procedures | S18 | No destructive tenant deletion; require backup/restore and recovery proof. |
| OD-13 | Client-specific numbering and fiscal calendar defaults | S04-S05, S12-S14 | Explicit configured sequences; no implied gapless numbers, no postings into closed periods. |

The BRS is authoritative for **approved directions**: perpetual weighted average; GRNI at valued acceptance; dock custody before valuation; three-way invoice match; immutable posted ledgers; price difference split by remaining coverage; controlled supplier replacement; two-stage payment bank clearing; effective-dated Indonesian tax logic. Numbers, rare exceptions and precise posting conditions explicitly left open in the BRS remain open here.

If a decision blocks a critical transaction, produce a decision request and continue independent UI/schema/test preparation or an unrelated slice, but do not auto-post or create fictional financial evidence.

## Delegated rulings (2026-11-30)
On the Owner's instruction, OD-01..OD-13 were ruled in `docs/decisions/ATH-CR-017-delegated-accounting-rulings.md`, except **OD-07 (tax), which stays open** pending a qualified Indonesian tax advisor. Where a ruling is more specific than the "safe behavior" column above, the ruling applies. These are delegated rulings, not Owner signatures.

| ID | Decision (post-MVP roadmap `ATH-POST-MVP-SLICES-002`) | Affected slices | Ruling |
|---|---|---|---|
| OD-14 | Manual-journal approval and control-account posting | S19 | CR-017 section 5 |
| OD-15 | Year-end close and retained earnings | S20 | CR-017 section 5 |
| OD-16 | Close order, reopen cascade, soft-lock override | S21 | CR-017 section 5 |
| OD-17 | Dimension set and mandatory rules | S23 | CR-017 section 5 |
| OD-18 | Exchange-rate types, revaluation method, FX accounts | S28-S30 | CR-017 section 5 |
| OD-19 | Permitted costing methods | S31-S32 | CR-017 section 5 (no LIFO) |
| OD-20 | Fixed-asset policy | S33 | CR-017 section 5; fiscal groups need the tax advisor |
| OD-21 | Revenue recognition | S21, S34 | CR-017 section 5 |
| OD-22 | Consolidation policy | S35-S36 | CR-017 section 5 |
| OD-23 | Accounting books | S37 | CR-017 section 5 |
| OD-24 | Statutory reports and filing | S38-S39 | CR-017 section 5; S39 BLOCKED |
| OD-25 | Bank formats and connectivity | S40-S41 | CR-017 section 5; S41 BLOCKED |
