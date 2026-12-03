# S42 Cross-Feature — Agent UAT Run Record

**Run by:** Devin agent (NOT Product Owner acceptance). Date: 2026-12-03/04. Actors: Budi (maker), Siti (checker). Entities NUSA-JKT/SBY. This run was executed against the live demo environment already mutated by the S32–S40 agent runs, not a fresh workspace — a deviation from the script preamble.

## Results

| Step | Result | Evidence |
|---|---|---|
| 1. Cross-currency IC pair with approved accounting rate | PASS | USD currency activated; ACCOUNTING rate USD→IDR 15800 eff. 2026-12-01 drafted by Budi, self-approval 403 `four_eyes_violation` (OD-02/OD-18), approved by Siti. IC journal USD 1000 (pair request `7b5d34d2-da59-45aa-a016-293e64f38eed`): JKT JRN-2026-12-00037 Dr 1160 15,800,000 / Cr 5300; SBY JRN-2026-12-00003 mirror. Lines carry transactionCurrencyCode USD, exchangeRate 15800, transactionDebitAmount 1000 — full FX traceability. Maker self-approval 403. **Deviation:** December soft-locks from S36 consolidation prep had to be lifted first (documented operational action). |
| 2. FX revaluation + close | PARTIAL — close impossible in real time | Second rate 15900 eff. 2026-12-03 approved (maker-checker). Preview computed exactly IDR 100,000 unrealized gain. Correctly blocked until FX_UNREALIZED_GAIN/LOSS mappings configured and fiscal year 2027 opened for day-1 reversal (OD-18). Run posted JRN-2026-12-00038 (Dr 1160 / Cr 4920, 100,000, dated 2026-12-31) + auto-reversal JRN-2027-01-00001 dated 2027-01-01; replay idempotent (same run returned). December close attempt correctly BLOCKED: "Post the remaining dispatch accruals and schedule releases before closing the period." — the December recognition run is future-dated 2026-12-31 and cannot be approved in real time (same constraint as S33/S34). **Deviation: period close not executed; the blocking control itself is the evidence.** |
| 3. Consolidation publish | PASS (in S36 run) | Run `2335fa82-1ef7-4b91-8f93-bd32b5c241e5` prepared by Budi, maker publish blocked 409 `consolidation_self_approval`, published by Siti; staleness + linked replacement verified. See S36 agent-run record. |
| 4. Adjustment-book correction | PASS (in S37 run) | Fiscal correction JRN-2026-11-00067 in adjustment book `c9f2e1f4-…`; commercial TB unchanged; reversal JRN-2026-11-00068. See S37 record. |
| 5. Tax calendar publish/lock | PASS (in S38 run) | TP 2026-11/2026-12 published, locked, reopened with maker-checker at each transition; credit note blocked in locked period. See S38 record. |
| 6. Bank statement interest entry + freeze | PASS (in S40 run) | Statement UAT-STMT-R1 frozen at exact ledger balance 250.0000 via approved BANK_INTEREST rule, maker-checker entry JRN-2026-12-00036; frozen statement immutable. See S40 record. |
| 7. Desktop/mobile legibility | PARTIAL | Payments & Bank page screenshot at narrow viewport — legible, no horizontal clipping. Full desktop+390px matrix across all screens not captured in this run. |

## Observations for Owner

1. **Inconsistent future-dating policy**: FX revaluation run posts a period-end-dated journal (2026-12-31) while today is 2026-12-03, and its reversal in 2027 — but recognition-run approval refuses future-dated postings. Either both should be allowed before period end or neither; flag for ruling.
2. The time paradox is structural: period-end processes are dated at period end, so a complete real-time UAT of close is impossible inside the month. Recommend a clock-controlled test environment for Owner acceptance.
3. `/finance/fx-revaluation/preview` with a non-UUID `periodId` returns 500 instead of 400 — minor robustness defect.
4. Synthetic USD rates are not real market rates; no filing or production use implied.
