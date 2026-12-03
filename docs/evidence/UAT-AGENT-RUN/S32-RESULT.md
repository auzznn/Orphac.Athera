# S32 — agent-executed UAT run record (NOT Owner acceptance)

Run 2026-12-03 against local `athera_dev` via browser UI (127.0.0.1:3200 maker Budi, localhost:3200 checker Siti) and same-session API calls from those pages. Journal numbers are real rows in athera_dev. Prerequisite mutations: account 1310 INVENTORY_IN_TRANSIT + mapping created; warehouse WH-UAT/LOC-UAT created; inventoryOps.ts and recurringAllocations.ts CSRF bug fixed in working tree (see D1).

## FIFO and supplier billing — PASS
1. FIFO item UAT-FIFO-692117: received 100 @50k (JRN-2026-12-00001), issued 60 (JRN-2026-12-00002), transfer TRF-2026-363743 dispatched 10 @500k — dispatch done in UI after fix D1.
2. Bill INV-UAT-S32-18405 100 @55k: self-approve blocked 403 (four_eyes_self_approval_forbidden); Siti approved; posted JRN-2026-12-00004: GRNI Dr 5,000,000; Inventory Dr 150,000; In-transit Dr 50,000; PPV Dr 300,000; AP Cr 5,500,000 — split exactly per script.
3. Siti received transfer in UI; receipt JRN-2026-12-00005: Dr 1300 550,000 Cr 1310 550,000. Pool 40/2,200,000; 1310 reconciled 0. NOTE: transfer list row shows dispatched value Rp 500,000 rather than receipt carrying value (minor display observation).
4. Costing method change rejected: 409 item_costing_method_locked ("The first valued movement has fixed the costing method"); UI shows "FIFO / Locked since the first valued movement".

## Standard cost and close — PASS
1. UAT-STD-149450: version 50,000 eff 2026-12-01 prepared in Catalog UI; self-approve blocked "The approver must differ from the preparer" after re-auth dialog; Siti approved in Finance → Inventory Costing. Server enforces (a) effective date later than prior approvals/postings, (b) approval not before effective date — same-day approve of a later standard impossible by design; second dated run used backdated postings (UAT-STD2-350264).
2. Accept 10 @40k eff-12-01: JRN-2026-12-00009 Inventory Dr 500,000 / PPV Cr 100,000 / GRNI Cr 400,000 — matches script.
3. Issue 2 (JRN-2026-12-00010, 100k) + transfer 3 dispatch (JRN-2026-12-00011, 150k). Version 55,000 eff 12-03 approved by Siti: revaluation JRN-2026-12-00012 Dr 1300 25,000 + Dr 1310 15,000, Cr PPV 40,000 — exactly per script. Budi transfer receive blocked 403 "Transfer receiver must differ from dispatcher"; Siti received in UI; receipt JRN-2026-12-00013 Dr 1300 165,000 Cr 1310 165,000.
4. Close checklist 2026-12: variance lines visible with journals/amounts; review recorded via UI as Budi with note → DONE. New variance (STD2 receipt @60k, JRN-2026-12-00014 PPV Dr 25,000) flipped review back to PENDING — verified.

## Landed cost and correction — PASS
1. FIFO item UAT-LC-709245: received 10 @50k (12-01), issued 2, transfer TRF-2026-C6792A dispatched 3. Freight bill S32-FRGHT-UAT-01 (100k, dept DEP-UAT-LOG, evidence doc f5b93590 linked to PO) created by Budi; self-approve-post blocked 403 four_eyes_violation; posted by Siti.
2. Allocation prepared in Inventory UI: bill selected, basis WEIGHT verified weight 20, evidence text entered. Budi "Approve and post" → alert "The approver must differ from the preparer".
3. Siti approved in Inventory UI → split On hand 50,000 / In transit 30,000 / Expense 20,000 / Variance 0. Journal JRN-2026-12-00019: Cr 5300 100,000; Dr 1300 50,000; Dr 1310 30,000; Dr 5300 20,000 — balanced. Replay POST /approve returns same journal 58f372b3 (idempotent).
4. Transfer received by Siti in UI: receipt JRN-2026-12-00020 Dr 1300 180,000 Cr 1310 180,000 (150k + 30k landed). Correction prepared by Budi in UI (reason recorded), approved by Siti: JRN-2026-12-00021 Dr 5300 100,000 / Cr 1300 80,000 / Cr 5300 20,000. Pool returns to 8/400,000 exactly. Original voucher remains POSTED alongside correction voucher.

## Defects found during run
- D1 (fixed in working tree, uncommitted): inventoryOps.ts + recurringAllocations.ts read `body.token` from /api/auth/csrf, but endpoint returns `requestToken` → no X-CSRF-Token header → ALL UI mutations in S25 inventory operations (adjustment/count approve, transfer dispatch/receive) and S26 recurring/allocation runs failed with "Missing or invalid CSRF token". Verified broken before fix, fixed by reusing shared ensureCsrfToken, verified working after. Typecheck running.
- D2 (open, minor): Inventory Operations panel (adjustments/counts/transfers) does not open the re-auth dialog when step-up proof is required — user only sees text "This action requires recent authentication proof. Complete step-up and retry the request." with no way to complete it from the panel. Workaround: other screens' dialog or fresh session. Finance panels (standard cost approval) do open the dialog correctly.
- D3 (observation): no web UI exists for non-PO expense bills (S24); API-only. Not a defect per se if intentional, but the UAT script step "create and post a supported non-PO freight bill" cannot be done in the UI.
