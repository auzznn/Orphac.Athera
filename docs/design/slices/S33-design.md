# S33 Fixed assets

S33 begins Stage 5 and uses the financial-critical verification tier. The Stage 4 gate passed at S32.

## Accounting policy

OD-20 governs the commercial book. The IDR default capitalizes a functional acquisition cost of Rp 5,000,000 or more when the useful life exceeds 12 months. An entity may record effective-dated policy versions. A non-IDR entity supplies its own functional-currency threshold. Depreciation is straight-line with zero residual from the ready-for-use month. After impairment, depreciate the lower carrying value over the remaining life. Commercial posting follows OD-20. The additional methods listed in the roadmap require a policy decision before use in the commercial book.

Register eligible posted debit lines from manual journals or supported non-PO expense bills. A line can fund one asset. Preserve the original document and use its posted functional value. Fixed asset and landed-cost approval share a source lock so the same bill charge cannot be booked by both subledgers. The capitalization journal moves that amount into the class's asset control account. The source journal must be posted by the capitalization date. The asset goes into the register only when an independent approver posts it.

For disposal, stop monthly depreciation after the preceding month. The operator records proceeds supported by evidence and the system debits the configured disposal clearing account. Collection uses normal cash or receivables processes. Balance the journal by releasing gross cost and accumulated charges and recognizing the gain or loss. A write-down can only decrease carrying value. Keep posted transactions and corrections linked.

Fiscal schedule rows capture externally supplied group, annual rate, amount and evidence for review. Treat rows as unreviewed and exclude them from every commercial posting path.

## Ownership and controls

Fixed Assets owns policy versions, classes, the register, depreciation and adjustment requests, asset movements and fiscal schedules in the fixed-assets schema. Accounts Payable and General Ledger own source records. General Ledger owns immutable journals and their balances. Use the existing scoped transaction, posting kernel and audit trail. GL blocks general posting to fixed asset control accounts and blocks standalone reversals of captured sources.

Prepare and approve through Finance. Finance configuration manages policy and asset classes. Finance journal posting prepares requests. Finance journal approval and recent authentication are required for the independent decision. Approval rechecks the asset timeline and the prepared amounts. Monthly runs post on period end, process eligible assets in sequence and never skip prior due months. Period close checks for missing depreciation. A retry returns the committed action without issuing another journal. The tenant scope, entity checks, database foreign keys, forced RLS, append-only movement records and unique source claims protect the transaction boundaries.

## Verification

Check source reclassification, independent approval, scoped reads and writes, concurrent replay, balance conservation, monthly rounding, impairment, disposal, correction and period close on PostgreSQL. Verify migration round trip on empty storage and retain posted records across supported upgrades. Check the Finance screens in Chromium. Update the handover with the evidence before starting S34.

## Continuation

The [S33 handover](../../handover/S33-CONTINUATION-HANDOVER.md) records the verified state and the scope of S34. Use the [acceptance walkthrough](../../evidence/S33/UAT.md) to review journal and register outcomes with synthetic data.
