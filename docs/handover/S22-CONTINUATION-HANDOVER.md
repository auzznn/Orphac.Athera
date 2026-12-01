# S22 Continuation Handover — where we are (2026-11-30)

Read this first when resuming. Then `docs/design/slices/S22-design.md` continuation-state section — it is the authoritative task list.

## Big picture

- Product: Orphac Athera, Indonesian SME ERP, Next.js + ASP.NET Core 10 + PostgreSQL, modular monolith, all postings through `GlPostingKernel`.
- Post-MVP NetSuite-parity roadmap `docs/product/ATH-POST-MVP-SLICES-002.md`: S19–S42 in 9 stages. Accounting decisions delegated to the agent as Senior/Executive Accountant via `docs/decisions/ATH-CR-017-delegated-accounting-rulings.md`.
- Stage 1 (ledger hardening): **S19 done** (`e7bf9f1` controlled manual journals), **S20 done** (`4d092b9` fiscal years/period balances/statements), **S21 done** (`8022523` close management — ordered close, checklist, soft locks, four-eyes reopen, audit numbers). All full-suite green at commit, PO acceptance pending on everything.
- **S22 opening balances/cutover: IN PROGRESS — backbone only.** This is the last Stage-1 slice. User instruction: do not stop until the design doc is implemented. No subagents (user instruction).

## S22 state precisely

Committed: `4c909c3` (wip backbone) + one docs commit. Working tree clean.

DONE, compiling, migration-verified on real PG:
- Migration `20261130234402_M26_OpeningBalancesAndGoLive`: `opening.opening_runs`/`opening_run_lines` (RLS forced, full CRUD for athera_app), `tax.tax_code_attestations` (insert-only), `platform.legal_entities` + `operational_status`/`go_live_at_utc`/`go_live_by_user_id` + backfill LIVE where journals exist. Round-trip test `S21_PG_07` passes with it.
- Kernel: `OPENING_BALANCE` source module; cutover gate refuses all postings except OPENING_BALANCE + GL_REVERSAL in CUTOVER entities.
- `LegalEntity`: operational status, `GoLive()`; `Create` defaults LIVE (no entity-creation API exists; cutover entities explicit).
- `OpeningBalanceService`: run lifecycle (create/replace-lines/submit/approve/reject/back-to-draft), four-eyes approve, GL-area posting (per-line journal vs lazy-created control account 3300), cutover-period resolution, tax attestation (`TaxCode.MarkReviewedInternal` added — reuses existing `ReviewStatus` field), go-live evaluation (no open runs + all active tax codes REVIEWED_INTERNAL + 5 reconciliations RECONCILED) and `GoLiveAsync`.
- Permissions `finance.opening.prepare`/`finance.opening.approve` registered.
- AR/AP/INVENTORY/GRNI approve-paths currently return `opening_area_not_implemented` by design.

NOT DONE (design doc has pointers with line numbers):
1. AR opening — real `CustomerInvoice` rows, lineage relaxed (`sales_order_id` nullable), dedicated opening posting Dr AR-control/Cr 3300, then `CustomerReceivable` exactly like billing (1:1 invoice constraint). Add `CreateOpening` factory.
2. AP opening — same shape for `SupplierBill`, straight to POSTED (run approval IS the four-eyes).
3. INVENTORY opening — pool+stock rows like `InventoryValuationService.PostAcceptedStockAndValuationAsync` (~line 363) but Dr Inventory/Cr 3300.
4. GRNI opening — hardest: FIRST learn what open-GRNI records actually are via `BuildSnapshotAsync` reconciliations (~line 326) before designing synthetic receipts consumable by bill matching.
5. Endpoints/contracts (`FinanceEndpoints.cs`): runs CRUD + submit/approve/reject (approve, attest, go-live need step-up — copy the reopen-request pattern incl. `RequireRecentAuth`), `GET /finance/opening/status`; OpenAPI export + `npm run api:check` client regen.
6. Demo seed: second demo entity in CUTOVER mid-opening for UAT.
7. Backend PG tests, web tab + vitest + e2e, evidence packet, state log, final commit. Per-slice rules in `AGENTS.md` apply unchanged.

## Environment facts

- Dev PG: docker `athera-greenfield-pg` on `127.0.0.1:55433`, roles `athera_app`/`athera_migrator`, dev db `athera_dev`. `scripts/dev/up.sh` migrates+seeds+runs; `scripts/dev/e2e-fresh-db.sh` runs Playwright on fresh retained dbs.
- Verification per slice: `dotnet test` full, EF drift `has-pending-model-changes`, web typecheck/lint/vitest/build, chromium e2e. Never run e2e concurrently with the .NET suite — load flakes (recorded twice).
- Backup of `athera_dev` before demo-journal cleanup: `~/.athera/backups/`.
- `athera_dev` is behind migrations (M25/M26 not yet applied) — `up.sh` applies on next start.
- Worktree had ~300 pre-existing uncommitted files committed as `17bb377` before S19; everything since is per-slice commits on `main`, nothing pushed.
