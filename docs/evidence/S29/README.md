# S29 Evidence Packet — Foreign-Currency AP, AR, and Bank

- **Slice:** S29 (Stage 3, Slice 2) — Foreign-currency PO, receipt acceptance (inventory valued in functional currency at receipt rate), supplier bills (PO-matched & non-PO with KMK tax rate), FX bank accounts, supplier payment release & bank clearing with automatic realized FX gain/loss, foreign-currency SO, customer invoices (KMK tax rate), and customer receipts with automatic realized FX on allocation and reversal (OD-18).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (T1) | `PO_ACCEPTANCE_PENDING`
- **Migration:** `20261201150239_M34_ForeignCurrencySubledgers` (relaxed 14 `currency_code = 'IDR'` check constraints to ISO-3, added `WIRE_SWIFT_FX` payment method, added functional-carrying & exchange-rate columns across AP/AR/Cash/Procurement/GL subledgers with safe backfill disabling/re-enabling user immutability triggers inside the migrator transaction; down/up round-trip verified).

## What Changed
- `ProcurementModels.cs`, `PurchaseOrderWorkflowService.cs`, `ReceiptAcceptanceCoordinator.cs`, `GlPostingKernel.cs`, `ReceivingModels.cs`, `GeneralLedgerModels.cs`: foreign-currency POs; valued acceptance converts at approved `ACCOUNTING` rate on acceptance date so inventory stays in functional currency while GRNI and GL lines carry transaction currency & rate.
- `AccountsPayableModels.cs`, `SupplierBillCoordinator.cs`, `ApArCompletenessService.cs`: foreign-currency PO-matched & non-PO bills; GRNI clears at receipt functional cost; AP books at bill-date `ACCOUNTING` rate; foreign taxes use `TAX` (KMK) rate; rate delta posts atomically to `FX_REALIZED_GAIN`/`FX_REALIZED_LOSS`; non-PO Rp 1,000 rounding cap evaluated in functional currency.
- `CashModels.cs`, `SupplierPaymentModels.cs`, `SupplierSettlementCoordinator.cs`, `BankReconciliationCoordinator.cs`: foreign-currency bank accounts, `WIRE_SWIFT_FX`, same-currency payment enforcement, proportional historical AP functional clearing with final-settlement dust sweep, atomic realized FX gain/loss on release and bank match.
- `SalesOrderModels.cs`, `SalesOrderCoordinator.cs`, `BillingAndReceivablesModels.cs`, `BillingAndReceivablesCoordinator.cs`, `CustomerReceiptsModels.cs`, `CustomerReceiptsCoordinator.cs`: foreign-currency SO/Invoice/Receivable/Receipt, KMK output tax rate, same-currency allocation enforcement, atomic realized FX settlement journal (`settlement_fx_journal_id`) reversed automatically on receipt reversal.
- `AccountingReportsService.cs`: `AR_TRADE_CONTROL`, `AP_TRADE_CONTROL`, and `BANK_OUTBOUND_CLEARING` reconcile against functional subledger carrying balances.
- `PaymentsAndBankingContracts.cs`, `PaymentsAndBankingEndpoints.cs`, `ApArCompletenessEndpoints.cs`, OpenAPI/TS client regen, `payments/page.tsx` (`WIRE_SWIFT_FX` + bank currency display).

## Verification (T1)
| Check | Result |
|---|---|
| `dotnet build Orphac.Athera.sln` | PASS (0 warnings, 0 errors) |
| `ef migrations has-pending-model-changes` | PASS (clean) |
| `S29ForeignCurrencySubledgersUnitTests` | PASS (2/2) |
| `S29ForeignCurrencySubledgersPostgresTests` (full USD P2P + O2C + KMK tax + realized FX + bank match + receipt reversal + all control reconciliations + M34 round-trip) | PASS (1/1) |
| T1 neighbor PG regression (`S05|S07|S09|S11|S12|S14|S15|S16|S24|S28`) | PASS (43/43; 42/43 initial caught M34 backfill vs posted-invoice immutability trigger on `S24_API_02`, fixed & rerun 2/2 green) |
| Web `api:check`, `typecheck`, `lint`, `build` | PASS (0 errors) |
| Web Vitest | PASS (30 files, 103/103) |
| Focused Chromium E2E (`s11` + `s14` on fresh PG) | PASS (2/2, 25.9s) |

## Manual UAT Script
1. Ensure `USD` currency and approved `ACCOUNTING` + `TAX` rates exist on Finance -> Currencies.
2. Map `FX_REALIZED_GAIN` and `FX_REALIZED_LOSS` in Finance -> Account Mappings.
3. Configure a `USD` bank account in Payments -> Bank Accounts and confirm currency code displays (`USD`) and `SWIFT / FX Wire` method is available on proposals.
4. Post a USD PO -> Receipt Acceptance -> Supplier Bill -> Payment Release -> Bank Match, and USD SO -> Invoice -> Customer Receipt -> Allocation; verify Reports -> Control Reconciliations all show `RECONCILED` and P&L shows realized FX gain/loss.

## Deferred / Governance
- Full `.NET` and full Chromium E2E Stage 3 boundary gate runs after S30.
- Product Owner acceptance remains `PENDING`.
