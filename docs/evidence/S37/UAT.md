# S37 — Product Owner acceptance script

Use a disposable tenant with a configured chart of accounts, a commercial accounting period, and separate accounts for a book preparer, journal approver, and period approver. Do not use real business data.

1. Record the commercial trial balance and the commercial journal register for a period that has closed. In Finance → Multi-book, create a fiscal adjustment book. Verify the corresponding adjustment-book period is still open and that adding a fiscal year creates book periods automatically.
2. In that adjustment book's journal workspace, submit a balanced manual correction with a unique reference and a description that identifies the supporting evidence. Verify the requester cannot approve it. Sign in as the independent approver, complete recent-auth verification, and approve it.
3. Verify the posted entry, its book, the exact amount, and the approval history. Switch back to Commercial (default) and compare the register and trial balance to the baseline. Neither should include the fiscal correction.
4. As a period approver, close the adjustment-book period with a reason. Try a new adjustment in that period and verify it is blocked; the commercial period must stay closed. Reopen the book period with a different reason and verify both audit entries retain actor, timestamp, period, and reason.
5. Request and independently approve a reversal of the original adjustment. Verify it is linked and posted in the same adjustment book, and that the commercial report remains unchanged.
6. Verify a user lacking the relevant entity grants cannot read or change the book. Verify the period selector, reason, and period controls work at a narrow mobile viewport.

Owner acceptance: **PENDING**. Record the environment, evidence references, reviewer, date, and disposition before any rollout.
