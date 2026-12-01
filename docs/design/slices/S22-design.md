# S22 — Opening Balances, Cutover and Go-Live Gate

Status: IN PROGRESS (backend backbone built, see continuation state below). Rulings: ATH-CR-017 OD-11 ("opening balances enter as approved opening documents that must tie to the opening trial balance before the first period opens") and CR-015-4 (real data blocked until go-live gate, tax review, Owner acceptance).

## Problem

A legal entity going live must bring in: unpaid customer invoices (AR), unpaid supplier bills (AP), valued inventory, received-not-billed stock (GRNI), bank and all other GL balances. These must become **real subledger documents** so that operational flows (receipt allocation, payment release, bill matching, moving-average costing) work on them unchanged — not GL-only plugs. Before operations may post, the cutover must prove itself: five control reconciliations tie, openings are four-eyes approved, tax codes are attested.

## Concepts

**Opening Balance Equity (3300 `Ekuitas Saldo Awal`).** New equity account. Only opening source modules may post to it (kernel-enforced). It absorbs the residual of every opening posting; the opening trial balance ties when total debits = total credits across all opening documents plus the GL-only opening journal. It is never required to net to zero — the residual is the net-asset plug the owner reclassifies to retained earnings with a controlled manual journal if desired.

**Opening run.** Batch document per area: `opening.opening_runs` + `opening.opening_run_lines` (schema `opening` owned by GeneralLedger module). Areas: `AR`, `AP`, `INVENTORY`, `GRNI`, `GL`. Lifecycle: DRAFT → SUBMITTED → APPROVED+POSTED (atomic in one transaction) or REJECTED. Four-eyes: preparer ≠ approver, approver needs `finance.opening.approve` + step-up, same pattern as journal requests and period reopen. Each approved line produces exactly one journal via the kernel with reserved source module `OPENING_BALANCE` and idempotency key `opening:{runId}:{lineId}`.

**Cutover period.** Opening journals post into the entity's first OPEN period, dated at period start. Opening is refused if that period has any non-opening journal already (cutover must precede operations) — except further opening runs.

**Entity operational status.** `core.legal_entities` gains `operational_status` (`CUTOVER`/`LIVE`) + `go_live_at_utc` + `go_live_approved_by`. New entities start in CUTOVER. Migration backfills LIVE for entities that already have journals (demo/dev databases keep working). Kernel refuses operational postings (all source modules except `OPENING_BALANCE`, `MANUAL_GL` opening-period entries? — no: manual journals are operational) for CUTOVER entities with `409 entity_in_cutover`. Exceptions: `OPENING_BALANCE` only.

## Opening documents per area

- **AR line**: customer, external reference (original invoice no., required), original date, amount open, due date. On approval creates a `CustomerInvoice` flagged `opening_run_line_id` (new nullable column), status POSTED, open amount = amount, posting Dr AR-control(1120) / Cr 3300. Receipt allocation works unchanged.
- **AP line**: supplier, external reference, original date, amount open, due date. Creates a `SupplierBill` flagged likewise, status POSTED, posting Dr 3300 / Cr AP-control(2100). Payment release works unchanged. No three-way match for opening bills (no receipt linkage; the match is bypassed by the opening flag, audited on the bill).
- **INVENTORY line**: item, warehouse, quantity, total value (unit cost = value/qty, moving average seed). Creates valued stock + valuation pool rows exactly as valued acceptance does, posting Dr Inventory(1300) / Cr 3300. Negative or zero quantity with nonzero value refused.
- **GRNI line**: supplier, item, warehouse, quantity, value, external receipt reference. Creates a synthetic valued-acceptance receipt flagged opening (bill matching can consume it), posts Dr Inventory(1300) / Cr GRNI(2110). Accountant note: GRNI stock is physically present, so it is part of inventory value; users must not also enter the same stock in INVENTORY lines — the UI groups the areas side by side and the manual UAT covers it.
- **GL line**: account, debit or credit amount, optional partner/item dimensions as allowed. Posts against 3300 as the plug — each GL line is one side; the run journal carries the line plus the 3300 counter-line. Bank balances enter here against bank accounts. Control accounts (AR/AP/Inventory/GRNI/clearing) are refused in GL lines — they must come through their own area runs (kernel control-account rule already blocks manual-style postings; opening GL applies the same rule).

## Go-live gate

`POST /finance/opening/go-live` (new `finance.opening.approve` + step-up, four-eyes vs the preparers is not required — the gate is one decisive act by an authorized approver, but a different user than any opening-run preparer is NOT enforced here since runs are already four-eyes). Refuses with reasons listed unless ALL:

1. Every control reconciliation ties in the cutover period: AR, AP, Inventory, GRNI, clearing — reuse the S16/S21 reconciliation service.
2. No DRAFT/SUBMITTED opening runs remain (nothing half-entered).
3. Every active tax code has provenance `REVIEWED_INTERNAL` (OD-07: the advisor review happens outside the system; an internal accountant attests per tax code with note + timestamp — new `tax.tax_code_attestations` insert-only table, `finance.tax.manage` + step-up).
4. An opening trial balance for the cutover period balances (debits = credits; trivially true since kernel enforces per-journal balance — but the report must show 3300's residual explicitly).
5. Match/approval policies exist — already mandatory from earlier slices (AP tolerances seeded per entity); verify presence.

Going live is irreversible in v1 (no return to CUTOVER; correction path is normal journals).

## Permissions

New: `finance.opening.prepare` (create/submit runs), `finance.opening.approve` (approve runs + go-live). Auto-sensitive as finance.*. Demo: Budi prepare+approve, Siti approve (same pattern as period reopen).

## Schema (M26)

- `opening.opening_runs` / `opening.opening_run_lines` — insert-mostly; status transitions; RLS forced.
- `core.legal_entities` + `operational_status`, `go_live_at_utc`, `go_live_by_user_id`.
- `billing.customer_invoices` + `opening_run_line_id` nullable; `ap.supplier_bills` same; inventory receipt/valuation tables: opening flag column where the receipt GRNI consumption needs it.
- `tax.tax_code_attestations` insert-only.
- Seed account 3300 for existing tenants in migration? No — CoA is tenant data. Migration inserts 3300 for every existing entity that has a CoA (deterministic idempotent INSERT ... SELECT ... WHERE NOT EXISTS) so demo works; new entities get it from the entity-setup template (update template too).

## Kernel changes

1. Reserved source module `OPENING_BALANCE`.
2. Account 3300 restricted: only `OPENING_BALANCE` may post lines to it (check via account number mapping — implement as `IsOpeningEquity` flag on `gl.accounts`? simpler: control-style flag column `opening_equity` boolean, set by seed/template).
3. CUTOVER entity check: refuse non-opening postings.

## API

- `GET/POST /finance/opening/runs`, `GET /finance/opening/runs/{id}`, `POST .../submit`, `POST .../approve` (step-up), `POST .../reject`.
- `GET /finance/opening/status` — per-area summary, reconciliation tie state, tax attestation state, operational status.
- `POST /finance/opening/tax-codes/{id}/attest` (step-up).
- `POST /finance/opening/go-live` (step-up).

## Web

Finance page new tab "Saldo Awal / Opening Balances": area cards with run lists, line entry grids, submit/approve, reconciliation tie panel, tax attestation list, go-live button with blocking reasons. Indonesian + English copy.

## Tests

- PG: opening AR/AP/inventory documents allocate/pay/cost exactly like operational ones; four-eyes; kernel cutover refusal; reconciliation gate; GRNI bill consumption; tax attestation; go-live happy + blocked paths; RLS negative; M26 down/up.
- Unit: run lifecycle transitions, line validation, gate evaluation.
- E2E: new entity → enter openings → attest tax → reconcile → go live → post operational journal.
- Demo seed: demo entities are already LIVE (backfilled); optionally a second demo entity in CUTOVER mid-opening for UAT.

## Deferred

- Opening fixed assets (S33 reuses opening runs with an FA area).
- Opening customer advances / unapplied receipts (S24).
- Return-to-cutover (irreversible v1).


## Implementation deltas (2026-11-30, as built)

1. No `opening_equity` flag column: account 3300 is a normal control account (`IsControlAccount = true`), which blocks manual journals with zero kernel change. `OpeningBalanceService.EnsureOpeningEquityAccountAsync` lazy-creates it (control-flagged) on first opening posting and refuses to use one that is not control-flagged.
2. No entity-creation API exists; entities are provisioned by seeding only. `LegalEntity.Create` therefore takes optional `operationalStatus`, defaulting to LIVE so all existing seed/tests are undisturbed; cutover entities are provisioned explicitly. When an entity-provisioning endpoint arrives it must default to CUTOVER. The M26 backfill marks every entity that already has journals LIVE.
3. Kernel cutover gate exempts `OPENING_BALANCE` and `GL_REVERSAL` (corrections of opening errors during cutover).
4. Tax attestation reuses the existing `TaxCode.ReviewStatus` field: attesting inserts insert-only evidence in `tax.tax_code_attestations` and flips the code to `REVIEWED_INTERNAL` (new `MarkReviewedInternal`).
5. GL-area opening posts one journal per line: the line account against 3300 as counter-line.

## Continuation state (session boundary)

DONE and compiling (full solution builds, M26 round-trip + S04 posting test pass on real PostgreSQL):
- Domain models `OpeningBalanceModels.cs` (runs, lines, attestation), entity operational status + `GoLive`, permissions `finance.opening.prepare`/`finance.opening.approve` in `PermissionCodes.KnownAll`.
- Kernel: `OPENING_BALANCE` source module, cutover gate, reversal exemption.
- `AtheraDbContext` mappings + migration `20261130234402_M26_OpeningBalancesAndGoLive` with RLS/grants/LIVE backfill (pattern copied from M25).
- `OpeningBalanceService`: run create/replace-lines/submit/approve lifecycle with four-eyes, GL-area posting through the kernel, cutover-period resolution (refuses once operational journals exist), tax attestation, go-live evaluation (no open runs, all active tax codes REVIEWED_INTERNAL, five reconciliations RECONCILED via `BuildSnapshotAsync`) and `GoLiveAsync`.

NOT DONE (in rough dependency order):
1. AR area posting: opening invoices. `CustomerInvoice` has mandatory lineage (`SalesOrderId`, invoice lines reference shipment/SO lines). Receivables are 1:1 with invoices (`ux_customer_receivables_invoice`). Approach per design: real CustomerInvoice rows flagged opening with relaxed lineage (make `sales_order_id` nullable or allow empty for opening doc type), zero operational lines, subtotal = amount, tax = 0, posting Dr AR-control / Cr 3300, then create the `CustomerReceivable` exactly as billing does. Check `BillingAndReceivablesCoordinator` for the receivable creation + invoice numbering.
2. AP area posting: same shape for `SupplierBill` (status flow Draft→PendingApproval→Approved→Posted can be shortcut for opening since the run approval IS the four-eyes).
3. INVENTORY area: create valuation pool + stock rows as valued acceptance does (see how `InventoryValuationService`/acceptance posts), Dr Inventory / Cr 3300.
4. GRNI area: synthetic opening receipt consumable by bill matching, Dr Inventory / Cr GRNI. Hardest part; see how GRNI clearing tracks open receipts.
5. Endpoints + contracts in `FinanceEndpoints.cs`/`ReportsEndpoints.cs`: runs CRUD, submit/approve/reject (approve + go-live + attest need step-up like reopen), `GET /finance/opening/status`, OpenAPI export + client regen.
6. `PostOpeningJournalAsync` already accepts `documentId` for linking created subledger documents.
7. Demo seed: a second demo entity in CUTOVER mid-opening for UAT (`operationalStatus: EntityOperationalStatuses.Cutover` in `LegalEntity.Create`).
8. Backend tests (PG): lifecycle, four-eyes, GL area happy path, cutover kernel refusal, go-live blocked/pass, attestation, RLS negatives, M26 round trip.
9. Web UI tab + vitest + e2e.
10. Evidence, state, commit. Backbone committed as wip `4c909c3`.

### Key implementation pointers (researched, do not re-read blindly)

- Invoice posting: `BillingAndReceivablesCoordinator` line ~279 `CustomerInvoice.CreateDraft(...)` — 28 positional args incl. invoice number, doc type, SO lineage, customer snapshots, totals, tax snapshot, idempotency key. Posting at line ~529 posts journal then line ~559 `CustomerReceivable.Create(...)` with the journal id. Opening AR: reuse `CreateDraft` with a sentinel empty-line shape, or better add a dedicated `CustomerInvoice.CreateOpening` factory + relax `sales_order_id` nullability in M27 and skip line rows entirely (posting totals come from header amounts, verify before assuming). Posting must bypass revenue/tax lines: write a dedicated opening posting path (Dr AR-control per mapping / Cr 3300), not the normal billing poster. Receivable number comes from `ReceivableSequence` — reuse the same sequence helper.
- Supplier bills mirror invoices in `AccountsPayable/SupplierBillCoordinator.cs`; opening bills shortcut straight to POSTED because the run approval IS the four-eyes — check what payables record payment release consumes (1:1 with bill?).
- Inventory: `InventoryValuationService.PostAcceptedStockAndValuationAsync` (line ~363) is the valued-acceptance path that creates pool+stock+journal atomically — read it before writing opening inventory; opening needs the same pool/stock rows but journal Dr Inventory/Cr 3300 instead of GRNI. `EnsureAndLockItemTargetsAsync` (line ~272) creates/locks per-item-per-warehouse targets.
- GRNI subledger: no dedicated open-GRNI table found in models by quick grep — check how close-reconciliation computes GRNI subledger balance (`BuildSnapshotAsync` in AccountingReportsService line ~326 area) to learn what "open GRNI" records actually are before designing synthetic receipts.
