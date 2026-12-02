# S35 — Product Owner acceptance script

Use a disposable seeded environment. Do not use real business data. Arrange a preparer and a different approver with the respective journal grants in both entities. Use two entities in one tenant with the same open ordinary GL month, dedicated due-from/due-to mappings and eligible offset accounts. Reviewer actions require recent verification.

| Check | Steps | Expected result |
|---|---|---|
| Hierarchy | Link a child to its parent in Finance → Intercompany. Attempt the opposite relationship and a parent from another tenant. Repeat with a user who cannot read the parent. | Valid link appears for readers of both entities. Cycle and foreign parent are refused. Restricted user cannot see the link. |
| Period and journal | Prepare an IDR allocation, then soft-lock one side before approval. Try approving as the preparer, as a reviewer with only one grant, and as an unverified reviewer. | Posting is refused in each case; neither entity's ledger nor outbox changes. |
| Atomic posting | Clear the lock using the existing period controls and approve with the independent reviewer. Retry the approval. Read each ledger. | One posted journal per entity; each balances. Due-from and due-to use the same transaction amount and opposite sides; both journal IDs appear. Retry adds nothing. |
| Correction | Prepare a correction in a later aligned open period and have the independent reviewer approve it. | Both originals remain unchanged. Two compensating journals reference the originals. |
| Order links | Create and approve a PO and SO whose frozen counterpart registrations, currency, items, base quantities and net amounts agree. Link them from the buyer's workspace. Try an unapproved or mismatched revision, then try using an already-paired order. | The exact revisions remain traceable; ineligible or reused orders are rejected. No stock, invoice, tax or settlement posting is created by the link. |
| Isolation | Use a user with a grant for only one side. Try the register and a foreign entity selector. | No data or write access for a pair outside the user's authorized scope. |

Record actual outcomes and exceptions in the Owner acceptance record. This script is not an acceptance signature.
