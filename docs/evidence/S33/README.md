# S33 fixed asset evidence

Code complete. Engineering verification passed. Product Owner acceptance is pending.

S33 adds the Finance fixed asset register and protected GL posting for capitalization, monthly depreciation, impairment, disposal, and corrections. Capitalization uses an eligible posted manual journal or non-PO supplier expense debit. A source debit can fund one asset, and a posted supplier bill charge can be capitalized as a fixed asset or allocated as inventory landed cost. The period close checklist blocks close while depreciation is due.

Under OD-20 the commercial book uses straight-line depreciation with zero residual value, starting in the month the asset is ready for use. The additional commercial methods in the roadmap require a policy ruling. Fiscal rows record supplied evidence as unreviewed for the tax advisor and create no commercial entries.

| Verification | Result |
|---|---|
| Backend build and EF model | Build completed with zero warnings and zero errors. No pending model changes. [Build](backend-build.log) · [EF](ef-model-drift.log) |
| Fixed assets and neighboring .NET tests | All 33 unit tests and 30 PostgreSQL integration tests passed. Covers the M37–M38 round trip, forced RLS, independent approval and step-up, concurrent replay, ledger reconciliation, close gating, and the landed-cost overlap guard. [Results](focused-postgres-and-unit.log) |
| Web contract, type check, lint, tests, and production build | Contract and types match. All 104 web tests passed. Lint reported two existing unused-variable warnings. [OpenAPI export](openapi-export.log) · [Checks](web-checks.log) · [Build](web-build.log) |
| Focused Chromium | One workflow passed on fresh PostgreSQL. Two demo users posted the Rp 12,000,000 acquisition and Rp 500,000 November charge. The register showed Rp 11,500,000 carrying value on desktop and mobile. [Run](focused-chromium.log) · [Desktop](register-desktop.png) · [Mobile](register-mobile.png) |

The production build used local copies of the configured fonts in this workspace. Ponytail and Impeccable were unavailable in the Cloud workspace. Code and layout were reviewed directly.

- [Design and accounting policy](../../design/slices/S33-design.md)
- [Accounting acceptance walkthrough](UAT.md)
- [Continuation handover](../../handover/S33-CONTINUATION-HANDOVER.md)
