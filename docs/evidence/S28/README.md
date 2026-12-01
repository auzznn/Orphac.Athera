# S28 Evidence Packet — Currency Foundation

- **Slice:** S28 (Stage 3, Slice 1) — Currency master, effective-dated four-eyes exchange rates (`ACCOUNTING` / `TAX`), functional currency immutability, and additive FX journal columns with v3 payload hashing (OD-18).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (T1) | `PO_ACCEPTANCE_PENDING`
- **Migration:** `20261201144232_M33_CurrencyFoundation` (forced RLS on `gl.currencies` and `gl.exchange_rates`, `trg_legal_entity_functional_currency_immutable` on `platform.legal_entities`, down/up round-trip verified).

## What Changed
- `CurrencyModels.cs` & `CurrencyService.cs`: tenant currency master, four-eyes `ACCOUNTING` (BI middle) and `TAX` (KMK) exchange rates, effective-dated rate lookup, functional currency immutability service & DB trigger guard.
- `GeneralLedgerModels.cs`, `GlPostingKernel.cs`, `JournalRequestModels.cs`, `JournalRequestCoordinator.cs`: additive FX columns on journals/lines/requests and `GlAccount`, v3 payload hash preserving v1/v2 bit-for-bit, functional-currency balance enforcement, reversal FX propagation, 4 FX GL mapping purposes (`FX_REALIZED_GAIN/LOSS`, `FX_UNREALIZED_GAIN/LOSS`).
- `CurrencyEndpoints.cs`, `FinanceContracts.cs`, `FinanceEndpoints.cs`, OpenAPI + TS client regen.
- `CurrencyRatesPanel.tsx` on Finance COA tab, Vitest (`s28-currencies.test.tsx`), Chromium E2E (`s28-currencies.spec.ts`), screenshot `docs/evidence/S28/screenshots/s28-currencies.png`.

## Verification (T1)
| Check | Result |
|---|---|
| `dotnet build Orphac.Athera.sln` | PASS (0 warnings, 0 errors) |
| `ef migrations has-pending-model-changes` | PASS (clean) |
| `S28CurrencyFoundationUnitTests` | PASS (2/2) |
| `S28CurrencyFoundationPostgresTests` (incl. four-eyes, trigger, RLS negative `athera_app`, M33 down/up round-trip) | PASS (1/1) |
| T1 neighbor PG regression (`S04|S19|S20|S21|S23`) | PASS (29/29) |
| Web `api:check`, `typecheck`, `lint`, `build` | PASS (0 errors) |
| Web Vitest | PASS (30 files, 103/103) |
| Focused Chromium E2E (`e2e/s28-currencies.spec.ts` on fresh PG) | PASS (1/1, 5.8s) |

## Manual UAT Script
1. Sign in as Group Controller (`budi.santoso@demo.athera.local`) -> Finance -> Chart of Accounts tab -> Currencies & Exchange Rates panel.
2. Observe Functional Currency `IDR (Locked — postings exist)`. Add `USD` (`US Dollar`, `$`).
3. Sign in as Finance Officer (`siti.rahayu@demo.athera.local`) -> submit `USD/IDR` `ACCOUNTING` rate `16000` effective `2026-11-01` (`BI-E2E-2026-11-01`). Confirm status is `DRAFT`.
4. Sign in as Group Controller -> click Approve -> confirm status updates to `APPROVED`.
5. Submit a `USD` manual journal request on Finance -> confirm auto-translation to `IDR` at `16000` and FX metadata persisted on posted journal & reversal lines.

## Deferred / Governance
- Full `.NET` and full Chromium E2E boundary gate runs after S30 per `ATH-POST-MVP-DELIVERY-PLAN.md`.
- Product Owner acceptance remains `PENDING`.
