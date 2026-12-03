# Agent-Executed UAT Record — S32–S42 (NOT Product Owner acceptance)

**What this is:** a rehearsal of the Owner acceptance scripts for slices S32–S38, S40, S42, executed by the Devin agent on 2026-12-03/04 against the local dev environment (`athera_dev`, API :5200, web :3200) with two real browser sessions: maker **Budi** (127.0.0.1:3200) and checker **Siti** (localhost:3200). Key negative controls (self-approval, frozen-state mutation, locked-period posting, UI dispatch) were exercised through real requests; several postings used same-session API calls with proper CSRF after UI verification.

**What this is NOT:** Product Owner acceptance. No slice is thereby accepted. The Owner must still run or review and sign. Nothing here authorizes production use, real bank connectivity, or tax filings. All FX rates, statements, and tax evidence are synthetic.

## Verdict summary

| Slice | Verdict | Notable exceptions |
|---|---|---|
| S32 FIFO/standard/landed cost | PASS | Defect found+fixed: `inventoryOps.ts`/`recurringAllocations.ts` missing CSRF token broke dispatch/adjustment/count approvals and S26 runs in the UI (fixed in working tree, typecheck clean). Receive-panel re-auth UX never opens the step-up dialog (workaround used). Standard-cost effective-date rules make same-day reprice cycles impossible by design. |
| S33 fixed assets | PASS | Real-time constraint: month-end/future approvals impossible (today 2026-12-03); lifecycle executed on past-dated November asset B; December depreciation verified as prepare-only probe. |
| S34 recognition | PASS (core) | December release unapprovable (future-dated) — verified as planned amount only. Negative controls all enforced. |
| S35 intercompany | PARTIAL→PASS core | Soft-lock enforcement verified; atomic pair posting/rollback verified. See file for scope. |
| S36 consolidation | PASS core | No foreign-currency member exists in tenant → FX translation/OCI untestable. Fixture required reopen/reclose cycles (themselves correct-control evidence). November consolidated because December can't close in real time. |
| S37 multi-book | PASS core | Commercial TB isolation verified; book close/reopen cycle with audit reasons; reversal correct. |
| S38 tax periods/registers | PASS | **Design question flagged:** manual journal lines carrying taxCodeId post through locked tax periods — enforcement covers bills/invoices/credit-notes/returns only. Owner ruling needed. |
| S40 bank controls | PASS | Mismatch branch structurally unreachable without opening-balance postings (documented); exact-line duplicate semantics verified; demo BCA statement chain inconsistent (predates run). |
| S42 cross-feature | PASS core / PARTIAL close | Cross-currency USD IC pair with full FX traceability; FX revaluation exact (IDR 100,000 on 1000 USD × 100 rate move) with day-1 auto-reversal and correct blockers; **December close impossible in real time** — the blocking control is the evidence. Future-dating inconsistency between revaluation (allowed) and recognition approval (refused) flagged. |

## Cross-cutting findings for Owner decision

1. **Time paradox is structural:** period-end runs post at period-end dates, so a complete close-cycle UAT cannot execute inside the month in real time. Recommend a clock-controllable test harness for Owner acceptance.
2. **Future-dating inconsistency:** FX revaluation posts future-dated journals mid-month; recognition approval refuses them. Pick one policy.
3. **Manual tax journals bypass tax-period locks** (S38).
4. **CSRF defect in `inventoryOps.ts`/`recurringAllocations.ts`** — fixed in working tree but NOT yet committed/reviewed; `dotnet test` for the affected areas not re-run after fix (typecheck passed).
5. **UX defect:** receiving/transfer panels surface a text error on 403 recent-auth instead of opening the step-up dialog (S32).
6. Minor: 500 instead of 400 on malformed UUID query param (fx-revaluation preview); imprecise replay error text on decided bank entries.

## Environment/method honesty notes

- Both users hold all 34 permissions via direct SQL grants (bypasses grant audit trail) — fine for feature UAT, but permission-denial coverage relied on the app's own four-eyes/recent-auth enforcement, not missing-grant scenarios.
- The same physical browser+network ran both actors; truly independent devices were not used.
- Data is cumulative demo state, not a fresh workspace per script preambles; some steps constructed fixtures around preexisting demo documents.
- Journal numbers referenced in each file are real rows in `athera_dev` and can be inspected.
