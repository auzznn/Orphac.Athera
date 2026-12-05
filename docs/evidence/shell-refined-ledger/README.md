# Refined Ledger shell — evidence packet

Status: CODE_COMPLETE / ENGINEERING_PASS / PO_ACCEPTANCE_PENDING.
Contract: `docs/handover/ATH-SHELL-REFINED-LEDGER-HANDOVER.md`. Design record: `docs/design/shell-refined-ledger.md`.

## Gates (logs in this directory)

| Gate | Result | Log |
|---|---|---|
| `npm run typecheck` | PASS | typecheck output embedded in build.log (tsc run before build) |
| `npm run lint` | PASS (warnings only, pre-existing) | lint output in session; zero errors on touched files |
| `npm test` (Vitest) | PASS 192/192 incl. 14 new focused tests | `vitest-final.log` |
| `npm run build` | PASS | `build.log` |
| Chromium s00-auth | PASS | `e2e-s00s43.log` |
| Chromium s01-workspace | PASS 5/5 (with s05) | `e2e-s01s05.log` |
| Chromium s05-procurement | PASS | `e2e-s01s05.log` |
| Chromium s43-ask-athera | PASS 3/3 | `e2e-s43b.log` |
| **Full Chromium suite** | **PASS 61/61 (EXIT 0, 5.0m)** — first run 59/2 with two stale-presentation assertions, fixed in the spec update commit and verified in isolation 6/6 before the final run | `e2e-full-final.log` (final), `e2e-full.log` (first run), `e2e-fixcheck.log` (isolation) |

## Screenshots (`shots/`)

32 captures: 1440, 1024, 800, 390 (page + drawer), palette, entity menu, sign-in — each in light+dark × id+en.
Missing vs the handover list, honestly:
- **1280px page captures** — not captured as a page viewport; Tanya-docked-at-1280 evidence exists in `../S43/screenshots/s43-sheet-docked-1280.png` (e2e).
- **Tanya open states** — the assistant is disabled locally (no model), so the trigger correctly hides; Tanya states are covered by the mocked `s43` e2e screenshots instead.
- **`signin-1440-id-*` rendered en-US copy** (capture script did not seed the locale on fresh sign-in pages); ID sign-in copy is catalogued and was verified live.

Comparison against the reference set and every accepted difference: `docs/design/shell-refined-ledger.md` §"Reference comparison".

## Contrast table

Computed table in `docs/design/shell-refined-ledger.md`; all text pairs pass WCAG AA ≥ 4.5:1 except the faint placeholder tone (decorative/placeholder use only).
