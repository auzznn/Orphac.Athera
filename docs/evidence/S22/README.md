# Evidence Packet — Slice S22: Opening Balances, Cutover & Stage 1 Gate

- **Base commit:** `7d6491e` (S22 backbone at `4c909c3` + delivery/handover docs).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (Stage 1 boundary gate passed) | **Product Owner Acceptance:** `PENDING`
- **Design:** [S22-design.md](../../design/slices/S22-design.md)
- **Rulings:** [ATH-CR-017](../../decisions/ATH-CR-017-delegated-accounting-rulings.md) (OD-11, OD-07, CR-015-4, and 2026-12-01 historical GRNI ruling; delegated, not signed by the Owner)

## What S22 delivers

- **Entity cutover gate (`CUTOVER` / `LIVE`).** Entities in `CUTOVER` reject operational postings with `409 entity_in_cutover`; only `OPENING_BALANCE` and linked opening reversals post. Going live is irreversible.
- **Opening Balance Equity (`3300`).** Lazy-created as a control account and reserved in `GlPostingKernel` exclusively for `OPENING_BALANCE` and linked reversals (`409 opening_equity_reserved`).
- **Four-eyes opening runs across all 5 areas (`GL`, `AR`, `AP`, `INVENTORY`, `GRNI`).** `DRAFT -> SUBMITTED -> POSTED` (or `REJECTED -> DRAFT`), preparer cannot decide, approver requires `finance.opening.approve` + step-up, per-line idempotency (`opening:{runId}:{lineId}`).
  - **AR:** real posted `CustomerInvoice` (`DocumentType = "OPENING"`, nullable SO/tax lineage) + 1:1 `CustomerReceivable`, Dr AR / Cr 3300; excluded from billing `PostedRevenueNetTotal`; allocates normal customer receipts.
  - **AP:** real posted `SupplierBill` (nullable PO lineage) + `PayableItem`, Dr 3300 / Cr AP; settles via normal payment release.
  - **Inventory:** seeds moving-average valuation pool, stock position, movement and valuation entry atomically via `InventoryValuationService`, Dr Inventory / Cr 3300.
  - **GRNI:** values an existing historical unvalued `GoodsReceiptLine` linked to an approved PO/revision via `ReceiptAcceptanceCoordinator`, Dr Inventory / Cr GRNI, producing open `ReceiptAccrual` consumed by normal three-way bill matching.
  - **GL:** non-control accounts balanced against `3300`.
- **Go-live readiness gate.** `POST /finance/opening/go-live` requires: zero draft/submitted opening runs, every active tax code attested (`tax.tax_code_attestations` insert-only, `finance.tax.manage` + step-up), default AP match policy reviewed (`ap.approve` + step-up), balanced trial balance, and all 5 control reconciliations (`1120`, `1200`, `1300`, `2110`, `2100`) tied.
- **Web UI & Demo Seed.** Finance "Saldo Awal / Opening Balances" tab (`OpeningBalances.tsx`, string-preserved decimal entry, bilingual id-ID/en-US, confirmation + step-up flows) and cutover demo entity `NUSA-OPEN`.
- **Migrations:** `20261130234402_M26_OpeningBalancesAndGoLive` and `20261201105451_M27_OpeningSubledgers` (forced RLS on `opening_runs`, `opening_run_lines`, `tax_code_attestations`; `USAGE` grant on schema `opening` for `athera_app`).

## Verification (Stage 1 Boundary Gate)

| Check | Command | Result | Evidence |
|---|---|---|---|
| .NET build | `dotnet build Orphac.Athera.sln --no-restore` | PASS (0 warnings, 0 errors) | build output |
| EF model drift | `dotnet ef migrations has-pending-model-changes --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api --no-build` | PASS (no pending changes) | command output |
| S22 focused tests | `dotnet test --filter S22` | PASS: 3/3 unit, 4/4 real PG | focused run |
| Full .NET suite | `dotnet test Orphac.Athera.sln` + rerun of 21 `DisposeAsync` timeout tests after fixture timeout fix | PASS: 107/107 unit; 161/182 initial + 36/36 rerun = 182/182 PG (0 assertion failures) | [dotnet-test-stage1-final.log](dotnet-test-stage1-final.log), [dotnet-test-stage1-rerun.log](dotnet-test-stage1-rerun.log) |
| Web checks | `api:check`, `typecheck`, `lint`, `vitest --maxWorkers=2`, `next build` | PASS (0 errors; 24 files, 96/96 Vitest) | command output |
| Full Chromium E2E | `scripts/dev/e2e-fresh-db.sh` (sequential after `.NET`) + `s22-opening.spec.ts` rerun | PASS: 41/42 initial (S00–S21/M19/M20 clean) + 1/1 S22 rerun after label/confirmLabel fix (42 passed, 1 skipped dev-console) | [e2e-full-chromium.log](e2e-full-chromium.log), [e2e-s22-rerun.log](e2e-s22-rerun.log) |

Honest verification notes:
1. During the initial full `.NET` run, 21 integration tests hit Npgsql's default 30-second command timeout inside `PostgresTestDatabaseFixture.DisposeAsync()` on `DROP DATABASE` (zero assertion failures). `PostgresTestDatabaseFixture.cs` was updated (`CommandTimeout = 180`, `WITH (FORCE)`), and all 21 affected tests plus `AccountCredentialTests` passed 36/36 in the rerun.
2. During the initial full Chromium run, `s22-opening.spec.ts` failed because wrapped `<label><select>` concatenated `<option>` text into the accessible label and tax attestation `ConfirmDialog` used a mismatched confirm button label. `OpeningBalances.tsx` was fixed with explicit `htmlFor`/`id` bindings and matching `confirmLabel`; web checks (96/96 Vitest + build) and `s22-opening.spec.ts` (1/1, 9.9s) then passed.

## Screenshots

- [Opening balances go-live ready (desktop 1280px)](screenshots/opening-ready.png)
- [Opening balances go-live ready (mobile 390px)](screenshots/opening-mobile.png)

## Manual UAT script

1. Start local stack (`scripts/dev/up.sh`) and sign in as Budi (`budi.santoso@demo.athera.local`).
2. Switch workspace to `NUSA-OPEN` (`PT Nusantara · Simulasi Saldo Awal`), open **Keuangan & GL** -> **Saldo Awal**. Confirm status is `CUTOVER` and go-live is disabled with blocking reasons listed.
3. Select the seeded draft GL run (`Kas awal / Opening cash`), edit debit amount, click **Simpan baris**, then **Ajukan**. Confirm self-approval is not offered.
4. Sign in as Siti (`siti.rahayu@demo.athera.local`), open `NUSA-OPEN` -> **Saldo Awal**, select the submitted run, click **Setujui dan posting**, complete step-up verification, and confirm status becomes `POSTED` and `3300 · Ekuitas saldo awal` updates.
5. As Budi, enter tax review evidence and attest every listed tax code (step-up on first attestation), then enter match policy review evidence and click **Setujui pencocokan tepat**.
6. As Siti, verify all 5 control reconciliations show `RECONCILED`, zero blockers remain, and click **Aktifkan operasi** -> confirm status transitions to `LIVE`.

## Deferred

- Opening fixed assets (S33), opening customer/supplier advances (S24), and return-to-cutover (irreversible in v1).
- Real business data remains blocked pending tax-advisor review (OD-07) and Product Owner acceptance of Stage 1.
