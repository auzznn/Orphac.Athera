# Evidence: brand migration to the orphac Athera identity (V1 sidebar shell)

Status: **ENGINEERING_PASS, PO_ACCEPTANCE_PENDING**. This is not an Owner sign-off. The design record is in [`docs/design/brand-migration.md`](../../design/brand-migration.md).

## Verification logs (real output, `apps/web`)

| Check | Log | Result |
|---|---|---|
| `npm run typecheck` | [typecheck.log](typecheck.log) | pass |
| `npm run lint` | [lint.log](lint.log) | pass |
| `npm run test` (vitest) | [test.log](test.log) | 18 files, 50/50 tests |
| `npm run build` | [build.log](build.log) | pass |
| `npm run e2e:fresh` (Playwright, fresh PostgreSQL DB, real API) | [e2e.log](e2e.log) | 31/31 |
| Impeccable detector over `apps/web/src` | [impeccable-detect.json](impeccable-detect.json) | `[]` |
| Rendered shell facts (computed styles, rail persistence, focus) | [shell-checks.log](shell-checks.log) | see log |

The e2e run regenerates the slice screenshots under `docs/evidence/S*/screenshots`. Those PNGs are pinned slice evidence, so the regenerated copies (now in the new identity) are stored here in [`e2e-screenshots/`](e2e-screenshots/), and the pinned originals were restored unchanged.

## Screenshots (`screenshots/`, 1440×900 and 390×844)

| View | App | app.html mock |
|---|---|---|
| Login | app-login-1440, app-login-390 | none (no mock) |
| Overview | app-overview-1440, app-overview-390 (`/` Ringkasan Sesi) | mock-overview-1440, mock-overview-390 |
| List | app-list-1440, app-list-390 (procurement PO list) | mock-list-1440, mock-list-390 |
| Detail sheet | app-detail-1440, app-detail-390 (procurement `#po-detail-sheet`, PO-2026-00007) | mock-detail-1440, mock-detail-390 (PO-2026-0418) |
| Collapsed rail | app-rail-collapsed-1440 | mock-rail-collapsed-1440 |
| Mobile drawer | app-drawer-390 | mock-drawer-390 |
| Entity switcher | app-scope-popover-1440 | none |

The detail shot uses the PO detail sheet because the fresh seed used for the screenshots held no supplier bills. The collapsed rail and the drawer each exist at one width only (the rail is desktop-only, the drawer mobile-only).

## Remaining visible differences from app.html, and why

1. **No "Tanya Athera" button or panel.** Ask Athera is not built, and the Owner brief forbids placeholder AI controls.
2. **The breadcrumb stops at the module** ("PT Nusantara Distribusi Jakarta / Pengadaan") instead of the document. Pages don't expose the selected document to the shell, and adding that is a logic change.
3. **No document trail.** No screen renders an ordered document chain with step state, and drawing one would invent steps.
4. **No posting preview drawer.** The Owner chose inline previews. Only the supplier-bill post has a review step (restyled inline). Other postings are one-step today; that is a behaviour gap, not styling.
5. **Dates read `2026-11-11`, not `12 Nov 2026`.** The page formatters are logic, out of scope. Money already renders `Rp 48.840.000`.
6. **The status filter is a native select**, not a segmented switch, because the markup and state differ.
7. **The navigation carries the app's real modules and labels.** It includes workspaces, invitations, approvals, partners and catalog, keeps Billing and Receivables separate, and uses labels such as "Ringkasan Sesi". Grouping follows the brand where modules map.
8. **Nav items are 40px (DESIGN.md)**, not the mock's ~33px, so the nav scrolls at 900px viewport height.
9. **Hover is Stone and selected segments are Cobalt Wash (DESIGN.md).** The mock uses an undocumented `#ECEAE3`. Item radius is 12px, against the mock's 9–10px.
10. **Account footer** shows email, a two-segment ID/EN toggle and a labelled sign-out, where the mock has role text, a one-button toggle and icon-only sign-out. These are existing data and controls.
11. **Collapsed rail** shows the small mark with the expand button under it, plus a vertical ID/EN toggle. The mock shows only the expand button.
12. **Copy is longer and more technical** (PostgreSQL/RLS mentions, OD policy banners, long page titles). i18n text was out of scope. Eight OD policy banners stay Ochre (pending policy), which is an Owner call.
13. **Tables are denser**: multi-line cells and document numbers in Ink rather than Cobalt Deep links. At 390px, rows stack as cards (the existing responsive pattern) instead of the mock's horizontal scroll with a sticky first column.
14. **Page content width and padding** follow each page's existing wrapper (max-w per page), not the mock's 1180px workbench.

## UAT script (Owner)

1. Run `npm run e2e:fresh` from `apps/web`, or open a seeded local stack, and sign in as a demo user. Check the login page: lockup, Urbanist headline, 44px inputs, an Ink "Masuk ke Athera" button.
2. On `/`, check the Card sidebar, the grouped nav, locked modules (lock icon plus a hover reason), the entity switcher, and the footer (ID/EN, Keluar).
3. Open an entity, then Pengadaan. Check the breadcrumb, the Urbanist title, the Cobalt tab underline, pill badges with icons, a Stone table header, and Rupiah with tabular figures.
4. Collapse the rail with the panel icon, reload, and confirm it stays collapsed. Expand it again.
5. At a width of 390px, open the menu (focus moves to the close button), press Esc (focus returns to the menu button), and open the drawer again to switch entity.
6. Tab from the top of any page: the first stop is "Lewati ke konten utama", and the focus ring is 2px Ink.
7. On a supplier bill in APPROVED state, press Posting. Check that the inline review shows supplier, date and net AP, with Batal and the named confirm.

## Impeccable audit (shell, procurement list, PO detail sheet)

| # | Dimension | Score | Key finding |
|---|---|---|---|
| 1 | Accessibility | 3 | Mobile drawer has no focus trap; content behind stays tabbable (P2) |
| 2 | Performance | 4 | Two font families via next/font, SVG logos, no new JS deps |
| 3 | Theming | 4 | Palette reset to tokens; no raw hex or palette classes; light-only by brand decision |
| 4 | Responsive | 3 | Nav scrolls at 900px height; long nav labels wrap |
| 5 | Implementation integrity | 3 | Breadcrumb lacks document level; trail and preview drawer absent (behaviour-bound) |
| **Total** | | **17/20** | **Good** |

Findings fixed during the audit:
- The duplicate login lockup was removed.
- The scope hint crowding the nav moved into the popover.
- The doubled "Pilih Entitas" label was collapsed to one line.
- The informational overview notice is now neutral.
- Two status-filled buttons became secondary.
- Opening the mobile drawer now focuses its close button.

Open items:
- P2 drawer focus trap / `inert` background.
- P2 document-level breadcrumb and trail (needs page→shell context).
- P3 collapsed-rail tooltips appear on hover only (`title`); accessible names are kept with sr-only labels.

Detector:
- Source scan: `[]`.
- Rendered scan of `/login`: one `cream-palette` warning on `body` (`#F2F1EC`). This is a false positive: Stone is the brand-mandated canvas.
