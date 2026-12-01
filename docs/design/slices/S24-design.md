# S24 — AP & AR Completeness

Status: CODE_COMPLETE (T1 engineering pass; PO acceptance pending). Rulings: ATH-CR-017 OD-03, OD-05, OD-06, OD-08, OD-09. Tier: T1 (FINANCIAL CRITICAL).

## Problem

MVP AP and AR cover only PO three-way-match bills, unpaid-bill credits, and receipt allocations against existing invoices. Real SME operations also require non-PO expense bills (utilities, rent, professional services), explicit supplier and customer advances on dedicated control accounts, post-payment supplier refund receivables, AR bad-debt write-offs, a Rp 1,000 bill header rounding policy surfaced at close, structured payment-release evidence, and optional customer credit-limit tracking.

## Design

### New GL Mapping Purposes (`GlMappingPurposes`)
- `SUPPLIER_ADVANCES` (Asset, control account — blocked from manual journals, reconciled in `AccountingReportsService` when mapped).
- `CUSTOMER_ADVANCES` (Liability, control account — blocked from manual journals, reconciled in `AccountingReportsService` when mapped).
- `INVOICE_ROUNDING` (Expense — receives OD-03 header rounding up to Rp 1,000 per bill).

### New / Extended Persistence (`M29_ApArCompleteness`, forced RLS on all new tables)
- `ap.supplier_bills`: add `expense_account_id`, `department_id`, `branch_id`, `project_id`, `evidence_document_id`, `header_rounding_amount` (numeric 18,4, default 0), relax PO check constraint to allow `bill_type = 'NON_PO_EXPENSE'` with `expense_account_id IS NOT NULL AND evidence_document_id IS NOT NULL AND ABS(header_rounding_amount) <= 1000`.
- `ap.supplier_advances` + `ap.supplier_advance_applications` (forced RLS): lifecycle `SUBMITTED -> POSTED` (four-eyes + step-up, Dr Supplier Advances / Cr Bank Main Operating), explicit apply to open `PayableItem` (Dr AP Control / Cr Supplier Advances), explicit refund of unapplied balance (four-eyes + step-up, Dr Bank Main Operating / Cr Supplier Advances).
- `ap.supplier_refund_receivables` (forced RLS): post-payment return/credit on a paid `PayableItem` (OD-05); four-eyes approve posts Dr Supplier Advances / Cr Expense (or credit account); settle records cash received (Dr Bank Main Operating / Cr Supplier Advances).
- `ar.customer_advances` + `ar.customer_advance_applications` (forced RLS): lifecycle `SUBMITTED -> POSTED` (four-eyes + step-up, Dr Bank Main Operating / Cr Customer Advances), explicit apply to open `CustomerReceivable` (Dr Customer Advances / Cr AR Control), explicit refund (four-eyes + step-up, Dr Customer Advances / Cr Bank Outbound Clearing with bank reference).
- `ar.receivable_write_offs` (forced RLS): four-eyes + step-up write-off of open `CustomerReceivable` (Dr Bad Debt Expense / Cr AR Control, reduces `CustomerReceivable.OpenAmount`).
- `cash.supplier_payments`: add nullable `bank_confirmation_document_id` (OD-06 structured evidence verified against `docs.document_records` in tenant/entity).
- `partners.partner_entity_profiles`: add nullable `credit_limit_idr` (OD-09 optional per-customer credit limit).

### Key Invariants & Controls
- All financial postings pass through `GlPostingKernel` with per-document idempotency keys (`ap:nonpo:{billId}`, `ap:adv:{id}`, `ap:adv-apply:{appId}`, `ap:adv-refund:{id}:{seq}`, `ap:refund-rec:{id}`, `ap:refund-settle:{id}`, `ar:adv:{id}`, `ar:adv-apply:{appId}`, `ar:adv-refund:{id}:{seq}`, `ar:writeoff:{id}`).
- Four-eyes (`approver != preparer`) + recent step-up auth required on non-PO bill approval, advance approval/refund, refund-receivable approval, and AR write-off approval.
- Header rounding strictly capped at `|amount| <= 1,000 IDR` (`400 rounding_exceeds_policy_limit`).
- `SUPPLIER_ADVANCES` and `CUSTOMER_ADVANCES` added to `GlMappingPurposes.SubledgerControl` (refused in manual journals) and reconciled against open advance subledgers in `AccountingReportsService`.

### API & Web
- Endpoints mapped under `/api/workspaces/{tenantId}/entities/{entityId}/payables/...` and `.../receivables/...` (`ApArCompletenessEndpoints.cs`):
  - Non-PO expense bills: `POST /payables/expense-bills`, `POST /payables/expense-bills/{id}/approve-post` (step-up).
  - Supplier advances: `GET/POST /payables/advances`, `POST /payables/advances/{id}/approve` (step-up), `POST /payables/advances/{id}/apply`, `POST /payables/advances/{id}/refund` (step-up).
  - Supplier refund receivables: `GET/POST /payables/refund-receivables`, `POST /payables/refund-receivables/{id}/approve` (step-up), `POST /payables/refund-receivables/{id}/settle`.
  - Customer advances: `GET/POST /receivables/advances`, `POST /receivables/advances/{id}/approve` (step-up), `POST /receivables/advances/{id}/apply`, `POST /receivables/advances/{id}/refund` (step-up).
  - AR write-offs: `GET/POST /receivables/write-offs`, `POST /receivables/write-offs/{id}/approve` (step-up).
  - Customer credit limit & exposure: `PUT /receivables/customers/{partnerId}/credit-limit`, `GET /receivables/customers/{partnerId}/credit-exposure`.
  - Payment release (`POST /payments/{id}/release`): optional `bankConfirmationDocumentId` validated in tenant/entity scope.
- Web: compact `ApCompletenessPanel.tsx` on Payables page (non-PO bills, supplier advances, refund receivables) and `ArCompletenessPanel.tsx` on Receivables page (customer advances, write-offs, credit exposure).

## Tests (Tier T1)
- Unit: rounding limit (`<= 1,000`), advance conservation, refund/write-off bounds, four-eyes guards.
- PostgreSQL integration: full lifecycle for non-PO expense bill (with department + attachment + rounding -> payable -> settlement), supplier advance (approve -> apply -> refund + control reconciliation), post-payment supplier refund receivable (approve -> settle), customer advance (approve -> apply -> refund + control reconciliation), AR write-off, payment release with `bankConfirmationDocumentId` (happy + foreign doc 404), customer credit exposure, idempotency replay, self-approval 403, step-up enforcement, RLS negative on all 6 new tables, M29 down/up migration round-trip.
- Neighbor regression filter: `S09|S10|S11|S14|S15|S16`.
- Web checks + focused Vitest + focused Chromium E2E.
