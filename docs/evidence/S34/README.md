# S34 recognition evidence

Code complete. The Stage 5 engineering gate passed. Product Owner acceptance is pending.

S34 posts the net selling amount for unbilled dispatches at period end and clears each matched accrual when Billing posts the invoice. Allocation supports partial invoices and conserves the outstanding balance. USD verification covers approved dispatch and closing rates and the realized difference on invoicing. Period close requires all due recognition to be posted. The legacy acknowledgement remains in the audit history.

Finance can defer a posted, evidenced service revenue credit or reclassify an eligible prepaid expense debit. The month-end run uses inclusive service days and releases the remaining rounding difference by the end of the term. Approval requires an independent user with recent authentication. Linked corrections preserve the original journals. Service schedules start from a posted revenue journal for the advance billing.

| Verification | Result |
|---|---|
| Stage 5 backend | All 135 unit tests and 204 PostgreSQL integration tests passed in the full suite, including the performance test. [Full run](stage5-dotnet.log) |
| Stage 5 Chromium | 47 passed on fresh PostgreSQL. The optional developer-console scenario was skipped by configuration. The S34 flow deferred Rp 300,000 and recognized Rp 100,000 for November. [Full run](stage5-chromium.log) · [Desktop](recognition-desktop.png) · [Mobile](recognition-mobile.png) |
| Backend build and EF model | Zero build warnings or errors. No pending EF model changes. [Build](backend-build.log) · [EF](ef-model-drift.log) |
| Focused PostgreSQL | Four cases passed. Covers IDR and USD accrual and clearing, an invoice already posted in a later period, stale request rejection, concurrent replay, daily schedule releases, linked reversal, scoped access, and the M38–M39 round trip. [Focused results](focused-postgres.log) |
| Web checks and production build | Contract check, type check, 104 web tests, and production build passed. Lint reported one existing unused variable in the S21 browser test. [Web checks](web-checks.log) · [Build](web-build.log) |

The first Chromium run exposed an outdated close checklist assertion and a catalog race that reset FIFO selection while item details loaded. Both cases passed in the fresh full rerun. The FIFO check deliberately delays item details to verify the selector waits for the record.

The production web build used local copies of the configured fonts. Ponytail and Impeccable were unavailable in the Cloud workspace. Code and layout were reviewed directly.

- [Design](../../design/slices/S34-design.md)
- [Accounting acceptance walkthrough](UAT.md)
- [Continuation handover](../../handover/S34-CONTINUATION-HANDOVER.md)
- [Stage 5 completion handover](../../handover/STAGE5-COMPLETE-HANDOVER.md)
