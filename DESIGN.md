---
name: Orphac Athera
description: "Warm-stone workspace for an AI-native ERP: Card sheets on a Stone ground, Ink actions, and one Cobalt point of light — Ask Athera, the current document step and the active tab."
colors:
  accent-primary: "#2F5BFF"
  accent-ink: "#1F44D6"
  accent-soft: "#B9C8FF"
  accent-tint: "#E3E9FF"
  accent-night: "#7D99FF"
  action-primary: "#17171A"
  action-primary-hover: "#2E2E33"
  action-primary-ink: "#F2F1EC"
  bg-canvas: "#F2F1EC"
  bg-surface: "#F8F7F3"
  border-hairline: "#DCDAD2"
  border-control: "#86857F"
  border-strong: "#62625E"
  text-primary: "#17171A"
  text-secondary: "#62625E"
  text-muted: "#62625E"
  night-line: "#2E2E33"
  family-tangerine: "#FF5A1F"
  status-ok-solid: "#1F6B45"
  status-ok-bg: "#E5F0EA"
  status-ok-text: "#1F6B45"
  status-warn-solid: "#8A5A00"
  status-warn-bg: "#F5EBD5"
  status-warn-text: "#8A5A00"
  status-danger-solid: "#B42318"
  status-danger-bg: "#FBE9E6"
  status-danger-text: "#B42318"
  status-neutral-bg: "#F8F7F3"
  status-neutral-text: "#62625E"
  status-neutral-border: "#DCDAD2"
typography:
  display:
    fontFamily: '"Urbanist", "Manrope", ui-sans-serif, system-ui, sans-serif'
    fontSize: "1.75rem"
    fontWeight: 500
    lineHeight: 1.2
    letterSpacing: "-0.02em"
  headline:
    fontFamily: '"Urbanist", "Manrope", ui-sans-serif, system-ui, sans-serif'
    fontSize: "1.5rem"
    fontWeight: 500
    lineHeight: 1.25
    letterSpacing: "-0.02em"
  title:
    fontFamily: '"Manrope", ui-sans-serif, system-ui, sans-serif'
    fontSize: "1rem"
    fontWeight: 600
    lineHeight: 1.5
    letterSpacing: "0em"
  body:
    fontFamily: '"Manrope", ui-sans-serif, system-ui, sans-serif'
    fontSize: "0.875rem"
    fontWeight: 400
    lineHeight: 1.55
    letterSpacing: "0em"
  label:
    fontFamily: '"Manrope", ui-sans-serif, system-ui, sans-serif'
    fontSize: "0.75rem"
    fontWeight: 600
    lineHeight: 1.333
    letterSpacing: "0em"
  metric:
    fontFamily: '"Manrope", ui-sans-serif, system-ui, sans-serif'
    fontSize: "1.5rem"
    fontWeight: 600
    lineHeight: 1.25
    letterSpacing: "-0.01em"
    fontFeature: "tnum"
  code:
    fontFamily: '"Manrope", ui-sans-serif, system-ui, sans-serif'
    fontSize: "0.8125rem"
    fontWeight: 500
    lineHeight: 1.4
    fontFeature: "tnum"
rounded:
  xs: "8px"
  sm: "12px"
  md: "16px"
  full: "9999px"
spacing:
  xs: "4px"
  sm: "8px"
  md: "12px"
  lg: "16px"
  xl: "24px"
  2xl: "32px"
  3xl: "48px"
components:
  button-primary:
    backgroundColor: "{colors.action-primary}"
    textColor: "{colors.action-primary-ink}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "0 16px"
    height: "40px"
  button-primary-hover:
    backgroundColor: "{colors.action-primary-hover}"
  button-secondary:
    backgroundColor: "{colors.bg-surface}"
    textColor: "{colors.text-primary}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "0 16px"
    height: "40px"
    border: "1px solid {colors.border-hairline}"
  button-secondary-hover:
    backgroundColor: "{colors.bg-canvas}"
  button-ghost:
    backgroundColor: "transparent"
    textColor: "{colors.text-secondary}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "0 12px"
    height: "40px"
  button-ghost-hover:
    backgroundColor: "{colors.bg-canvas}"
  button-icon:
    backgroundColor: "transparent"
    textColor: "{colors.text-secondary}"
    rounded: "{rounded.sm}"
    width: "36px"
    height: "36px"
  button-icon-hover:
    backgroundColor: "{colors.bg-canvas}"
    textColor: "{colors.text-primary}"
  button-danger:
    backgroundColor: "{colors.bg-surface}"
    textColor: "{colors.status-danger-text}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "0 16px"
    height: "40px"
    border: "1px solid {colors.border-hairline}"
  button-danger-hover:
    backgroundColor: "{colors.status-danger-bg}"
  button-ask-send:
    backgroundColor: "{colors.accent-primary}"
    textColor: "#ffffff"
    rounded: "{rounded.full}"
    width: "32px"
    height: "32px"
  input-text:
    backgroundColor: "{colors.bg-surface}"
    textColor: "{colors.text-primary}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "0 12px"
    height: "40px"
    border: "1px solid {colors.border-control}"
  card-surface:
    backgroundColor: "{colors.bg-surface}"
    textColor: "{colors.text-primary}"
    rounded: "{rounded.md}"
    padding: "24px"
    border: "1px solid {colors.border-hairline}"
  badge-neutral:
    backgroundColor: "{colors.status-neutral-bg}"
    textColor: "{colors.status-neutral-text}"
    typography: "{typography.label}"
    rounded: "{rounded.full}"
    padding: "4px 10px"
    border: "1px solid {colors.status-neutral-border}"
  badge-ok:
    backgroundColor: "{colors.status-ok-bg}"
    textColor: "{colors.status-ok-text}"
    typography: "{typography.label}"
    rounded: "{rounded.full}"
    padding: "4px 10px"
  badge-warn:
    backgroundColor: "{colors.status-warn-bg}"
    textColor: "{colors.status-warn-text}"
    typography: "{typography.label}"
    rounded: "{rounded.full}"
    padding: "4px 10px"
  badge-danger:
    backgroundColor: "{colors.status-danger-bg}"
    textColor: "{colors.status-danger-text}"
    typography: "{typography.label}"
    rounded: "{rounded.full}"
    padding: "4px 10px"
  alert-warn:
    backgroundColor: "{colors.status-warn-bg}"
    textColor: "{colors.status-warn-text}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "12px 14px"
  alert-danger:
    backgroundColor: "{colors.status-danger-bg}"
    textColor: "{colors.status-danger-text}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "12px 14px"
  nav-item:
    backgroundColor: "transparent"
    textColor: "{colors.text-secondary}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "0 12px"
    height: "40px"
  nav-item-hover:
    backgroundColor: "{colors.bg-canvas}"
    textColor: "{colors.text-primary}"
  nav-item-active:
    backgroundColor: "{colors.accent-tint}"
    textColor: "{colors.text-primary}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "0 12px"
    height: "40px"
  nav-item-locked:
    backgroundColor: "transparent"
    textColor: "{colors.text-secondary}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "0 12px"
    height: "40px"
  tab:
    backgroundColor: "transparent"
    textColor: "{colors.text-secondary}"
    typography: "{typography.body}"
    padding: "0 4px"
    height: "40px"
  tab-active:
    textColor: "{colors.text-primary}"
    borderBottom: "2px solid {colors.accent-primary}"
  table-header:
    backgroundColor: "{colors.bg-canvas}"
    textColor: "{colors.text-secondary}"
    typography: "{typography.label}"
    padding: "10px 16px"
  locale-toggle:
    backgroundColor: "{colors.bg-surface}"
    textColor: "{colors.text-secondary}"
    typography: "{typography.label}"
    rounded: "{rounded.sm}"
    padding: "3px"
  locale-toggle-active:
    backgroundColor: "{colors.accent-tint}"
    textColor: "{colors.text-primary}"
    rounded: "{rounded.xs}"
  ask-scope-chip:
    backgroundColor: "{colors.accent-tint}"
    textColor: "{colors.text-primary}"
    typography: "{typography.label}"
    rounded: "{rounded.xs}"
    padding: "6px 11px"
    border: "1px solid {colors.accent-soft}"
  ask-bubble-user:
    backgroundColor: "{colors.action-primary}"
    textColor: "{colors.action-primary-ink}"
    typography: "{typography.body}"
    rounded: "{rounded.md}"
    padding: "10px 14px"
  ask-draft:
    backgroundColor: "{colors.accent-tint}"
    textColor: "{colors.text-primary}"
    typography: "{typography.body}"
    rounded: "{rounded.sm}"
    padding: "12px 14px"
    border: "1px solid {colors.accent-soft}"
---

<!-- SEED: rewritten to the orphac Sillage Athera identity (2026-11-23); the sage system below the seed line is retired. Re-run /impeccable document once there's code to capture the actual tokens and components. -->

# Design System: Orphac Athera

## Overview

**Creative North Star: "The Calm Ledger Under a Clear Sky"**

Athera presents the whole business as one set of books under one clear sky. A warm Stone ground carries Card sheets held together by Silt hairlines; Ink is the strongest tone on any screen and the single primary action. Cobalt is a point of light, never a field: the brightest star in the mark, the step you are viewing in a document trail, the active tab, Ask Athera's send and working line, and the wash that holds an Athera draft waiting for a person. Everything else is Ink, Stone and quiet warm neutrals, so the interface reads composed and exact rather than promotional.

The four brand traits set how the system behaves. *Intelligent*: Ask Athera is quiet and contextual, a small mark beside the work and evidence for every claim, never a chatbot home. *Integrated*: one rail, one card vocabulary and one status language across purchasing, stock, sales and ledgers. *Reliable*: exact tabular Rupiah, explicit document state, nothing animated near money. *Modern*: generous radii, air between sheets, warm neutrals, Manrope for the work and Urbanist for the few display lines. The scene is a daytime trading or distribution office and a warehouse receiving desk, so the system is light by default; a Dark theme is opt-in per browser from account settings.

Source: `../design/athera/PRODUCT.md`, the brand authority, which supersedes the sage ribbon board of 2026-11-21 (Athera Green, Inter, Plus Jakarta Sans — retired). Status washes are *derived* for WCAG AA and tuned in the build. `apps/web/src/app/globals.css` still carries the retired sage tokens until a UI slice migrates them. Confirmed rejections: coloured or accent button fills, colour-only status, fabricated metrics and empty charts, context-free chatbot boxes, gradients, pure black and cool greys.

**Key Characteristics:**
- Stone (`#F2F1EC`) ground, Card (`#F8F7F3`) sheets, Silt (`#DCDAD2`) hairlines and a single allowed shadow; the top bar shares the Stone.
- Star-trail Night: sign-in, the session gate and the navigation rail sit on Ink with a Cobalt exposure glow, drifting Stone stars and a bundle of Stone hairline trails, every fifth in Starlight — the sky from orphac.com/products/athera.
- Neutral actions: Ink (`#17171A`) primary button with a Stone label, Card secondary with a Silt stroke, transparent ghost.
- Cobalt (`#2F5BFF`) only where Athera itself acts: the mark's star, Ask Athera send and working line, the current trail step, the active tab underline, Cobalt Wash (`#E3E9FF`) selection and draft surfaces.
- Manrope for all UI and every number (tabular); Urbanist 500 for the wordmark, display and page titles only.
- Soft geometry: `12px` controls, `16px` sheets, `8px` chips, pills only for status badges, avatars and segmented switches; `1.75px`-stroke outline icons.
- Bilingual `id-ID` / `en-US` copy; status is always icon plus text plus colour.

## Colors

Orphac's warm neutrals with one cobalt accent; the semantic set stays apart from the brand.

### Primary
- **Cobalt** (`accent-primary`, `#2F5BFF`): the point of light. The mark's star, Ask Athera's send button and working line, the current-step star in a document trail, the active tab underline, display words at 24px and above. White text on it passes AA (5.2:1); Stone 4.6:1. On Night it is a star and large display only (3.5:1). Never a fill outside Athera's own actions, never a field of colour on product screens.
- **Cobalt Deep** (`accent-ink`, `#1F44D6`): the only cobalt allowed as ink. Links and cobalt text on Stone (6.5:1) and Card (6.9:1); hover and pressed fills.
- **Cobalt Wash** (`accent-tint`, `#E3E9FF`): presence and drafts. Selected segment, chip or row, Ask Athera's scope chip and draft surface. Ink text on it (14.8:1), Pebble 5.1:1.
- **Cobalt Line** (`accent-soft`, `#B9C8FF`): the `1px` border on Cobalt Wash surfaces; text selection on Stone (Ink on Cobalt Line).
- **Starlight** (`accent-night`, `#7D99FF`): cobalt text and links on Night (6.7:1).

### Neutral
- **Ink** (`text-primary`, `action-primary`, `#17171A`): headings, values, body ink, the mark's lines, the primary button fill (Stone label at 15.8:1), the Night sky.
- **Pebble** (`text-secondary`, `text-muted`, `#62625E`): secondary text, rail labels, table header labels, placeholders, inactive tabs — on Stone (5.4:1) and Card (5.7:1) only.
- **Faint** (`#A8A7A1`): non-text on light. Inactive dots, disabled icons, hollow trail steps. Never text on Stone (3.1:1 fails AA); on Night it is the secondary text colour (7.6:1).
- **Control** (`border-control`, `#86857F`): the stroke of inputs, selects, checkboxes and radios and the toggle-off track. 3.3:1 on Stone, 3.5:1 on Card — it meets the 3:1 non-text minimum that Silt cannot.
- **Silt** (`border-hairline`, `#DCDAD2`): hairlines, table rules, secondary-button strokes, dividers, the neutral-status rule.
- **Card** (`bg-surface`, `#F8F7F3`): raised sheets, tables, inputs, the app sidebar, neutral badge ground.
- **Raised** (`bg-raised`, `#FFFFFF`; Dark `#27272B`, hover `bg-raised-hover`): cards that sit on a Card sheet without nesting it — the Ask Athera composer tray, suggestion rows, evidence list and question bubble. In Dark it is one step lighter than Card so those cards read against the panel.
- **Stone** (`bg-canvas`, `action-primary-ink`, `#F2F1EC`): the app ground, text and stars on Night.
- **Inkline** (`night-line`, `action-primary-hover`, `#2E2E33`): hairlines and raised panels on Night; primary-button hover on light.
- **Tangerine** (`family-tangerine`, `#FF5A1F`): orphac only — the Sillage dot in the `athera by orphac` endorsement. Never an Athera accent, never in product UI.

### Semantic Status
Each register is an ink on a *derived* wash, always paired with an icon and explicit Bahasa/English text — never colour alone. Cobalt is never a status; information notices are neutral, never blue.
- **Success — Fern** (`status-ok-*`): ink `#1F6B45`, wash `#E5F0EA`. Ink is 5.54:1 on its wash, 6.03:1 on Card. Disetujui, diposting, diterima bernilai, dibayar, direkonsiliasi.
- **Pending — Ochre** (`status-warn-*`): ink `#8A5A00`, wash `#F5EBD5`. Ink is 5.00:1 on its wash, 5.53:1 on Card. Menunggu persetujuan, di dok belum dinilai, diterima sebagian, ditahan untuk ditinjau.
- **Blocked — Brick** (`status-danger-*`): ink `#B42318`, wash `#FBE9E6`. Ink is 5.60:1 on its wash, 6.13:1 on Card. Diblokir, ditolak, selisih harga, kurang, gagal. A negative difference carries a minus sign plus a Brick label, not red numerals alone.
- **Neutral** (`status-neutral-*`): Pebble ink on Card with a `1px` Silt rule (5.71:1). Draf, dibatalkan, dibalik, digantikan; ungranted modules and locked capability; informational notices that are not a document state.

### Named Rules
**The Neutral Action Rule.** Every button is neutral: Ink primary, Card secondary, transparent ghost. No cobalt and no status colour ever fills a button except the Cobalt send inside Ask Athera; destructive intent is carried by Brick ink, an icon and a confirm step.

**The One Cobalt Rule.** Cobalt appears only where Athera itself acts or where the reader's place is marked — at most about 5% of any screen. Where you are is generally a Cobalt Wash fill with Ink text; the active rail item is the neutral Stone exception. Ink fill is reserved for action and is never a selected state.

**The Distinct Semantic Signal Rule.** Status colours stay apart from the brand: cobalt never means success or info, and Fern is never decoration. Every status pairs its wash with an icon and explicit text.

### Dark theme
Dark is opt-in per browser from account settings. These shared palette tokens are overridden in Dark:

| Token | Dark value |
|---|---|
| `--color-canvas` | `#121214` |
| `--color-surface` | `#1b1b1e` |
| `--color-hairline` | `#2e2e33` |
| `--color-control` | `#6e6d68` |
| `--color-faint` | `#7a7974` |
| `--color-pebble` | `#a8a7a1` |
| `--color-ink` | `#ecebe6` |
| `--color-inkline` | `#cfcec8` |
| `--color-cobalt` | `#7d99ff` |
| `--color-cobalt-deep` | `#a3b6ff` |
| `--color-cobalt-wash` | `#1e2541` |
| `--color-cobalt-line` | `#34418a` |
| `--color-ok` | `#5fbf8c` |
| `--color-ok-wash` | `#15291e` |
| `--color-warn` | `#e0a93b` |
| `--color-warn-wash` | `#2e2410` |
| `--color-danger` | `#ff7a6b` |
| `--color-danger-wash` | `#3a1714` |
| `--shadow-drawer` | `0 12px 32px -12px rgb(0 0 0 / 0.6)` |

`--color-night` remains `#17171a` in both themes. Night surfaces (sign-in and session gate) retain the light token values and `color-scheme: light`, so they look identical in either theme. The Appearance toggle lives only on the account profile and confirms changes, like the language toggle.

## Typography

**Display Font:** Urbanist 500 (with Manrope and the system sans as fallback)
**Body Font:** Manrope 400/500/600 (with the system sans as fallback)
**Label/Mono Font:** none — document numbers are Manrope 500 with tabular figures; there is no monospace face

**Character:** Manrope does the work: clear, warm, with true tabular figures. Urbanist, the orphac display face, gives the wordmark and the few display lines their voice. Headings use sentence case, tracking `-0.02em`, line-height 1.05; the largest display size is `6rem`.

### Hierarchy
- **Display** (500, `1.75rem` / 28px, line-height `1.2`, `-0.02em`, Urbanist): sign-in headline, overview greeting, empty-state headline. At most one per screen.
- **Headline** (500, `1.5rem` / 24px, line-height `1.25`, `-0.02em`, Urbanist): the page title of every workbench. In the app Urbanist appears only here and in the wordmark.
- **Title** (600, `1rem` / 16px, line-height `1.5`, Manrope): card, panel, sheet and dialog titles; sub-card titles drop to `0.875rem` at 600.
- **Body** (400, `0.875rem` / 14px, line-height `1.55`, Manrope): prose, inputs, table cells; rail labels and button labels at 500–600. Prose is capped at 65 to 75ch.
- **Label** (600, `0.75rem` / 12px, line-height `1.333`, Manrope): KPI labels, table headers, badges, captions, breadcrumbs, field hints. Sentence case, never uppercase.
- **Metric** (600, `1.5rem` / 24px, line-height `1.25`, `-0.01em`, Manrope tabular): KPI values and document totals.
- **Code** (500, `0.8125rem` / 13px, line-height `1.4`, Manrope tabular): hashes, raw status codes and technical identifiers. Nothing a business user compares.

### Named Rules
**The Manrope Counts Rule.** Every figure a person compares (amounts, quantities, dates, document numbers, item codes) is Manrope with `font-feature-settings: "tnum"`, right-aligned in tables. Urbanist never sets a number in a table, KPI or form. Money is written `Rp 48.840.000` with full-stop thousands; dates read `12 Nov 2026`.

**The Two Voices Rule.** Urbanist appears only at Display, Headline and the wordmark. Buttons, labels, inputs, tables and navigation are always Manrope.

**The Direct Heading Rule.** Headings enter directly in medium weight with no uppercase eyebrow above them. No tracked uppercase exists in the system.

## Layout

The shell is one rail, one top bar and a Stone ground of Card sheets. Measurements marked *derived* come from the board's proportions and are tuned in the build.

- **Rail** (`240px`, `60px` collapsed): Card ground with a Silt right hairline in both themes (white-ish in Light, near-black in Dark), no star trails. The active item is Stone ground, Ink 600 label and a `2px` Ink leading bar. The lockup sits at the top, followed by the legal-entity switcher naming the company and workspace, then grouped navigation — Ringkasan; Pembelian; Persediaan; Penjualan; Keuangan; Dokumen & Jejak Bukti; Administrasi — with a lock and reason on ungranted modules. The collapsed desktop rail hides the lockup and keeps the expand button centred. Collapse and expand slide the rail width over `240ms` (`cubic-bezier(0.16, 1, 0.3, 1)`) while labels fade and clip in place; icons, avatar and toggle never move off the rail's centre line, group headings become short Silt marks, and the saved state applies before first paint. The footer links to the account profile and offers sign out with confirmation. Signed-in users change ID/EN on the profile and confirm before the new language takes effect in this browser. Below `1024px` the rail becomes a slide-over drawer behind a top bar (menu, mark, page title).
- **Top bar** (*derived*, Stone ground, Silt bottom hairline): breadcrumb to the current document on the left, "Tanya Athera" at the right on every page.
- **Workspace:** `16px` / `24px` / `40px` page padding at base / `640px` / `1024px`. Workbenches run to `1180px` (*derived*); forms and reading views to `896px`. A skip link jumps to main content.
- **Page header:** the Urbanist title, the document's status badge, an optional one-line lead in Pebble, and at most one primary button (Ink), right-aligned. Tabs sit directly beneath with a Cobalt underline on the active tab, then filters, then the content sheet.
- **Card grid:** 12 columns, `16px` gap, `24px` between sections. Worklists group as stacked sheets with Silt header strips, not metric tiles. A main sheet pairs with the `400px` Ask Athera panel and stacks below `1024px`.
- **Density:** `40px` controls, `44px` table rows, `24px` card padding (`16px` below `640px`). Touch targets reach `44px` on coarse pointers.
- **Tables** scroll horizontally inside their sheet below `1024px` with a sticky first column; the page never scrolls sideways.
- **Document detail** is the signature screen: a document trail of small stars across the top — Ink when a step is done, hollow when not reached, Cobalt on the step being viewed — above Ringkasan / Penerimaan / Tagihan / Jurnal / Riwayat tabs.

### Named Rules
**The Single-Rail Rule.** One rail carries primary navigation. No inner sidebars and no second horizontal nav; movement inside a page is tabs.

**The One Job Per Sheet Rule.** A sheet holds one job: a table, a form group, a journal, the Ask Athera panel. Sheets never nest; inside a sheet, structure is Silt hairlines and spacing.

## Elevation & Depth

Quiet and near-flat. Depth comes first from Card on Stone and a Silt hairline; shadow is reserved for surfaces that float above the work.

### Shadow Vocabulary
- **The one shadow** (`box-shadow: 0 12px 32px -12px rgb(23 23 26 / .18)`): the Ask Athera panel, popovers, menus and drawers. It is the only shadow in the system.
- **Scrim** (`rgb(23 23 26 / .32)`): under the mobile rail drawer, the Ask Athera sheet below `1440px`, and posting/draft drawers.

### Named Rules
**The Hairline Rule.** If a surface isn't floating it has no shadow: buttons, inputs, badges, table rows and resting cards are Silt hairlines and Stone-to-Card steps only. A shadow always means the surface sits above the page.

## Shapes

Soft, consistent rounding with hairline strokes.

- **8px** (`xs`): chips, the Ask Athera scope chip, keyboard-hint chips, the inner segment of a segmented control.
- **12px** (`sm`): buttons, inputs, selects, rail items, alerts, draft surfaces.
- **16px** (`md`): sheets, table containers, panels, message bubbles, drawers, dialogs.
- **Pill** (`full`): status badges, avatars, segmented switches, the round Cobalt send.
- **Nesting** stays concentric: inner radius equals outer radius minus padding.
- **Strokes** are `1px`: Silt for structure and labelled buttons, Control (`#86857F`) for form-control boundaries, Cobalt Line on Cobalt Wash surfaces.
- **Icons** are authored outline SVG with a `1.75px` stroke and round caps and joins: `16px` inline and in buttons, `18px` in the rail, `20px` in tiles. Never emoji or unicode glyphs.

## Components

Every control ships default, hover, focus-visible, active and disabled states, plus loading where it submits. Focus is a `2px` Ink outline with a `3px` offset on every interactive element (Stone on Night). The caret is Cobalt; text selection is Ink on Cobalt Line; scrollbars are thin, Silt thumb on transparent. Motion is state feedback only: `150–200ms` on colour, border and background, plus the rail's `240ms` width slide; nothing animates around posting, approval or payment beyond the instant state change; all of it is off under `prefers-reduced-motion`, where every animated mark sits composed.

### Buttons
Quiet, neutral and flat.
- **Shape:** softly rounded (`12px`). `40px` default, `36px` compact (table rows, top bar), `44px` for form submit and touch. Label in Manrope 600 at 13–14px, optional `16px` leading icon with an `8px` gap.
- **Primary:** Ink fill, Stone label, `0 16px` padding. One per view region.
- **Hover / Focus:** hover shifts to Inkline and active returns to Ink; disabled keeps the fill at 60% opacity with a not-allowed cursor and, where the reason is a missing approval, a label that says why; loading keeps the label and swaps the leading icon for a spinner with `aria-busy`.
- **Secondary:** Card fill, `1px` Silt stroke, Ink label; hover Stone.
- **Ghost / Icon:** transparent with a Pebble label or icon; hover Stone. Icon buttons are `36px` square and carry an accessible name.
- **Danger:** a secondary button with Brick ink and rule; hover Brick wash. Never a red fill.
- **Ask send:** the one allowed Cobalt fill — a `32px` round button with a white up-arrow, only inside the Ask Athera composer.

### Chips / Badges & Alerts
- **Status badge:** register wash, ink label (Label), `14px` icon, pill radius, `4px 10px` padding, one line that never wraps; the column grows instead. Neutral badges add the `1px` Silt rule. Every badge is icon plus text.
- **Alert / callout:** the same register at `12px` radius with `12px 14px` padding, a `16px` icon and Body text. Errors use `role="alert"` and name the blocking reason and the way out.
- **Scope chip / draft chip:** Cobalt Wash with a Cobalt Line rule and Ink text — only for Ask Athera's named scope and draft values.
- **Filter chip / segment:** Card with a Silt stroke at rest; selected is Cobalt Wash with an Ink label.

### Cards / Containers
- **Corner Style:** `16px`.
- **Background:** Card on the Stone ground.
- **Shadow Strategy:** none at rest; see Elevation & Depth.
- **Border:** `1px` Silt.
- **Internal Padding:** `24px` (`16px` below `640px`). Table sheets have no padding and clip their header strip.
- **Worklist group:** a Silt header strip on Stone naming the queue and its count, then the rows. Work lists are grouped tables, never metric tiles.
- **Sheets and dialogs:** Card, `16px` corners, the one shadow, anchored to the row or control that opened them; focus returns there on close.

### Inputs / Fields
- **Style:** `40px` (`44px` on sign-in and touch), Card fill, `1px` Control stroke, `12px` radius, `0 12px` padding, Ink text, Pebble placeholder, label above in Body 500. Selects drop the native arrow for a `16px` Pebble chevron inset `12px` from the right edge, with `36px` end padding so the label never runs under it.
- **Focus:** the global `2px` Ink outline; the stroke itself does not change. Caret is Cobalt.
- **Error / Disabled:** `aria-invalid` turns the stroke to Brick ink and links the message through `aria-describedby`; disabled is a Stone-tinted fill with Pebble text.
- **Checkbox / Radio:** `16px` with a Control stroke at rest; checked is Ink with a Stone mark.
- **Toggle:** a pill with a Control track when off, an Ink track when on, and a Card thumb.

### Navigation
- **Rail:** Card ground with a Silt right hairline in both themes (white-ish in Light, near-black in Dark), with no star trails. The scope list opens as a Card sheet.
- **Rail item:** `40px`, `12px` radius, `0 12px` padding, `18px` icon and a label in Body 500, Pebble at rest. Hover Canvas with an Ink label. Active is Stone with an Ink 600 label and a `2px` Ink leading bar, marked `aria-current="page"`. Ungranted modules stay visible in Pebble with a `14px` lock and a spoken reason.
- **Tabs:** underline tabs on a Silt baseline. Active is Ink with a `2px` Cobalt underline; inactive is Pebble, Ink on hover.
- **Breadcrumb:** Label in Pebble with slashes; the current page in Ink.
- **Scope switcher:** a secondary control showing legal entity, workspace and currency in Manrope tabular with a chevron; its list carries the one shadow.
- **Locale toggle:** a two-segment control in a Card tray with a Silt stroke, `12px` radius and a `3px` inset. The active segment is Cobalt Wash with an Ink label; the inactive one is Pebble. It appears only on the account profile; no other surface switches language.
- **Account avatar:** a `30px` circle with an Inkline ground and Stone initials. It links to the signed-in user's account profile, including when the desktop rail is collapsed.

### Tables
- **Header:** Stone strip, Pebble Label, `10px 16px` padding.
- **Rows:** `44px` minimum, `12px 16px` cells, Silt rules, hover Stone, selected Cobalt Wash.
- **Alignment:** text left; quantities and amounts right, in Manrope tabular with their unit or currency (`240 krt`, `Rp 48.840.000`); document numbers and item codes in Manrope 500–600.
- **Exceptions** (shortage, variance, overdue) use Brick ink plus a label or icon, never colour alone; money is never coloured to mean good or bad.
- **Row actions** are compact secondary buttons with named verbs ("Tinjau & posting"). At most one is visible per row; the rest sit in an overflow menu.
- **Balanced totals** end every journal and bill table; the debit total equals the credit total and a Fern "Seimbang" badge says so.

### Ask Athera
The brand's signature surface: scoped, evidentiary, confirm-first.
- **Panel:** a `400px` right-side surface beside the record, the system's one allowed shadow, Card ground; full-height sheet below `1024px`. The header holds the small mark, "Tanya Athera" and a close control; reopen from the top-bar button.
- **Scope chip:** Cobalt Wash with a Cobalt Line rule naming the record ("Tagihan INV/CKN/1187 · PO-2026-0418") before any message.
- **Messages:** the person's message is a right-aligned Ink bubble with Stone text; the answer is left-aligned Manrope beside the small mark, in short factual Bahasa Indonesia. Referenced records (document numbers, dates, quantities) are Manrope 500 tabular and link to their source.
- **Evidence:** hairline rows under each answer, one per source document, each linked.
- **Drafts:** a next step Athera drafted sits in Cobalt Wash with a Cobalt Line rule, "Tinjau draf" / "Abaikan". Nothing is applied until a person confirms; review opens a drawer with the draft text and a named save.
- **Working state:** a thin Cobalt line inside the panel while Athera works — no progress narration, no confidence scores, no chat history as a home screen.
- **Entry points:** the top-bar "Tanya Athera" button on every page, always carrying the current record as context. Never a floating chat bubble.
- **Composer:** pinned at the panel foot, a borderless Raised tray lifted by the one shadow, the round Cobalt send. The field inside has no stroke or focus outline; the Cobalt caret marks focus.
- **Tone:** first person ("Saya membandingkan tagihan ini dengan…"), no certainty it doesn't have, no glow, shimmer or gradient text.

### Brand Mark, Illustration & Data
- **Mark and lockup:** the Balance constellation (four stars in a parallelogram plus the S1–S3 brace, top-right star Cobalt) and the lowercase `athera` wordmark in Urbanist 500 from `../design/athera/logo/`; the mark alone at `22px` in tight chrome. Never redrawn, never an icon standing in for it; the Tangerine Sillage dot appears only in the endorsed `athera by orphac` lockup.
- **Star trails:** 24 curved `1.4px` hairlines converging left to right (Stone at 12–40%, every fifth Starlight) over a still four-star dot field; full-bleed on sign-in, a `128px` exposure at the top of the rail. Decorative and `aria-hidden`. Under `prefers-reduced-motion: no-preference` only: 30 soft-edged stars (`4px` far, `6px` near, radial falloff so sub-pixel positions resample cleanly) drift east across the viewport at two depths (`220–280s` and `120–150s` per crossing), each on its own transform-only animation. The trails themselves never animate. The `1px` dot field never translates: slow sub-pixel drift of hard dots shimmers and steps on high-density screens. Nothing twinkles. Reduced motion stops the drift, leaving the still dot field. Forms sit on a Card sheet over the sky, never on the sky itself.
- **Trail:** the document trail reuses the mark's star language — small stars on a Silt hairline, Ink when done, hollow Faint when not reached, Cobalt on the step being viewed.
- **Charts:** the primary series is a `2px` Ink line over a flat Cobalt Wash area; the comparison series is a `1.5px` dashed Faint line; Silt gridlines, Pebble axis labels, and a legend with a dot and label. No chart without real data.

## Do's and Don'ts

### Do:
- **Do** keep every button neutral: Ink (`#17171A`) primary with a Stone label, Card secondary with a Silt stroke, transparent ghost.
- **Do** show selection and current location as a Cobalt Wash (`#E3E9FF`) fill with Ink text.
- **Do** use Cobalt Deep (`#1F44D6`) whenever cobalt must be read, and Cobalt (`#2F5BFF`) only as fill, star or send.
- **Do** set every comparable figure in Manrope with `tabular-nums`, right-aligned in tables, with its unit or `Rp`.
- **Do** pair every status with an icon, explicit bilingual text and its register wash.
- **Do** keep the `2px` Ink `focus-visible` outline with a `3px` offset on every link, input and button (Stone on Night), and `36px` to `44px` interactive heights.
- **Do** give inputs, selects, checkboxes and radios the Control (`#86857F`) stroke so their boundary holds 3:1; Silt never carries a control edge.
- **Do** keep the caret Cobalt and text selection Ink on Cobalt Line.
- **Do** switch off transitions and pulse animations under `prefers-reduced-motion: reduce`, leaving every mark composed.
- **Do** let a posting preview name its consequences and a named button confirm it — never a one-click posting.

### Don't:
- **Don't** fill a button with Cobalt or any status colour — the only exception is the round send inside Ask Athera.
- **Don't** set text in Cobalt (`3.7:1` on Stone) or Faint; use Cobalt Deep, and keep Faint for non-text marks.
- **Don't** use blue for information notices; info is neutral Pebble on Card.
- **Don't** colour money to mean good or bad; a negative difference is a minus sign plus a Brick label.
- **Don't** add a second shadow, a gradient, a glow on a static mark, or pure black. The one exception is the Night sky's single Cobalt exposure glow behind the star trails; it never reaches a Stone work surface.
- **Don't** nest sheets, and don't add shadows to buttons, inputs, badges or rows.
- **Don't** use cobalt to mean success, or Fern as decoration.
- **Don't** show a metric, chart or Ask Athera answer without real records and evidence behind it.
- **Don't** float a context-free chat bubble; Ask Athera always carries the current scope or record.
- **Don't** substitute emoji or unicode glyphs for `1.75px`-stroke authored SVG icons, and don't ship vague errors such as "Something went wrong".
- **Don't** carry retired sage tokens, the ribbon mark, Inter or Plus Jakarta Sans into new UI — `apps/web/src/app/globals.css` keeps them only until a UI slice migrates.
