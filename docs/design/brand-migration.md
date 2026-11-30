# Brand migration: orphac Athera identity (V1 sidebar shell)

Date: 2026-11-23. Scope: `apps/web` styling, layout, assets, fonts and metadata only. No API, database, migration, OpenAPI/client or business-logic change. Directed by the Product Owner; **not accepted** (PO_ACCEPTANCE_PENDING).

Sources: `DESIGN.md` (tokens and components), `../design/athera/PRODUCT.md` (brand rules), `../design/athera/app.html` (visual target), `../design/athera/logo/` (artwork, copied unmodified).

## What changed

- **Tokens** — `apps/web/src/app/globals.css` replaces the teal/sage `:root` variables with a Tailwind v4 `@theme`. `--color-*`, `--radius-*` and `--shadow-*` are reset to `initial`, so the default palette (green-, slate-, blue- …), stray radii and stray shadows no longer generate CSS. Every component uses token classes (`bg-surface`, `text-pebble`, `border-control`, `rounded-sm` …). `rg 'var\(--' apps/web/src --glob '*.tsx'` returns nothing, and no raw hex or palette class remains in `src`.
- **Browser surfaces** — text selection is Ink on Cobalt Line, the caret is Cobalt, `:focus-visible` is a 2px Ink outline at a 3px offset, scrollbars are thin with a Silt thumb, checkboxes and radios use an Ink accent, and `font-feature-settings: "tnum"` is on tables, `.tabular-nums`, `.font-code`, `time`, and date and number inputs. The `prefers-reduced-motion` block is kept.
- **Fonts** — `next/font/google`: Urbanist 500 (`--font-urbanist`) for page titles and the login headline, Manrope 400/500/600 (`--font-manrope`) for everything else. The system stack is now only a fallback. `.font-code` is now Manrope 500 with tnum; there is no monospace face. `font-bold` became `font-semibold`, and uppercase and tracked labels were removed.
- **Logo and icons** — `public/brand/athera-lockup.svg`, `athera-mark.svg` and `athera-mark-small.svg` are byte-identical copies (`cmp`). `src/app/icon.svg` is a copy of `athera-mark-small.svg`. `src/app/apple-icon.png` is `athera-icon.svg` rasterized at 180×180 with no recolour (Owner approved). Metadata title is "Athera", description "AI-native ERP for Indonesian businesses."
- **App shell** (`AppShell.tsx`):
  - Sidebar: 240px Card sidebar with the lockup, an explicit legal-entity switcher (entity name plus `tenant · entity · currency`), and grouped navigation (Pembelian / Penjualan / Keuangan headers; the other groups are separated by spacing).
  - Nav states: the active item is Cobalt Wash with Ink text. Locked items show a Pebble label, a Pebble lock and the existing `lockedSuffix` reason (title plus sr-only).
  - Collapse: the sidebar collapses to a 60px rail (mark-small, icon-only items with sr-only labels), persisted in `localStorage["athera.shell.navCollapsed"]`.
  - Footer and top bar: an account footer (initials avatar, name, email, ID/EN toggle, sign out), and a Stone top bar with a breadcrumb (entity / current module).
  - Below 1024px: a Card top bar (menu, mark, page title), and the sidebar opens as a 264px drawer with a scrim. Esc closes it and returns focus to the menu button; opening it focuses the close button.
  - Unchanged: every route, permission rule, i18n key, aria label, panel id and Escape/outside-click handler.
- **Pages and detail sheets** — mechanical token codemod (AST-based, className strings only; an AST comparison with className values blanked shows no other change outside the files listed under Deviations), then a manual pass:
  - Page titles are Urbanist 24px.
  - Badges are pills: icon, label and wash, with a Silt rule for neutral.
  - Buttons: Ink primary, Card/Silt secondary, danger secondary with Brick ink. No status-filled buttons remain.
  - Inputs have a Control stroke.
  - Tabs are underline tabs with a Cobalt underline; segmented filters are Card trays with a Cobalt Wash segment.
  - Tables have Stone header strips and Silt rules.
  - 12 money/variance sites lost their status colour (each already had a label).
  - The supplier-bill posting review is restyled inline as key/value rows with Cancel plus the named confirm.

## Token map (old variable → new token)

| Old (teal ledger) | New token / utility | Value |
|---|---|---|
| `--bg-canvas` | `canvas` (Stone) | `#F2F1EC` |
| `--bg-surface` (#fff) | `surface` (Card) | `#F8F7F3` |
| `--bg-chrome` | `canvas` (hover, skeleton); sidebar → `surface` | |
| `--bg-subtle` | `canvas` (table headers, strips) | |
| `--border-hairline` | `hairline` (Silt) | `#DCDAD2` |
| `--border-strong` | `control` on input/select/textarea; `hairline` elsewhere | `#86857F` / `#DCDAD2` |
| `--text-primary` | `ink` | `#17171A` |
| `--text-secondary`, `--text-muted` | `pebble` | `#62625E` |
| `--accent-primary` | `ink` (action fill) · `cobalt-wash` (selected fill) · `cobalt-deep` (link text) · `pebble` (icons) · `cobalt-line` (selected border) | |
| `--accent-primary-hover` | `inkline` | `#2E2E33` |
| `--accent-primary-ink` | `canvas` on Ink; `ink` on Cobalt Wash | |
| `--accent-tint` | `cobalt-wash` (selected); hover → `canvas` | `#E3E9FF` |
| — | `cobalt`, `cobalt-line`, `faint` | `#2F5BFF`, `#B9C8FF`, `#A8A7A1` |
| `--status-ok-bg/-text` | `ok-wash` / `ok` (Fern) | `#E5F0EA` / `#1F6B45` |
| `--status-warn-bg/-text` | `warn-wash` / `warn` (Ochre) | `#F5EBD5` / `#8A5A00` |
| `--status-danger-bg/-text` | `danger-wash` / `danger` (Brick) | `#FBE9E6` / `#B42318` |
| `--status-*-border` | removed on washes; `hairline` on Card; `danger`/`control` on inputs | |
| `--radius-sm` (4px) | `rounded-sm` 12px controls; badges `rounded-full`; chips `rounded-xs` 8px | |
| `--radius-md` (6px) | `rounded-md` 16px sheets, popovers | |
| `shadow-lg` etc. | `shadow-drawer` only (drawer, popover) | `0 12px 32px -12px rgb(23 23 26 / .18)` |

## Contrast (computed, WCAG 2.x relative luminance)

| Pair | Ratio | Use |
|---|---|---|
| Ink on Stone / Card | 15.82 / 16.69 | body text |
| Pebble on Stone / Card | 5.42 / 5.71 | secondary text, labels, nav |
| Stone on Ink / Inkline | 15.82 / 11.94 | primary button / hover |
| Cobalt Deep on Stone / Card / Cobalt Wash | 6.50 / 6.86 / 6.08 | links |
| Ink on Cobalt Wash | 14.79 | active nav, selected rows and segments |
| Pebble on Cobalt Wash | 5.07 | secondary text in selected rows |
| Ink on Cobalt Line | 10.88 | text selection |
| Fern on Fern wash / Card | 5.54 / 6.03 | ok badges |
| Ochre on Ochre wash / Card | 5.00 / 5.53 | pending badges, warn alerts |
| Brick on Brick wash / Card | 5.60 / 6.13 | blocked badges, errors, danger buttons |
| Control on Stone / Card (non-text) | 3.27 / 3.45 | input strokes (≥3:1) |
| Cobalt on Stone / Card (non-text) | 4.57 / 4.82 | active tab underline |
| Ink focus ring on Stone / Card | 15.82 / 16.69 | focus |
| Faint on Stone / Card | 2.13 / 2.25 | decorative breadcrumb separator only (aria-hidden); never text or meaningful icon |

## Deviations and decisions

- **New i18n keys** (Owner approved): `shell.navGroups.{purchasing,sales,finance}`, `shell.collapseNav`, `shell.expandNav`, `shell.breadcrumbLabel`. No existing text changed; `appName` stays "Orphac Athera".
- **Small shell logic additions** needed by the brief: collapse state plus localStorage, focus return on Esc, focus to the drawer close button on open, a presentational nav-group list, and a `vertical` prop on `LocaleToggle`. The mobile scope trigger is no longer rendered (one switcher inside the sidebar serves both). `mobileTriggerRef` and its Escape branch were left untouched and are now unused.
- **Posting previews stay inline** (Owner decision). Only the supplier-bill post has a review step. Other posting actions are one-step today, and adding previews would change behaviour.
- **Lock icon is Pebble, not Faint**: the icon carries meaning, and Faint is 2.25:1 on Card (below 3:1).
- **Danger button stroke is Silt** (DESIGN YAML), not Brick (DESIGN prose says "Brick ink and rule").
- **Native checkboxes and radios** use `accent-color: Ink`. The Control stroke at rest is the browser's own.
- **Scope hints** (`scopeBoundHint`) moved into the entity popover; `scopeUnboundHint` sits under the unbound chip. Text is unchanged.
- **E2E**: two selectors `banner` → `complementary` (user name and scope now live in the sidebar), and one S10 assertion of the old teal tab fill → the Cobalt underline colour. No business assertion changed. The receiving KPI badge lost `whitespace-nowrap` (it overflowed by 1–2px).
- **Eight OD policy banners stay Ochre** (receivables, payments, fulfillment, sales-orders, billing, returns, payables, receiving). They describe open policy gates awaiting Owner sign-off, which reads as "pending". Making them neutral is an Owner call.
- `.impeccable/design.json` is **stale** against the current DESIGN.md. It was not regenerated (out of scope).

## Conflicts between sources (reported, not silently resolved)

1. Brand PRODUCT.md and DESIGN.md put "Tanya Athera" at the right of the top bar on every page. The Owner brief forbids any Ask Athera control until it is built. Followed the brief; nothing was added.
2. DESIGN.md states Cobalt on Stone is 3.7:1 and Faint on Stone 3.1:1. Measured values are 4.57:1 and 2.13:1.
3. DESIGN.md `button-danger` YAML border is Silt; the prose says Brick rule. Used the YAML.
4. Brand PRODUCT.md's base table lists Silt for "input borders"; its Control row and DESIGN.md use Control. Used Control.
5. app.html uses an undocumented hover/selected tone `--sel #ECEAE3` and 9–10px item radii. DESIGN.md specifies hover Stone, a Cobalt Wash selected segment and 12px. Used DESIGN.md.
6. DESIGN.md says a lock on ungranted modules is Faint. It fails 3:1, so Pebble was used.

## Remaining visible differences from app.html

The paired screenshots and the full list were in `docs/evidence/brand-migration/README.md`, removed from the working tree on 2026-11-30 at the user's instruction; read it with `git show c5bfb81:docs/evidence/brand-migration/README.md`.
