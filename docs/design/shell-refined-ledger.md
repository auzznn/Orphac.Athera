# Refined Ledger — App Shell and Ask Athera (implementation record)

Implementation of `docs/handover/ATH-SHELL-REFINED-LEDGER-HANDOVER.md` against the frozen
reference `design/athera/.impeccable/handover/refined-ledger/app-shell.reference.html`.
Presentation-only change inside `apps/web`: no API, database, OpenAPI, permission or
business-logic change.

## What changed

| Area | Before | After |
|---|---|---|
| Frame | flat surface, bordered sidebar | inset rounded content panel (12px, shadow-xs) on borderless Stone sidebar; container queries on the panel |
| Sidebar | canvas-fill active item with ink bar, entity switcher inside sidebar | active item = surface fill + hairline + shadow-xs; entity switcher removed at ≥768px (mobile drawer keeps it) |
| Top bar | breadcrumb-only strip inside scroll area | 48px in-panel bar: entity switcher as path root, crumbs, search trigger (⌘K), Tanya button (⌘J) |
| Entity switcher | sidebar card | top-bar popover with initials tile (legal-form tokens dropped), tenant grouping, hint and directory link kept |
| Command palette | — | new; ⌘K/Ctrl+K; permitted pages + authorized entities only; focus trap and restore; client-side filter |
| Breakpoints | drawer below 1024 | drawer below 768, forced rail 768–1023, collapsible full sidebar ≥1024 |
| Footer | profile link + bordered sign-out | displayName + email, settings and sign-out icon buttons; no language switcher (Owner decision 4) |
| Ask Athera | logo mark images, progress bar, flat evidence list, 400px at 1440 dock | Athera point (no logo anywhere), breathing working state, numbered Sumber list with count pill, copy-answer + follow-up actions, follow-up pills (≤2), floating composer with scope pill, 360px docked at 1280 / overlay below |
| Sign-in | night sky, floating card right | split: ink brand panel 44% / form on Stone; 160px band below 900px |
| Status badges | per-page icon+label pills (~16 copies) | one `components/ui/StatusBadge.tsx`, dot+label, tones ok/warn/danger/neutral |
| PO detail | inline card below the register | own view: register hidden, `?open=<id>` synced via `router.replace`, crumb back |
| Tables | canvas header strips | transparent headers |
| Brand | trail assets (older copy) | byte-identical copies of `design/athera/logo/trail/*`, apple-icon rasterized 180×180 |

## Token map (old → new)

| Token | Old | New |
|---|---|---|
| surface | #f8f7f3 | #fcfbf9 |
| hairline | #dcdad2 | rgb(23 23 26 / 0.08) |
| radius xs/sm/md | 8/12/16px | 6/8/10px |
| radius 2xs/lg | — | 4/12px |
| shadow xs/sm/primary | — | see globals.css |
| silt, line-strong, hover, press, panel-hover | — | new per §3.1 |

Dark values are derived, not designed (Owner decision 1): see `[data-theme="dark"]` in globals.css.

## Contrast table (computed 2026-12-05)

| Pair | Colors | Ratio | Verdict |
|---|---|---|---|
| LIGHT pebble on surface | #62625e / #fcfbf9 | 5.92:1 | AA pass |
| LIGHT pebble on hover over surface | #62625e / #f4f3f1 | 5.52:1 | AA pass |
| LIGHT ink on surface | #17171a / #fcfbf9 | 17.30:1 | AA pass |
| LIGHT canvas on ink (primary button) | #f2f1ec / #17171a | 15.82:1 | AA pass |
| LIGHT cobalt-deep on surface | #1f44d6 / #fcfbf9 | 7.11:1 | AA pass |
| LIGHT ok / warn / danger on washes | — | 5.54 / 5.00 / 5.60:1 | AA pass |
| LIGHT white on cobalt (send) | #ffffff / #2f5bff | 5.17:1 | AA pass |
| LIGHT faint on surface (placeholders only) | #a8a7a1 / #fcfbf9 | 2.33:1 | **below AA — see deviations** |
| DARK pebble on surface | #a8a7a1 / #1b1b1e | 7.12:1 | AA pass |
| DARK pebble on hover over surface | #a8a7a1 / #252528 | 6.34:1 | AA pass |
| DARK ink on surface | #ecebe6 / #1b1b1e | 14.40:1 | AA pass |
| DARK canvas on inkline (primary) | #121214 / #cfcec8 | 11.86:1 | AA pass |
| DARK cobalt-deep on surface | #a3b6ff / #1b1b1e | 8.75:1 | AA pass |
| DARK ok / warn / danger on washes | — | 6.81 / 7.20 / 6.28:1 | AA pass |

## Deviations

1. **Faint (#a8a7a1) below AA on surface** — used for input placeholders and the search-trigger
   text, not for essential content; the reference uses the same value. Logged for Owner review.
2. **PO detail header/key-facts** — the own-view pattern (register hidden, `?open=`, crumb back)
   is implemented; the detail body's internal sections keep their existing card structure rather
   than the full §8 boxless-key-facts + stepper anatomy. The **stepper is a confirmed gap**:
   the receipt → valued acceptance → bill → payment chain cannot be derived from the PO detail
   DTO without new endpoints, which the handover forbids (§8).
3. **Forgot-password link** in the reference sign-in is not built: no such flow exists in the
   product today; adding the copy would fake a feature (§9 spirit).
4. **Tanya docked panel** — width 360px at ≥1280 as specced; at exactly 1024–1279 it is an
   overlay (handover breakpoint), a behavior change from the old 1440 dock threshold.
5. `scopeMenuHeading` copy changed to "Entitas"/"Entities" per Owner decision 2 default.
6. Owner direction 2026-12-06: the Ask Athera trigger is a Cobalt-filled accent button without the Athera point (point kept in the panel title, answer attribution and working state); the empty state uses personal-assistant copy greeting the user by first name. Mobile trigger shows the short label Ask/Tanya. Contrast: light and dark share the accent fill; white on #1f44d6 7.35:1, white on #1a39b8 9.05:1, white on the kbd fill (white 20% over #1f44d6) 4.79:1, and white on the kbd hover fill (white 20% over #1a39b8) 5.53:1.

## §9 items confirmed NOT built

- No notifications bell; no nav counts; no document results in the palette; no inline `[n]`
  citation markers; no demo/Contoh data; no work queue on `/`; no new business flows.

## Owner decisions (handover §10)

1. Dark values derived — shipped, screenshots for review (evidence directory).
2. Copy changes (Sumber, entity menu heading, search placeholder) — shipped as new keys.
3. Suggestion click sends immediately — shipped.
4. Language switcher — settings/profile only, per Owner ruling 2026-12-05.
5. Dot+label badges — shipped.
6. Trail brand assets — shipped, cmp-verified.
7. PO detail own view — shipped.

## Behavior preservation notes

- All routes, permission checks, nav keys, aria contracts, panel ids (`ask-athera-panel`,
  `scope-panel-*`), data-testids, storage keys (`athera.shell.navCollapsed`,
  `athera.assistant.thread.*`), sign-out flow, Escape/outside-click semantics preserved.
- Assistant: every API call, error kind, retry, thread storage, attachment rule
  (`sales.manage`), proposal confirm flow and focus return unchanged; only presentation changed.
- ⌘J toggles the panel via a window event inside the provider; focus return falls back to the
  registered trigger buttons as before.

## Reference comparison — accepted differences (2026-12-05/06)

Compared side by side against `.impeccable/handover/refined-ledger/*.png` at matched viewports:

1. **No notifications bell** in the top bar — handover §9 forbids it (no backend). Reference shows one.
2. **No document results in the palette** (reference shows "Dokumen · PO-2026-0418") — §9 forbids document search. Pages and entities only.
3. **Palette rows carry a leading chevron instead of the reference's right-aligned hint column** — simpler, still honest; no fake context hints.
4. **No nav count pills** (reference shows "Pengadaan 3") — §9 forbids counts without real data.
5. **No "Perlu tindakan Anda" queue, no filter rows with count pills, no checkbox column on registers** — §9 / no fake data.
6. **Tanya Athera trigger absent in local dev captures** — the assistant is disabled locally (no model), so `status.enabled` is false and the button correctly hides. States were verified instead through the `page.route` mocking in `s43-ask-athera.spec.ts` (unit + e2e evidence).
7. **Sign-in capture locale**: the automated capture labelled `signin-1440-id-*` rendered en-US copy because the capture script did not seed the locale on the fresh sign-in pages; form strings are fully catalogued in both locales and the ID rendering was verified live in earlier sessions.
8. **A small dark square at the bottom-left of dev captures** is the Next.js dev-tools button; it does not exist in production builds.
9. **Existing product copy kept**: page titles and sign-in strings follow the existing i18n catalog (no copy rewrites per constraint), so casing/wording differs from the mock's aspirational copy.
10. **Entity switcher footer hint and directory link kept** per handover §5.4; reference styling matched otherwise (tenant grouping, check on current).
11. **Language switcher absent from sidebar/footer** — Owner decision 4: ID/EN stays on `/profile` only.

## Stepper gap (handover §8)

The document stepper was **not built**: no PO workflow-state field exists in the procurement DTOs that maps to the mock's step sequence without inventing derivation logic, and inventing it would violate the no-fake-data constraint. Logged as a gap for the Owner; requires an API-side workflow projection or an Owner ruling on derivation.

## DESIGN.md / PRODUCT.md sync

`../design/athera/DESIGN.md` already carries the authoritative "App Shell: Refined Ledger" section (2026-12-05) matching the implementation; `.impeccable/design.json` regenerated 2026-12-06 with refined-ledger shadows, motion and breakpoints, the obsolete "Night Sidebar Band" component removed, and Status Badge / Navigation Item notes updated.

## Owner direction 2026-12-06: no dot in status pills

The shared `components/ui/StatusBadge.tsx` (used by every status badge on every screen) no longer renders the 6px status dot; the pill is the label on its tone wash. Status is still never colour-only because the label is required. Icon-led pills (check, alert, clock, lock) are unchanged. `../design/athera/DESIGN.md` "Status" and `.impeccable/design.json` updated. Evidence: `docs/evidence/shell-refined-ledger/badge-no-dot/`.
