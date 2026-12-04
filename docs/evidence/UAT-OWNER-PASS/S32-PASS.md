# S32 pass instructions — inventory costing (FIFO / standard / landed cost)

Agent rehearsal: PASS — `../UAT-AGENT-RUN/S32-RESULT.md`. Script: `../S32/UAT.md`.

## Inspect (fast path)
1. Catalog → item UAT-FIFO: ledger shows receipt 100@50k, issue 60, dispatch 10 (500k), receipt back at exact dispatch value.
2. Item UAT-STD: revaluation JRN-2026-12-00012 Dr Inventory 25k + Dr In-Transit 15k / Cr PPV 40k; transfer receipt carried exactly 165k.
3. Inventory → Landed cost: allocation split on-hand 50k / in-transit 30k / expense 20k / variance 0; correction restored pool to exactly 400k.
4. Reports → close checklist December: variance review shows DONE then reverted PENDING after new variance.

## Re-verify (strong path, ~20 min)
- Create one FIFO item, PO/receive/accept, dispatch a transfer through the Inventory UI and confirm Dispatch now succeeds (this exercises the CSRF fix).
- Try approving your own standard-cost version → must be rejected; approve as Siti.

## Known defects/decisions
- CSRF fix committed but integration suite not re-run → decision D4.
- Receive panels print a text error on 403 recent-auth instead of opening the step-up dialog (UX defect, non-blocking).
- Same-day standard-cost reprice impossible by design (effective date must exceed posting dates; approval can't precede effective date).

## Sign-off
PASS / FAIL / CONDITIONAL: ______  Signature: ______________  Date: ______
