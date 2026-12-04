# S37 pass instructions — multi-book accounting

Agent rehearsal: PASS core — `../UAT-AGENT-RUN/S37-RESULT.md`. Script: `../S37/UAT.md`.

## Inspect
1. Adjustment book `c9f2e1f4-32e4-46a7-9266-83e05a9c5b65` with auto-created OPEN periods despite commercial close.
2. Fiscal correction JRN-2026-11-00067 posted in adjustment book only; commercial trial balance unchanged before/after (verified twice).
3. Book period close blocked new adjustments (409); reopen retained audit reasons; reversal JRN-2026-11-00068.

## Re-verify
- Try a manual journal request against the adjustment book as Budi, approve as Siti, export commercial TB and confirm absence.

## Not covered
- No-grant user denial; mobile viewport.

## Sign-off
PASS / FAIL / CONDITIONAL: ______  Signature: ______________  Date: ______
