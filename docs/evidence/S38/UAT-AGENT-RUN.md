# S38 Tax Periods and Registers — Agent UAT Run Record

**Run by:** Devin agent (NOT Product Owner acceptance). Date: 2026-12-03. Actors: Budi (maker), Siti (checker).
**Environment:** local dev, NUSA-JKT entity.

## Results

| Step | Result | Evidence |
|---|---|---|
| 1. Tax period propose + maker-checker publish | PASS | TP 2026-11 `b76d4720-f593-4dd4-a39f-2cf3f3d8112f` proposed by Budi (201). Maker self-decide blocked (403). Siti approved v1 → OPEN. TP 2026-12 `8fef46e7-c7ce-4cc7-be64-6978650e1523` same flow → OPEN. |
| 2. Lock with reason (maker-checker) | PASS | Nov: Budi requested LOCKED v3, Siti approved v3 → LOCKED. Dec: same flow v3 → LOCKED. |
| 3. Tax-affecting posting blocked in locked period even though commercial Dec OPEN | PASS | Credit note create against INV-2026-00002 dated 2026-12-02 → **409 `tax_period_locked`**: "The transaction date is in a locked tax period." (BillingAndReceivablesCoordinator enforcement.) |
| 4. Reopen flow (request OPEN + approve) | PASS | Budi requested OPEN v5 with reason; Siti approved → OPEN. |
| 5. Correction posts in reopened open period | PASS | Same credit note retried → 201 POSTED as CN-2026-00001, tax evidence FP-CN-UAT-01. |
| 6. PPN input register | PASS | 7 rows Nov–Dec. Samples: BILL-2026-00005 PPN-IN-11 605000.0000 SUPPLIED; SCN-2026-00001 −16500.0000 (negative credit) SUPPLIED. |
| 7. PPN output register | PASS | 6 rows. CN-2026-00001 −10450.00 negative output for credit note; INV-2026-00001 20900.00; INV-2026-00002 33000.00. Exact decimals. |
| 8. PPh withholding register | PASS | 1 row: BILL-2026-00005 PPH23-SVC-2 110000.0000, evidence REQUIRED_MISSING (correctly flags missing evidence, no filing claim). |
| 9. CSV export | PASS | 200 text/csv, header + 6 data rows for PPN_OUTPUT, exact decimal rendering, quoted fields. |
| 10. Pagination | PASS | page=2&pageSize=3 → 3 items, totalCount 7. page=0 → 400 `tax_register_invalid_page`. |
| 11. Cross-entity isolation | PASS | SBY: PPN_OUTPUT 0 rows, tax-periods list empty. |

## Deviations / observations

1. **Manual journal with taxCodeId NOT tax-period-blocked** — probe JRN-2026-12-00033 (journal line carrying PPN-OUT-11 taxCodeId, dated in locked December) posted successfully. Enforcement exists in SupplierBillCoordinator, SupplierReturnCoordinator, BillingAndReceivablesCoordinator (invoice/credit-note paths) only. Whether manual journal lines should carry tax codes at all, or be blocked by tax period lock, is a design question — **flagged for Owner decision**. The manual probe journal remains posted in the demo DB.
2. Proposal response already carries RequestedStatus=Open — decide acts directly on the initial open request (no separate request call needed for first publish). Matches implementation.
3. No filing-completed claims made anywhere; register correctly reports evidence REQUIRED_MISSING.
