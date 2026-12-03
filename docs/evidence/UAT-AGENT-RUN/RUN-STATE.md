# Agent UAT run state (updated as run progresses)

## Environment
- App: http://127.0.0.1:3200 (Budi, preview tab 17b680a8-5eee-4b0f-a2d8-c544ac86db62) and http://localhost:3200 (Siti, preview tab 5f345819-af9a-444b-9fca-6bedc7c6bf4f). Both signed in, password AtheraDemo!2026.
- Browser helpers must be reinstalled after any navigation: window.T tenant aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01; window.E={JKT:'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101',SBY:'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa102'}; fetch /api/auth/csrf -> CT=requestToken; api(m,p,b,ent) prefixes /api/workspaces/T/entities/E[ent]; step-up via api('POST','/api/auth/step-up',{method:'password',password:'AtheraDemo!2026'}) — expires after a few minutes, redo on 403 "recent authentication proof".
- Budi+Siti have ALL 34 permissions on NUSA entities (direct SQL grants, unaudited).
- Periods: 2026-11 OPEN, 2026-12 OPEN, 2026-13 OPEN(adj), 2026-10 CLOSED. Today real time: 2026-12-03. Approvals reject future-dated postings.
- CSRF fix in working tree (inventoryOps.ts, recurringAllocations.ts use ensureCsrfToken) — uncommitted, REQUIRED for inventory ops UI; typecheck passes.
- Dept DEP-UAT-LOG e58e5780-e678-4409-bcaf-cb886a6d8cb8; evidence doc f5b93590-5b71-4d48-8813-83d823703be6; supplier ac99b1e4-6859-4b8e-95b3-42bbc9643e72; customer 9ba46572-fef2-40ef-8f26-0df5d9993606 (Karya Niaga); PCS uom ef7ae383-d4ee-4ef6-851c-8089fa02586e; WH-MAIN 37971280-01f7-4d10-9e80-5410f0ac6cb0; LOC-MAIN e18c8e18-f1f6-4e38-9792-3238a0db271f; WH-UAT 17e96932-0c6e-4bbc-a849-ca409c01c120; LOC-UAT c0580806-1edf-4597-a216-003de93e4e34.
- Accounts created: 1310 INVENTORY_IN_TRANSIT(+mapping), 1500/1590/1591/5400/5410/1350/4200/5420 FA accounts, 1150 UNBILLED_RECEIVABLE db14a2f8-3018-4b39-bad9-a671e4c38433; recognition mappings set: UNBILLED_RECEIVABLE->1150, DEFERRED_REVENUE->2250 (fdc410f1-6c20-48c0-9162-083ecf2eeed8, preexisting control), PREPAID_EXPENSE->1450 (1e3c4a5b-7093-4d14-ad26-9f27ae0fec03, preexisting control). Mapping endpoint is PUT /finance/account-mappings.
- FA class EQ-UAT 292e2779-0c9d-4b21-aa66-aad1524e9681; assets FA-UAT-001 1dd4f8d4, FA-UAT-002 42b0d218 (carrying 9.2M, dep 500k, imp 2.3M), FA-UAT-003 59ae7649 (8M from bill).

## Results so far
- S32: PASS all sections — docs/evidence/UAT-AGENT-RUN/S32-RESULT.md (defects D1 CSRF fixed-in-tree, D2 inventory panel no re-auth dialog, D3 no UI for non-PO expense bills)
- S33: PASS with documented timing deviations — docs/evidence/UAT-AGENT-RUN/S33-RESULT.md (D4 month-end+no-future-approval makes literal script sequencing impossible in one session; D5 cosmetic)
- S34 in progress: mappings configured. Next: step 1 needs full sales chain (order->reservation->pick->shipment dispatch 4 @150k net in Nov -> invoice 2 in Nov). Checklist should report recognition due.

## Rules for remainder
- Evidence per slice: docs/evidence/UAT-AGENT-RUN/Sxx-RESULT.md, honest pass/fail/deviation.
- Script files: docs/evidence/S34/UAT.md ... S42 paths similar (S36/S37/S38/S40/S42 check exact filenames).
- Final: decide with user re committing CSRF fix; do NOT mark anything Owner-accepted.

## UPDATE after S34
- S32 PASS, S33 PASS(deviations), S34 PASS(steps 1-3,5-6,7; step4 not executable in-session; FX untested). Evidence files written.
- S35 next: needs due-from/due-to control accounts+mappings in BOTH NUSA-JKT and NUSA-SBY, hierarchy link, allocation workflow. Both entities need open period (check SBY periods). Budi+Siti both have full perms in SBY too.
- Key IDs for S35: entities JKT aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101, SBY aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa102.
- S34 IDs: SO 1664f57e, ship 198ade4e, recognition register verified. Deferred Dec run draft 1f035647 left pending (cannot approve before 12-31).
- New account 1190 Other receivables created (non-control GENERAL asset).
- S34 FX step untested — needs foreign currency setup.
- Invoices: INV1 492d0d7f (Nov 2u), INV2 1e2980b6 (Dec 1u), INV3 final (Dec). Clearing journals verified.
