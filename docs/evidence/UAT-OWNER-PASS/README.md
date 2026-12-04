# Owner Pass Instructions — S32–S42

These are YOUR acceptance documents. The agent cannot sign them. Each file gives:
1. The shortest path to re-verify the slice on the running local app.
2. What the agent already verified in its rehearsal (`docs/evidence/UAT-AGENT-RUN/Sxx-RESULT.md`) — you may re-check or trust-but-sample.
3. What ONLY you can decide (policy questions the rehearsal surfaced).
4. A sign-off block. Signing = Owner acceptance. Until signed, the slice stays PO_ACCEPTANCE_PENDING.

## Before you start
- App: http://127.0.0.1:3200/login (use exactly this origin).
- Maker: `budi.santoso@demo.athera.local` / Checker: `siti.rahayu@demo.athera.local` — password `AtheraDemo!2026` for both. Use two browser profiles or normal+incognito so sessions stay separate.
- Data is cumulative demo state from the agent rehearsal — the documents already exist. You can INSPECT them (fastest) or REBUILD fresh ones (strongest). Recommended: inspect a sample, rebuild one flow per slice.
- Time paradox warning: period-end close CANNOT be fully executed inside the month (postings are period-end dated). The rehearsal documents this. Decide whether you accept the control evidence as-is or want a clock-controllable environment first.

## Files
| Slice | Instruction file | Agent rehearsal verdict |
|---|---|---|
| S32 inventory costing | S32-PASS.md | PASS (with defects found+fixed) |
| S33 fixed assets | S33-PASS.md | PASS (time deviation) |
| S34 recognition | S34-PASS.md | PASS core |
| S35 intercompany | S35-PASS.md | PASS core |
| S36 consolidation | S36-PASS.md | PASS core (no FX member) |
| S37 multi-book | S37-PASS.md | PASS core |
| S38 tax periods | S38-PASS.md | PASS + 1 policy question |
| S40 bank controls | S40-PASS.md | PASS |
| S42 cross-feature | S42-PASS.md | PASS core + policy questions |

Cross-slice policy questions requiring YOUR ruling before or during sign-off: see OWNER-DECISIONS.md.
Comparison of what the agent did vs what remains yours: see AGENT-VS-OWNER.md.
