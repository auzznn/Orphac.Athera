# S40 — Bank statement formats and matching rules

Cash owns statement intake, matching, bank entry proposals and reconciliation. AP owns supplier liabilities and payment release. GL validates and posts approved bank entries. Provider connectivity, live submission and confirmation stay gated in S41.

## Part (a): statement intake

Both Payments and Receivables call the same intake coordinator. Finance configuration managers can save a CSV profile on a scoped bank account; the existing import permissions can use it or supply an explicit profile for that import. The profile maps header names, direction codes, delimiter, date format, and decimal separator. A bank account without a profile can still take canonical CSV; structured staging remains available. Record the applied profile in the import audit without storing raw statement content. **Deferred: MT940 and CAMT.053.** No representative statements from supported banks or version/variant acceptance criteria are available; validate those before shipping either parser. Mapped CSV remains available in the meantime.

Under an account advisory lock, reject duplicate reference, raw payload or normalized transaction fingerprints. Reject malformed fields and amounts that cannot be represented exactly at the stored precision. Debits represent outgoing cash. A first statement's opening balance is the operator-entered bank balance; later statements append in date order and their opening must equal the preceding closing balance. Check opening + credits − debits = closing. M49 guards new statement inserts and adds the scoped profile without rewriting historical rows.

## Part (b): ordered matching rules

Save a bank account's ordered rules as a revision. A finance configuration manager proposes a revision; a different period approver with recent authentication approves or rejects it with a reason. The latest approved revision remains active while a replacement is pending. For an unmatched statement line, the first rule with the same direction and a case-insensitive description substring wins. A matching rule suggests payment-reference matching, a bank charge, or interest; the suggestion is not a posting. M50 preserves the ordered proposal and its one-time decision with forced RLS and an immutable revision trigger.

## Part (c): approved bank entries

Use the approved rule to classify an unmatched line, then submit a separate Cash proposal with the statement line and scoped offset GL account. A bank charge debits expense and credits the bank operating account; interest debits the bank operating account and credits revenue. Approval by a different user posts through `GlPostingKernel` in the same entity transaction as the proposal decision and statement-line match. Key the posting by the statement line, not by a retry request. Lock the line before verifying it is still unmatched, so a concurrent supplier match, customer receipt, or approval cannot consume it twice. Preserve proposal and decision history; neither availability of a rule nor an AP payment-file action authorizes a bank GL entry.

## Part (d): statement reconciliation and freeze

A finance period approver with recent authentication finalizes a statement with a reason. The operating GL account must identify one bank account; every imported line must be fully matched by the statement date. Compare the exact closing balance against commercial ledger activity through that date, in the statement currency (transaction amounts for foreign accounts). Do not infer an opening journal or settle a variance. M52 stores the approved proof immutably, protects it with forced RLS, and freezes statement lines in PostgreSQL. The close and line mutations serialize on the same statement advisory lock. Supplier matches, customer receipts and bank entry postings may not change a frozen statement; any later correction must use separate, linked compensating postings without rewriting the reconciled evidence.

## Parts (e) and (f): posting controls

Standard manual journals cannot use bank controls. Payment file preparation does not change AP.
