# Handover: Refined Ledger app shell and Ask Athera (web)

Date: 2026-12-05. Directed by the Product Owner ("implement this, strictly follow the design"). Scope: `apps/web` styling, layout, shell behaviour, Ask Athera presentation and brand assets. **No API, database, migration, OpenAPI/client, permission or business-logic change.** Status on completion: CODE_COMPLETE / ENGINEERING_PASS / PO_ACCEPTANCE_PENDING. The implementer cannot sign acceptance.

## 1. Sources of truth (read all before coding)

| What | Where | Authority |
|---|---|---|
| Frozen visual spec (open in a browser, inspect the CSS) | `../design/athera/.impeccable/handover/refined-ledger/app-shell.reference.html` | Wins on every visual value: size, colour, radius, spacing, state, motion |
| Reference screenshots (17, numbered) | `../design/athera/.impeccable/handover/refined-ledger/*.png` | What "done" looks like per viewport |
| Design rules | `../design/athera/DESIGN.md` § "App Shell: Refined Ledger, modern pass (2026-12-05)" | Wins over this repo's `DESIGN.md` where they differ |
| Brand and product rules | `../design/athera/PRODUCT.md` | Copy, data honesty, assistant limits |
| This document | — | Wins on **data, behaviour and scope**: what the prototype fakes, the real app must not |

The live prototype `../design/athera/app-shell.html` may keep evolving; build against the frozen `app-shell.reference.html`.

Rule of interpretation: copy every visual decision from the reference exactly. Where the prototype shows something the real app has no data or API for, follow §9 ("Do not build"); never fake it.

## 1b. Current app vs design (captured 2026-12-05, demo seed, `budi.santoso@demo.athera.local`, entity NUSA-JKT)

Real-app captures: `../design/athera/.impeccable/handover/refined-ledger/current-app/`.

| Area | Current app | Design (build this) |
|---|---|---|
| Frame | Sidebar on Card with a right rule; content directly on Stone, no panel | Sidebar on Stone, borderless; content in an inset rounded panel |
| Logo | Balance constellation lockup and mark | Star-trail tile lockup (§4) |
| Entity | Bordered card at the top of the sidebar (`NUSA · NUSA-JKT · IDR`); breadcrumb root is a plain entity link | Switcher is the root of the top-bar path; no switcher in the desktop sidebar (§5.3–5.4) |
| Top bar | Breadcrumb only; Tanya button when enabled | Path, centred search (⌘K), Tanya (§5.3) |
| Nav active state | Stone fill plus an Ink left bar | Panel fill, hairline border, shadow-xs, Ink icon |
| Footer | "Account profile" plus displayName, sign out | displayName plus email, settings, sign out. **Language stays on settings** (§5.2) |
| PO detail | Inline card under the 31-row register on the same page; the URL does not change | Its own document view with a document crumb, header, key facts, then sections (§8) |
| Cards and tables | 16px radius, Card fill, Stone header strips, cards nested in cards (Four-Eyes controls) | 10px cards on the panel, transparent table headers, no nested card chrome (§7) |
| Badges | Pill with icon, label and wash | Pill with dot, label and wash (§7) |
| Tabs | Cobalt underline, icon tabs | Ink underline, count pills (§7) |
| Sign-in | Full-bleed night sky, form card floating right | Split: Ink brand panel left, form on Stone right (§5.7) |
| Overview `/` | Session Identity & Authorization Summary | Same page restyled with the recipes. The mockup's "Perlu tindakan Anda" queue is not built (§9) |
| Mobile 390 | 48px Card top bar (menu, mark, page title), drawer below 1024 | 52px top bar with search icon and "Tanya"; drawer below 768, rail 768–1023 |
| Dark theme | Works (profile → Appearance) | Keep it, with the §3.2 tokens |
| Ask Athera | Hidden locally (no model configured) | §6. For screenshots, use the route-mocking approach in `e2e/s43-ask-athera.spec.ts` |
| Copy | English-first labels, long page titles | **Unchanged.** The mockup's Indonesian demo copy is illustrative; only the §10 keys are new |

## 2. Phases and order

1. Tokens and brand assets (§3, §4)
2. Shell frame, sidebar, top bar, entity switcher, command palette (§5)
3. Ask Athera (§6)
4. Shared component recipes across all `(shell)` pages (§7)
5. Document-page patterns: key facts and stepper, where data exists (§8)
6. Sign-in restyle (§5.7)
7. Docs, evidence, state ledger (§11)

Commit locally per phase. Do not push.

## 3. Tokens (`apps/web/src/app/globals.css`)

Change token values in place, so most existing utilities pick up the new system without class churn.

### 3.1 Light (`@theme`)

| Token | Old | New | Use |
|---|---|---|---|
| `--color-canvas` | `#f2f1ec` | unchanged (Stone) | body/frame ground, sidebar ground |
| `--color-surface` | `#f8f7f3` | `#fcfbf9` | the inset content panel, Tanya panel, cards, inputs, popovers, secondary buttons |
| `--color-hairline` | `#dcdad2` | `rgb(23 23 26 / 0.08)` | all dividers, card borders, table rules |
| `--color-silt` (new) | — | `#dcdad2` | scrollbar thumb only (`::-webkit-scrollbar-thumb`, `scrollbar-color`) |
| `--color-line-strong` (new) | — | `rgb(23 23 26 / 0.14)` | secondary button, kbd, chip borders, totals rule |
| `--color-hover` (new) | — | `rgb(23 23 26 / 0.035)` | hover fills, neutral badge/chip fill, empty-state icon disc |
| `--color-press` (new) | — | `rgb(23 23 26 / 0.06)` | pressed fills (Tanya button open, active secondary) |
| `--color-panel-hover` (new) | — | `#f6f5f1` | secondary button hover |
| `--radius-2xs` (new) | — | `4px` | kbd, citation-number squares |
| `--radius-xs` | `8px` | `6px` | menu items in popovers, entity initials tile |
| `--radius-sm` | `12px` | `8px` | buttons, inputs, nav items, suggestion rows |
| `--radius-md` | `16px` | `10px` | cards, popovers, draft card |
| `--radius-lg` (new) | — | `12px` | content panel, Tanya panel, command palette, drawers, composer |
| `--shadow-xs` (new) | — | `0 1px 2px rgb(23 23 26 / 0.05)` | panel, cards, active nav item, secondary button, search trigger |
| `--shadow-sm` (new) | — | `0 1px 2px rgb(23 23 26 / 0.06), 0 1px 1px rgb(23 23 26 / 0.03)` | active segment, composer, skip link |
| `--shadow-primary` (new) | — | `inset 0 1px 0 rgb(255 255 255 / 0.10), 0 1px 2px rgb(23 23 26 / 0.24)` | primary button |
| `--shadow-drawer` | unchanged | unchanged | popovers, palette, drawers, overlay Tanya |

Pills keep `rounded-full`. Every other token stays as it is (status colours and washes, Cobalt family, Ink, Pebble, Control, Faint).

### 3.2 Dark (`[data-theme="dark"]`)

The design is light-first, and the dark values below are **derived, not designed**. List them as an Owner decision in the PR (§10). Keep the existing dark values and add:

| Token | Dark |
|---|---|
| `--color-hairline` | `rgb(236 235 230 / 0.09)` |
| `--color-silt` | `#2e2e33` |
| `--color-line-strong` | `rgb(236 235 230 / 0.16)` |
| `--color-hover` | `rgb(236 235 230 / 0.05)` |
| `--color-press` | `rgb(236 235 230 / 0.09)` |
| `--color-panel-hover` | `#222225` |
| `--shadow-xs` | `0 1px 2px rgb(0 0 0 / 0.40)` |
| `--shadow-sm` | `0 1px 2px rgb(0 0 0 / 0.45), 0 1px 1px rgb(0 0 0 / 0.25)` |
| `--shadow-primary` | `inset 0 1px 0 rgb(255 255 255 / 0.06), 0 1px 2px rgb(0 0 0 / 0.5)` |

Dark `--color-surface` stays `#1b1b1e` and `--color-canvas` stays `#121214`, so the panel still reads lighter than the frame. Night surfaces keep `color-scheme: light`, as today.

### 3.3 Fonts

`app/layout.tsx` loads Urbanist at weight `500` only. Add `600`: page titles are Urbanist 600. Keep Manrope 400/500/600.

### 3.4 Motion utilities

Add a keyframe `aibreath` (opacity 1 → .35 → 1, 1.4s ease-in-out infinite) and a `citeflash` keyframe (Cobalt Wash background fading to transparent over 1.2s). Both are disabled under `prefers-reduced-motion: reduce` (static dot, static wash). Keep the existing reduced-motion block.

## 4. Brand assets

`public/brand/*` still carries the retired Balance constellation (`athera-lockup.svg` is byte-identical to `../design/athera/logo/athera-lockup.svg`). Passage Ledger replaced it on 2026-12-03 (`../design/athera/PRODUCT.md` § Brand Commitments). Replace with byte-identical copies from `../design/athera/logo/trail/`:

| `public/brand/` | Copy from `logo/trail/` |
|---|---|
| `athera-lockup.svg` | `athera-lockup.svg` |
| `athera-lockup-night.svg` | `athera-lockup-night.svg` |
| `athera-mark.svg` | `athera-icon-medium.svg` |
| `athera-mark-small.svg` | `athera-icon-small.svg` |
| `athera-mark-small-night.svg` | `athera-icon-small.svg` (the tile is Ink in both themes) |
| `src/app/icon.svg` | `favicon.svg` |
| `src/app/apple-icon.png` | rasterize `athera-icon.svg` at 180×180, no recolour (same method as the 2026-11-23 migration) |

Verify each with `cmp`. Remove `StarTrail` usage only where §5 says to; the session gate and sign-in keep it.

## 5. Shell (`components/AppShell.tsx` and children)

Keep every route, permission check, nav key, i18n key in use, `aria` contract, panel id, the `athera.shell.navCollapsed` localStorage key, sign-out flow, session-storage cleanup and Escape/outside-click semantics. Change presentation and placement only, except for the additions listed below.

### 5.1 Frame (reference 01, 12, 13, 14)

- Body: Stone (`bg-canvas`).
- Desktop grid: sidebar `240px` (rail `56px`) | main area. The main area has `8px` padding on top, right and bottom, and `0` on the left.
- **Content panel**: `bg-surface`, `border border-hairline`, `rounded-lg`, `shadow-xs`, `overflow-hidden`, height `calc(100dvh - 16px)`. It contains the 48px top bar and a scrolling region. The page content wrapper is `mx-auto w-full max-w-[1120px] px-8 pt-7 pb-16`.
- **Tanya docked** at `≥1280px` (`xl`): a second inset panel, `360px`, same panel styling, `8px` gap. Below 1280: an overlay drawer inset `8px` from the viewport edges, with `rounded-lg`, `shadow-drawer` and a scrim. Today's breakpoint (1440) and width (400) change accordingly.
- Breakpoints: `<768` mobile (52px mobile top bar, sidebar as a 264px drawer, panel full-bleed with no radius, border or margin); `768–1023` sidebar forced to the 56px rail; `≥1024` full sidebar, collapsible to the rail. This replaces today's single `lg` switch.

### 5.2 Sidebar (reference 01, 14, 16)

- No background fill and no right border: it sits on Stone.
- Lockup row 48px: lockup (or the small tile in rail mode) plus the collapse button (32px icon button, tooltip).
- **No entity switcher and no search** at `≥768px`. On mobile the entity switcher row sits at the top of the drawer (reference 16): 24px Ink tile with initials (§5.4), name 13/600 clamped to 2 lines, `code · currency` 12 Pebble, chevron.
- Group headers: sentence case, 12px 500 Pebble, 20px top margin. Never uppercase.
- Items: 30px, `rounded-sm`, 16px icons (stroke 1.5) in Pebble, label 13.5px 500 Ink, `hover:bg-hover`. **Active**: `bg-surface border border-hairline shadow-xs`, Ink icon. The old Ink left bar is gone.
- Locked items: unchanged semantics (disabled, lock icon, reason as title plus sr-only).
- Rail: icon-only with tooltips. Hover expansion stays as it works today.
- Footer (border-top hairline): avatar (30px Inkline circle, initials) with `displayName` 13/600 and `email` 12 Pebble (the API carries no role; do not invent one), linking to `/profile`; a settings icon button linking to `/profile`; and the sign-out icon button (existing ConfirmDialog). **No language switch in the sidebar** (Owner decision 2026-12-05): ID/EN stays on the settings/profile page with its existing `LocaleToggle` confirm flow, restyled to the segmented recipe (§7). This overrides the reference, which shows ID/EN in the footer.

### 5.3 Top bar (inside the panel, 48px, border-bottom hairline; reference 01, 12)

Left to right:
1. **Context path**: the entity switcher button (§5.4), a `/` separator (Faint, `aria-hidden`), then group / page / document. Document = `record.number` from the published Ask Athera record (`usePublishAskAtheraRecord`, already used on procurement and sales-orders) when present. The last crumb is Ink 500 with `aria-current="page"`. Earlier crumbs are Pebble links where a route exists.
2. **Search trigger** (§5.5): 32px, up to 380px, `margin-left:auto`.
3. Tanya Athera button (§6.1).

No notifications button (§9).

**Width priority**: add `container-type:inline-size` to the panel and use container queries, matching the reference:
- The entity name and the document number never truncate.
- `≤1000px`: show only entity / last crumb, and the search shrinks to a minimum of 150px.
- `≤760px`: the search becomes a 32px icon button with tooltip "Cari (⌘K)", and the kbd hints hide.
- `≤600px`: the entity name truncates at 140px, with a `title` attribute.

### 5.4 Entity switcher (reference 11)

- Trigger: 30px ghost button, `rounded-sm`: a 20px Ink tile with initials, then `entity.name` 13/600 (not truncated), then an up-down chevron (14px, Pebble). Hover and open state: `bg-hover`. `aria-haspopup="menu"`, `aria-expanded`, an accessible label from the existing `t.shell.switchScopeLabel`, and a tooltip `name · city/currency` (use `code · functionalCurrencyCode`).
- Initials: take the words of `entity.name`, drop the legal-form tokens `PT`, `PT.`, `CV`, `UD` and `Tbk`, then use the first letter of the first two remaining words, uppercased.
- Popover: `min-w-[280px] rounded-md border border-hairline bg-surface p-1 shadow-drawer`, positioned under the trigger and clamped to the viewport. Heading from the existing `t.shell.scopeMenuHeading` (currently "Entitas Hukum Diotorisasi"; the reference shows "Entitas", see §10 #2), 12/500 Pebble. Keep the existing **tenant grouping and data** (`tenant.code · tenant.name` group label, then entities). Rows are 32px or more and `rounded-xs`: tile, then name 13/600, then `code · currency` 12 Pebble, with a check on the current row (`role="menuitemradio"`, `aria-checked`). Keep the existing footer: `t.shell.scopeBoundHint` (12 Pebble, above a hairline) and the `/workspaces` link `t.shell.openDirectoryLink` (Cobalt Deep 12/600, `hover:bg-hover`).
- Esc closes and returns focus to the trigger; so does an outside click (existing logic, now with one trigger).
- No scope selected: the trigger shows a Building2 icon and `t.shell.selectScope (n)` in Pebble. No authorized entities: show the existing `scopeUnboundBadge` as a warn-wash pill in the same slot, with `scopeUnboundHint` as its tooltip.

### 5.5 Command palette (reference 09)

- Opened by the top-bar trigger, the mobile search icon, and ⌘K / Ctrl+K. It is a 560px dialog with `rounded-lg` and `shadow-drawer`, at the top third of the screen, with a scrim. It fades and scales in from .98 over 120ms (no motion under reduced motion).
- Input: 48px, borderless.
- Results: 36px `rounded-sm` rows, with `bg-hover` and `aria-selected` on the active row. Group headings are sentence-case 12 Pebble.
- Footer: `↑↓ pilih · ↵ buka · esc tutup`.
- Focus is trapped while open and restored to the opener on close.
- **Data**:
  - "Halaman": the user's **permitted** nav items (never locked ones), each with its group as a hint.
  - "Entitas": the authorized entities, navigating to `/w/{tenantId}/{entityId}`.
  - Filtering is client-side.
  - No "Dokumen" group (§9). Trigger placeholder: "Cari halaman atau entitas…" (§10).

### 5.6 Shortcuts and Escape order

- ⌘K / Ctrl+K toggles the palette. ⌘J / Ctrl+J toggles Tanya, only when the Tanya button would render.
- Escape closes the topmost layer in this order: palette, popover, posting/draft drawer, mobile nav drawer, overlay Tanya.
- Keep the skip link, restyled: Ink, 8px radius, `shadow-sm`.

### 5.7 Sign-in (reference 10; `app/login/page.tsx`)

- Layout: a split screen. The left 44% is the Ink panel with the static trail art, the night lockup top-left and the existing headline and support copy. The right side is Stone, with a vertically centred, left-aligned 360px form.
- Fields: 40px, `rounded-sm`, Control border, labels 13/500. The forgot-password link sits right-aligned on the password label row. The primary button is 40px, full width, with `shadow-primary`.
- Below 900px the Ink panel becomes a 160px top band and the form lockup shows.
- Content mapping from today's page:
  - The Ink panel takes the large wordmark, the "Account access" list and the "Demo account" note.
  - The form side takes the heading, subtitle, email, password (with the reveal toggle), "Stay signed in" and the submit button, placed directly on Stone without the floating card.
  - The "Business workspace" chip stays beside the night lockup.
- Keep every auth behaviour, catalogued messages (commit `0826dcd`), passkey flow and test ids.

## 6. Ask Athera (`components/assistant/*`; reference 02–05, 17)

Keep every API call, error kind, retry, thread storage, attachment rule (`sales.manage`), proposal flow, `data-testid` and focus-return logic. Presentation changes only, plus the small behaviours marked **new**.

### 6.1 Athera point (replaces the logo on every assistant surface)

- Remove all `<img src="/brand/athera-mark-small*.svg">` from `AskAtheraButton`, the panel header and the answer attribution. The product tile never represents the assistant.
- New `AtheraPoint` element (`aria-hidden`): an 8px Cobalt circle with `box-shadow: 0 0 0 3px var(--color-cobalt-wash)`. Small variant: 6px with a 2px halo.
- Used in:
  - the top-bar button: `[point] Tanya Athera [⌘J kbd]`, secondary recipe, `aria-pressed` and `bg-press` while open;
  - the mobile button: `[point] Tanya`;
  - the panel title: `[point] Tanya Athera`, 14/600;
  - the answer attribution: `[point.sm] Athera`, 12/600 Pebble.

### 6.2 Panel anatomy

- **Header** (48px, border-bottom): the title, then 28px icon buttons with tooltips: new conversation (Plus) and close (X).
- **Context row** (44px, border-bottom, 16px horizontal padding): "Konteks" 12 Pebble, then chips (22px pills, `bg-hover`, 12/500 tnum, 12px leading icon):
  - an entity chip (Building2, `entityName`);
  - when a record is published, a record chip (FileText, its scope label) linking to `evidenceHref(base, record)`.

  The old Cobalt Wash chips are gone. *(Adaptation: the prototype shows record chips only. The entity is the real read scope, so it stays visible.)*
- **Empty state**:
  - a title, 14/600 (**new keys** `emptyTitleRecord` "Tanya tentang {number}" when a record is published, else `emptyTitleEntity` "Tanya tentang {entity}");
  - the existing `emptyLead`, 13 Pebble;
  - "Saran" (new key, 12/500 Pebble), followed by the existing examples as full-width suggestion buttons (36px, `border-hairline`, `rounded-sm`, 13 Ink, trailing ArrowUpRight 14px Pebble, hover `bg-hover` plus `border-line-strong`, 8px gap).
  - **New behaviour**: clicking a suggestion sends it immediately, as in the reference, instead of filling the composer (§10).
- **User message**: right-aligned Ink bubble, max 85% width, `rounded-[12px]` with a 4px bottom-right corner, 13.5/1.6.
- **Working**:
  - Remove the progress bar.
  - Render the pending attribution row immediately, with its point breathing (`aibreath`); the header point breathes as well.
  - Keep the existing `role="status"` sr-only `m.working` text.
  - No visible narration.
- **Answer**: attribution row, then the answer text 13.5/1.6 Ink.
- **Sources**:
  - A "Sumber" heading (§10) with a count pill.
  - A card (`border-hairline rounded-sm`) with one row per citation. Each row: an 18px number square (`rounded-2xs bg-hover` 11/600 Pebble), then `citation.number` (Cobalt Deep 13/500 tnum), then `label` (Pebble, truncate), then the record-type label (12 Pebble), then a chevron.
  - Rows link via the existing `evidenceHref`, and the existing close-on-navigate rule stays.
  - **No inline `[n]` markers in the answer text** (§9).
- **Answer actions** (new): ghost 28px icon buttons with tooltips:
  - "Salin jawaban" copies `turn.answer` via `navigator.clipboard`, shows the tooltip "Disalin" for 1.5s, and is guarded when the clipboard is unavailable;
  - "Tanya lanjutan" focuses the composer.
- **Error**: the existing alert, restyled as a `danger-wash` block (`rounded-sm`) with the existing retry for retryable kinds.
- **Draft / proposal** (`AssistantDraftCard`):
  - Card: Cobalt Wash, 1px Cobalt Line, `rounded-md`, 12px 14px padding.
  - Header: "Draf" 12/600 Cobalt Deep, then "Menunggu tinjauan Anda" 12 Pebble (new key).
  - Existing title, meta and line/attention counts stay as the body.
  - Actions: primary sm "Tinjau draf", ghost sm "Abaikan".
  - Saved and dismissed states keep their existing copy, restyled as a 12 Pebble line.
- **Follow-ups** (new): after the latest successful answer, show up to 2 pill buttons (28px, `border-line-strong`, `rounded-full`, 12px) with example questions not yet asked in this thread. Clicking one sends it.
- **Scroll**: on a new answer, scroll so the answer's top is in view, not the bottom. No smooth scrolling under reduced motion.
- **Composer** (floating, 12px from the panel edges, `bg-surface border border-control rounded-lg shadow-sm`):
  - Top-left: a scope pill (record number, else the entity name).
  - Textarea: auto-grows up to 5 lines.
  - Bottom-left: the existing attach button when `canAttach` (28px ghost), with the attachment chip above the textarea restyled as a neutral pill.
  - Bottom-right: a 28px round Cobalt send button with ArrowUp. Disabled when there's no text and no file: `bg-silt`, Pebble icon.
  - Keep the existing Enter / Shift+Enter behaviour.
  - Below: the existing `m.footnote` (12 Pebble). Reference copy: "Athera tidak mengubah apa pun tanpa konfirmasi Anda." Keep the current key's text unless the Owner approves the change (§10).

## 7. Shared component recipes (all `(shell)` pages and `components/**`)

Apply them app-wide with an AST className codemod, as in the 2026-11-23 migration (className strings only; no logic edits), followed by a manual pass. Class names below assume the §3 tokens.

| Element | Recipe |
|---|---|
| Page title `h1` | `font-display text-[26px] font-semibold leading-tight tracking-[-0.025em] text-ink` |
| Primary button | `inline-flex h-8 items-center justify-center gap-1.5 whitespace-nowrap rounded-sm border border-ink bg-ink px-3 text-[13px] font-medium text-canvas shadow-primary hover:border-inkline hover:bg-inkline disabled:opacity-50 disabled:shadow-none` |
| Secondary | `… h-8 rounded-sm border border-line-strong bg-surface px-3 text-[13px] font-medium text-ink shadow-xs hover:bg-panel-hover active:bg-press` |
| Danger secondary | the secondary recipe with `text-danger` |
| Ghost / icon | `h-8 rounded-sm px-3 hover:bg-hover`; icon button `h-8 w-8 text-pebble hover:bg-hover hover:text-ink` |
| Small button | `h-7 px-2.5 text-[12.5px]` |
| Status badge | one new `components/ui/StatusBadge.tsx` (`tone: ok\|warn\|danger\|neutral`): `inline-flex h-[22px] items-center gap-1.5 rounded-full px-2 text-xs font-medium` with a 6px dot in `currentColor`. Tones: `bg-ok-wash text-ok`, `bg-warn-wash text-warn`, `bg-danger-wash text-danger`, `bg-hover text-pebble`. Replace the markup of the ~20 local `*StatusBadge` functions with it, keeping each status→tone map where it is. The label is required. No icons inside badges (§10) |
| "Contoh" tag | `h-[22px] rounded-full border border-dashed border-line-strong px-2 text-xs font-medium text-pebble` |
| Card / sheet | `rounded-md border border-hairline bg-surface shadow-xs`; header `h-13 px-4` with title 14/600 and right meta 12 Pebble |
| Table | `th`: `h-9 text-xs font-medium text-pebble border-b border-hairline`, **no background**; `td`: `h-11 text-[13px] border-b border-hairline` (last row none); rows `hover:bg-hover`; numbers right-aligned tnum; totals row `font-semibold border-t border-line-strong`; wide tables scroll inside their card |
| Tabs | `text-[13.5px] font-medium text-pebble aria-selected:text-ink`, a **2px Ink underline** on the active tab (was Cobalt), 1px hairline baseline, counts as an 11px `bg-hover` pill. Keep each page's roving-tabindex code |
| Input / select / textarea | `h-8 rounded-sm border border-control bg-surface px-2.5 text-[13px]` (textarea auto height) |
| Segmented filter | tray `rounded-full bg-hover p-0.5`; segment `h-7 rounded-full px-3 text-[13px] text-pebble`; active `bg-surface text-ink shadow-sm`; counts Pebble tnum |
| Popover / menu | `rounded-md border border-hairline bg-surface p-1 shadow-drawer`; items `min-h-8 rounded-xs px-2 hover:bg-hover` |
| Drawer / dialog | inset 8px, `rounded-lg`, `shadow-drawer`; keep the posting-preview + named-confirm pattern |
| Empty state | centred 40px `bg-hover` disc with a 20px line icon, title 14/600, one 13 Pebble sentence, one secondary action. No star trails |
| Tooltip | Ink, Stone text 12/500, `rounded-sm`, 7px 10px padding |

Codemod rules:
- `hover:bg-canvas` → `hover:bg-hover`.
- `bg-canvas` on `thead`/`th`/header strips → removed.
- Other `bg-canvas` inside the panel (wells, skeletons) → `bg-hover`.
- `text-canvas` (text on Ink) is unchanged.
- `rounded-*` names stay as they are (their values changed in §3).
- `min-h-10`/`min-h-11` on desktop buttons → `h-8`. Mobile top-bar icon buttons are also 32px, as in the reference.
- Uppercase or letter-spaced labels must not reappear.

## 8. Document-page patterns (reference 01, 15)

**Purchase-order detail becomes its own document view, as in the mockup (Owner: "follow this design mockup").**
- Inspecting a PO (the row's "Manage & Revise" action, or `?open=<id>`) replaces the register with the detail view on the same route.
- The URL is updated with `router.replace` to `?open=<id>`, so back navigation and deep links work.
- The path shows `… / Procurement / PO-2026-00024`. The "Procurement" crumb returns to the register by clearing `?open`, and the register's filter and scroll state is preserved.
- Same data, same handlers, no API change.

The sections of the current detail keep their content, in this order, each as a §7 card: snapshot info, revisions, delivery/terms/four-eyes record, line items and tax totals, lifecycle controls. Lifecycle controls are two forms side by side; drop the nested card chrome around them and use one card with a hairline split.

Apply the same pattern to other document detail views only where the page already has a dedicated detail state; do not convert drawer "DetailSheet" components.
- **Header**: an eyebrow (document type, 13 Pebble), the Urbanist title with its badges inline, secondary actions, then **one** Ink primary.
- **Key facts** (for the PO: Supplier, Approved Ordered Base Qty, Valued Accepted, Remaining Open Commitment, Gross Commitment Total, and Receiving Progress as a badge; existing fields only): a boxless `<dl>` directly on the panel, `flex-wrap gap-x-10 gap-y-3`, label 12 Pebble over value 14/500 tnum (values may wrap and never ellipsize at ≥1280), followed by a hairline divider.
- **Stepper**:
  - Layout: a boxless track of N equal columns, with an 18px node on a 2px connector.
  - Node states: done = Ink fill with a white check; current = Cobalt 2px ring with a 6px dot and a `0 0 0 4px` Cobalt Wash halo; not reached = 1.5px Control ring.
  - Connectors: Ink, then Cobalt Line into the current step, then hairline.
  - Text: label 13/500 on one line, meta 12 Pebble tnum on one line.
  - Accessibility: sr-only state text and `aria-current="step"`.
  - Mobile: vertical.
  - **Only render steps whose state comes from fields the existing DTO already returns.** If the PO detail cannot derive the chain (receipt / valued acceptance / bill / payment) without a new API, ship the key facts and header only, and log the stepper as a gap in the record (§11). No new endpoints in this handover.

## 9. Do not build (the prototype fakes these; the real app has no data or API)

- Notifications bell. No endpoint exists.
- Nav item counts. No counts endpoint exists.
- "Dokumen" results in the command palette. There is no search endpoint, so the palette searches pages and entities only.
- Inline citation markers `[1] [2]` inside answer text. `AssistantCitationDto` has no spans; the numbered Sumber list ships alone.
- Any demo data, "Contoh" rows or example amounts from the prototype in product screens.
- Business-flow additions shown in the prototype (e.g. "Terima selisih" with second approval) unless that flow already exists on the page.
- The "Perlu tindakan Anda" work-queue overview and the "Persediaan" stock table as designed. The real `/` is the Session Overview and Inventory has its own content; restyle those with §7, without inventing queues.
- Copy rewrites. Page titles and labels keep their current i18n text, apart from §10.

## 10. Owner decisions to list in the PR (implement the default; do not block on them)

| # | Decision | Default in this handover |
|---|---|---|
| 1 | Dark-theme values for the new tokens are derived, not designed | ship §3.2, Owner reviews screenshots |
| 2 | Copy changes: "Sumber" (today `evidenceHeading` = "Catatan yang digunakan"), the composer footnote text (today "Athera reads only the records you can open…" / its ID twin), the entity menu heading "Entitas" (today "Entitas Hukum Diotorisasi"), search placeholder "Cari halaman atau entitas…" | new keys and the reference copy; old text restorable via i18n |
| 3 | Suggestion click sends immediately (was: fills the composer) | follow the reference |
| 4 | ID/EN switch placement | **Decided by Owner 2026-12-05: stays on settings/profile only.** Not in the sidebar |
| 5 | Status badges carry a dot plus label instead of an icon plus label (this repo's DESIGN.md rule) | dot plus label. The label stays the non-colour carrier |
| 6 | Brand assets switch to the star-trail tile, including a new apple-icon raster | §4 |
| 7 | PO detail as its own document view (register hidden, `?open=` in the URL) instead of an inline card under the register | follow the mockup (§8) |

New i18n keys (ID / EN), all in `messages.ts` / `assistantMessages.ts`:

| Key | ID | EN |
|---|---|---|
| `shell.search.trigger` | `Cari halaman atau entitas…` | `Search pages or entities…` |
| `shell.search.label` | `Cari atau lompat ke` | `Search or jump to` |
| `shell.search.tooltip` | `Cari (⌘K)` | `Search (⌘K)` |
| `shell.search.groupPages` | `Halaman` | `Pages` |
| `shell.search.groupEntities` | `Entitas` | `Entities` |
| `shell.search.empty` | `Tidak ada hasil.` | `No results.` |
| `shell.search.hints` | `↑↓ pilih · ↵ buka · esc tutup` | `↑↓ select · ↵ open · esc close` |
| `assistant.contextLabel` | `Konteks` | `Context` |
| `assistant.suggestionsHeading` | `Saran` | `Suggestions` |
| `assistant.sourcesHeading` | `Sumber` | `Sources` |
| `assistant.emptyTitleRecord` | `Tanya tentang {number}` | `Ask about {number}` |
| `assistant.emptyTitleEntity` | `Tanya tentang {entity}` | `Ask about {entity}` |
| `assistant.copyAnswer` | `Salin jawaban` | `Copy answer` |
| `assistant.copied` | `Disalin` | `Copied` |
| `assistant.followUp` | `Tanya lanjutan` | `Ask a follow-up` |
| `assistant.draftAwaiting` | `Menunggu tinjauan Anda` | `Awaiting your review` |

On Mac show `⌘`; elsewhere `Ctrl`.

## 11. Verification and evidence

Run from `apps/web`: `npm run typecheck`, `npm run lint`, `npm test`, `npm run build`. Then e2e `s00-auth`, `s01-workspace`, `s05-procurement-po`, `s43-ask-athera`. Then the full `npm run e2e` once as the final gate. Update tests only where they assert removed presentation (e.g. the mark image in the Tanya button); never weaken behaviour assertions.

Add focused tests:
- **Entity switcher**: opens, lists tenants and entities, Esc returns focus, initials helper (`PT Contoh Niaga Sejahtera` → `CN`).
- **Palette**: ⌘K opens, shows permitted pages only (never locked ones), Enter navigates, focus trapped and restored.
- **Tanya**:
  - no `img[src*="athera-mark"]` inside the panel or the buttons;
  - the point carries the breathing class while working and has no animation under reduced motion;
  - suggestion click sends;
  - follow-ups capped at 2;
  - copy is guarded.
- **Shell**: rail at 800px, drawer at 390px, docked Tanya at 1280px, overlay at 1024px, no horizontal scroll at 390.

Ask Athera screenshots: the local stack has no model (`scripts/dev/up.sh` logs "Ask Athera is off"), so capture the panel states (empty, working, answer with sources, draft, error) with the `page.route` mocking used in `e2e/s43-ask-athera.spec.ts`.

Capture in both ID and EN, because English labels are longer and must not break the top bar or nav.

Screenshots: real dev data at the reference viewports (1440 Tanya open/closed, 1280, 1024, 800, 390 page/drawer/Tanya, palette, entity menu, sign-in), in light **and** dark, compared side by side with the reference set. Record the differences you accept, with a reason.

Contrast: recompute the brand-migration contrast table for the new pairs, all text ≥4.5:1. In particular: Pebble on `surface`; Pebble on `hover` over `surface`; badge text on washes; Stone on Ink; Cobalt Deep on `surface`; and the dark equivalents.

Record:
- `docs/design/shell-refined-ledger.md`: what changed, token map old → new, contrast table, deviations, Owner decisions (§10), stepper gap if any.
- Evidence logs and screenshots under `docs/evidence/shell-refined-ledger/`.
- Sync this repo's `DESIGN.md` (Shapes, Elevation, Navigation, Ask Athera, Brand Mark sections) and `PRODUCT.md` to `../design/athera/DESIGN.md` / `PRODUCT.md`. Regenerate `.impeccable/design.json`.
- Add a `WORKSTREAM-STATE.md` entry marked CODE_COMPLETE / ENGINEERING_PASS / PO_ACCEPTANCE_PENDING, with the commit SHAs.

## 12. Done means

- Every reference screenshot is matched at its viewport, except the §9 omissions.
- No route, permission, API or business behaviour changed.
- The trail tile appears only in the sidebar lockup, the mobile top-bar mark, sign-in and the session gate.
- The entity name and document number never truncate on desktop.
- Every gate in §11 is green with logs saved.
- §10 is listed for the Owner. Nothing is self-accepted.
