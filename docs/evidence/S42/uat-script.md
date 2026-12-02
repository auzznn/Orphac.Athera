# S42 — Owner cross-feature UAT (unsigned)

Run only in a fresh, synthetic-data environment. Assign two distinct authorized users as maker and checker. Record the tenant, both entity codes, currency and rate evidence, period codes, actors, times, document IDs, journals and audit event references. Stop on any failed control; do not override it to complete this script.

| Step | Action | Acceptance evidence |
|---|---|---|
| 1 | In Finance → Intercompany, make a cross-currency journal pair using the approved accounting rate; have the independent checker approve with step-up. | Both ledger postings appear, the two sides share the pair ID, debit and credit agree in each entity, and the transaction currency and rate are traceable. Reject self-approval. |
| 2 | Review both commercial close checklists; run any required period-end FX revaluation, reconcile controls, then close both periods in order. | Before closing, the package is blocked. Both commercial periods show closed and control balances agree afterward. |
| 3 | In Finance → Consolidation, prepare the package using the documented ownership and acquisition evidence. Have the independent checker review and publish after step-up. | Record run ID, close cycles, both actors, linked pair elimination and balanced group trial balance. The maker cannot publish their own run. |
| 4 | In Finance → Accounting Books, submit a balanced correction against an open adjustment-book period for the closed month; have the checker approve. | Record journal and book IDs. Commercial trial balance and published consolidation are unchanged; only the adjustment register contains the correction. |
| 5 | In Finance → Fiscal Periods & Tax, publish the synthetic calendar and request its lock; have the checker decide each request. | Calendar shows locked and audit records both actors. Tax and commercial calendars remain independent; do not file anything. |
| 6 | In the next open commercial period, import a statement against a dedicated bank GL account. Using an independently approved matching rule, propose an interest entry and have the checker approve. Then reconcile to the exact statement closing balance and freeze. | Record statement, rule revision, entry and journal IDs. Every line is fully matched; the posted ledger and statement balances tie exactly. The reconciled record and statement lines cannot be edited. |
| 7 | Review the package, period and Payments screens at desktop and 390px. | Labels, amounts and the final states remain legible without horizontal page clipping. Preserve screenshots without live data. |

The Owner records pass/fail and exceptions against each step and signs separately. This script is not authorization to use production data, connect providers or deploy.
