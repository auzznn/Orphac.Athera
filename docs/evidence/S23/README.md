# Evidence Packet — Slice S23: Accounting Dimensions

- **Base commit:** `87eae23` (S22 state log / Stage 1 close).
- **Status:** `CODE_COMPLETE` | `ENGINEERING_PASS` (Tier T3) | **Product Owner Acceptance:** `PENDING`
- **Design:** [S23-design.md](../../design/slices/S23-design.md)
- **Ruling:** [ATH-CR-017](../../decisions/ATH-CR-017-delegated-accounting-rulings.md) OD-17 (delegated, not signed by the Owner)

## What S23 delivers

- **Tenant-defined dimensions with entity eligibility (`M28_Dimensions`).** `gl.dimension_values` (`DEPARTMENT`, `BRANCH`, `PROJECT`, `ALL_ENTITIES` or `SELECTED_ENTITIES`, `ACTIVE`/`INACTIVE`) and `gl.dimension_entity_eligibilities`, both with forced PostgreSQL RLS.
- **Additive journal & request line dimensions.** Nullable `department_id`, `branch_id`, `project_id` on `gl.journal_lines` (with partial indexes) and `gl.journal_request_lines`; `GlPostingHash` and `JournalRequestPayloadHash` preserve v1 hashes when null and add a `|v2` dimension suffix when populated.
- **Kernel enforcement.** Validates dimension existence, slot type match (`400 dimension_type_mismatch`), active status (`400 dimension_inactive`), and entity eligibility (`403 dimension_entity_ineligible`). When `platform.legal_entities.require_department_on_pnl` is enabled, refuses Revenue/Expense lines missing `DepartmentId` (`400 department_required_on_pnl`). Reversals propagate original line dimensions.
- **Dimensional reporting.** `GET /reports/overview` accepts `departmentId`, `branchId`, `projectId`, and `groupByDimension` (`DEPARTMENT`/`BRANCH`/`PROJECT`); unfiltered queries stay on the fast `gl.period_account_balances` path.
- **API & Web.** `GET/POST /finance/dimensions`, `PUT /finance/dimensions/{id}`, `PUT /finance/dimensions/policy`; Finance `DimensionsPanel` under CoA & Mappings; Reports dimension filter and P&L breakdown table.

## Verification (Tier T3)

| Check | Command | Result |
|---|---|---|
| .NET build | `dotnet build Orphac.Athera.sln --no-restore` | PASS (0 warnings, 0 errors) |
| EF model drift | `dotnet ef migrations has-pending-model-changes --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api --no-build` | PASS |
| S23 unit tests | `dotnet test tests/Orphac.Athera.UnitTests --filter S23` | PASS (2/2) |
| S23 PG integration tests | `dotnet test tests/Orphac.Athera.IntegrationTests --filter S23` | PASS (2/2, real PostgreSQL, RLS negative + M28 round-trip) |
| OpenAPI + TS client | `--export-openapi` + `npm run api:generate` + `npm run api:check` | PASS |
| Web checks | `typecheck`, `lint`, `vitest --maxWorkers=2`, `next build` | PASS (0 errors; 25 files, 97/97 Vitest) |

## Manual UAT script

1. Open Finance -> **Bagan Akun & Pemetaan** -> **Dimensi Akuntansi**.
2. Create `DEPARTMENT` (`SALES`), `BRANCH` (`JKT`), and toggle **Wajibkan Departemen pada Laba Rugi** on.
3. Submit a manual journal touching a Revenue/Expense account without a department and verify `400 department_required_on_pnl`; submit with `SALES` and approve.
4. Open **Laporan & Tutup Buku**, filter by `SALES` or choose **Kelompokkan Laba Rugi -> Per Departemen**, and verify filtered P&L and per-dimension breakdown reconcile to total Net Income.

## Deferred

- Custom user-defined dimension segments (deferred per OD-17).
- Source-document line propagation onto AP non-PO bills lands in S24.
- Full `.NET` + full Chromium E2E runs at Stage 2 boundary (after S27) per `ATH-POST-MVP-DELIVERY-PLAN.md`.
