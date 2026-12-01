# S28 — Currency Foundation (Stage 3, Slice 1)

Status: **CODE_COMPLETE / ENGINEERING_PASS (T1)** | Migration: `M33_CurrencyFoundation` | Verification tier: **T1 FINANCIAL CRITICAL** | Delegated ruling: `ATH-CR-017` (OD-18)

## Purpose
Introduce multi-currency master data, effective-dated exchange rates with independent four-eyes approval (`ACCOUNTING` / BI middle rate and `TAX` / KMK statutory rate), functional currency immutability after an entity's first posted journal, and additive transaction-currency columns on GL journals with versioned payload hashing (`v3`).

## Module Ownership & Schema (`gl`, `platform`)
1. `gl.currencies` (tenant-scoped, forced RLS, PK `(tenant_id, currency_code)`):
   - `currency_code char(3)`, `name`, `symbol`, `decimal_places` (`0..4`, default `2`), `status` (`ACTIVE`/`INACTIVE`), audit timestamps & `version`.
   - Entity functional currency (default `IDR`) is lazily treated as active when absent so historical S00–S27 tests remain undisturbed.
2. `gl.exchange_rates` (tenant-scoped, forced RLS, PK `exchange_rate_id`, AK `(tenant_id, exchange_rate_id)`):
   - `from_currency_code char(3)`, `to_currency_code char(3)`, `rate_type` (`ACCOUNTING` | `TAX`), `effective_date date`, `rate numeric(18,8)` (`> 0`), `source_reference`, `status` (`DRAFT` | `APPROVED` | `REJECTED`), `created_by_user_id`, `approved_by_user_id`, `approved_at_utc`, `rejection_reason`, timestamps, `version`.
   - Four-eyes check constraint: `status <> 'APPROVED' OR (approved_by_user_id IS NOT NULL AND approved_by_user_id <> created_by_user_id)`.
   - Partial unique index on `(tenant_id, from_currency_code, to_currency_code, rate_type, effective_date) WHERE status = 'APPROVED'`.
   - No automatic external rate fetching (OD-18); rates are entered or uploaded and independently approved.
3. Additive columns:
   - `gl.journal_entries`: nullable `transaction_currency_code char(3)`, nullable `exchange_rate numeric(18,8)`. Header `currency_code` stays functional currency so all existing reporting and `period_account_balances` triggers remain invariant.
   - `gl.journal_lines` & `gl.journal_request_lines`: nullable `transaction_currency_code char(3)`, `exchange_rate numeric(18,8)`, `transaction_debit_amount numeric(18,4)`, `transaction_credit_amount numeric(18,4)`.
   - `gl.accounts`: nullable `currency_code char(3)` and `revalue_at_period_end boolean NOT NULL DEFAULT false` (to flag monetary foreign-currency GL accounts for S30 while blocking non-monetary categories).
4. Functional currency immutability (`platform.legal_entities`):
   - `LegalEntity.SetFunctionalCurrency(currencyCode, nowUtc)` + service guard + PostgreSQL `BEFORE UPDATE` trigger `trg_legal_entity_functional_currency_immutable` raising `functional_currency_immutable` whenever any posted journal exists in `gl.journal_entries` for `(tenant_id, legal_entity_id)`.
5. GL mapping purposes (`GlMappingPurposes`):
   - `FX_REALIZED_GAIN` (`REVENUE`/`EXPENSE`), `FX_REALIZED_LOSS` (`EXPENSE`), `FX_UNREALIZED_GAIN` (`REVENUE`/`EXPENSE`), `FX_UNREALIZED_LOSS` (`EXPENSE`).

## Kernel & Hash Compatibility
- `GlPostingHash` & `JournalRequestPayloadHash`:
  - Existing v1 (no dimensions, no FX) and v2 (dimensions, no FX) hashes are preserved bit-for-bit.
  - When any line specifies `TransactionCurrencyCode`, append `|v3` and include per-line `TransactionCurrencyCode|ExchangeRate:F8|TransactionDebitAmount:F4|TransactionCreditAmount:F4`.
- `GlPostingKernel.PostJournalAsync`:
  - Balances strictly in functional currency (`DebitAmount == CreditAmount`).
  - Validates any foreign `TransactionCurrencyCode` against active `gl.currencies`, verifies `ExchangeRate > 0`, verifies non-revaluation line functional amount matches `round(txAmount * rate, 4)` within `0.01` tolerance.
  - Reversals propagate `TransactionCurrencyCode`, `ExchangeRate`, and inverted `TransactionDebitAmount` / `TransactionCreditAmount`.

## API & Permissions
- `GET/POST /api/workspaces/{tenantId}/entities/{entityId}/finance/currencies` (`finance.read` / `finance.config.manage`)
- `PUT /api/workspaces/{tenantId}/entities/{entityId}/finance/currencies/{currencyCode}` (`finance.config.manage`)
- `GET/POST /api/workspaces/{tenantId}/entities/{entityId}/finance/exchange-rates` (`finance.read` / `finance.config.manage` or `finance.journal.post`)
- `POST /api/workspaces/{tenantId}/entities/{entityId}/finance/exchange-rates/{rateId}/decide` (`finance.journal.approve` or `finance.period.approve`, four-eyes enforced)
- `GET /api/workspaces/{tenantId}/entities/{entityId}/finance/exchange-rates/resolve` (`finance.read`)
- `PUT /api/workspaces/{tenantId}/entities/{entityId}/finance/functional-currency` (`finance.config.manage`)

## Verification (T1)
- Unit: `S28CurrencyFoundationUnitTests.cs` (v1/v2/v3 payload hash compatibility, currency/rate validation, four-eyes transitions, conversion math, functional currency change rules).
- Real PostgreSQL: `S28CurrencyFoundationPostgresTests.cs` (currency CRUD, four-eyes rate approval + self-approval refusal, `ACCOUNTING` vs `TAX` effective-dated lookup, FX manual journal + reversal propagation, functional currency immutability DB trigger before/after first posting, RLS negative with `athera_app` on `gl.currencies` and `gl.exchange_rates`, M33 down/up round-trip).
- Neighbor regression filter: `S04|S19|S20|S21|S23`.
- Web: `api:check`, `typecheck`, `lint`, Vitest (`s28-currencies.test.tsx`), `build`, focused Chromium E2E (`s28-currencies.spec.ts`).

## Governance
- Delegated policy OD-18; Product Owner acceptance remains `PENDING`.
