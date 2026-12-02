# ATH-CR-017 - Delegated Accounting Rulings (OD-01..OD-25, ATH-CR-015, ATH-CR-016)

- **Status:** **DELEGATED RULINGS RECORDED** - made by the engineering agent acting as accounting advisor on the Owner's instruction. Not an Owner signature. Owner countersignature block is blank.
- **Date recorded:** 2026-11-30
- **Supersedes:** the "safe behavior until decided" column of `ATH-OPEN-DECISIONS-001` where a ruling below is more specific; PRD section 5 exclusions for the accounting capabilities listed in `ATH-CR-016`.

## 1. Authority and its limits
Owner instruction, session of 2026-11-30: *"I need you to act as my Senior/Executive accountant and make the decisions for me in favor how a sound, reliable, strong system should have. Go!"*

This delegates **accounting-policy rulings**. It does not delegate, and this record does not contain:
- statutory tax rates, treatments, exemptions or filing positions (invariant 11) - a qualified Indonesian tax advisor must review them;
- Product Owner acceptance of any slice, or any signature on an acceptance record;
- production deployment, paid services, real bank submissions, real filings, external data transfer;
- real opening-balance figures (they come from the company's closing books).

The agent is not a licensed accountant. Before real books run on Athera, a public accountant should read this record once. The Owner may overrule any line by amending this file.

## 2. Principles applied
1. Prudence: when two treatments are defensible, take the one that cannot overstate assets or profit.
2. Nothing posted is ever edited; every correction is a linked, dated, approved compensating entry.
3. No one approves their own financial action. No amount is small enough to waive that.
4. Every control account must equal its subledger at every close. Anything that can break that tie is blocked.
5. Revenue and its cost land in the same period.
6. Policies follow IFRS-aligned Indonesian SAK; where tax law is narrower (inventory methods, retention), take the narrower rule.
7. Numbers that are company policy get a conservative default and stay configurable per legal entity.

## 3. Rulings on the existing register (OD-01..OD-13)
| ID | Ruling | Why | Lands in |
|---|---|---|---|
| OD-01 | Over-receipt tolerance is zero. Excess stays in unvalued custody and can only be accepted through an approved PO revision. No "unlimited" flag. | The commitment, not the truck, decides what the company owes. | Current behaviour ratified |
| OD-02 | Submitter is never the approver for: PO approval, price-variance bills, supplier-return corrections, payment release, customer credit notes, manual journals, period reopen, opening balances, bank-account changes. No amount threshold, no small-team exemption; a tenant needs two authorized people. | Principle 3. | Ratified; S19 adds journals |
| OD-03 | Price variance: no automatic tolerance; every variance needs independent approval, then DEC-P2P-013 apportionment. Quantity: billed quantity may never exceed accepted unbilled quantity. Header difference: up to Rp 1,000 per bill to a dedicated rounding account; every use listed in the close review. | Rounding of tax on supplier invoices is real; anything larger is a discrepancy. | Ratified; rounding policy activated in S24 |
| OD-04 | Strict positive pools; carrying value is authoritative; unit cost is derived. One pool per legal entity and item. The issue that takes quantity to zero takes the whole remaining value. Zero-cost receipts stay blocked until S25 introduces approved bonus-goods receipts. | Keeps Inventory GL equal to the pools to the cent. | Ratified; S25 |
| OD-05 | Valued-unbilled and billed-unpaid returns post with four-eyes. Returns after payment are built in S24 with a supplier-refund receivable; blocked until then. Returns post in the current open period, never backdated. | Principle 2. | Ratified; S24 |
| OD-06 | Release is the moment the bank instruction is irrevocably submitted. Evidence: bank reference, release date and time, attached bank confirmation, releaser different from preparer, recent re-authentication. Free-text alone is not evidence. | A reference nobody can check is not a control. | Tightened in S24 |
| OD-07 | **Not ruled.** Control only: an entity cannot go live while any tax code it uses is `UNREVIEWED_CONFIGURABLE`. Tax follows the supplier's or company's tax invoice, not a recomputation. | Invariant 11. | Go-live gate in S22 |
| OD-08 | Non-PO expense bills allowed with independent approval, expense account, department and attachment. Supplier advances sit on their own control account and are applied to bills explicitly. | Advances are assets, not negative payables. | S24 |
| OD-09 | Credit limit optional per customer; when set, exceeding it (open receivables plus open orders) needs independent finance approval. Discounts beyond price policy need approval and reduce revenue. No cancellation after dispatch: use a customer return, restocked at the original cost, plus a credit note. Unapplied customer money is a liability (Customer Advances), not negative receivables. Refunds need four-eyes and go through payment release. Aging buckets: current, 1-30, 31-60, 61-90, over 90. Receivables over 90 days are reviewed monthly; provisions are approved journals to an allowance account. | Principles 1 and 4. | S24 |
| OD-10 | Negative stock is forbidden. Reservations are first-approved, first-served; override needs a permission and a reason. | A negative quantity has no cost. | Ratified |
| OD-11 | Cut over at the start of a fiscal year where possible, otherwise at a month start. Opening balances enter as approved opening documents that must tie to the opening trial balance before the first period opens. | Principle 4. | S22 |
| OD-12 | Accounting records and their documents are retained 10 years. No tenant deletion; offboarding is export, read-only, retention hold. | Indonesian company-document and tax rules, as the agent understands them; counsel to confirm. | Ratified |
| OD-13 | Fiscal year is the calendar year: 12 monthly periods plus one adjustment period dated 31 December. Journal numbers are gapless per entity and fiscal year. Tax-invoice numbers are external references, never generated. Open GRNI does not block close; a GL-to-subledger variance does. A LOCKED period is never unlocked; later corrections are prior-period adjustments in the open period. | Audit trail. | S20, S21 |

## 4. Rulings on ATH-CR-015 and ATH-CR-016
**ATH-CR-015 (Option C, path by path):**
1. Price-variance posting: ratified as built.
2. Supplier-return corrections M2/M3: ratified as built.
3. Payment release: direction ratified; evidence tightened in S24 (OD-06).
4. Tax codes: **not ratified for real data.** S22 adds the go-live gate (OD-07).
5. Customer credit notes and receipt reversal: ratified as built.

Effect: CR-015 no longer blocks engineering. Real business data stays blocked until the S22 go-live gate passes, a tax advisor has reviewed the tax codes, and the Owner has accepted the slices.

**ATH-CR-016:** Option A. S19-S42 are authorized for design, code, local tests and local commits. S39 (filing) and S41 (bank connectivity) stay BLOCKED until the Owner names a provider in a separate CR.

## 5. Rulings on the new decisions (OD-14..OD-25)
| ID | Ruling | Why | Slice |
|---|---|---|---|
| OD-14 | Every manual journal needs independent approval. Manual journals may not touch subledger control accounts (inventory, GRNI, trade payables, trade receivables, outbound clearing, advances). Only manual journals can be reversed from the ledger screen; subledger journals are reversed by their own document. A written reason is mandatory. | Principles 3 and 4. | S19 |
| OD-15 | Current-year earnings are computed. At year-end close the system posts a closing journal to a single Retained Earnings account that no one can post to manually. Reopening the year reverses it. | Posted closing entries are what auditors expect; computing during the year avoids stale balances. | S20 |
| OD-16 | Periods close in order. Reopening needs a reason and independent approval and reopens every later period. Soft-lock override belongs to one controller permission and is logged. | Later balances depend on earlier ones. | S21 |
| OD-17 | Dimensions: Department (mandatory on every revenue and expense line), Branch and Project (optional). Custom segments later. | Smallest set that gives a useful P&L by responsibility. | S23 |
| OD-18 | Two rate types: accounting (Bank Indonesia middle rate) and tax (the Ministry of Finance rate for tax invoices). Rates are entered or uploaded and approved; nothing is fetched automatically. Monetary items are revalued at period end and reversed on the first day of the next period. Inventory, fixed assets and advances are not revalued. Realized and unrealized differences use separate accounts. | IAS 21; reversing keeps subledgers at historical rate. | S28-S30 |
| OD-19 | Moving average is the default; FIFO is offered. **LIFO is not built**: IAS 2 and Indonesian tax law accept only average and FIFO. Method is fixed after an item's first valued movement. Standard cost is offered with mandatory variance review each close. | Building a method the books may not use is a liability. | S31-S32 |
| OD-20 | Cost model only; no upward revaluation. Capitalize items of Rp 5,000,000 or more with a useful life over 12 months (entity-configurable). Straight-line, zero residual, from the month the asset is ready for use. Fiscal depreciation is a separate non-posting schedule whose groups and rates are loaded unreviewed until the tax advisor confirms them. Write-downs for impairment are allowed. | Prudence; revaluation has tax consequences nobody has reviewed. | S33 |
| OD-21 | Goods revenue is recognized when control passes, at dispatch. Goods dispatched but not invoiced at period end are accrued (unbilled receivable) and cleared by the invoice. Services billed in advance are deferred and released straight-line by day. Until S34, the close checklist lists dispatched-uninvoiced lines and requires acknowledgement. | Today cost posts at dispatch and revenue at invoice; across a month end that misstates profit. | S21, S34 |
| OD-22 | Full consolidation of controlled entities with ownership percentage and non-controlling interest. Translation: closing rate for the balance sheet, average for P&L, historical for equity; the difference is a computed translation reserve. Intercompany balances must agree before elimination runs. One period calendar per tenant. | IFRS 10, IAS 21. | S35-S36 |
| OD-23 | One primary (commercial) book plus adjustment-only books, first use being fiscal corrections. Full parallel secondary books are not built until a concrete need exists. | Covers the commercial-versus-tax reconciliation at a fraction of the risk. | S37 |
| OD-24 | Build tax periods, registers and export files. Filing stays manual by the taxpayer. S39 remains blocked. | Invariant 11. | S38 |
| OD-25 | Statement import by standard formats and per-bank profiles. Payment files are submitted by a releaser who is not the preparer. S41 remains blocked. | Invariant 10. | S40 |

## 6. Consequences for the roadmap
- S22 gains the go-live gate (reviewed tax codes, reviewed match policy, tied opening balances).
- S24 gains structured release evidence, Customer Advances, returns after payment and the rounding policy.
- S31 drops LIFO. S33 drops revaluation. S37 is limited to adjustment-only books.
- S21 gains the dispatched-uninvoiced check; S34 replaces it with the accrual.
- S39 and S41 stay blocked.

## 7. Owner countersignature (Owner only; optional, blank until signed)
- **Name / Role:** `____________________`
- **Lines overruled or amended:** `____________________`
- **Date:** `____________________`
- **Signature:** `____________________`

### 2026-12-01 · OD-11 historical GRNI (delegated accounting ruling)

Opening GRNI must identify a historical unvalued receipt line linked to the approved PO and revision. Record the supplier delivery note and quantity against that PO before submitting the opening. An independent opening approver values the remaining quantity at the documented PO cost at cutover. A mismatch in supplier, item, quantity, value or receipt evidence blocks approval. The resulting receipt accrual is the source for ordinary three-way matching. Exclude these quantities and values from the paid inventory opening. Owner acceptance remains pending.

## 8. Stage 4 clarification — 2026-12-02

Delegated accounting ruling under the Product Owner's acting CFO authorization. Product Owner acceptance remains pending.

- **OD-19 / S31:** Moving average remains the default. FIFO is the approved layered posting method. Lot and specific unit identification are stock provenance and traceability controls. Separate lot and specific-identification valuation methods require a subsequent accounting ruling with a defined use case and fiscal treatment. FIFO order is based on the recorded valuation posting sequence. Block a FIFO posting dated before the most recent posted valuation for that pool.
- **DEC-P2P-013 / FIFO:** Capitalize a supplier invoice difference only against evidenced remaining stock attributable to the invoiced receipt. Assign available coverage proportionately across outstanding billable units on a partial bill and take the remaining eligible coverage on the final bill, subject to source chronology and per-layer valuation floors. Recognize the uncovered amount in the approved price-difference P&L account. Preserve receipt provenance and carrying cost while stock is in transit. A supplier return removes evidenced source-layer cost and keeps commercial settlement distinct from the inventory credit.
- **OD-19 / S32 standard cost:** Approve the documented standard on or after its effective date. Post transactions in valuation order and stop postings that predate a later approved version. Post the difference between standard inventory and actual receipt accrual to Purchase Price Variance. Revalue the carrying amount of goods on hand and in transit on approval of a changed standard. The period close reviewer records the review against immutable variance journal lines. A subsequent variance posting reopens the review requirement.
- **S32 landed cost:** Require an eligible acquisition charge on a posted non-PO expense bill, one allocation voucher per source charge, and independent approval. Allocate by comparable base quantities, functional receipt value, or verified weight in kilograms. On-hand attribution for moving-average items is capped at available pooled quantity across selected receipts. Wait for open moving-average transfers to be received before allocating where the transfer has no receipt-layer provenance. For FIFO, trace the on-hand and in-transit portion to each receipt layer and keep the issued share in expense. At standard, record the charge in Purchase Price Variance. Correct a posted allocation with a separately approved linked voucher using current coverage and valuation floors.

## 9. S34 prepaid expense clarification — 2026-12-02

Delegated accounting ruling under the acting CFO authorization. Product Owner acceptance remains pending.

- Reclassify a prepaid expense from its evidenced posted debit in the source accounting month. Amortize straight-line by inclusive calendar days over the documented service term. At period end, post the increase in cumulative incurred value, with any remaining rounding difference in the final release.
- Apply the same cumulative daily calculation to advance-billed service revenue under OD-21. Use the posted functional net amount as the schedule basis. Preserve the original posting, source dimensions, and independent approval evidence.

## 10. S35 intercompany controls and S42 release scope

Delegated ruling under the Product Owner's CFO and Senior System Engineer authorization; not an Owner signature or acceptance.

- **OD-22 / S35 calendar:** One Gregorian month calendar per tenant forms the common period reference. Statutory period status remains local to each entity. Both GL periods must align to the base month and be open, with no applicable soft-lock override, before posting either side.
- **OD-22 / S35 journals:** Use dedicated due-from asset and due-to liability mappings for each entity. Pair a due-from debit with a due-to credit for the same transaction-currency amount; offset each within its own GL, using only eligible non-control offsets. Preserve approved accounting rates and functional amounts if conversion is required. Do not use intercompany posting to bypass cutover, recognize tax, transfer inventory or settle balances. Each approval requires recent authentication, an approver other than the preparer, and grants on both entities. Store immutable counterpart and journal references for elimination. A correction is a separately approved pair of linked compensating entries; do not edit originals.
- **OD-22 / S35 hierarchy and trade:** A parent link stays within one tenant; a child may have only one parent and cycles are prohibited. Link exact approved PO/SO revisions with matching net commercial consideration. Tax remains governed by the existing entity-specific determinations and reviews; this ruling sets no tax rate or treatment. S36 owns ownership percentages, translation and elimination.
- **S42 / release scope:** Proceed with the second release gate on the authorized, non-provider scope. S39 filing integration and S41 bank connectivity remain blocked until separate signed Owner change requests name their providers; list both as explicit exclusions in the S42 dossier until then. Do not claim provider readiness or change the manual filing and banking controls.

- **OD-17/18/22 / intercompany FX responsibility:** Attribute unrealized intercompany FX gains and losses to the department on the original posted offset in that entity, not the counterparty or an arbitrary default. Revalue by control account, currency and originating department; the day-one reversal mirrors that attribution. If OD-17 requires a department but an unclassified balance would generate an adjustment, block revaluation and require an evidenced intercompany correction and replacement rather than assigning a department silently. Normal entity eligibility and active-dimension rules continue to apply to new FX adjustments.

## 11. S36 group consolidation

Delegated rulings under the Product Owner's CFO and Senior System Engineer authorization; not an Owner signature or acceptance.

- **Control and acquisition basis:** Include the group parent's complete S35 descendant tree only where documented direct ownership exceeds 50%. Include 100% of controlled results in the group and multiply direct ownership down the tree to determine effective ownership. Measure NCI on the proportionate documented net-assets basis rather than fair value/full goodwill; attribute adjusted net assets and period results to outside interests and show the parent residual separately. Do not infer goodwill, acquisition gains, or ownership changes. Require evidenced acquisition elimination for investment and pre-control equity; do not use this workflow for fair-value acquisitions, changes of control, or equity-method investments.
- **Translation:** Present in the root entity's functional currency. Same-currency translation is one. Use evidenced rates at exact keys: month-end closing for assets/liabilities, each originating month’s average for P&L, and movement date historical for equity. Transfer consolidated earnings on fiscal close at their existing translated amounts. Round once per translated component to four decimals, midpoint away from zero; the residual is CTA in OCI/equity, never used to balance an unbalanced source TB.
- **Elimination and publication:** Eliminate verified reciprocal S35 balances only when both counterparties are inside the group and agree after translation. Do not net away mismatches, infer trade accounting from linked orders, or invent any tax or transfer pricing treatment. Store balanced, sourced entries in the consolidation reporting layer, separate from immutable member ledgers. Use aligned closed or locked entity periods; an independent, recently authenticated approver publishes a verified package. A source reopen makes affected packages stale; keep the previous package as evidence and publish a linked replacement.

## 12. S37 multi-book

Delegated rulings under the Product Owner's CFO and Senior System Engineer authorization; not an Owner signature or acceptance.

- **Book scope:** Retain the existing commercial ledger as the default book and add user-created adjustment-only books for fiscal corrections. Each adjustment book belongs to one tenant/legal entity, uses the entity chart of accounts and currency, and permits only balanced manual journals and linked manual reversals. Full parallel operational books, alternate charts, tax books, and separate subledgers are outside S37 and are not implied by this ruling.
- **Book periods and close:** Every adjustment book has independently controlled OPEN/CLOSED status for each entity financial period. The commercial period supplies calendar dates only: an open adjustment-book period can receive fiscal corrections after commercial close, without reopening the commercial period or changing its ledger or reports. Closing or reopening a book period never changes the commercial period or another book. Close blocks later postings atomically; both transitions require a reason, recent authentication and the existing independent approval permission.
- **Audit and correction:** Book identity is part of the immutable journal/request snapshot, idempotency payload and displayed audit record. Existing journals remain commercial-book records. Posted adjustment journals are immutable and corrected with linked reversals in the same book; tax and statutory treatment is not inferred.

## 13. S38 statutory control

- **Supplier bill withholding cutover:** If posting finds a different effective withholding version or amount than the approved bill, keep the invoice number and return that bill to pending approval with recalculated amounts. Audit the reason, previous and revised amounts and versions, and approval revision. Retain the original requester for four-eyes enforcement and post only after independent approval.

Delegated under the Product Owner's CFO and Senior System Engineer authorization; not an Owner or advisor signature.

- **Control accounts:** Protect GL accounts assigned to a tax-purpose mapping or used by a configured tax code against new standard manual journals in all books. A historical journal can still be corrected with its exact linked reversal. Tax activity belongs in the source workflows so the statutory register can trace it; S40 owns the separate bank restriction.
- **Configuration approval:** An unapproved proposal does not reserve a GL control account or apply a rate. Publish only after an independent checker with the entity's period-approval grant and recent authentication records a reason. Effective dates are inclusive and may not overlap another published version of the same entity/code. Preserve any previously posted version; internal approval is not OD-07 advisor attestation.
- **Version replacement:** Approval of a successor closes a previously open-ended version immediately before the successor's effective start. The decision records both version IDs and the boundary. It cannot backdate that boundary across postings that already use the old version. Tax is determined by invoice date, not the GL date or approval date; a linked credit reverses the original version and amounts. An unposted customer invoice whose quoted tax version has changed must be cancelled and recreated, not silently repriced.
- **Independent tax calendar:** A published tax period is an inclusive date range independent of commercial and adjustment-book periods. Lock and reopen take effect only on an independent, recently authenticated checker's reasoned decision. A locked period blocks tax-affecting postings by tax date. A linked correction to a locked period must use a date in the approved open period containing the entity's current local date; if none exists, block rather than guess another period or rewrite history. Existing integrations may still post ordinary transactions on dates outside configured tax periods; introducing a calendar does not close unconfigured dates.
- **Split customer credits:** Use the original pinned version and allocate from cumulative credited quantity, less the subtotal, taxable base and VAT actually posted on prior credits. The credit exhausting a line reverses its remaining subtotal and VAT; the credit exhausting the invoice reverses the remaining register base. Reserve a positive subtotal for any quantity remaining on a line. Full credit of an unpaid invoice clears the receivable without rewriting earlier credits.

## 14. S40 bank statement intake (OD-25)

- **Statement chain:** The first imported statement starts at the operator-entered bank opening balance. Each later statement must have a nondecreasing statement date and open at the previous statement's closing balance. Opening plus credits less debits must equal closing in the account currency. Reject duplicate statement references, payloads and normalized transactions; do not infer balances or rewrite existing statements.
- **Format control:** Finance configuration managers maintain the audited CSV profile for each bank account. Authorized importers may supply a one-time CSV layout; it does not update the bank profile. Statement intake alone does not post GL or settle AP. Live payment connectivity remains S41-gated.
- **Matching rules:** The first applicable rule in the latest approved revision wins. Configuration managers propose ordered revisions; an independent period approver with recent authentication records a decision and reason. Pending rules never affect matching. A suggestion does not itself post or settle anything.
- **Bank control accounts:** Standard manual journals cannot use bank operating or outbound clearing control accounts, including accounts assigned directly to a bank account. Bank activity must use the source workflows; a linked reversal of a historical manual journal remains available.
- **Charges and interest:** An approved matching rule classifies a line but does not authorize a journal. A separate proposal records the expense or revenue offset and applicable dimensions. A different finance period approver with recent authentication must authorize posting, using the statement line as the unique source. Use its value date for the accounting period and any approved accounting FX rate.
- **Closing balance:** A finance period approver can finalize only after every line is fully matched and the commercial operating ledger, in the statement currency as of the statement date, equals the closing balance. Require a dedicated bank GL account and a reason. The approval and statement lines are immutable; do not reopen or overwrite them. Any subsequent correction must be separate and linked.
