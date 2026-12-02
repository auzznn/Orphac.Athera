# S36 — Product Owner UAT

Use a disposable tenant with a group parent and a controlled subsidiary. Use separate maker and approver identities; grant setup rights to the maker and period approval rights to the approver in both members. A reader needs finance read in both members. Do not use production data.

1. Use closed, aligned entity periods and obtain both entity TBs. Include a posted S35 reciprocal balance, documented acquisition balances, and a foreign-currency entity with evidenced closing, average, and historical rates.
2. Open Finance → Consolidation. Select the month, enter evidenced ownership and acquisition cancellation, and enter the three rate types. Omit a required rate once and confirm that preview blocks. Restore the rate and preview.
3. Reconcile the functional columns to entity TBs. Verify the closing rate on assets/liabilities, average on period P&L, historical rates on equity, and translation reserve in OCI. Verify ownership, parent and NCI amounts, and each balanced acquisition/reciprocal elimination against the supporting documents.
4. Prepare the package. Confirm entity journal counts and amounts did not change. Check that the maker cannot publish. Have the independent approver review by run ID, complete recent authentication and publish. Verify the published reconciled status as a reader.
5. Remove a reader’s grant in one entity and confirm the group package is not disclosed. Reopen a source period and verify the original package is marked stale, then reclose, prepare a linked replacement, and independently publish it. Verify both packages remain visible to an authorized reader.
6. Repeat the publication review at a mobile viewport; verify content fits and the TB can scroll within its table.

Record actor, test date, tenant/root, month, run IDs, expected/observed totals, discrepancies and Owner sign-off separately. This script is not acceptance.
