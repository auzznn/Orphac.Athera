# ATH-LONG-HORIZON — Greenfield workstream state ledger

**Initial state:** 2026-11-17 | New repository / planning documents only | No code, tests, migrations or PO acceptance exist yet.

- Stack: Next.js 16.4.6 + ASP.NET Core 10 + PostgreSQL 18.
- Current target: **Local S18 regression PASS; release gate BLOCKED on ATH-CR-015, PO_ACCEPTANCE_PENDING (0/19).**
- Post-S18 M19 account-security foundation: **CODE_COMPLETE, focused engineering checks PASS, PO_ACCEPTANCE_PENDING**. [M19 verification and UAT](../evidence/M19/README.md). The full integration run needed two isolated retries for PostgreSQL connection timeouts; this entry does not change the S18 release gate.
- Post-M19 account settings: **CODE_COMPLETE, focused ENGINEERING_PASS, PO_ACCEPTANCE_PENDING**. [M20 verification and UAT](../evidence/M20/README.md). Email changes require an operator-configured TLS mail relay; no live mail or deployment. No change to the release gate.
- Post-M20 security remediation: **CODE_COMPLETE, ENGINEERING_PASS, PO_ACCEPTANCE_PENDING**. Clean `aee37c4` full-suite run after the replay-classification fix: 79 unit, 154 PostgreSQL integration, 67 web tests passed without retries. [M21 verification and UAT](../evidence/M21/README.md). A retired handle first reaching the database after rotation still triggers account-wide sign-out. Release gate unchanged.
- Original S18 implementation SHA: `895add3` (baseline `e25008f`).
- S18 local verification and release evidence SHA: `f6de2aaf5187e751f8c2b060b983d464aabba231` (`greenfield/mvp`; not an Owner sign-off).
- S18 supplier-bill confirmation follow-up: `f7269471d5dc0e24150197753487c8ae51c0ce03`; [targeted verification](../evidence/S18/supplier-bill-confirmation.log). Release status unchanged.
- S02 local-only development operator console (`bc0be96`): **CODE_COMPLETE, focused ENGINEERING_PASS, PO_ACCEPTANCE_PENDING**; [focused evidence and manual test](../evidence/S02/dev-console/README.md). Release gate unchanged.
- S06/S12 E2E regression fix (`f28ebdd`): focused 2/2 then **full Chromium suite 38/38 PASS (2.6m)** on fresh PostgreSQL, no retries; [verification log](../evidence/S18/e2e-receiving-sales-regression.log). One earlier attempt failed 8 tests under heavy machine load; not a product defect. Release gate unchanged.
- PostgreSQL test instance: VERIFIED (`athera-greenfield-pg` healthy on `127.0.0.1:55433/athera_dev`; low-privilege `athera_app` + `athera_migrator` verified).
- Ponytail skill availability: AVAILABLE (`v5.3.3` `full`).
- Impeccable skill availability: AVAILABLE (`v4.9.1`).
- First Owner acceptance document: NOT SIGNED (S00–S18 PO acceptance packets staged under `docs/evidence/S00/README.md` through `docs/evidence/S18/README.md`, consolidated in `docs/evidence/S18/PO-FOUR-PILLAR-ACCEPTANCE-PACKET.md` and `docs/handover/ENGINEERING_AND_OPERATIONAL_HANDOVER.md`).
- Design language: orphac Athera identity (2026-11-23, `DESIGN.md` + `../design/athera/PRODUCT.md`, V1 sidebar shell from `../design/athera/app.html`) supersedes the 2026-11-21 sage board. **Brand migration (web only): CODE_COMPLETE, ENGINEERING_PASS, PO_ACCEPTANCE_PENDING** — tokens, fonts, logo, app shell and page restyle in `apps/web`; typecheck/lint/50 vitest/build/31 e2e pass; [record](../design/brand-migration.md), [evidence](../evidence/brand-migration/README.md). No business behaviour changed; no Ask Athera/AI code exists. Pinned S00–S18 screenshots still show the previous teal system (new-identity re-shots are under `docs/evidence/brand-migration/e2e-screenshots/`). `.impeccable/design.json` is stale against DESIGN.md.

| Slice | Implementation | Engineering verification | PO acceptance | SHA | Blocker / evidence |
|---|---|---|---|---|---|
| S00 | CODE_COMPLETE | PASS | PENDING | 920bc78 | [S00 Evidence Packet](../evidence/S00/README.md) |
| S01 | CODE_COMPLETE | PASS | PENDING | 737971a | [S01 Evidence Packet](../evidence/S01/README.md) |
| S02 | CODE_COMPLETE | PASS | PENDING | 57618ad | [S02 Evidence Packet](../evidence/S02/README.md); [ATH-CR-001 (OD-02)](../decisions/ATH-CR-001-OD02-four-eyes-and-role-matrix.md) |
| S03 | CODE_COMPLETE | PASS | PENDING | 287d7e5 | [S03 Evidence Packet](../evidence/S03/README.md) |
| S04 | CODE_COMPLETE | PASS | PENDING | 0fcb7b5 | [S04 Evidence Packet](../evidence/S04/README.md); [ATH-CR-002 (OD-07/OD-13)](../decisions/ATH-CR-002-OD07-OD13-tax-and-fiscal-calendar.md) |
| S05 | CODE_COMPLETE | PASS | PENDING | d2bf6b5 | [S05 Evidence Packet](../evidence/S05/README.md); [ATH-CR-003 (OD-01)](../decisions/ATH-CR-003-OD01-po-delivery-tolerance-policy.md) |
| S06 | CODE_COMPLETE | PASS | PENDING | 876a916 | [S06 Evidence Packet](../evidence/S06/README.md); [ATH-CR-003 (OD-01)](../decisions/ATH-CR-003-OD01-po-delivery-tolerance-policy.md) |
| S07 | CODE_COMPLETE | PASS | PENDING | e64f46b | [S07 Evidence Packet](../evidence/S07/README.md); [ATH-CR-004 (OD-04)](../decisions/ATH-CR-004-OD04-moving-average-valuation-edge-cases.md) |
| S08 | CODE_COMPLETE | PASS | PENDING | 606f138 | [S08 Evidence Packet](../evidence/S08/README.md); [ATH-CR-005 (OD-10)](../decisions/ATH-CR-005-OD10-negative-stock-and-reservation-policy.md) |
| S09 | CODE_COMPLETE | PASS | PENDING | b42150e | [S09 Evidence Packet](../evidence/S09/README.md); [ATH-CR-006 (OD-03/OD-08)](../decisions/ATH-CR-006-OD03-OD08-invoice-match-tolerances-and-ap-scope.md) |
| S10 | CODE_COMPLETE | PASS | PENDING | 0d7a969 | [S10 Evidence Packet](../evidence/S10/README.md); [ATH-CR-007 (OD-05/OD-07)](../decisions/ATH-CR-007-OD05-OD07-supplier-returns-replacements-and-credits.md) |
| S11 | CODE_COMPLETE | PASS | PENDING | 1b84521 | [S11 Evidence Packet](../evidence/S11/README.md); [ATH-CR-008 (OD-06)](../decisions/ATH-CR-008-OD06-payment-release-and-bank-clearing.md) |
| S12 | CODE_COMPLETE | PASS | PENDING | d60e309 | [S12 Evidence Packet](../evidence/S12/README.md); [ATH-CR-009 (OD-09)](../decisions/ATH-CR-009-OD09-sales-order-commercial-terms-and-credit-policy.md) |
| S13 | CODE_COMPLETE | PASS | PENDING | 2633364 | [S13 Evidence Packet](../evidence/S13/README.md); [ATH-CR-010 (OD-10/OD-09)](../decisions/ATH-CR-010-OD10-OD09-sales-fulfillment-pick-dispatch-policy.md) |
| S14 | CODE_COMPLETE | PASS | PENDING | b4625e8 | [S14 Evidence Packet](../evidence/S14/README.md); [ATH-CR-011 (OD-07/OD-09)](../decisions/ATH-CR-011-OD07-OD09-customer-billing-tax-and-ar-policy.md) |
| S15 | CODE_COMPLETE | PASS | PENDING | 20e0ab2 | [S15 Evidence Packet](../evidence/S15/README.md); [ATH-CR-012 (OD-09)](../decisions/ATH-CR-012-OD09-customer-receipts-unapplied-and-ar-aging-policy.md) |
| S16 | CODE_COMPLETE | PASS | PENDING | 308be0e | [S16 Evidence Packet](../evidence/S16/README.md); [ATH-CR-013 (OD-11/OD-13)](../decisions/ATH-CR-013-OD11-OD13-opening-balances-and-period-close-policy.md) |
| S17 | CODE_COMPLETE | PASS | PENDING | 6814aec | [S17 Evidence Packet](../evidence/S17/README.md); [ATH-CR-014 (OD-12)](../decisions/ATH-CR-014-OD12-document-retention-and-sharing-policy.md) |
| S18 | CODE_COMPLETE | BLOCKED (automated checks PASS) | PENDING | f6de2aa | [S18 Evidence Packet](../evidence/S18/README.md); [PO Four-Pillar Acceptance](../evidence/S18/PO-FOUR-PILLAR-ACCEPTANCE-PACKET.md); [Handover Guide](../handover/ENGINEERING_AND_OPERATIONAL_HANDOVER.md); [ATH-CR-015](../decisions/ATH-CR-015-live-posting-paths-under-open-decisions.md) |
