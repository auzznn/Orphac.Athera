# S40 pass instructions — bank controls

Agent rehearsal: PASS — `../UAT-AGENT-RUN/S40-RESULT.md`. Script: `../S40/UAT.md`.

## Inspect
1. UAT-BA-2 statement UAT-STMT-R1 frozen at exact ledger 250.0000; further mutation → 409 "reconciled statement cannot be changed"; double-finalize idempotent.
2. Import rejections all live: duplicate reference, exact duplicate line, wrong opening balance, arithmetic inconsistency.
3. Rules: draft classifies nothing; maker self-decide 409; first-match-wins BANK_CHARGE.
4. Entry maker-checker: reject then approve; journal JRN-2026-12-00035 balanced; no replay journal.
5. Manual journal on 1115/1125 → control_account_manual_posting_blocked.
6. Payment file simulation: instructions generated, payment still draft, no journal/AP effect.

## Known gaps
- Ledger/closing mismatch branch unreachable without opening-balance postings — structurally self-consistent; decide if code-inspection suffices.
- Replay error message imprecise (cosmetic).
- Demo-seed BCA statements inconsistent (predates run).

## Sign-off
PASS / FAIL / CONDITIONAL: ______  Signature: ______________  Date: ______
