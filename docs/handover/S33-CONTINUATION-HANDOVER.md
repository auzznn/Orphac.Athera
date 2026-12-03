# S33 continuation handover

December 2, 2026. S33 Fixed Assets passed its financial-critical engineering gate. [Design and controls](../design/slices/S33-design.md) · [Verification and acceptance walkthrough](../evidence/S33/README.md)

Under OD-20 the commercial book uses straight-line depreciation, zero residual value, and the ready-for-use month as its starting month. Asset cost is reclassified from a posted acquisition debit. Monthly depreciation, impairment, disposal, and corrections require a separate preparer and approver. Fiscal depreciation is an evidence schedule for tax review and creates no journal entries. [Delegated accounting rulings](../decisions/ATH-CR-017-delegated-accounting-rulings.md)

M38 adds the fixed asset schema, scoped source references, and database checks that protect the link to the general ledger. Use a separate database and runtime for review. Once asset records, configuration, or reserved accounts exist, M38 blocks downgrade to retain the history. The user acceptance walkthrough starts with synthetic data. [Acceptance walkthrough](../evidence/S33/UAT.md)

## Next slice

S34 implements OD-21 recognition. Recognize dispatch-based goods revenue, accrue unbilled receivables at period end, and clear them at invoice. Defer billed-ahead services and release revenue daily over the service period. Include prepaid expense amortization and month-end recognition in close. Use the existing posted sources, period locks, four-eyes controls, immutable compensations, and posting idempotency.

Run the full .NET and Chromium Stage 5 gates after S34. Product Owner acceptance and production rollout remain pending. [Roadmap](../product/ATH-POST-MVP-SLICES-002.md#stage-5---assets-and-recognition) · [Delivery plan](ATH-POST-MVP-DELIVERY-PLAN.md)
