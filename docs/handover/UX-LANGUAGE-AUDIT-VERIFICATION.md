# UX language verification record

These observations apply to the working copy based on `cfcbdca`. The draft changed between runs. The results cannot certify main or a future port of those changes.

| Gate | Recorded outcome |
| --- | --- |
| Web unit and component tests | Baseline passed 104 tests. An intermediate run passed 114. The later run passed 114 of 115. The failed finance test checks the pending journal request and independent approval notice after submission in `s04-finance-gl.test.tsx`. Cause unresolved. |
| TypeScript | The latest captured typecheck reported TS2739 at `apps/web/src/__tests__/product-copy.test.ts:98`. The expression traversed by the regression test has a broader type than the inferred variable. |
| ESLint and API contract check | Lint reported two warnings also seen at baseline. The web API contract check passed in the recorded run. |
| Production web build | The default build could not retrieve Google Fonts. A webpack build succeeded with process-local font responses. The normal release build still requires verification. |
| Dependency audit | The production npm dependency audit reported zero vulnerabilities at the time of the check. |
| .NET | Release build succeeded. Debug and Release unit runs each passed 121 tests. The focused documents PostgreSQL suite passed both tests. The captured full integration logs lack a final result. |
| Browser journeys | Pinned Chromium download returned HTTP 403. Checks used system Chromium. The suite recorded failures in sign-out recovery, administration and approvals, finance posting and access, payment reconciliation, sales orders and document evidence. Some test selectors were updated locally. A complete passing rerun is unverified. |

## Rendered route observations

Each route below was opened in Indonesian as a requester at 390 px and in English as a controller at 1280 px. The sweep recorded 46 observations and zero instances of page-width overflow. Some views showed access denials. A visit verifies only the state that role reached. Tenant and entity segments are represented by placeholders.

| Route | Indonesian heading observed | English heading observed |
| --- | --- | --- |
| `/` | Ringkasan akun | Account overview |
| `/profile` | Profil akun | Account profile |
| `/workspaces` | Direktori Ruang Kerja | Workspace Directory |
| `/invitations` | Terima Undangan Organisasi | Accept Organization Invitation |
| `/dev-admin` | Konsol tidak tersedia | Console unavailable |
| `/w/:tenant/:entity` | PT Nusantara Distribusi Jakarta | PT Nusantara Distribusi Jakarta |
| `/w/:tenant/:entity/admin` | Izin Entitas Tidak Mencukupi | Entity Administration, Invitations & Audit |
| `/w/:tenant/:entity/approvals` | Kotak Masuk Persetujuan Empat Mata | Four-Eyes Approval Inbox |
| `/w/:tenant/:entity/billing` | Akses Penagihan & Piutang Ditolak | Customer Billing, Output Tax & Accounts Receivable |
| `/w/:tenant/:entity/catalog` | Katalog Barang & Satuan UoM | Item Catalogue & Units of Measure |
| `/w/:tenant/:entity/documents` | Dokumen Bisnis, Jejak Bukti & Operasional | Business Documents, Evidence Trails & Operations |
| `/w/:tenant/:entity/finance` | Izin Entitas Tidak Mencukupi | Financial Configuration & General Ledger |
| `/w/:tenant/:entity/fulfillment` | Pemenuhan SO, Reservasi Stok, Pick & Pengiriman | Sales Fulfillment, Stock Reservation, Pick & Dispatch |
| `/w/:tenant/:entity/inventory` | Persediaan, Valuasi Rata-Rata Bergerak & Akrual GRNI | Inventory, Moving-Average Valuation & Open GRNI |
| `/w/:tenant/:entity/partners` | Mitra Bisnis (Pemasok & Pelanggan) | Business Partners (Suppliers & Customers) |
| `/w/:tenant/:entity/payables` | Akses Modul Hutang Usaha Ditolak | Accounts Payable, Three-Way Match & Price Difference |
| `/w/:tenant/:entity/payments` | Izin Entitas Tidak Mencukupi | Supplier Payments, Outbound Clearing & Bank Reconciliation |
| `/w/:tenant/:entity/procurement` | Pesanan Pembelian (PO), Revisi & Empat Mata | Purchase Orders (PO), Revisions & Four-Eyes |
| `/w/:tenant/:entity/receivables` | Akses Penerimaan & Umur Piutang Ditolak | Customer Receipts, Allocation & AR Aging |
| `/w/:tenant/:entity/receiving` | Penerimaan di Dermaga & Penerimaan Stok Bernilai | Dock Receiving & Stock Acceptance |
| `/w/:tenant/:entity/reports` | Laporan Akuntansi, Rekonsiliasi Kontrol & Tutup Buku | Accounting Reports, Control Reconciliations & Period Close |
| `/w/:tenant/:entity/returns` | Retur Pemasok, Penggantian & Kredit | Supplier Returns, Replacements & Credits |
| `/w/:tenant/:entity/sales-orders` | Izin Entitas Tidak Mencukupi | Customer Sales Orders & Commercial Commitments |

## Remaining verification

The sign-in page is outside this signed-in sweep. Role and viewport varied together, so the observations cannot distinguish a translation effect from a permissions or layout difference. Repeat relevant routes with the same permissions at both widths and in both locales. Exercise keyboard navigation, accessible names, dialogs, loading, empty results, validation, failed writes and success. Inspect generated documents and CSVs directly. Record unavailable fixtures, inaccessible states and terms awaiting a domain decision.

For a release candidate, record the commit, locale, role and fixture for each check. From `apps/web`, run the repository's typecheck, lint, unit, API contract and production build scripts. Run the full .NET and browser suites against a fresh test database. Attach the terminal summaries and any outstanding failures to the release record.
