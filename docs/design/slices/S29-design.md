# S29 — Foreign-Currency AP, AR, and Bank (Stage 3, Slice 2)

Status: **CODE_COMPLETE / ENGINEERING_PASS (T1)** | Migration: `M34_ForeignCurrencySubledgers` | Verification tier: **T1 FINANCIAL CRITICAL** | Delegated ruling: `ATH-CR-017` (OD-18)

## Purpose
Enable foreign-currency purchase orders, valued receipt acceptances (inventory valued in functional currency at the receipt rate), foreign-currency supplier bills (PO-matched and non-PO), foreign-currency bank accounts, supplier payments with automatic realized FX gain/loss on release and bank clearing, foreign-currency sales orders, customer invoices, and customer receipts with automatic realized FX gain/loss on allocation while preserving exact functional-currency control reconciliations.

## Accounting Rules (OD-18 / IAS 21)
1. **Inventory at receipt rate:** Foreign-currency PO lines are converted at the approved `ACCOUNTING` rate effective on `AcceptanceDate`. `ValuationPool` and `ValuationEntry` stay in legal-entity functional currency (`IDR`). `ReceiptAccrual` records both functional accrued amount and original `TransactionCurrencyCode` + `ExchangeRate`.
2. **Supplier bills (PO & Non-PO):**
   - Converted at approved `ACCOUNTING` rate effective on `InvoiceDate` (and `TAX` KMK rate when foreign-currency PPN/PPh tax > 0).
   - For PO-matched FX bills: GRNI clears at receipt-date functional cost; AP liability posts at bill-date functional amount; receipt-to-bill exchange rate difference posts to `FX_REALIZED_GAIN` / `FX_REALIZED_LOSS`; genuine transaction-currency unit-price variance follows DEC-P2P-013 at receipt rate.
   - For non-PO FX expense bills: expense & header rounding (rounding cap evaluated in functional currency <= Rp 1,000) convert at `InvoiceDate` `ACCOUNTING` rate.
3. **Payables & Supplier Payment Release:**
   - `PayableItem` stores transaction-currency balances alongside `ExchangeRate` and functional-currency carrying balances (`FunctionalNetPayableAmount`, `FunctionalPaidAmount`, `FunctionalCreditedAmount`, `FunctionalRemainingOpenAmount`).
   - Bank accounts (`cash.bank_accounts`) accept any active tenant currency (`CurrencyCode`); `PaymentMethods` adds `WIRE_SWIFT_FX`.
   - Same-currency enforcement: payment bank account currency must match payable currency (`409 currency_mismatch`).
   - On payment release: approved `ACCOUNTING` rate on `PostingDate` translates payment outflow; AP settles at historical functional carrying value (proportional on partial payments, sweeping remaining functional balance on final settlement so zero rounding dust remains); difference posts atomically to `FX_REALIZED_GAIN` / `FX_REALIZED_LOSS`.
   - On bank statement match: outbound clearing clears at release functional value vs bank GL at statement match rate; any delta posts to `FX_REALIZED_GAIN` / `FX_REALIZED_LOSS`.
4. **Sales Orders, Customer Invoices & Receipts:**
   - `SalesOrder` accepts any active tenant currency; `CustomerInvoice` converts at approved `ACCOUNTING` rate on `InvoiceDate` (and `TAX` KMK rate for output PPN, posting BI-vs-KMK tax translation delta to realized FX so journal balances cleanly in functional currency).
   - `CustomerReceivable` stores transaction-currency balances alongside `ExchangeRate` and functional carrying balances (`FunctionalOriginalAmount`, `FunctionalCreditedAmount`, `FunctionalReceivedAmount`, `FunctionalOpenAmount`).
   - `CustomerReceipt` inherits bank account currency, converts at `ReceiptDate` `ACCOUNTING` rate, stores functional receipt/allocated/unapplied balances.
   - Same-currency enforcement on receipt allocation (`409 currency_mismatch`); difference between receipt functional value consumed and receivable historical functional value posts atomically to a linked settlement FX journal (`settlement_fx_journal_id` on `ReceiptAllocation`), reversed automatically if the receipt is reversed.
5. **Control Reconciliations (`AccountingReportsService`):**
   - `AR_TRADE_CONTROL`, `AP_TRADE_CONTROL`, and `BANK_OUTBOUND_CLEARING` reconcile functional GL balances against functional subledger carrying sums (`FunctionalOpenAmount - FunctionalUnappliedAmount`, `FunctionalRemainingOpenAmount`, `FunctionalRemainingClearingAmount`).

## Migration (`M34_ForeignCurrencySubledgers`)
- Relax hardcoded `currency_code = 'IDR'` check constraints to `currency_code ~ '^[A-Z]{3}$'` across commercial/monetary tables; add `WIRE_SWIFT_FX` to `ck_supplier_payments_method`.
- Add additive FX & functional-carrying columns across `gl.receipt_accruals`, `procurement.valued_acceptances`, `ap.supplier_bills`, `ap.payable_items`, `ap.supplier_payments`, `ap.payment_allocations`, `billing.customer_invoices`, `ar.customer_receivables`, `ar.customer_receipts`, `ar.receipt_allocations`.
- Backfill all existing rows (`exchange_rate = 1`, functional columns = transaction columns) so S00–S28 data and control reconciliations remain invariant.

## Verification (T1)
- Unit: `S29ForeignCurrencySubledgersUnitTests.cs` (realized FX gain/loss math, partial settlement dust sweep, KMK tax delta, currency mismatch).
- Real PostgreSQL: `S29ForeignCurrencySubledgersPostgresTests.cs` (end-to-end USD PO -> receipt -> bill -> USD bank -> payment release -> bank match; end-to-end USD SO -> invoice -> receipt -> allocation -> reversal; control reconciliations `RECONCILED`; hostile missing-rate & currency-mismatch checks; idempotent replay; M34 down/up round-trip).
- Neighbor PG regression: `S05|S07|S09|S11|S12|S14|S15|S16|S24|S28`.
- Web: `api:check`, `typecheck`, `lint`, Vitest (`s29-fx-subledgers.test.tsx`), `build`, focused Chromium E2E (`e2e/s11-payments-bank-reconciliation.spec.ts` / `e2e/s14-billing-ar.spec.ts`).

## Governance
- Delegated policy OD-18; Product Owner acceptance remains `PENDING`.
