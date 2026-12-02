# S35 — Entity hierarchy and intercompany

## Ownership and controls

Platform owns membership, legal entities, and hierarchy. General Ledger owns the tenant base calendar and remains the only writer of journal entries. Intercompany coordinates bilateral operations without taking over Procurement's PO or Sales' SO lifecycle. S36 owns consolidation, translation, and elimination posting.

Use one Gregorian month calendar per tenant. Existing local GL periods remain the statutory posting and close authority. Both ordinary posting periods must have the same boundaries as the tenant month. Never reopen a period or override a soft lock through intercompany. Reconcile or configure any non-aligned local periods before using the workflow.

Store one parent link per child with tenant-qualified foreign keys. Serialize hierarchy changes by tenant; reject self-links and cycles. Initial links are immutable; reparenting and ownership percentages are not implicit and are not implemented here. Restrict responses to relationships where the actor can read both entities.

## Bilateral journals

The preparer supplies a stable request ID, posting date, business reason, positive transfer amount and the ordinary debit/credit offset accounts. The paying/receiving side is explicit in the request: the receivable side debits its intercompany due-from account and credits its ordinary offset; the payable side debits its ordinary offset and credits its intercompany due-to account. Resolve dedicated account mappings per entity and do not accept caller-supplied control accounts as ordinary offsets. Preserve the transaction currency and functional amounts separately if an approved accounting rate is needed. Do not infer transfer pricing, tax treatment or settlement from an intercompany journal.

`PENDING → POSTED`; corrections use a new, linked bilateral request with an independent approver and current eligible periods. Prepare/read/approve authorization is checked for both entities. Approval requires recent authentication and a different actor. Resolve both scopes inside one tenant transaction, then use each side's own authorized entity context when invoking the GL kernel. Serialize requests and lock local periods in deterministic order. Both journals, request state, audit references and outbox messages commit together, or neither does. Use immutable pair IDs, counterpart IDs, per-side journal references and original/correction links for S36.

## Paired commercial orders

Link one approved PO revision and one approved SO revision on separate entities, identifying both counterparties and preserving the exact document snapshots. Validate bilateral grants, eligible revision state, transaction currency, and matching commercial quantities and net consideration before recording the pair. Leave tax snapshots and downstream posting to each ordinary module; creating the link does not dispatch, receive, invoice or settle anything. No PO or SO may be linked to a second pair, and a later unlinked revision is not implied to be paired.

## Contracts and verification

Expose hierarchy, calendar context, journal requests and order pairs in Finance via scoped endpoints and the generated client. Apply transaction-local tenant RLS to new tables, tenant/entity composite references, immutable link records and scoped uniqueness. Test hostile tenant/entity selectors and runtime role RLS, concurrent replay and hierarchy cycle prevention, second-side failure rollback, ordinary period controls, bilateral approval and immutable pairing. Exercise the finance workflow on desktop/mobile and run the focused real-PostgreSQL migration round trip, web checks, and build.
