# S19 - Controlled manual journals

**Owner:** General Ledger owns journal requests and the posting kernel. Identity owns the new permission. No other module changes.
**Authority:** `ATH-POST-MVP-SLICES-002` Stage 1; ruling OD-14 in `ATH-CR-017` (delegated). Product Owner acceptance pending.

## Problem (verified in code at `c5bfb81`)
- `POST /finance/journals` posts immediately with one permission, lets the client choose `SourceModule` and `SourceEventKey`, and accepts lines on subledger control accounts. One user can break the GL-to-subledger tie or occupy a subledger's idempotency key.
- `POST /finance/journals/{id}/reverse` reverses any journal, including subledger journals, without reversing the subledger document.

## Business behaviour
`prepare -> PENDING -> (independent approver) APPROVED = posted | REJECTED`, or `PENDING -> CANCELLED` by the preparer.

- A manual journal exists in the ledger only as the result of an approved request. Preparer and approver are different people; no amount threshold.
- Manual journals cannot touch subledger control accounts: any account flagged `IsControlAccount` or mapped to `INVENTORY_ASSET`, `GRNI_CLEARING`, `AP_TRADE_CONTROL`, `AR_TRADE_CONTROL` or `BANK_OUTBOUND_CLEARING`.
- Reversal is also a request. Only journals with source module `GL_MANUAL` can be reversed this way; subledger journals are reversed by their own document.
- A standard request may carry an auto-reversal date (accruals). Approval posts the journal and its reversal in one transaction; if the reversal period is not open, nothing posts.
- Nothing is edited. A wrong pending request is cancelled and re-entered.

## Data (migration `M23_ControlledManualJournals`, schema `gl`)
`gl.journal_requests` (mutable only while PENDING): `journal_request_id`, `tenant_id`, `legal_entity_id`, `reference` (<=100), `kind` (`STANDARD`|`REVERSAL`), `status` (`PENDING`|`APPROVED`|`REJECTED`|`CANCELLED`), `posting_date`, `currency_code`, `description` (<=300, required), `total_debit numeric(18,4)`, `auto_reverse_on date null`, `reversal_of_journal_id null`, `payload_hash`, `requested_by_user_id`, `requested_at_utc`, `decided_by_user_id null`, `decided_at_utc null`, `decision_reason null`, `posted_journal_id null`, `auto_reversal_journal_id null`, `version`.

`gl.journal_request_lines` (insert-only): `line_id`, scope keys, `journal_request_id`, `line_number`, `account_id`, `description`, `debit_amount`, `credit_amount`, `partner_id`, `item_id`, `tax_code_id`.

Constraints:
- Four-eyes in the database: `status NOT IN ('APPROVED','REJECTED') OR (decided_by_user_id IS NOT NULL AND decided_by_user_id <> requested_by_user_id)`.
- `status <> 'APPROVED' OR posted_journal_id IS NOT NULL`; kind shape (`REVERSAL` needs `reversal_of_journal_id` and no `auto_reverse_on`; `STANDARD` has no `reversal_of_journal_id`); `auto_reverse_on > posting_date`.
- Partial unique index `(tenant_id, legal_entity_id, reference) WHERE status IN ('PENDING','APPROVED')`; unique `posted_journal_id` when not null.
- Composite FKs to `gl.journal_entries` and `gl.accounts` in the same tenant and entity.
- Trigger: no delete; update only while `OLD.status = 'PENDING'`; content columns never change. Lines: no update or delete.
- Forced RLS and grants as in M04: requests `SELECT, INSERT, UPDATE`; lines `SELECT, INSERT`.
- `gl.enforce_journal_entry_integrity()` is replaced (down restores the M04 body) to add, for `source_module = 'GL_MANUAL'` only: no line on a control account, and an `APPROVED` request with `posted_journal_id = NEW.journal_id` and a different decider must exist. The trigger is deferred, so the request update in the same transaction satisfies it.

## Kernel
- `GlSourceModules.Manual = "GL_MANUAL"`, `GlSourceModules.Reversal = "GL_REVERSAL"`; `GlMappingPurposes.SubledgerControl` lists the five control purposes.
- `PostJournalAsync(db, cmd, ct, validateOnly: false)`: with `validateOnly` it returns success with no journal just before the sequence is taken. One validation path for submit and approve.
- When the normalized source module is `GL_MANUAL`, a line on a control account fails `409 control_account_manual_posting_blocked`.
- `ReverseJournalAsync` is unchanged; coordinators keep using it for their own journals.

## Application (`JournalRequestCoordinator`, static, runs inside `ExecuteInEntityAsync`)
| Operation | Rules |
|---|---|
| Submit standard | Validates through the kernel (`validateOnly`, module `GL_MANUAL`). A live request with the same reference: identical payload by the same user returns it (200), otherwise `409 journal_request_reference_conflict`. |
| Submit reversal | Target exists in the entity, is `STANDARD`, has module `GL_MANUAL` (`409 subledger_journal_reversal_blocked`), is not already reversed (`409 journal_already_reversed`). Reference is `REV-{journalNumber}`; a live one gives `409 journal_reversal_request_pending`. Reason required. |
| Decide | Row lock. Not PENDING: `409 journal_request_already_decided`. Decider is the preparer: `403 four_eyes_violation`. Reject needs a reason. Approve posts with module `GL_MANUAL`, document type `MANUAL_JOURNAL`, document id = reference, event key `jrq:{requestId:N}`; then the auto-reversal if set. Any posting failure aborts the whole transaction and the request stays PENDING. |
| Cancel | Preparer only (`403 journal_request_not_owner`), PENDING only. |

Each transition appends an audit event (`GL_JOURNAL_REQUEST_SUBMITTED|APPROVED|REJECTED|CANCELLED`). The kernel's own audit and outbox records are unchanged.

## API (all under `/api/workspaces/{tenantId}/entities/{entityId}/finance`)
| Route | Permission | Result |
|---|---|---|
| `POST journal-requests` | `finance.journal.post` | 201 detail, 200 on identical replay |
| `POST journals/{journalId}/reversal-requests` | `finance.journal.post` | 201 detail |
| `GET journal-requests?status=&page=&pageSize=` | `finance.read`, `finance.journal.post` or `finance.journal.approve` | paged list |
| `GET journal-requests/{id}` | same | detail with lines, `canDecide`, `canCancel` |
| `POST journal-requests/{id}/decision` | `finance.journal.approve` + recent authentication | 200 detail with `postedJournalId` |
| `POST journal-requests/{id}/cancel` | `finance.journal.post` | 200 detail |
| `POST journals`, `POST journals/{id}/reverse` | removed | - |

New permission `finance.journal.approve`; added to the `ENTITY_APPROVER` template together with `finance.read`. `FINANCE_OFFICER` keeps `finance.journal.post` (now "prepare") and does not get approve.

## Web (finance page)
Composer submits a request ("Ajukan jurnal"), no source-module field. New "Permintaan jurnal" list with status, preparer, amount; detail shows lines, approve/reject (reason, step-up prompt as on payment release) when `canDecide`, cancel when `canCancel`. Journal detail offers "Ajukan pembalikan" only for `GL_MANUAL` journals and states why otherwise. A preparer who also holds approve sees why they cannot approve their own request.

## Tests
PostgreSQL integration (`S19ControlledManualJournalsPostgresTests`): submit/approve happy path with step-up; self-approval 403; control account by mapping and by flag 409; direct SQL insert of a `GL_MANUAL` journal as `athera_app` without an approved request fails at commit; reversal of manual journal; reversal of subledger journal blocked; double reversal blocked; auto-reversal posts both, and posts nothing when the next period is not open; two concurrent approvals yield one journal; reject; cancel by non-preparer 403; decided request cannot be updated by SQL; live reference conflict and identical replay; closed-period submit 409; foreign tenant and foreign entity denied; removed routes are gone. Unit tests for request state transitions. Existing S04, S16 and S18 tests move to the request flow through one shared test helper. Web: Vitest for the page states, one E2E for prepare -> approve by a second user -> reverse request.

## Known limits
- Journals posted before S19 with client-chosen modules (`MANUAL_GL`, `FINANCE`) cannot be reversed from the ledger screen. Only demo data exists.
- Remapping a control purpose to a different account is not restricted here; S21/S22 own that.
- Bank and tax accounts remain open to approved manual journals (bank charges, monthly tax settlement) until S38/S40.

## Owner-only
Acceptance of this slice. OD-14 is a delegated ruling and may be overruled in `ATH-CR-017`.
