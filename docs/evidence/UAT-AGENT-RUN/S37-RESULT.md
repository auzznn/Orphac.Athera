# S37 — agent-executed UAT run record (NOT Owner acceptance) — PASS (core)

Run 2026-12-03, NUSA-JKT, commercial 2026-11 CLOSED as baseline.

1. PASS: Fiscal adjustment book FISCAL-UAT (c9f2e1f4) created; book periods auto-created mirroring fiscal year; book 2026-11 period OPEN while commercial 2026-11 CLOSED — exactly per script.
2. PASS: Balanced correction 750,000 (1190/5300, evidence memo TAX-MEMO-UAT-01) in book; self-decision blocked 403 "The preparer cannot decide their own journal request."; Siti approved after auth: JRN-2026-11-00067 with accountingBookId set to the book.
3. PASS: Commercial trial balance export for 2026-11 after posting: 1190 ending credit 2,320,000 — unchanged, excludes the fiscal correction (verified again after reversal). NOTE: trial-balance export has no book parameter (commercial-only by design); book register visibility via the multi-book journal workspace (book-scoped journal requests carry accountingBookId).
4. PASS: Book period closed with reason; new adjustment blocked 409 "The selected adjustment-book period is closed."; commercial 2026-11 unaffected (stays CLOSED). Reopened with different reason — closeNote/reason retained on period record with actor+timestamp fields.
5. PASS: Reversal journal request (linked reversalOfJournalId) approved by Siti: JRN-2026-11-00068 posted in same adjustment book; commercial TB still unchanged.
6. PARTIAL: no-grant user read/write denial not separately tested (no third login; generic permission middleware enforced throughout run). Mobile viewport cosmetic check not performed.
