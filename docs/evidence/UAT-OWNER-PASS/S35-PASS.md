# S35 pass instructions — intercompany

Agent rehearsal: PASS core — `../UAT-AGENT-RUN/S35-RESULT.md`. Script: `../S35/UAT.md`.

## Inspect
1. Hierarchy with cycle refusal.
2. IC pair posted atomically: JKT and SBY journals balance with opposite sides; soft-lock correctly blocked posting until cleared; correction approved.
3. December cross-currency evidence (from S42 step 1) also exercises this slice: USD 1000 pair, JRN-2026-12-00037 / SBY JRN-2026-12-00003, rate 15800 on lines.

## Re-verify
- Prepare one small IC journal as Budi; attempt self-approval (must 403); approve as Siti.

## Not covered in rehearsal
- IC order pairing (PO/SO mirror) — heavy fixture; integration tests cover it. Decide if sufficient.
- Single-entity-user denial — no third login existed.

## Sign-off
PASS / FAIL / CONDITIONAL: ______  Signature: ______________  Date: ______
