# S21 - Close management

**Owner:** General Ledger (close gate, checklist, soft locks, reopen requests, audit numbers). Approval module supplies the existing `DocumentApproval` four-eyes record. Identity gains two permissions. Fulfillment and Billing are read only.
**Authority:** `ATH-POST-MVP-SLICES-002` Stage 1; rulings OD-13, OD-16 and OD-21 in `ATH-CR-017` (delegated). Product Owner acceptance pending.

## Problem (verified in code at `700dea3`)
- Two close paths disagree. `POST /finance/periods/{id}/close` (S04) closes or locks with no trial-balance, projection or reconciliation check. `POST /reports/periods/{id}/close` (S16) checks them, but the client may send `blockOnVariance: false` and close with control variances (OD-13 says a variance blocks close).
- Any open period can close regardless of earlier periods; reopen is immediate, single-person, and does not touch later periods, so their close reviews describe balances that changed.
- No soft locks, no checklist, no dispatched-but-uninvoiced check (OD-21), journal numbers are gapless per period only (OD-13 wants per fiscal year).

## Rulings applied
- OD-13: gapless journal numbering per entity and fiscal year; a variance blocks close; LOCKED is permanent.
- OD-16: periods close in order; reopen needs a reason and an independent approver and reopens every later period; soft-lock override is one controller permission and is logged.
- OD-21: until S34 the close checklist lists dispatched-uninvoiced lines and requires acknowledgement.
- Agent decisions (accountant role): lock order is not enforced separately; instead a reopen that would cascade into a LOCKED period is refused, so a LOCKED period freezes everything before it. Requesters are finance staff (`finance.config.manage` or `finance.journal.post`); approvers hold the new `finance.period.approve`. AP lock covers `ACCOUNTS_PAYABLE` and `AP_CASH`; AR lock covers `BILLING` and `RECEIVABLES`; Lock All covers every module. `GL_YEAR_END` is never soft-locked (it is the close itself). A reversal takes the area of the journal it reverses. Unmapped control accounts count as variances (unchanged S16 rule).

## Business behaviour
```
period: OPEN [+ soft locks AP/AR/ALL] --close (gate)--> CLOSED --lock--> LOCKED (final)
CLOSED --reopen request (reason)--> PENDING --approve (other user, step-up)--> OPEN, and every later CLOSED period OPEN
                                            --reject (reason) / cancel (requester)--> no change
```
Close gate, in this order (single implementation, used by both close endpoints and the year close):
1. Every earlier period (by fiscal year, period number) is CLOSED or LOCKED, else `409 prior_period_not_closed`.
2. Period-balance projection equals journal lines (S20).
3. Trial balance balanced.
4. No control-reconciliation variance (always; the request flag is removed).
5. Dispatched-uninvoiced lines as of the period end: if any exist, an acknowledgement for the current close cycle whose evidence hash equals the current list must exist, else `409 dispatched_uninvoiced_unacknowledged`.
6. On success: audit numbers are assigned to every journal of the period without one, continuing the fiscal year's sequence in `posted_at_utc, journal_number` order.

Reopen approval: target must be CLOSED (`period_not_closed`); LOCKED target `period_locked_reopen_blocked`; any later LOCKED period `later_period_locked`; any affected period in a CLOSED fiscal year `fiscal_year_closed` (S20). A fiscal-year reopen request runs the S20 reopen (reverse closing journal, reopen period 13) and then the same cascade into later periods. Each reopened period gets a REOPENED close review; its `reopen_count` (close cycle) increases, so earlier acknowledgements no longer count. One pending request per target (`reopen_request_pending`). Requester cannot approve (`four_eyes_violation`).

Soft locks: set on OPEN periods only, by `finance.config.manage`; audited. The kernel refuses a posting in a locked area with `409 period_soft_locked` unless the acting user holds `finance.period.lock.override`, in which case it posts and appends audit `GL_SOFT_LOCK_OVERRIDDEN`. The acting user's permissions reach the kernel through the entity scope recorded on the `AtheraDbContext` by `TenantScopeExecutor` (no scope = no override).

## Data (migration `M25_CloseManagement`, schema `gl`)
- `gl.financial_periods` gains `ap_locked`, `ar_locked`, `all_locked` (boolean, default false) and `reopen_count integer NOT NULL DEFAULT 0`.
- `gl.period_close_tasks` (insert-only: app `SELECT, INSERT`): `task_id`, scope keys, `period_id`, `close_cycle`, `task_code` (`DISPATCHED_UNINVOICED_REVIEWED`), `evidence_hash` (64), `evidence_json`, `note` (required, <=300), `completed_by_user_id`, `completed_at_utc`. Composite FK to periods.
- `gl.journal_audit_numbers` (insert-only): PK `(tenant_id, legal_entity_id, journal_id)`, `fiscal_year`, `audit_number integer > 0`, `period_id`, `assigned_at_utc`; unique `(tenant_id, legal_entity_id, fiscal_year, audit_number)`. Composite FKs to journals and periods.
- RLS forced, policies and grants as in M24. Reopen requests are `approval.document_approvals` rows: module `GL`, type `PERIOD_REOPEN` or `FISCAL_YEAR_REOPEN`, document = target period (period 13 for a year), revision = new id, summary = reason; policy `GL_PERIOD_REOPEN` (four-eyes) created on first use.

## API
| Endpoint | Permission | Notes |
|---|---|---|
| `POST /finance/periods/{id}/close` `{note, hardLock}` | `finance.config.manage` | Delegates to the close gate; `hardLock` locks a CLOSED period (OPEN -> `period_must_be_closed_before_lock`) |
| `POST /reports/periods/{id}/close` `{note}` | unchanged | `blockOnVariance` removed |
| `POST /finance/periods/{id}/soft-locks` `{apLocked, arLocked, allLocked}` | `finance.config.manage` | OPEN only |
| `GET /reports/periods/{id}/checklist` | finance read set | Ordered items with status and evidence; dispatched-uninvoiced lines |
| `POST /reports/periods/{id}/checklist/dispatched-uninvoiced` `{note}` | close permissions | Stores evidence for the current cycle |
| `POST /reports/periods/{id}/reopen` `{reason}` | `finance.config.manage` or `finance.journal.post` | Now creates a PENDING request (201) |
| `POST /finance/fiscal-years/{fy}/reopen` `{reason}` | same | Now creates a PENDING request (201) |
| `GET /reports/reopen-requests?status=` | finance read set | Display names, kind, target, affected periods preview |
| `POST /reports/reopen-requests/{id}/decision` `{decision, reason}` | `finance.period.approve`, recent auth | Approve executes reopen + cascade |
| `POST /reports/reopen-requests/{id}/cancel` | requester | |
| Period DTOs | | gain `apLocked`, `arLocked`, `allLocked`; journal detail gains `auditNumber` |

## Web
- Finance periods table: soft-lock toggles (AP, AR, All) with explicit text; close for OPEN, lock for CLOSED.
- Reports: close drawer shows the checklist in order with status text and blocks submit until required items pass; dispatched-uninvoiced list with acknowledgement note; the variance-bypass checkbox is removed; reopen drawer submits a request; a "Reopen requests" section lists requests with approve/reject (step-up) or cancel.
- Finance fiscal-year panel: reopen submits a request and says it awaits approval.
- Journal detail shows the audit number once assigned.

## Tests
Unit: area classification; dispatched-uninvoiced computation and hash; soft-lock domain rules; audit-number sequencing helper.
PostgreSQL: both close endpoints run the same gate; variance cannot be bypassed; prior period open blocks close; dispatched-uninvoiced blocks until acknowledged, re-blocks when the list changes and after a reopen; audit numbers gapless across two periods of a year, restart at 1 in the next year, continue after reopen/re-close; reopen request four-eyes, step-up, reject and cancel; approve cascades to later periods with REOPENED reviews; later LOCKED blocks; fiscal-year reopen request cascades into the next year; soft locks per area incl. reversal area, override posts with audit, no-override refused; app role cannot update/delete tasks or audit numbers.
E2E: S16 close with checklist and acknowledgement, reopen request approved by another user; S20 year reopen through approval; soft-lock toggle.

## Owner-only decisions
None new.
