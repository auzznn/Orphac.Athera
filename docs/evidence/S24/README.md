# Evidence Packet — Slice S24: AP & AR Completeness

- **Base commit:** `e2a5126` (S23 state log).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (Tier T1) | **Product Owner Acceptance:** `PENDING`
- **Design:** [S24-design.md](../../design/slices/S24-design.md)
- **Rulings:** [ATH-CR-017](../../decisions/ATH-CR-017-delegated-accounting-rulings.md) OD-03, OD-05, OD-06, OD-08, OD-09 (delegated, not signed by the Owner)

## What S24 delivers

- **New GL control & policy mappings.** `SUPPLIER_ADVANCES` (Asset control), `CUSTOMER_ADVANCES` (Liability control) — both blocked from manual journals in `GlPostingKernel` and reconciled in `AccountingReportsService` when mapped — plus `INVOICE_ROUNDING` (Expense).
- **Non-PO expense bills (OD-08 + OD-03).** `POST /payables/expense-bills` and `.../approve-post` (four-eyes + step-up): requires active Expense GL account, Department dimension (S23), attached `BusinessDocument`, and enforces header rounding `|amount| <= Rp 1,000` (`400 rounding_exceeds_policy_limit`); creates a `PayableItem` payable via normal payment release.
- **Supplier advances (OD-08) & Post-payment refund receivables (OD-05).** `ap.supplier_advances`, insert-only `ap.supplier_advance_applications`, and `ap.supplier_refund_receivables` (all forced RLS): four-eyes approve -> apply to open `PayableItem` / refund unapplied balance; post-payment supplier return creates refund receivable settled by bank receipt; reconciled to `SUPPLIER_ADVANCES`.
- **Customer advances & AR write-offs (OD-09).** `ar.customer_advances`, insert-only `ar.customer_advance_applications`, and `ar.receivable_write_offs` (all forced RLS): four-eyes approve -> apply to open `CustomerReceivable` / refund unapplied balance; four-eyes + step-up write-off reduces `CustomerReceivable.OpenAmount` against bad-debt expense.
- **Payment release evidence (OD-06) & Customer credit exposure (OD-09).** `SupplierPayment.BankConfirmationDocumentId` validated against `BusinessDocuments` in tenant/entity scope (`404 bank_confirmation_document_not_found`); `PartnerEntityProfile.CreditLimitIdr` + `PUT /receivables/customers/{id}/credit-limit` & `GET .../credit-exposure`.
- **Migration:** `20261201125657_M29_ApArCompleteness` (6 new tables with forced RLS; insert-only runtime privileges on application logs).
- **Web UI:** `ApCompletenessPanel` (Payables) and `ArCompletenessPanel` (Receivables).

## Verification (Tier T1)

| Check | Command | Result |
|---|---|---|
| .NET build & EF drift | `dotnet build Orphac.Athera.sln` + `ef migrations has-pending-model-changes` | PASS (0 warnings, 0 errors, no drift) |
| S24 unit + PG tests | `dotnet test --filter S24` | PASS: 2/2 unit, 2/2 real PG (four-eyes, step-up, idempotency, reconciliations, RLS negatives, insert-only, M29 round-trip) |
| T1 neighbor PG regression | `dotnet test --filter "S09|S10|S11|S14|S15|S16"` | PASS: 26/26 real PG |
| OpenAPI + Web checks | `--export-openapi`, `api:generate`, `api:check`, `typecheck`, `lint`, `vitest --maxWorkers=2`, `next build` | PASS (26 files, 99/99 Vitest) |
| Focused Chromium E2E | `scripts/dev/e2e-fresh-db.sh e2e/s09-supplier-bills-ap.spec.ts e2e/s15-receivables-aging.spec.ts` | PASS: 3/3 |

## Manual UAT script

1. Configure GL mappings `SUPPLIER_ADVANCES`, `CUSTOMER_ADVANCES`, and `INVOICE_ROUNDING`; verify manual journal to `SUPPLIER_ADVANCES` is refused.
2. Submit a non-PO expense bill with department, attached PDF, and Rp 300 rounding; verify self-approval is blocked and independent approver posts Dr Expense + Rounding / Cr AP.
3. Submit and approve a supplier advance, apply part to the payable, verify `SUPPLIER_ADVANCES` reconciliation ties in Reports, and refund the remainder.
4. Submit and approve a customer advance, apply to an open AR receivable, and four-eyes approve a write-off for any remaining balance.
5. Release a supplier payment attaching a valid `bankConfirmationDocumentId` and verify invalid document IDs return 404.

## Deferred

- Full `.NET` + full Chromium E2E runs at Stage 2 boundary (after S27) per `ATH-POST-MVP-DELIVERY-PLAN.md`.
