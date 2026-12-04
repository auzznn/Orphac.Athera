# Agent rehearsal vs Owner acceptance — who did what, what remains

| Dimension | Agent rehearsal (2026-12-03/04) | Owner acceptance (you) |
|---|---|---|
| Authority | None. Cannot accept, cannot sign, cannot change business policy | Sole acceptance authority. Your signature = slice accepted |
| Environment | Live demo DB `athera_dev`, cumulative mutated state | Same environment, or you may demand a fresh reseed/clock-controlled rig |
| Actors | Budi+Siti, both with ALL 34 permissions granted via direct SQL (bypassed grant audit) | You choose realistic role sets; can test genuine permission denials with least-privilege users |
| Method | Mix of real UI interactions and same-session API calls (CSRF-correct). Negative controls mostly real | You can repeat any step purely through the UI at your own pace |
| Time | Single real-time session → period-end close impossible; documented as deviation | Same constraint unless you approve a clock-controllable test rig |
| Depth | Every script step attempted; controls probed (self-approval, frozen mutation, locked periods, duplicates, isolation) | Sampling is your prerogative — but only you can decide a deviation is acceptable |

## What the agent verified that you can INSPECT rather than rebuild
Journal numbers are real rows in `athera_dev` — open them in Finance → Journals and compare against the evidence files.

| Slice | Inspectable artifacts |
|---|---|
| S32 | JRN-2026-12-00001/00012 (FIFO/revaluation), landed cost split 50k/30k/20k, close-checklist variance review PENDING→DONE→reopened |
| S33 | JRN-2026-11-00051 (dep), impairment respread 400k/month, disposal loss 4.2M JRN-2026-12-00025 + reversal, control-account block 409 |
| S34 | Recognition runs Nov (490k incl. 190k demo shipment explained), clearing journals, deferral 300k + Nov release 100k |
| S35 | Atomic IC pair both sides, rollback, soft-lock enforcement |
| S36 | Published consolidation `2335fa82-…`, elimination exactness (2.5M IC, 100M investment), staleness after reopen |
| S37 | Adjustment-book-only correction JRN-2026-11-00067/00068, commercial TB unchanged |
| S38 | Tax period lock→credit-note 409, reopen→posted, registers exact decimals, CSV export |
| S40 | Frozen statement at exact 250.0000, duplicate/chain/arithmetic rejections, control-account blocks |
| S42 | USD IC pair with rate 15800 traceability, revaluation exactly 100,000 with day-1 reversal JRN-2027-01-00001 |

## What ONLY you can do
1. **Sign** — no artifact in this repo is valid acceptance without it.
2. **Rule on the open policy questions** (OWNER-DECISIONS.md): tax-lock bypass via manual journals, future-dating inconsistency, time-paradox handling.
3. **Decide defect disposition** — the CSRF fix is committed locally but the affected integration tests were not re-run; you may require full suite green before accepting S32/S25/S26-dependent flows.
4. **Accept or reject deviations** — e.g. November-dated consolidation instead of December, prepare-only depreciation probe, absent FX-member translation testing.
5. **Decide environment** — cumulative demo state vs fresh reseed vs clock-controlled rig.

## Suggested effort
| Path | Time per slice | Strength |
|---|---|---|
| Inspect artifacts + spot-check one flow | 15–30 min | Medium — relies on agent evidence being truthful |
| Rebuild one fresh flow per slice + inspect the rest | 45–90 min | High |
| Full re-execution in fresh reseeded env | half day+ | Maximum |
