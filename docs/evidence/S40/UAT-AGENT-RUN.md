# S40 Bank Controls — Agent UAT Run Record

**Run by:** Devin agent (NOT Product Owner acceptance). Date: 2026-12-03/04. Actors: Budi (maker), Siti (checker). Entity NUSA-JKT.

## Setup
Dedicated GL pair + bank accounts created live: 1115/1125 UAT-BA-1 `691d3f45-4cba-4475-a8d1-7ce10f3b05b2`; 1116/1126 UAT-BA-2 `c5b6f092-3770-4643-8edc-41e446e67903`. (Existing BCA account's demo statement chain is polluted/inconsistent, so dedicated accounts per script.)

## Results

| Step | Result | Evidence |
|---|---|---|
| 1. Save CSV mapping + import | PASS | csv-profile PUT 200. UAT-STMT-1 (open 1000, close 950, DEBIT 100 + CREDIT 50) → 201 `aeb5bac0-34e9-4508-a9ac-83a2ca9040b4`. |
| 1a. Reimport same payload | PASS (blocked) | 409 "statement reference 'UAT-STMT-1' was already imported". |
| 1b. Exact duplicate line in different payload | PASS (blocked) | 409 `duplicate_bank_statement_line` "reference 'UAT-BK-1' … cannot be re-imported to settle twice". |
| 1c. Wrong opening balance on later statement | PASS (blocked) | 409 "Append statements in date order with an opening balance equal to the previous closing balance." |
| 1d. Arithmetic validation | PASS (blocked) | open 250 − debit 100 ≠ close 999 → 400 "opening balance plus credits less debits must equal closing balance". |
| 2. Ordered rules, first-match-wins | PASS | Draft ruleset: line unclassified (action null). Maker self-decide 409. Siti approved → UAT-BK-1 classifies BANK_CHARGE (first rule 'monthly fee' beats second 'fee'). CREDIT interest line unclassified until a CREDIT rule approved on BA3. |
| 3. Charge proposal maker-checker | PASS | Proposal PENDING, no journal while pending. Maker self-approve 409. First proposal REJECTED by Siti. Second approved → JRN-2026-12-00035 balanced Dr 5300 100 / Cr 1115 100. Replay decision 409 — no second journal. Line → MATCHED. Interest entry on BA3 → JRN-2026-12-00036 Dr 1116 250 / Cr 4100 250. |
| 4. Finalize gates | PASS (partial, see deviation) | Unresolved-line finalize → 409 `bank_statement_lines_unresolved`. After all lines matched and GL 1116 = 250 = closing → finalize 200, ledgerBalance "250.0000", frozen. Double-finalize idempotent (returns existing close). Further change to frozen line → 409 "A reconciled statement cannot be changed." |
| 5. Manual journal on operating/clearing control | PASS (blocked) | Both → 409 `control_account_manual_posting_blocked` ("subledger control account"). |
| 5b. Simulated payment file no side effects | PASS | PAY-DRF-2026-00001 `/simulate-file` 200 returns instructions preview; payment stays draft — paymentNumber null, releaseJournalId null before and after; no AP/journal change. |
| 6. Access + layout | PARTIAL | Unauthenticated API probe → 401. Payments page renders legibly at narrow viewport (screenshot taken); clearing proof badge visible. Hendra-role denial not re-probed here (covered in earlier slices). |

## Deviations / observations

1. **Independent ledger/closing mismatch not reproducible in this environment**: matching always posts exact line amounts into a control account that manual journals cannot touch, so after lines resolve, ledger necessarily equals the internally-consistent statement closing. Mismatch branch exists in code (`bank_statement_closing_balance_mismatch`); exercising it needs opening-balance postings or payment releases on the operating account. The unresolved-line alternative required by the script was verified.
2. **Duplicate detection is exact-line based**: re-importing the same bank reference with a DIFFERENT amount succeeds (imported as a distinct transaction — UAT-STMT-2 line UAT-BK-1 amount 50 vs original 100). Consistent with "an existing transaction" being the identical line; hygiene note: two lines can share one bank reference.
3. Replay error text for a decided entry is the generic "Only a different user can decide a pending entry" — outcome correct, message imprecise.
4. Demo-seed BCA statement chain is internally inconsistent (overlapping dates, opening≠prior closing) — predates this run.
