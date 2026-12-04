# S38 pass instructions — tax periods and registers

Agent rehearsal: PASS — `../UAT-AGENT-RUN/S38-RESULT.md`. Script: `../S38/UAT.md`.

## Inspect
1. Finance → tax periods: 2026-11 LOCKED, 2026-12 OPEN — both transitions maker-checker with reasons.
2. Credit note in locked December → 409 tax_period_locked; after reopen, CN-2026-00001 posted.
3. Registers: PPN input 7 rows exact decimals incl. negative credit −16,500; PPN output 6 rows incl. CN −10,450; PPh row with evidence REQUIRED_MISSING (no filing claims anywhere).
4. CSV export header+rows exact; page=0 rejected 400.
5. Cross-entity: SBY register empty.

## Policy question BEFORE signing — D1
Manual journal lines with tax codes post through locked periods (JRN-2026-12-00033). Decide: block, enforce, or accept.

## Re-verify
- Lock 2026-12 again as Siti, attempt a credit note dated December as Budi, reopen. ~5 minutes.

## Sign-off
PASS / FAIL / CONDITIONAL: ______  Signature: ______________  Date: ______
