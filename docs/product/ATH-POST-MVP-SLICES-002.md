# ATH-POST-MVP-SLICES-002 - Post-MVP accounting roadmap (NetSuite feature parity)

Version 0.2 | 2026-11-30 | Status: **Authorized for engineering under delegated ruling `ATH-CR-017` (ATH-CR-016 Option A); Owner acceptance pending per slice.** S39 and S41 are BLOCKED.

## Purpose
The Owner instructed (session of 2026-11-30) that Athera moves past the MVP and that every accounting capability previously excluded is now in scope. This roadmap extends `ATH-MVP-SLICES-001` (S00-S18) with S19-S42. The reference for feature shape is Oracle NetSuite's published accounting behaviour; Athera's own invariants (`AGENTS.md` 1-12) stay binding and win wherever the two differ.

Scope of "everything excluded": the six gaps found inside the MVP scope and the eleven capability groups the PRD deferred (multi-currency and revaluation, intercompany and consolidation, multi-book, budgets, revenue recognition, fixed assets, recurring journals, dimensions, FIFO/LIFO/standard costing, tax periods and filing, bank integration). Non-accounting PRD exclusions (MES/APS, HR/payroll, POS, storefront, AI assistant) are **not** included here.

## Starting position (verified in code, 2026-11-30)
- S00-S18 are CODE_COMPLETE with engineering PASS; Owner acceptance is 0/19 and the release gate is blocked on `ATH-CR-015`.
- Ledger is single-currency (IDR enforced in `GlPostingKernel`), single-book, one legal entity per posting, moving-average costing only.
- Reports compute from raw journal lines in memory; there is no period-balance projection, no fiscal-year boundary and no retained-earnings logic.
- Manual journals post immediately with one permission, can hit control accounts, and accept a client-chosen source module.
- Periods close in any order; reopening does not cascade.

## Stages and slices
Migration numbers continue from M23 and are independent of slice numbers.

### Stage 0 - Governance gate (no code)
| Item | Outcome |
|---|---|
| G0.1 | DONE 2026-11-30: `ATH-CR-016` ruled Option A under delegation (`ATH-CR-017`). |
| G0.2 | DONE 2026-11-30: `ATH-CR-015` ruled path by path (`ATH-CR-017` section 4). Real data stays blocked until the S22 go-live gate. |
| G0.3 | DONE 2026-11-30: `AGENTS.md` and `ATH-PO-GOVERNANCE-001` workstream range, `ATH-OPEN-DECISIONS-001` (rulings and OD-14..OD-25). The PRD file is not reissued; `ATH-CR-017` records which section 5 exclusions it supersedes. |

### Stage 1 - Ledger hardening (fixes gaps inside MVP scope; prerequisite for all later stages)
| Slice | Name | NetSuite behaviour mirrored | Depends on | Athera outcome | Risk |
|---|---|---|---|---|---|
| S19 | Controlled manual journals | Journal approval preference, reversing journals | S04, S02 | Manual journals use a reserved source module the client cannot choose; subledger source modules are kernel-reserved; control accounts reject manual lines; draft -> submit -> independent approve -> post; optional dated auto-reversal | FINANCIAL CRITICAL |
| S20 | Fiscal years, period balances and statements | Automatic year-end close, period-ranged reports, cash flow statement | S16, S19 | Fiscal-year record; `gl` period-balance projection written in the posting transaction and reconciled to lines; P&L by period, range and year-to-date; retained earnings computed at the fiscal-year boundary, with posted closing journals as an entity policy; adjustment period; indirect cash flow statement | FINANCIAL CRITICAL |
| S21 | Close management | Lock A/P, Lock A/R, Lock All, period close checklist, GL audit numbering | S20 | Per-area soft locks with an override permission; ordered checklist with stored task evidence; prior periods must be closed first; reopening reopens later periods and invalidates their close reviews; gapless audit numbering assigned at close; dispatched-uninvoiced check; LOCKED stays permanent | FINANCIAL CRITICAL |
| S22 | Opening balances and cutover | Opening Balance equity account, historical imports | S20, S21 | Opening journal plus opening AR/AP items, inventory pools, GRNI and bank balances as source-linked documents; five control reconciliations must tie before the cutover period opens; four-eyes; go-live gate refuses unreviewed tax codes or match policy | FINANCIAL CRITICAL |

### Stage 2 - Single-entity completeness (IDR)
| Slice | Name | NetSuite behaviour mirrored | Depends on | Athera outcome | Risk |
|---|---|---|---|---|---|
| S23 | Dimensions | Departments, classes, locations, custom segments, mandatory preferences | S19 | Tenant-defined dimensions with entity eligibility; carried on source-document lines and journal lines; mandatory rules per account type; statements filtered and grouped by dimension | Data integrity |
| S24 | AP and AR completeness | Expense bills, vendor prepayments, customer deposits, customer refunds, write-offs | S23 | Non-PO expense bills with approval; supplier advances and Customer Advances on their own control accounts; returns after payment; refund of unapplied funds; rounding policy (Rp 1,000); structured payment-release evidence | FINANCIAL CRITICAL |
| S25 | Inventory adjustments, counts and in-transit | Inventory adjustment, inventory count, transfer orders with Inventory In Transit | S08, S20 | Approved quantity/value adjustments and count variances post stock, valuation and GL atomically; in-transit account for transfers between warehouses | FINANCIAL CRITICAL |
| S26 | Recurring journals, allocations and statistical accounts | Memorized journals, allocation schedules, statistical accounts, dynamic allocation | S19, S23 | Scheduled journal templates posted by a worker through the approval path; fixed and statistical-weight allocations; non-monetary statistical ledger excluded from the trial balance | Financial |
| S27 | Budgets | Budgets per fiscal year, budget categories, Budget vs. Actual | S20, S23 | Versioned budgets by account, period and dimension; budget-vs-actual report; budgets never post | Reporting |

### Stage 3 - Multi-currency
| Slice | Name | NetSuite behaviour mirrored | Depends on | Athera outcome | Risk |
|---|---|---|---|---|---|
| S28 | Currency foundation | Currency records, exchange-rate tables, base currency fixed after first use | S20 | Currency master, effective-dated rates by rate type; journal lines carry transaction amount, rate and functional amount; functional currency immutable once an entity has a posting | FINANCIAL CRITICAL |
| S29 | Foreign-currency AP, AR and bank | Foreign-currency transactions, automatic realized gain/loss on settlement | S28, S24 | Foreign-currency PO, bill, invoice, payment and receipt; inventory valued in functional currency at the receipt rate; realized FX posted in the settlement transaction; foreign-currency bank accounts | FINANCIAL CRITICAL |
| S30 | Period-end revaluation | Revalue Open Foreign Currency Balances | S29, S21 | Revaluation run for open AR/AP and monetary accounts at the period-end rate as a close-checklist task; idempotent per period and account; rerun required for later periods after a reopen | FINANCIAL CRITICAL |

### Stage 4 - Costing methods
| Slice | Name | NetSuite behaviour mirrored | Depends on | Athera outcome | Risk |
|---|---|---|---|---|---|
| S31 | Layered costing | FIFO alongside moving average; lot and unit identification for traceability (OD-19 clarification) | S25 | Costing method per item, immutable after the first valued movement; FIFO layers consumed in recorded sequence; receipt-level price-difference apportionment (DEC-P2P-013) | FINANCIAL CRITICAL |
| S32 | Standard cost and landed cost | Standard costing variances, landed cost allocation | S31, S29 | Standard cost versions, purchase price variance at receipt, revaluation journal on standard change; landed cost allocated by quantity, value or weight into inventory | FINANCIAL CRITICAL |

### Stage 5 - Assets and recognition
| Slice | Name | NetSuite behaviour mirrored | Depends on | Athera outcome | Risk |
|---|---|---|---|---|---|
| S33 | Fixed assets | Fixed Assets Management: asset types, depreciation methods, disposal, revaluation, tax methods | S24, S26 | Asset register created from bills or journals; straight-line, declining-balance, sum-of-years and usage methods; monthly depreciation run; disposal and impairment write-down, no upward revaluation (OD-20); separate fiscal depreciation schedule that does not post | FINANCIAL CRITICAL |
| S34 | Revenue and expense recognition | Revenue arrangements, elements, rules and plans; deferred revenue; amortization | S24, S21 | Recognition plans from invoice or fulfilment lines; deferred revenue and unbilled receivable accounts; prepaid expense amortization; month-end recognition run as a close task | FINANCIAL CRITICAL |

### Stage 6 - Multi-entity and multi-book
| Slice | Name | NetSuite behaviour mirrored | Depends on | Athera outcome | Risk |
|---|---|---|---|---|---|
| S35 | Entity hierarchy and intercompany | Subsidiary hierarchy, intercompany accounts, advanced intercompany journals | S28, S23 | Parent/child entities inside one tenant; tenant-level base period calendar; intercompany journals and paired PO/SO that balance inside each entity; actor needs grants on every entity touched | SECURITY + FINANCIAL CRITICAL |
| S36 | Consolidation and elimination | Consolidated exchange rates (current, average, historical), CTA, intercompany elimination | S35, S30 | Consolidated trial balance, balance sheet and P&L; translation by account rate type with computed CTA; elimination journals in an elimination entity as a close task | FINANCIAL CRITICAL |
| S37 | Multi-book | Accounting books, book-specific journals, adjustment-only books, per-book close | S21, S28 | Adjustment-only books (first use: fiscal corrections); period status per book. Full secondary books not built (OD-23) | FINANCIAL CRITICAL |

### Stage 7 - Tax and statutory
| Slice | Name | NetSuite behaviour mirrored | Depends on | Athera outcome | Risk |
|---|---|---|---|---|---|
| S38 | Tax periods and statutory reports | Tax periods, tax reports | S24, S21 | Tax periods with their own lock; PPN input/output and PPh withholding registers from posted determinations; evidence completeness report; export files only | Statutory |
| S39 | Filing integration (gated) | Localization filing tools | S38 | Submission to the tax authority's channel through a named provider; a filing is recorded as filed only on the provider's acknowledgement | OWNER-GATED |

### Stage 8 - Banking
| Slice | Name | NetSuite behaviour mirrored | Depends on | Athera outcome | Risk |
|---|---|---|---|---|---|
| S40 | Statement formats and matching rules | Bank data import, system and user matching rules, auto-create rules, reconcile account statement | S29 | Parsers for standard statement formats; ordered matching rules; auto-create for bank charges and interest; reconciliation statement tied to the closing balance | Financial |
| S41 | Bank connectivity (gated) | Bank Feeds, electronic payments | S40 | Scheduled statement retrieval and payment-file submission through a named provider; submission is not settlement (invariant 10 unchanged) | OWNER-GATED |

### Stage 9 - Release gate 2
| Slice | Name | Depends on | Outcome |
|---|---|---|---|
| S42 | Cross-feature UAT, upgrade and release readiness | All prior | Upgrade of an S18 database through every migration; end-to-end multi-entity, multi-currency close; performance targets on period balances; unsigned Owner acceptance dossier |

## Dependency order
`G0 -> S19 -> S20 -> S21 -> S22`, then Stage 2. Stage 3 precedes Stages 5 and 6 because it changes the journal-line shape. Stage 4 needs only S25 (S32 also needs S29). Stages 7 and 8 need only S24/S21 and S29 and may run beside Stages 4-6. S39 and S41 never start without their own signed CR.

## Engineering rulings that apply to every slice
1. `GlPostingKernel` remains the only ledger writer. New subledgers post through it with their own reserved source module.
2. Journal tables change by additive columns only. The payload hash gains a version so historical idempotent replays still verify.
3. A journal balances in functional currency; transaction-currency amounts are carried, never used for the balance check.
4. Book and period status are checked in both the kernel and the PostgreSQL constraint trigger, as today.
5. Costs are never recalculated in place. Backdated or corrective cost effects are linked valuation adjustments.
6. Every projection (period balances, consolidated balances) is rebuilt from the ledger in a test and compared at close.
7. Every new table has forced RLS, composite tenant/entity keys and a negative test with the low-privilege role.
8. Per-slice execution, evidence and status tracking follow `AGENTS.md` unchanged.

## Deliberate differences from NetSuite
| NetSuite | Athera | Reason |
|---|---|---|
| Posted transactions editable in open periods unless GL Impact Locking is on | Always immutable; corrections are linked compensating postings | Invariant 6 |
| Quick Close marks checklist tasks complete without running them | Not offered | Close evidence must be real |
| Negative inventory allowed, costed at last purchase price | Forbidden unless the Owner rules otherwise (OD-10) | `ATH-CR-005` |
| Backdated transactions trigger cost recalculation | Linked valuation adjustment | Invariant 6 |
| Custom GL lines and custom transaction types (SuiteGL) | Not planned | PRD principle 5, configuration over forks |
| Payroll lock | Not applicable | No payroll module |
| LIFO costing | Not built | OD-19: IAS 2 and Indonesian tax law accept only average and FIFO |
| Fixed-asset upward revaluation | Not built | OD-20: cost model only |
| Full parallel secondary books | Not built | OD-23: adjustment-only books cover the need |

## New decisions OD-14..OD-25 (all ruled in `ATH-CR-017` section 5)
| ID | Decision | Blocks |
|---|---|---|
| OD-14 | Manual-journal approval thresholds; whether any role may post to control accounts | S19 |
| OD-15 | Computed vs posted year-end close; retained-earnings account; adjustment period | S20 |
| OD-16 | Soft-lock override roles; sequential close and cascade reopen confirmed | S21 |
| OD-17 | Dimension set and mandatory rules | S23 |
| OD-18 | Rate source and rate types; revaluation reversal method; FX gain/loss accounts | S28-S30 |
| OD-19 | Permitted costing methods (ruled: moving average and FIFO; no LIFO), negative-stock ruling | S31-S32 |
| OD-20 | Asset classes, useful lives, fiscal depreciation groups (tax advisor) | S33 |
| OD-21 | Revenue recognition policy and triggers | S34 |
| OD-22 | Ownership percentages, non-controlling interest, elimination and translation policy | S35-S36 |
| OD-23 | Purpose and number of accounting books | S37 |
| OD-24 | Statutory report set, filing channel and provider | S38-S39 |
| OD-25 | Bank provider, formats, who may submit payment files | S40-S41 |

Existing open decisions are resolved inside these slices: OD-03, OD-08 and OD-09 in S24; OD-10 in S25 and S31; OD-11 in S22; OD-13 in S20-S21. Until a decision is signed the affected path follows the register's rule: build reversible prerequisites, block the posting path.

## Stage exit rule
A stage is complete when each slice has CODE_COMPLETE and engineering PASS with evidence under `docs/evidence/Sxx/`, the full `dotnet test` and E2E suites pass on a fresh PostgreSQL, and its Owner decisions are listed as signed or BLOCKED. Owner acceptance stays PENDING until signed. The next stage may start only on slices with no unresolved Owner decision.
