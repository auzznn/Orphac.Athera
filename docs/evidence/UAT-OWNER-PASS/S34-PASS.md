# S34 pass instructions — revenue/expense recognition

Agent rehearsal: PASS core — `../UAT-AGENT-RUN/S34-RESULT.md`. Script: `../S34/UAT.md`.

## Inspect
1. November close checklist: recognition blocker was PENDING; legacy manual acknowledgement correctly rejected (409).
2. Nov recognition run 490k = 300k UAT units + 190k demo shipment (aggregation correct, explained in evidence).
3. December invoice for 1 unit produced separate clearing journal; idempotent re-post verified.
4. Deferred revenue: 300k deferred, Nov release exactly 100k; December run planned exactly 200k but unapprovable (future-dated — time paradox).
5. Negatives: source reuse blocked; reversal-with-dependents blocked; prepaid reversal correct.

## Re-verify
- Try posting a recognition run for an open period yourself; confirm the blocker clears and checklist flips DONE.

## Deviations
- December release verified as planned amount only (approval impossible in real time) → decision D3.

## Sign-off
PASS / FAIL / CONDITIONAL: ______  Signature: ______________  Date: ______
