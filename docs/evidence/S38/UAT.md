# S38 — Product Owner acceptance script

Use a disposable entity with separate tax configuration makers, period/tax checkers and read-only Finance users. Use sample configuration only. Do not enter real evidence or file a return.

1. In **Finance → Fiscal Periods & Tax**, propose a tax version with a code/type, treatment, rate, dates, GL mapping and evidence document type. Check that it cannot be used before independent approval and that the maker cannot approve it. As the checker, reauthenticate and approve with a reason. Verify the version and audit history. Internal approval must not claim OD-07 advisor verification.
2. Post sample transactions on both sides of an approved version cutover. Verify each posting pinned the version effective on its tax date, and confirm previously posted amounts, version IDs and evidence snapshots did not change.
3. Propose and publish an independent tax period using separate actors. Lock it with a reason and check that a tax-affecting posting dated in it is blocked even if the commercial period is open. Post an eligible linked correction into the current open tax period, then confirm the original record is unchanged and discoverable from the correction. Reopen with a separate request, approval and reason.
4. Run the PPN input, PPN output and PPh withholding registers. Reconcile sample rows to source postings and journals, including separate negative rows for linked credits. Use the evidence report to distinguish supplied, required but missing, and not required. Check that the configured evidence type is separate from the actual reference.
5. Export a filtered register with more than one page. Check the CSV contains all matching rows, not just the visible page, and preserves exact decimal amounts. Check read-only and cross-entity access, including source links. Review desktop and mobile. No screen or export should claim filing was completed.

Product Owner acceptance: **PENDING**. Record the reviewer, date, environment, evidence and disposition separately from engineering verification. OD-07 tax advisor validation remains separate.
