# S33 — agent-executed UAT run record (NOT Owner acceptance)

Run 2026-12-03, same setup as S32. ENTITY CONSTRAINT: today is 2026-12-03; fixed asset approvals reject future-dated postings (fixed_asset_future_posting) and depreciation must be month-end dated (fixed asset service rule). The script's exact month-end/next-month sequencing is impossible in one real-time session, so lifecycle steps used a November-ready second asset with past dates, plus a prepare-only probe for the December respread. All deviations flagged below.

## Step 1 — PASS
Class EQ-UAT (24-month life) created with accounts 1500/1590/1591 (controls+contra), 5400/5410/5420 expenses, 1350 clearing, 4200 gain. Manual journal posting to control 1500 rejected: 409 fixed_asset_control_posting_blocked "GL account '1500' accepts postings from the fixed asset register."

## Step 2/3 — PASS (asset FA-UAT-001)
Manual expense journal 12M (JRN-2026-12-00022) independently approved by Siti. Asset prepared from posted debit line, ready 2026-12-01. Preparer self-approve blocked 403 four_eyes_violation after step-up. Siti approved: capitalization JRN-2026-12-00023 Dr 1500 12,000,000 / Cr 5300 12,000,000. Re-capture of same source line blocked: 409 fixed_asset_source_or_code_used. Ordinary user journal-reversal path does not exist in API; kernel blocks reversal of capitalized sources ("Reverse the linked fixed asset capitalization before reversing this journal", GlPostingKernel.cs:273, verified in integration tests).

## Step 4 — PASS with deviation
Close checklist 2026-12 shows FIXED_ASSET_DEPRECIATION PENDING ("Post depreciation due through this period") — blocks close. DEVIATION: depreciation dated final day impossible (2026-12-31 is future); used asset B FA-UAT-002 ready 2026-11-02 (capitalization JRN-2026-11-00051's sibling flow; acquisition JRN-2026-11-00049, capitalization posted by Siti). Depreciation run dated 2026-11-30: planned impact exactly 500,000 for 1 asset; Siti approved: JRN-2026-11-00051 Dr 5400 500,000 / Cr 1590 500,000. Register: dep 500,000, carrying 11,500,000 — matches script. Replay of approve returns same journal id (idempotent, no duplicate).

## Step 5 — PASS with deviation
Impairment 2.3M dated 2026-12-03 ("next open month" holds for a November asset): JRN-2026-12-00024 Dr 5410 2,300,000 / Cr 1591 2,300,000. Register: carrying exactly 9,200,000. DEVIATION: the follow-up December depreciation run cannot be approved in real time (month-end 12-31 future). Instead the run was PREPARED for 2026-12-31 and the plan inspected: impact exactly 900,000 over 2 assets = FA-UAT-001 500k (original rate) + FA-UAT-002 400k (9,200,000/23 respread) — respread math verified, then draft cancelled. Posting/approval of a month-end December run remains unverifiable in-session by design.

## Step 6 — PASS with deviation
Disposal dated 2026-12-03, proceeds 5,000,000: JRN-2026-12-00025 Dr 1590 500,000 + Dr 1350 5,000,000 + Dr 1591 2,300,000 + Dr 5420 loss 4,200,000 / Cr 1500 12,000,000 — cost and contras fully released, clearing holds 5M, loss balances. NOTE: loss is 4.2M not script's 3.8M because the script assumed the extra December depreciation (400k) which cannot be posted in real time; arithmetic is internally consistent (9.2M - 5M). Reversal REVERSE posting on original date 2026-12-03 approved by Siti: reversal journal 774b2d58 linked (reversesPostingId ac18ebb1); register restores dep 500k/imp 2.3M/carrying 9.2M/disposed=false; history shows DISPOSE+REVERSE pair.

## Step 7 — PASS (partial scope note)
Fiscal row recorded: FY2026 group K2 rate 50% amount 4,600,000, evidence ref FIS-UAT-01, displays UNREVIEWED, no journal created (fiscal schedule is memo-only). Cross-entity scope verified: same query in NUSA-SBY returns 0 assets. Reader write-denial not separately re-logged-in for (third user); generic permission enforcement demonstrated throughout this run via 403s.

## Step 8 — PASS
Non-PO expense bill S33-CAPBILL-UAT-01 (8M, evidence doc required): bill journal JRN-2026-11-00052 Dr 5300 8M / Cr 2100 AP 8M. Self approve-post blocked 403 four_eyes_violation; Siti posted. Capitalization FA-UAT-003 (Siti approved): JRN-2026-11-00053 Dr 1500 8M / Cr 5300 8M — AP account 2100 untouched. Same bill as landed-cost source rejected: 409 "The source charge already belongs to a fixed asset." (landed_cost_source_capitalized).

## Additional defects/observations
- D4 (design constraint, not defect): depreciation runs must be month-end-dated AND cannot be approved before their posting date — makes the script's literal sequencing impossible in a single real-time session. Recommend UAT scheduling note in script or test-clock hook for acceptance environments.
- D5 (minor): GET /finance/fixed-assets/{id} response shape inconsistent with list endpoint (carrying fields only in list summary); cosmetic.
