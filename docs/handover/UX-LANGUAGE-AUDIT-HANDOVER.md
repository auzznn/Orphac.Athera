# Client-facing language audit handover

The audit examined the local Athera checkout at `cfcbdca`. This handover was prepared against `cc7b0fa` on main. The audit checkout contained 24 Next.js pages and an ASP.NET Core API backed by PostgreSQL. Main also contains later work, including Stage 4 and Stage 5. Those additions require a fresh inventory before anyone can claim repository-wide coverage.

## Where to resume

The working copy at `/workspace/Orphac.Athera`, branch `work`, held the draft application edits, tests and proposed glossary when this handover was written. The handover branch publishes documentation only. A fresh clone of the branch provides the findings and verification record. Recover the original working copy to inspect the implementation. Start with `git status --short` to include untracked files and `git diff` for tracked edits. Review generated screenshots separately before staging anything.

## Findings and draft dispositions

| Surface | Finding and local disposition |
| --- | --- |
| Shared language and accessibility | Revised Indonesian and English labels, field help, dialogs, feedback and accessible names. Added six missing English finance validation messages and a localized missing-page view. Conditional states still need paired review in both languages. |
| Account, organization and access | Distinguished membership, entity access, invitation and identity verification. Added display names for 34 defined permissions and eight role templates. Existing permission codes remain the values used for authorization. |
| Approval and audit history | Reworded independent approval requirements and mapped 47 audit event labels. Historical free-text narratives retain their recorded meaning. Review legacy and unfamiliar events with representative records. |
| Operations and accounting | Distinguished physical receipt from valued stock acceptance, a supplier bill from a customer invoice, and a payment proposal from release and bank reconciliation. Some state labels still depend on a generic fallback. |
| Documents and integration failures | Draft API and display changes give the client an actionable failure message while retaining stored diagnostics for investigation. Verify retry, denial and eventual delivery separately. |
| Reports and exports | Preserve document references, currency codes, account numbers, exact amounts and contract-defined CSV headers used in reconciliation. English PDF output remains an open localization decision. |
| Regression prevention | Draft standard in `docs/governance/client-language.md`, repository guidance and product-copy tests cover terminology, locale parity and implementation leakage. The latest test edit has a type error. |

## Decisions to carry forward

Use **organization / organisasi** for membership, **legal entity / entitas hukum** for the company whose books and permissions apply, and **workspace / ruang kerja** for the place a person works with that entity. Keep **submitted**, **approved** and **posted** distinct. Identify who must approve independently. Explain permanent locks before confirmation. Describe a retry as queuing another attempt and a simulated payment instruction as a simulation.

Preserve NPWP, PPN, PPh and Faktur Pajak where users identify Indonesian tax registrations, taxes or documents. Preserve SHA-256 when a user verifies evidence, and debit, credit and functional currency where an accountant reconciles balances. Keep unfamiliar match reasons available when they carry a material business fact. Finance and localization reviewers should decide how to express those facts in both languages.

## Acceptance work

1. Compare the audited source tree with the intended release revision. Inventory added modules, API messages, permissions, reports and exports. Reconcile the local edits individually against current behavior.
2. Resolve the typecheck and finance test failures, then complete the browser and integration runs. The [verification record](UX-LANGUAGE-AUDIT-VERIFICATION.md) identifies the affected paths and coverage gaps.
3. Record a disposition for each newly discovered or conditional surface. Have finance, access administration and bilingual reviewers resolve ambiguous terms, export language and legacy fallbacks. Release sign-off remains open.
