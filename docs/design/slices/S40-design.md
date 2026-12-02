# S40 — Bank statement formats and matching rules

Cash owns statement intake, matching, bank entry proposals and reconciliation. AP owns supplier liabilities and payment release. GL validates and posts approved bank entries. Provider connectivity, live submission and confirmation stay gated in S41.

## Part (a): statement intake

Both Payments and Receivables call the same intake coordinator. Finance configuration managers can save a CSV profile on a scoped bank account; the existing import permissions can use it or supply an explicit profile for that import. The profile maps header names, direction codes, delimiter, date format, and decimal separator. A bank account without a profile can still take canonical CSV; structured staging remains available. Record the applied profile in the import audit without storing raw statement content. Start with mapped CSV; MT940 and CAMT.053 need representative bank fixtures and are not part of this checkpoint.

Under an account advisory lock, reject duplicate reference, raw payload or normalized transaction fingerprints. Reject malformed fields and amounts that cannot be represented exactly at the stored precision. Debits represent outgoing cash. A first statement's opening balance is the operator-entered bank balance; later statements append in date order and their opening must equal the preceding closing balance. Check opening + credits − debits = closing. M49 guards new statement inserts and adds the scoped profile without rewriting historical rows.

## Planned parts (b)–(g)

Publish ordered matching rules through independent approval. A suggestion is not a posting; only an independently approved charge or interest proposal may produce source-keyed GL lines. Reconciliation ties statements to the posted bank ledger and freezes the reconciled statement. Standard manual journals cannot use bank controls. Payment file preparation does not change AP. Verify through PostgreSQL, component, browser and full slice gates with screenshot evidence.
