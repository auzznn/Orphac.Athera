# S42 pass instructions — cross-feature release readiness

Agent rehearsal: PASS core — `../UAT-AGENT-RUN/S42-RESULT.md`. Script: `../S42/uat-script.md`.

This slice replays the whole chain. Steps 3–6 evidence lives in the S36/S37/S38/S40 runs.

## Inspect
1. USD IC pair with rate traceability (transactionCurrencyCode USD, exchangeRate 15800, amount 1000) — JRN-2026-12-00037 + SBY mirror; rate approval four-eyes enforced.
2. FX revaluation: exactly IDR 100,000 gain (1000 USD × 100 rate move) JRN-2026-12-00038 with correct unrealized mapping + next-period blockers; auto-reversal JRN-2027-01-00001; idempotent replay.
3. December close attempt correctly blocked by pending recognition accruals — the blocking control IS the evidence.

## Decide before signing
- D2 future-dating inconsistency, D3 time paradox. Step 2 close was NOT executed (impossible in real time).
- Step 7 desktop/390px matrix only partially captured.

## Re-verify
- Preview FX revaluation for any open period; confirm blockers listed are truthful.

## Sign-off
PASS / FAIL / CONDITIONAL: ______  Signature: ______________  Date: ______
