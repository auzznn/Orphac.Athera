# S34 continuation handover

December 2, 2026. S34 recognition passed the Stage 5 engineering gate. [Design](../design/slices/S34-design.md) · [Accounting acceptance walkthrough](../evidence/S34/UAT.md)

Recognition uses actual dispatch quantities and approved prices. Finance posts the net goods accrual and monthly schedule releases through independent approval. Billing clears each matched accrual atomically with its invoice. For historical late invoices, recognizing the dispatch month also creates clearing journals in the respective invoice periods. The earlier S21 acknowledgement survives as audit history.

Use M39 to create the scoped recognition schema and control account categories. The three mappings are unbilled receivables, deferred revenue, and prepaid expense. The demo seeder configures them. A production entity needs the applicable mappings before it can post. Service schedules use an evidenced, posted revenue journal from advance billing. Prepaid schedules accept eligible non-PO supplier expense bills and manual expense journals.

The full .NET and Chromium gates passed. Product Owner acceptance and production rollout are pending. Stage 6 starts with S35 Entity Hierarchy and Intercompany. [Stage 5 completion handover](STAGE5-COMPLETE-HANDOVER.md) · [Roadmap](../product/ATH-POST-MVP-SLICES-002.md)
