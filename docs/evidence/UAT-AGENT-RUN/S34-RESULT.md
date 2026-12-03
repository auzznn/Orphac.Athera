# S34 — agent-executed UAT run record (NOT Owner acceptance) 

Run 2026-12-03, same setup. Recognition mappings configured: UNBILLED_RECEIVABLE->1150 (new control), DEFERRED_REVENUE->2250, PREPAID_EXPENSE->1450 (preexisting controls).

## Step 1 — PASS
SO-2026-00004 (4 units ITM-S07-703194 @150k net, PPN 11%) approved by Siti after submit; chain reservation RSV-2026-00003 -> pick -> shipment SHP-2026-00002 dispatched 2026-11-05 (4 units). Invoice 2 units posted 2026-11-20 (JRN-2026-11-00055). November close checklist: RECOGNITION_POSTED PENDING. Legacy acknowledgement endpoint POST checklist/dispatched-uninvoiced rejected 409 "Prepare and approve the period recognition run in Finance." — cannot clear it, exactly per script.

## Step 2 — PASS with explained amount difference
November PERIOD_RUN prepared (self-approve blocked 403 "A different user must approve recognition"), approved by Siti: JRN-2026-11-00056. Lines: Dr 1150 300,000 / Cr 4100 300,000 (our 2 unbilled units — exactly per script) PLUS Dr 1150 190,000 / Cr 4100 190,000 for pre-existing demo shipment SHP-2026-00001 (4 units dispatched 2026-11-19, never invoiced). Total 490,000 vs script's 300,000 — deviation explained by non-clean demo entity; system correctly aggregates ALL unbilled dispatch. Checklist RECOGNITION_POSTED -> DONE.

## Step 3 — PASS
December invoice unit 3 (2026-12-01): invoice JRN-2026-12-00027 Dr 1200 166,500 / Cr 4100 150,000 / Cr 2210 16,500 (trade receivables+tax intact) plus SEPARATE clearing JRN-2026-12-00028 Cr 1150 150,000 / Dr 4100 150,000 — unbilled clears and December net revenue excludes the already-recognized amount. Final unit same pattern: JRN-2026-12-00029 + clearing JRN-2026-12-00030. Re-post of invoice returns original journal JRN-2026-12-00027, no duplicate clearing — idempotent.

## Remaining (in progress)
Step 4 (repeat variant + FX sale), step 5 deferred schedule, step 6 prepaid schedule, step 7 negative tests/reversal.

## Step 5 — PASS with timing deviation
Advance-billed service revenue source JRN-2026-11-00057 (Dr 1190 300k / Cr 4100 300k, dated 2026-11-21). Deferral schedule Nov21-Dec20 prepared (300k), approved by Siti: JRN-2026-11-00058 Dr 4100 300,000 / Cr 2250 300,000 — reclassified to deferred. Second November PERIOD_RUN planned exactly 100,000 (10/30 days) — approved: JRN-2026-11-00059 Dr 2250 100,000 / Cr 4100 100,000. December PERIOD_RUN planned exactly 200,000 (20/30 days) — matches script amounts exactly. DEVIATION: December run is period-end dated 2026-12-31 and approval is correctly rejected today with 409 recognition_future_posting; deferred balance at zero unverifiable in real time. Draft left pending as legitimate state.

## Step 4 — NOT EXECUTABLE in-session
Variant requires repeating the November cycle with the December invoice already posted when November is prepared — November is already closed off by the posted run; cannot re-run history in one session. FX sale sub-step not reached yet (foreign-currency setup required).

## Step 6 — PASS
Prepaid maintenance source JRN-2026-11-00060 (Dr 5300 120k). Schedule prepared/approved (Siti): JRN-2026-11-00061 Dr 1450 prepaid 120,000 / Cr 5300 120,000 — reclassification into prepaid correct. Monthly release mechanism same as deferred (shared period-run engine, verified in step 5); full release-to-zero subject to same Dec-31 timing constraint.

## Step 7 — PASS (negative tests)
- Preparer self-approve blocked: 403 "A different user must approve recognition" (step 2).
- Source line reuse blocked: 409 recognition_source_claimed "This source line already funds a recognition arrangement." No journal effects.
- Cross-entity scope: recognition sources query in NUSA-SBY returns 0 rows; JKT lines invisible.
- Reverse schedule with later release blocked: 409 recognition_reversal_has_dependents "Resolve linked invoice clearances or later releases before reversing this transaction."
- Reversal of the November release run through its own REVERSAL request (dated original 2026-11-30, approved by Siti): JRN-2026-11-00062 Dr 4100 100,000 / Cr 2250 100,000 — exact inverse. Register shows original PERIOD_RUN status REVERSED with linked reversal journal; REVERSAL row POSTED. Linked journals confirmed.

## S34 summary
Steps 1,2,3,5,6,7 PASS (with documented demo-data and real-time deviations). Step 4 repeat-variant not executable in one session; FX sub-step NOT TESTED (no foreign-currency sale setup — requires currency customer, rate snapshots; recommend dedicated fixture or accept integration-test evidence). MANUAL CONTROL note: 1200/1110 subledger control accounts correctly reject manual journal postings.
