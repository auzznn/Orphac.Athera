# Owner decisions required before/during sign-off

These emerged from the agent rehearsal. None are agent-resolvable.

## D1. Manual journals bypass tax-period locks
Fact: journal lines can carry taxCodeId; a manual journal dated in a LOCKED tax period posts successfully (JRN-2026-12-00033). Lock enforcement exists only in supplier bills, returns, customer invoices, credit notes.
Options: (a) block tax codes on manual journals entirely; (b) enforce tax-period lock on manual journals too; (c) accept as designed (manual journals are trusted adjustments).
Your ruling: ______________  Date: ______

## D2. Future-dating inconsistency
Fact: FX revaluation run posts a period-end-dated journal mid-month (JRN-2026-12-00038 dated 2026-12-31, run on 2026-12-03) including a 2027 reversal; recognition-run approval refuses future-dated postings.
Options: (a) allow period-end dating for all system period-end runs; (b) forbid all before period end (makes real-time close UAT impossible); (c) keep as-is with documented rationale.
Your ruling: ______________  Date: ______

## D3. Time paradox handling for acceptance
Fact: period-end close cannot execute inside the month in real time. The rehearsal verified close-blocking controls instead of an executed close.
Options: (a) accept control evidence; (b) require a clock-controllable test environment before signing close-dependent slices (S33/S34/S36/S42 step 2); (c) accept now, re-verify close at real month-end 2026-12-31.
Your ruling: ______________  Date: ______

## D4. CSRF defect disposition
Fact: inventoryOps.ts/recurringAllocations.ts CSRF fix committed locally; `dotnet test` integration suite not re-run after fix (typecheck clean).
Options: (a) require full green suite before signing S32; (b) accept typecheck + manual UI verification evidence.
Your ruling: ______________  Date: ______

## D5. November-dated consolidation / missing FX translation coverage
Fact: S36 acceptance evidence is November-dated; no foreign-currency member exists in the demo tenant so translation/OCI is untested.
Options: (a) accept IDR-only coverage, defer FX translation to a dedicated test; (b) require FX-member fixture before signing S36.
Your ruling: ______________  Date: ______
