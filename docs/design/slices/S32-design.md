# S32 — Standard costing and landed cost

Status: **IMPLEMENTED, VERIFICATION IN PROGRESS**. Verification tier: **T1 Financial Critical**, followed by the Stage 4 boundary gate.

## Standard cost

- Standard cost is a measurement technique for eligible stocked items. It must approximate actual cost. Keep the functional-currency actual basis, standard-cost version, and resulting variance linked to the same source.
- Finance prepares an effective-dated version per item and legal entity with the calculation basis and supporting evidence. A different authorized actor approves before use. Approved versions are immutable. Each version becomes effective on its approved date and is superseded by the next version. Approval occurs on or after the effective date. A posting must use the latest approved version, which must be effective on the posting date.
- At valued receipt, record standard inventory, actual receipt clearing, and the difference on the appropriate purchase-price variance account. Reconcile the three amounts to the receipt. At an approved change of standard, value only the remaining stock and in-transit quantity at the difference between versions. Post the version transition, valuation and journal together in an open period. Prevent backdated changes from altering posted history.
- Period close requires a documented review of variances and approval of any correction. Evidence distinguishes a variance in purchase price, a standard version change and a later vendor invoice or landed-cost charge.
- Establish the standard over positive quantities, at the same base UoM and legal-entity functional currency as the pool. The item method lock remains in force. Stock movements without acquisition consideration are carried at the approved standard with the difference recorded to the variance account.

## Landed cost

- Eligible vendor charges must relate directly to bringing the stock to its present location and condition. Freight and handling are included when the source supports them. Ordinary selling costs, avoidable abnormal charges, duplication of amounts already included in receipt cost, and unsupported inputs are excluded. Tax-code treatment is determined by the existing tax process and advisor review.
- Use a separate controlled allocation tied to an eligible posted non-PO expense bill. Record the original charge, receipt lines, basis (comparable base quantity, functional receipt value, or verified weight in kilograms), allocations, source documents, reviewer and GL links. Reject a zero allocation basis and source reuse. Keep one basis per charge and allocate rounding residual deterministically to preserve the exact functional-currency amount.
- Inventory assigns the evidenced still-held portion to stock and the portion on the move to Inventory In Transit. Amounts attributable to stock already issued follow the designated expense account. For standard-cost items, route actual-cost differences through the approved variance treatment and reconcile them against the fixed standard.
- AP owns the payable source, Inventory owns layer and pool valuation, and General Ledger owns the balanced journal. Require independent approval and atomically post the allocation, valuation, journal, and audit evidence. Corrections use linked compensating postings under the same independent approval rule. Moving-average stock uses the approved pool coverage rule. Where an open transfer lacks receipt-layer proof, complete receipt of the transfer before allocating the source charge.

## Verification outline

Verify exact allocations across eligible stock, transit, and issued quantities. Cover zero or missing bases, source replay, competing approvals, concurrent stock changes, and functional-currency conversions. Test closed periods, negative corrections, and valuation floors. Verify tenant and entity isolation, historical report tie-out, variance review at close, and upgrade and rollback. Complete the full Stage 4 tests in sequence.
