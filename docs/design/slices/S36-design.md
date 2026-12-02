# S36 — Consolidation and elimination

## Controls and ownership

The consolidation reporting layer reads, but never posts to, General Ledger. The selected legal entity roots the group; membership is the complete S35 descendant tree. Resolve the actor's permission independently in all members, never consolidate just the visible subset. Each month closes on immutable entity source periods with the same Gregorian boundaries. A group-close package snapshots the input policy, entity TB contributions, adjustments, and statements. A maker prepares; a separate recently authenticated approver verifies the unchanged basis and publishes into the consolidation-only layer. Corrections are replacement packages linked to the superseded package, not entity entries or edits. Keep the prior package available as evidence; do not present it as current after source reopen.

## Accounting

Use full consolidation for controlled subsidiaries, including 100% of their post-control results; multiply ownership down the hierarchy and present the outside interests separately. The supported acquisition basis is documented proportionate net assets, not a default fair-value NCI election. Acquisition equity/investment cancellation uses separately evidenced consolidation entries; reject incomplete acquisition evidence instead of inferring goodwill or an acquisition gain. Changes of control, fair-value acquisition accounting, and equity-method associates require a separately approved workflow.

Use the group parent's functional currency. Closing rates apply to asset/liability closing balances; month-specific average rates apply to non-closing P&L; dated historical rates apply to equity movements. Fiscal-year closing transfers carry the translated earnings being closed, not the December closing exchange rate. Use exact supplied rates with evidence and do not substitute the latest spot rate for a missing rate. Round translated components once at four decimals (midpoint away from zero) and report the difference as CTA within OCI/equity. Group source and adjustment contributions must independently reconcile; CTA must not plug a source TB imbalance.

Use the S35 pair IDs and both posted journal references to test reciprocal amounts before eliminating. Only matched balances are eligible; external-to-group affiliates are not eliminated. Store balanced group adjustments with source references and expose their contribution separately from member TBs. Do not infer eliminated revenue/expense from an order link or invent tax, unrealized inventory profit, or transfer pricing.

## Surface and verification

Expose a group/month workspace for preparation, review, and published consolidated TB, balance sheet and P&L, showing source contribution, adjustment, CTA and owners/NCI. History must be addressable without a fixed register cutoff. Consolidation tables use composite tenant keys, transaction-local tenant RLS with forced owner controls, and an insert-only runtime path except the guarded approval transition. Approvals use the existing recent-auth flow. Verify independent reconciliation, missing/hostile selectors, ownership chains, multiple historical/average rates, rounding and CTA, reciprocal mismatches, grant leakage, replay, immutability, migration round-trip, and UI prepare/approve/report.
