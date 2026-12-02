# S34 Revenue and expense recognition

S34 applies OD-21 and completes Stage 5 after the full verification gate. Billing owns customer invoices and trade receivables. Fulfillment owns dispatch evidence. Accounts Payable owns supplier bills. Recognition owns schedules and allocations. The General Ledger owns journal entries and period enforcement.

## Goods dispatched before billing

Use the frozen sales order quantity conversion and price linked to the actual dispatch. At month-end, accrue the unbilled net selling amount to unbilled receivables and sales revenue. Keep the tax calculation and trade receivable in Billing. Invoices posted in the same month before the run satisfy recognition for the corresponding quantity. Later invoices clear the matching accrual in the posting transaction, including partial quantities and final rounding. Keep the invoice and accrual links. An earlier close needs evidence for goods billed late even if the later invoice has already posted. Any catch-up clearing uses the invoice period. A subsequent invoice-currency change is attributed to FX. Revalue open foreign unbilled balances under OD-18 using approved rates.

## Time-based arrangements

Finance records a schedule against the net posting for an evidenced advance-billed service or prepaid expense. The source is an eligible, posted revenue or expense journal line, including an eligible supplier expense bill. The service schedule uses the posted commercial journal for an advance-billed service. The existing goods invoice entry flow continues to require a shipment. Each line funds one arrangement. Keep the amount in the functional currency and retain the source's department and other dimensions. Initial approval posts from revenue or expense into the mapped deferred revenue or prepaid expense account in the source month. Each month, release the increase in cumulative earned or incurred value using inclusive service days. Round cumulative amounts to currency precision so the last release clears the balance. Retain the start, end, source and evidence. A schedule can be corrected through a linked reversal after compensating any subsequent releases.

## Approval and close

Finance prepares arrangements and period runs. A different authorized user posts with recent authentication. Approval rechecks the prepared snapshot under transaction locks. Entries retain scoped IDs and journal references. Billing clearing is part of its existing authorized posting. PostgreSQL owns forced tenant scope, immutable movement history and unique claims. Scoped API grants and database foreign keys protect entity boundaries. Source corrections pass through the linked recognition records. The close checklist shows pending recognition whenever a run or correction is still due. Historical S21 acknowledgements are retained as audit evidence.

## Verification and continuation

Use a disposable PostgreSQL instance for dispatch accrual, invoice clearing, timing and rounding, replay, role checks, RLS, migration round trip, and ledger reconciliation. Run full .NET and Chromium gates for Stage 5. Product Owner acceptance is pending.
