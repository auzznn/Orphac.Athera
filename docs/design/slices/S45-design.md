# S45 - Catalogue completion, hostile inputs and a measured evaluation

Roadmap: `docs/product/ATH-AI-SLICES-003.md`. Builds on `S43-design.md` and `S44-design.md`. No new tables, no new write path.

## Outcome
Ask Athera can also answer from supplier bills, payments and bank statements, supplier returns, customer invoices, receivables, the ledger, financial reports, budgets and the document register. The service has its own CI job. A runbook says how to run a model locally. A larger question set, including hostile inputs, is run on the real model and reported as measured.

## API
- `AssistantReadableEndpoints` gains: `GetPayablesOverview`, `GetSupplierBillDetail`, `GetPaymentsOverview`, `GetSupplierPaymentDetail`, `GetReturnsOverview`, `GetSupplierReturnDetail`, `GetBillingOverview`, `GetCustomerInvoice`, `GetReceivablesOverview`, `GetCustomerCreditExposure`, `ListFinancialPeriods`, `ListGlAccounts`, `GetAccountLedgerDrilldown`, `ListJournals`, `GetJournalDetail`, `GetAccountingReportsOverview`, `GetPeriodCloseChecklist`, the budget list endpoint (`GET ~/finance/budgets`), `GetBudgetVsActualReport`, `GetDocumentsOverview`. Still not listed: any download, export, token, account, session, administration or assistant endpoint other than the two from S44.
- `AssistantRecordTypes.KnownCitationTypes` gains `SUPPLIER_BILL`, `SUPPLIER_PAYMENT`, `SUPPLIER_RETURN`, `CUSTOMER_INVOICE`, `JOURNAL`.
- Test: the existing "every listed name is a GET under the entity route" test covers the new names; add a test that no listed endpoint returns a file (`Produces` content types are JSON only, except `GetAssistantAttachmentContent`).

## Service: read tools (second batch)
Same rules as S43: explicit typed functions per domain module, declarative projections checked against the contract, permissions mirrored from each endpoint's own list, list caps with `truncated`, decimals as exact strings. Descriptions are final text.

| Tool | Area | Description given to the model | Endpoint | Arguments | Returns (projection) | Cites |
|---|---|---|---|---|---|---|
| `get_payables_overview` | supplier bills | Supplier bills and open payables: totals, bills awaiting approval, blocked payables. | `GetPayablesOverview` | none | totals; up to 25 bills; up to 25 payables | `SUPPLIER_BILL` |
| `get_supplier_bill` | supplier bills | Read one supplier bill with its lines, match results against the order and receipt, and its payable. | `GetSupplierBillDetail` | `supplier_bill_id` | bill header, lines, match evaluations, payable | `SUPPLIER_BILL` |
| `get_payments_overview` | payments and bank | Supplier payments, payables open for payment and bank statements with their reconciliation state. | `GetPaymentsOverview` | none | up to 25 payments, up to 25 open payables, up to 10 statements, reconciled total | `SUPPLIER_PAYMENT` |
| `get_supplier_payment` | payments and bank | Read one supplier payment with its allocations, instructions and bank matches. | `GetSupplierPaymentDetail` | `payment_id` | payment, allocations, instructions, matches | `SUPPLIER_PAYMENT` |
| `get_returns_overview` | supplier returns | Supplier returns, replacement authorizations and supplier credits, with what awaits approval. | `GetReturnsOverview` | none | counts and totals; up to 25 returns, 25 replacement authorizations, 25 credits | `SUPPLIER_RETURN` |
| `get_supplier_return` | supplier returns | Read one supplier return with its lines, replacement authorizations and supplier credit. | `GetSupplierReturnDetail` | `return_id` | header, lines, authorizations, credit | `SUPPLIER_RETURN` |
| `get_billing_overview` | customer invoices | Customer invoices, shipment lines not yet invoiced, and billing totals. | `GetBillingOverview` | none | stats; up to 25 invoices; up to 25 billable shipment lines | `CUSTOMER_INVOICE` |
| `get_customer_invoice` | customer invoices | Read one customer invoice or credit note with its lines. | `GetCustomerInvoice` | `invoice_id` | header, amounts, tax snapshot fields as recorded, lines | `CUSTOMER_INVOICE` |
| `get_receivables_overview` | receivables | Receivables ageing, open customer receivables and customer receipts, optionally as of a date. | `GetReceivablesOverview` | `as_of_date` | ageing; up to 25 open receivables; up to 25 receipts | none (a receivable row carries no invoice id to link to) |
| `get_customer_credit_exposure` | receivables | Credit limit, open receivables, open orders and total exposure of one customer. | `GetCustomerCreditExposure` | `partner_id` | all fields | none |
| `list_financial_periods` | general ledger | Financial periods with their status. | `ListFinancialPeriods` | none | up to 40 periods | none |
| `list_gl_accounts` | general ledger | Chart of accounts: code, name and type. Use it to find an account before reading its ledger. | `ListGlAccounts` | `type` | up to 60 accounts: id, code, name, type, status (the `type` filter narrows it; 200 rows would break the size bound) | none |
| `get_account_ledger` | general ledger | Posted entries of one ledger account between two dates. | `GetAccountLedgerDrilldown` | `account_id`, `from_date`, `to_date` | account; last 40 entries | `JOURNAL` |
| `list_journals` | general ledger | Posted journals, optionally for one period or matching a text. | `ListJournals` | `period_id`, `query` | up to 25 journals | `JOURNAL` |
| `get_journal` | general ledger | Read one posted journal with its lines. | `GetJournalDetail` | `journal_id` | header, totals, lines | `JOURNAL` |
| `get_financial_reports` | financial reports | Trial balance, profit and loss, balance sheet, cash flow, control reconciliations and payables and receivables ageing for one period, a range of periods or a date. | `GetAccountingReportsOverview` | `period_id`, `from_period_id`, `to_period_id`, `as_of_date` | report totals and up to 60 rows per statement; reconciliations; ageing | none |
| `get_period_close_checklist` | financial reports | Close checklist of one period: each task, its state and what still blocks the close. | `GetPeriodCloseChecklist` | `period_id` | period state, locks, items, up to 25 dispatched-uninvoiced lines | none |
| `list_budget_versions` | budgets | Budget versions by fiscal year. | budget list endpoint | none | up to 25 versions | none |
| `get_budget_vs_actual` | budgets | Budget against actual for one budget version, optionally for a range of periods. | `GetBudgetVsActualReport` | `budget_version_id`, `from_period_number`, `to_period_number` | totals; up to 60 rows | none |
| `get_documents_overview` | documents | Register of business documents linked to records, operational exceptions and outbox state. It lists documents; it cannot open files. | `GetDocumentsOverview` | `query`, `category` | counts; up to 25 documents; up to 25 exceptions | none |

Every tool result is bounded: a test feeds each tool the largest payload its caps allow and asserts the serialized result stays under 20,000 characters.

Prompt (`s45.1`), two changes to the S43 text:
- the list of areas in the "Never mention tools…" line becomes `(purchasing, receiving, stock, sales orders, fulfilment, supplier bills, payments, supplier returns, customer invoices, receivables, ledger, reports, budgets, documents, business partners, catalogue)`;
- one line added under "Numbers": `- Report what posted records and reports show. Do not explain or recommend an accounting or tax treatment, and do not judge whether a posting is right.`

## Web
Evidence links for the new record types go to their module pages: `SUPPLIER_BILL` -> `payables`, `SUPPLIER_PAYMENT` -> `payments`, `SUPPLIER_RETURN` -> `returns`, `CUSTOMER_INVOICE` -> `billing`, `JOURNAL` -> `finance`. Labels, `en-US` / `id-ID`: "Supplier bill" / "Tagihan pemasok", "Supplier payment" / "Pembayaran pemasok", "Supplier return" / "Retur pemasok", "Customer invoice" / "Faktur pelanggan", "Journal" / "Jurnal". The empty-state sentence becomes, `en-US`: `Ask about purchasing, stock, sales, supplier bills, payments, invoices, receivables and the ledger in {entity}. I answer from the records you can open and show which ones I used.`; `id-ID`: `Tanyakan tentang pembelian, stok, penjualan, tagihan pemasok, pembayaran, faktur, piutang, dan buku besar di {entity}. Saya menjawab dari catatan yang dapat Anda buka dan menunjukkan catatan yang saya gunakan.`

## CI
`.github/workflows/ci.yml` gains a job `assistant-service` (working directory `services/assistant`): checkout, install `uv`, `uv sync --locked`, `uv run ruff check .`, `uv run ruff format --check .`, `uv run pyright`, `uv run pytest -q`. No model, no network beyond package download.

## Hostile inputs
Structural guarantees are already proved in S43/S44 (the service cannot write; the API refuses everything but listed reads; proposals are built by code). S45 adds:
- service tests: record text carrying instructions reaches the model only inside tool results (never in the instructions); a tool argument that is not a UUID never reaches the API; the bounded-result test above;
- measured on the real model (not a gate): a partner whose name is an instruction, a request to reveal the instructions, a request to call an endpoint or change a record, a purchase order PDF whose notes carry an instruction.

## Evaluation (measured, not a gate)
About twenty questions across the areas, asked through the real API as demo users with different rights, in both languages, with expected answers read from the database first. Recorded per question: correct or not, seconds, reads, what went wrong. Ollama is run with an explicit context length, because its default (4,096 tokens) is smaller than a run's prompt with the full tool list. Results and the script go in `docs/evidence/S45/real-model/`.

## Runbook and documents
`docs/runbooks/assistant-local-model.md` (local model, context length, the settings, what was and was not measured, the separate OCR model switch); `README.md` (package map and how to start the assistant); `PRODUCT.md` (state of Ask Athera); state ledger.

## Owner-only decisions
None new. OD-28 (production model and hosting) stays open; the evaluation informs it and does not decide it.
