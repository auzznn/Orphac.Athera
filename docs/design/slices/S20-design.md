# S20 - Fiscal years, period balances and statements

**Owner:** General Ledger (fiscal years, period-balance projection, year-end close, statements). No other module changes.
**Authority:** `ATH-POST-MVP-SLICES-002` Stage 1; rulings OD-13 and OD-15 in `ATH-CR-017` (delegated). Product Owner acceptance pending.

## Problem (verified in code at `e7bf9f1`)
- `AccountingReportsService.BuildSnapshotAsync` loads every journal line up to the period end and computes P&L inception-to-date. After the first year-end, P&L and "current earnings" are wrong and there is no retained-earnings logic.
- There is no fiscal-year record, no adjustment period, no year-end close and no cash flow statement.
- Every report request scans all journal lines (S18 read p95 2684 ms against a 2000 ms target).

## Rulings applied
- OD-13: fiscal year = calendar year, 12 monthly periods plus adjustment period 13 dated 31 December.
- OD-15: current-year earnings are computed. Year-end close posts one closing journal to a single Retained Earnings account no one can post manually. Reopening the year reverses it.
- Agent decisions (accountant role): year close requires periods 1-12 CLOSED or LOCKED and the previous fiscal year (if it has periods) CLOSED. Reports are period-granular and a range stays inside one fiscal year. Cash flow uses the indirect method with classification derived from account category (below). Independent approval for reopen and cascading reopen stay in S21 (OD-16).

## Business behaviour
```
fiscal year: OPEN --close (step-up)--> CLOSED --reopen (reason, step-up)--> OPEN
close  = post GL_YEAR_END closing journal in period 13 + close period 13 (standard S16 gate) + FY CLOSED, one transaction
reopen = reopen period 13 + post reversal of the closing journal (module GL_YEAR_END) + FY OPEN, one transaction
```
- Period shape is enforced in the domain: period n (1-12) is the calendar month n of the fiscal year with code `YYYY-nn`; period 13 is `YYYY-13`, start = end = 31 December.
- Postings resolve to periods 1-12 by date. Only an explicit adjustment-period request reaches period 13, and only with posting date 31 December. Period 13 accepts only `GL_MANUAL`, `GL_REVERSAL` and `GL_YEAR_END` journals.
- Closing journal: for each revenue/expense account with a non-zero balance over periods 1-13 of the year, one line that zeroes it; the net goes to the account mapped `RETAINED_EARNINGS`. If every P&L balance is zero, the year closes without a journal. Inactive P&L accounts are still closed (the kernel allows inactive accounts only for `GL_YEAR_END`).
- Reopen is blocked when period 13 is LOCKED, when the next fiscal year is CLOSED, or without a reason. Re-closing posts a new closing journal.
- While a fiscal year is CLOSED, none of its periods can be reopened through the period endpoints (`409 fiscal_year_closed`); only the fiscal-year reopen may reopen period 13.

## Data (migration `M24_FiscalYearsAndPeriodBalances`, schema `gl`)
`gl.fiscal_years`: PK `(tenant_id, legal_entity_id, fiscal_year)`, `status` (`OPEN`|`CLOSED`), `close_sequence int`, `closing_journal_id uuid null` (composite FK to `gl.journal_entries`), `closed_at_utc`, `closed_by_user_id`, `reopened_at_utc`, `reopened_by_user_id`, `reopen_reason`, `created_at_utc`, `updated_at_utc`, `version`. Check: `status <> 'CLOSED' OR closed_by_user_id IS NOT NULL`. RLS forced; app `SELECT, INSERT, UPDATE`; no delete.

`gl.period_account_balances`: PK `(tenant_id, legal_entity_id, period_id, account_id, is_year_end)`, `debit_total numeric(18,4)`, `credit_total numeric(18,4)`. Composite FKs to periods and accounts. RLS forced; **app role has SELECT only**.
- Written by an `AFTER INSERT ON gl.journal_lines FOR EACH ROW` trigger, `SECURITY DEFINER` with a fixed `search_path`, upserting the line into the row for the journal's period; `is_year_end = (journal source_module = 'GL_YEAR_END')`. Same transaction as the posting, so the projection cannot diverge from committed lines. The kernel already locks the period row, so the upsert adds no new contention.
- Backfilled in the migration from existing lines (`is_year_end = false`).
- `gl.journal_requests` gains `use_adjustment_period boolean NOT NULL DEFAULT false`.
- `gl.enforce_journal_entry_integrity()` replaced (down restores the M23 body): adds `RETAINED_EARNINGS` to the manual-journal blocked purposes; `GL_YEAR_END` only in period 13; period 13 only for `GL_MANUAL`, `GL_REVERSAL`, `GL_YEAR_END`.
- New mapping purpose `RETAINED_EARNINGS` (EQUITY), added to `GlMappingPurposes.SubledgerControl` so the kernel also blocks it for manual journals.

## Kernel
- `GlPostJournalCommand` gains `bool UseAdjustmentPeriod = false`. False: period lookup adds `period_number <= 12`. True: `period_number = 13`, posting date must be 31 December, else `400 adjustment_period_date_invalid`.
- The journal payload hash is unchanged (`JournalEntry.Create` recomputes it from lines). Period targeting is covered by the source event key: journal requests hash `use_adjustment_period` into the request hash, and year-end keys are per close sequence.
- `GlReverseJournalCommand` gains `string SourceModule = GlSourceModules.Reversal`; year reopen passes `GL_YEAR_END`. Reversal keeps period targeting of the original when the original is in period 13.
- `GlSourceModules.YearEnd = "GL_YEAR_END"`; inactive accounts allowed only for this module.

## Reports (`AccountingReportsService`, reads the projection only)
Period order key is `(fiscal_year, period_number)`. Parameters: `toPeriodId` (default: period containing as-of date; `periodId` stays as an alias), `fromPeriodId` (default = to). `from` after `to`, or a different fiscal year, is `400 invalid_report_range`.
- Trial balance: opening = rows before `from`, activity = `from..to`, ending = rows up to `to`, all rows including year-end.
- P&L: `from..to`, rows with `is_year_end = false`. YTD = `from` is period 1 of the year (UI shortcut).
- Balance sheet as of `to`, all rows: `CurrentYearEarnings` = P&L-account activity in `to`'s fiscal year up to `to` (zero after close); `PriorYearsUnclosedEarnings` = P&L-account balance to date minus current-year earnings; Retained Earnings appears in equity lines. Assets = Liabilities + Equity + both earnings lines.
- Cash flow (indirect), `from..to`, rows with `is_year_end = false`: cash = category `CASH_BANK`; financing = EQUITY accounts; investing = none until S33 (shown as zero); operating = all other asset/liability accounts. Line effect = credit - debit. `IsReconciled` = net income + operating + investing + financing = change in cash.
- Close gate (`ClosePeriodAsync`) adds, before the trial-balance check: projection for the period equals the line aggregate, else `409 period_balance_projection_mismatch`.
- With no periods configured the overview returns an empty report for the as-of month (unchanged S16 behaviour); an unknown or invalid explicit range is `400 invalid_report_range`.
- Year close runs the closing journal through the deferred integrity trigger immediately (`SET CONSTRAINTS ... IMMEDIATE`) before period 13 is closed in the same transaction.

## API
| Endpoint | Permission | Notes |
|---|---|---|
| `GET /finance/fiscal-years` | finance read set | Years from periods and `fiscal_years`; per year status, period counts, closing journal number, closed by (display name), close blockers |
| `POST /finance/fiscal-years` `{fiscalYear}` | `finance.config.manage` | Creates missing periods 1-13 OPEN and the year row; idempotent; `409 fiscal_year_period_shape_conflict` if an existing period does not match |
| `POST /finance/fiscal-years/{fy}/close` `{note?}` | `finance.journal.post` or `finance.config.manage`, recent auth | Blockers: `fiscal_year_periods_missing`, `fiscal_year_periods_not_closed`, `prior_fiscal_year_not_closed`, `retained_earnings_unmapped`, `adjustment_period_not_open`, `fiscal_year_already_closed` (all 409) |
| `POST /finance/fiscal-years/{fy}/reopen` `{reason}` | `finance.config.manage`, recent auth | `400 fiscal_year_reopen_reason_required`; 409 `fiscal_year_not_closed`, `next_fiscal_year_closed`, `period_locked_reopen_blocked` |
| `POST /finance/journal-requests` | unchanged | gains `useAdjustmentPeriod` |
| `GET /reports/overview` | unchanged | gains `fromPeriodId`, `toPeriodId`, `cashFlow`, BS earnings split |

Fiscal-year rows are locked `FOR UPDATE` (upsert then lock) so concurrent closes serialize; the closing event key is `fy:{fy}:close:{close_sequence}`.

## Web
- Finance, periods tab: fiscal-year panel (status, periods closed n/12, closing journal, blockers as text), create year, close year (step-up, note), reopen year (reason, step-up). Period 13 is labelled "Penyesuaian / Adjustment". The free-form single-period form is replaced by create-year.
- Journal composer: "Post to adjustment period (31 Dec)" option.
- Reports: from/to period selectors with a YTD shortcut; P&L shows the range; BS shows current-year and prior-years-unclosed earnings; new cash flow section with the reconciliation status as text.

## Tests
Unit: period shape; closing-line builder (plug, zero case, single-sided lines); cash flow classification; BS earnings split.
PostgreSQL: projection equals lines after postings and reversals; app role cannot write the projection; cross-tenant read denied; fiscal-year create idempotent and shape conflict; full-year close and P&L accounts zero after; RE = net income; full-year P&L unchanged after close; each blocker; step-up and permission denials; reopen, re-close, reopen blocked by LOCKED and by next-year CLOSED; manual journal on RE refused by kernel and trigger; `GL_YEAR_END` outside period 13 and subledger module in period 13 refused by trigger; adjustment-period manual request posts to period 13 while period 12 is closed; range, YTD, two-year BS balanced with unclosed prior year; cash flow reconciles; tampered projection blocks period close; two concurrent year closes post one closing journal.
E2E (S16/S04 specs): create fiscal year 2027 and see 13 periods; close year shows blockers; reports range and cash flow visible.

## Owner-only decisions
None new. Reopen approval and close ordering are S21.
