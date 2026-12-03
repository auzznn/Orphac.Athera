# S36 — agent-executed UAT run record (NOT Owner acceptance) — CORE PASS

Run 2026-12-03. DEVIATIONS: (a) no foreign-currency entity exists in the NUSA tenant (SMDR-BDG is a separate tenant) so FX translation rates/OCI reserve untestable here; both members IDR, rates array empty — preview accepted without rates since no foreign member; (b) fixture construction required reopen/reclose cycles of 2026-11 in both entities (itself evidence for step 5 mechanism); (c) consolidation month = November because December cannot close in real time (month-end depreciation/future-posting constraints documented in S33/S34).

## Verified
- Period gate: preview before closing rejected 409 consolidation_period_not_closed (enforced: all member periods through month must be non-OPEN; soft-locks alone INSUFFICIENT despite error message saying "locked" — status must be CLOSED/LOCKED. Tested: soft-locked-but-open December rejected).
- Acquisition elimination enforced: preview without elimination rejected 409 "Supply the investment/pre-control equity elimination for PT Nusantara Niaga Surabaya."
- Fixture: JKT investment 100M (JRN-2026-11-00066 Dr 1170/Cr 3100), SBY equity 100M cash, reciprocal IC balance 2.5M (posted in Nov via approved reopen cycle: JKT rj 12462902, SBY pj 41ba75cf).
- Preview math exact: 1160 due-from 2,500,000 adj -2,500,000 ending 0; 2320 due-to -2.5M adj +2.5M ending 0; 1170 investment 100M adj -100M ending 0. Automatic PAIR elimination references exact S35 journal e3b75848. Attribution: effectiveOwnership 100, NCI zero. Statements include translationReserve/nciEquity/parentEquity keys.
- Four-eyes: maker publish blocked 409 consolidation_self_approval "An independent approver must publish the package." (after step-up). Siti published run 8d00ce65 at 2026-12-03T16:51:23Z.
- Consolidation creates NO entity journals (report-only) — consistent with unchanged entity journal counts.
- Step 5 staleness: approved reopen of JKT 2026-11 -> review of published run returns stale:true. Reclosed, prepared linked replacement 2335fa82 (replacesRunId set), Siti published: both packages visible in register (total 2).
- Step 2 omit-rate blocking and step 5 reader-grant-removal non-disclosure, step 6 mobile viewport: NOT TESTED (no FX member / no third user / cosmetic).
