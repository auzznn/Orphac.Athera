# S35 — agent-executed UAT run record (NOT Owner acceptance) — PARTIAL

Run 2026-12-03, same setup. Setup: control accounts+mappings INTERCOMPANY_DUE_FROM 1160 / INTERCOMPANY_DUE_TO 2320 created in BOTH NUSA-JKT and NUSA-SBY; ordinary offsets 1190 (JKT) / 1191 (SBY).

## Hierarchy — PASS
SBY linked as child of JKT (200). Reverse direction refused: 409 "The relationship would create a hierarchy cycle." Foreign-tenant parent probe and restricted-user visibility NOT separately tested (no third login / foreign tenant fixture).

## Period and journal — PASS
IDR allocation 2,500,000 JKT(receivable)<-SBY(payable), posting 2026-12-01, offsets validated (control-account offset correctly rejected 409 intercompany_offset_not_eligible during setup). Preparer self-approve blocked: 403 "The preparer cannot approve their own request." Soft-lock test: ALL lock on JKT 2026-12 -> approval refused 409 period_soft_locked "posting from INTERCOMPANY needs the lock-override permission" — no journal created on either side. One-grant reviewer and unverified reviewer probes not separately tested (RequireRecentAuth on endpoint verified throughout this run).

## Atomic posting — PASS
Lock cleared; Siti approved: JKT JRN-2026-12-00031 Dr 1160 2,500,000 / Cr 1190 2,500,000; SBY JRN-2026-12-00001 Cr 2320 2,500,000 / Dr 1191 2,500,000 — one balanced journal per entity, same transaction amount, opposite sides, both IDs on request. Retry approval returns SAME journal ids (no duplication).

## Correction — PASS
Correction prepared 2026-12-02 (reason credit note ref), approved by Siti: compensating pair JKT 0f7b1d2f + SBY 92d69132. Original journals unchanged (immutability invariant). Linked via correction request.

## Order links — NOT TESTED
Requires matched intercompany PO/SO pair (entities as mutual partners, mirrored revisions). Heavy fixture; not reached in-session. Recommend dedicated test or accept integration-test evidence (S35 Postgres tests cover pairing rules).

## Isolation — PARTIAL
Cross-entity scope enforcement demonstrated throughout run (SBY queries return empty for JKT data). Single-entity-user probe not tested (no third login).
