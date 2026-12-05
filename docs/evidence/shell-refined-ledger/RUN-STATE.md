# Shell implementation run state (working notes, not evidence)

## Contract facts (handover ATH-SHELL-REFINED-LEDGER-HANDOVER.md)
- Frozen spec CSS: ../design/athera/.impeccable/handover/refined-ledger/app-shell.reference.html (read; key recipes extracted below)
- Owner override: language switcher stays on /profile only, NEVER in sidebar
- Keep ALL routes, permission checks, nav keys, aria contracts, panel ids, data-testid, localStorage key `athera.shell.navCollapsed`, sign-out flow, Escape/outside-click semantics
- Never fake data: no notifications bell, no nav counts, no palette "Dokumen" group, no inline [n] citations, no work queue
- Assistant: keep all API calls/error kinds/retry/thread storage/attachment rule sales.manage/proposal flow/focus return. Remove ALL img athera-mark from assistant surfaces; use AtheraPoint (8px cobalt circle + 3px cobalt-wash halo; sm 6px+2px)

## Phase status
- P1 tokens/fonts/motion/brand: DONE committed 1167339. typecheck clean.
- P2 shell: DONE committed 4d73941. AppShell rewritten (frame/sidebar/topbar/entity switcher in topbar/palette/breakpoints/footer), CommandPalette.tsx new, entityInitials in lib/entityInitials.ts. i18n keys shell.search.* + entityMenuHeading + settings + assistant new keys ALL ADDED both locales. tsc+eslint clean on touched files. NOT yet runtime-verified, e2e NOT run.
- P3 assistant: NOT STARTED. Next: rewrite AskAtheraPanel (breakpoints 1280/360, inset panel when docked, context chips row 44px, empty state with Saran heading + suggestions that SEND on click, breathing point replacing progress bar, numbered Sumber list w/ sourcesHeading+count pill, copy/follow-up actions, follow-up pills max2, floating composer w/ scope pill), AskAtheraButton (AtheraPoint replacing img, secondary recipe, aria-pressed, kbd hint), AssistantDraftCard restyle. Cmd+J handler missing — add in AppShell or provider. Remove ALL img athera-mark from assistant surfaces.
- P4-P8: not started. See original plan.
- KNOWN GAPS in P2 to verify/fix: AskAtheraPanel still uses old breakpoints 1440px/400px width and will look wrong inside new flex frame until P3. Panel width classes: shell uses shell-panel container; container queries @container(max-width:760px) on search trigger need container-type working (shell-panel class set). Sign-in split layout NOT done (P6). Footer settings icon + avatar both link /profile (intended). scopeContainerRef dead-ish: escape effect still references it for legacy outside-close; new scopeNodesRef does real work; harmless duplication.
- assistantMessages: evidenceHeading kept but new sourcesHeading is the one to display (Owner decision 2: "Sumber"/"Sources"). suggestions now SEND on click (decision 3).

## Key token recipes (reference CSS)
- shell grid: 240px sidebar | main; main padding 8px 8px 8px 0, gap 8px; mcol = content panel bg-surface border-hairline rounded-lg(12) shadow-xs overflow-hidden h calc(100dvh-16px), container-type:inline-size
- vwrap: max-w 1120px margin auto padding 28/32/64
- sidebar: transparent bg no border; mast 48px; nav items 30px rounded-sm(8) 13.5px/500; active = bg-surface border hairline shadow-xs (padding 0 7px); icons 16px pebble, active ink; groups 12/500 pebble margin-top 20px sentence case
- rail 56px at 768-1023 forced; ≥1024 collapsible, hover-expansion stays
- mobile <768: 52px topbar (menu, mark, title, search icon, Tanya), drawer 264px sidebar with entity switcher row on top
- footer acct: avatar 28px inkline circle initials, name 13/600 + email 12 pebble -> /profile; settings icon btn -> /profile; signout icon btn (existing ConfirmDialog). NO language switch
- topbar inside panel 48px border-bottom hairline, padding 0 16px: ctx path (entity switcher btn 30px: 20px ink tile initials + name 13/600 + chevron14 pebble; hover/open bg-hover), sep / faint, group/page/document crumbs (last ink 500 aria-current), then search trigger (32px h, border line-strong, surface, shadow-xs, max 380px min 150px margin-left auto, kbd ⌘K), then Tanya button (secondary recipe, aria-pressed+bg-press when open, point + "Tanya Athera" + ⌘J kbd)
- container queries on panel: ≤1000px hide all crumbs except entity+last; ≤760px search becomes 32px icon btn tooltip, kbd hints hide; ≤600px entity name truncates 140px+title attr. Entity name and doc number NEVER truncate otherwise
- palette: 560px rounded-lg shadow-drawer at 12vh, scrim rgb(23 23 26/.24), input 48px borderless, rows 36px rounded-sm aria-selected bg-hover, groups sentence-case 12 pebble, footer "↑↓ pilih · ↵ buka · esc tutup", focus trap+restore, cmdin animation 120ms scale .98 (none reduced-motion). Data: permitted nav pages w/ group hint + authorized entities -> /w/{t}/{e}. No documents. filter client-side
- Escape order: palette, popover, posting/draft drawer, mobile nav drawer, overlay Tanya
- entity initials: drop PT/PT./CV/UD/Tbk tokens, first letter of first 2 remaining words uppercase (PT Contoh Niaga Sejahtera -> CN)
- Tanya panel: docked ≥1280 = second inset panel 360px same panel styling; overlay <1280 fixed inset 8px rounded-lg shadow-drawer scrim, width min(420px, 100vw-16px). breakpoint changes from 1440/400 to 1280/360
- AtheraPoint: 8px cobalt circle box-shadow 0 0 0 3px cobalt-wash; sm 6px+2px halo; breathing = aibreath class on header point + pending answer point while working
- context row 44px border-bottom padding 0 16: "Konteks" 12 pebble + chips 22px(24px in css) pill bg-hover 12/500 tnum: entity chip Building2+entityName, record chip FileText+scope label linking evidenceHref
- empty: title 14/600 (new keys emptyTitleRecord/emptyTitleEntity), emptyLead 13 pebble, "Saran" 12/500 pebble then suggestion buttons 36px full-width border-hairline rounded-sm 13 ink trailing ArrowUpRight 14 pebble hover bg-hover+border-line-strong; CLICK SENDS immediately (new)
- user msg: right ink bubble max85% rounded-12 with 4px bottom-right, 13.5/1.6
- working: NO progress bar; pending attribution row with breathing point; keep role=status sr-only m.working
- answer: attribution [point.sm] Athera 12/600 pebble + text 13.5/1.6
- sources: "Sumber" heading + count pill; card border-hairline rounded-sm rows: 18px number square rounded-2xs bg-hover 11/600 pebble + citation.number cobalt-deep 13/500 tnum + label pebble truncate + type label 12 pebble + chevron; NO inline [n] markers in answer text
- answer actions new: ghost 28px icon buttons: copy (Salin jawaban/Disalin 1.5s guarded clipboard) + follow-up focus composer
- draft card: cobalt-wash bg cobalt-line border rounded-md padding 12/14; header "Draf" 12/600 cobalt-deep + "Menunggu tinjauan Anda" 12 pebble; actions primary sm Tinjau draf + ghost sm Abaikan
- follow-ups new: max 2 pills 28px border-line-strong rounded-full 12px example questions not yet asked, click sends
- scroll on new answer: answer top in view not bottom; no smooth under reduced motion
- composer floating 12px from edges: surface border-control rounded-lg shadow-sm; scope pill top-left (record number else entity name); textarea autogrow max 5 lines; attach 28px ghost bottom-left when canAttach, attachment chip neutral pill; send 28px round cobalt ArrowUp bottom-right disabled bg-silt pebble icon when no text+no file; Enter/Shift+Enter unchanged; footnote 12 pebble below
- sign-in split: left 44% ink panel (radial-gradient cobalt-tinted, trail art static, night lockup top-left 32/28, headline+support copy bottom), right stone form 360px centered-left; fields 40px rounded-sm control border labels 13/500; forgot link right on password label row; primary btn 40px full width shadow-primary; <900px ink becomes 160px top band + form lockup shows. content mapping: ink panel = wordmark+"Account access" list+"Demo account" note; form = heading subtitle email password reveal remember submit directly on stone no card. "Business workspace" chip beside night lockup. keep ALL auth behavior/messages/passkey/testids

## Recipes (section 7) for codemod+manual
- h1: font-display text-[26px] font-semibold leading-tight tracking-[-0.025em] text-ink
- primary btn: inline-flex h-8 items-center justify-center gap-1.5 whitespace-nowrap rounded-sm border border-ink bg-ink px-3 text-[13px] font-medium text-canvas shadow-primary hover:border-inkline hover:bg-inkline disabled:opacity-50 disabled:shadow-none
- secondary: h-8 rounded-sm border-line-strong bg-surface px-3 text-[13px] font-medium text-ink shadow-xs hover:bg-panel-hover active:bg-press
- ghost: h-8 rounded-sm px-3 hover:bg-hover; icon btn h-8 w-8 text-pebble hover:bg-hover hover:text-ink
- small: h-7 px-2.5 text-[12.5px]
- StatusBadge new component components/ui/StatusBadge.tsx tone ok|warn|danger|neutral: inline-flex h-[22px] items-center gap-1.5 rounded-full px-2 text-xs font-medium + 6px dot currentColor; tones bg-ok-wash/text-ok etc, neutral bg-hover text-pebble; label required no icons; replace ~20 local *StatusBadge fns keeping status->tone maps
- card: rounded-md border-hairline bg-surface shadow-xs; header h-13 px-4 title 14/600 meta 12 pebble
- table: th h-9 text-xs font-medium text-pebble border-b hairline NO background; td h-11 text-[13px] border-b hairline last-row none; rows hover:bg-hover; nums right tnum; totals font-semibold border-t line-strong
- tabs: 13.5/500 pebble, active ink 2px INK underline (was cobalt), counts 11px bg-hover pill, keep roving tabindex
- inputs: h-8 rounded-sm border-control bg-surface px-2.5 text-[13px]
- segmented: tray rounded-full bg-hover p-0.5; segment h-7 rounded-full px-3 13px pebble; active bg-surface ink shadow-sm
- popover/menu: rounded-md border-hairline bg-surface p-1 shadow-drawer; items min-h-8 rounded-xs px-2 hover:bg-hover
- empty state: centered 40px bg-hover disc 20px line icon, title 14/600, 13 pebble sentence, one secondary action, NO star trails
- tooltip: ink bg stone text 12/500 rounded-sm 7px 10px padding
- codemod: hover:bg-canvas -> hover:bg-hover; bg-canvas on thead/th/header strips removed; other bg-canvas in panel -> bg-hover; text-canvas unchanged; min-h-10/11 desktop buttons -> h-8; no uppercase labels

## PO detail (section 8)
- ?open=<id> own view replacing register on same route, router.replace, crumb back clears ?open preserving filter+scroll
- sections as cards: snapshot info, revisions, delivery/terms/four-eyes, line items+tax totals, lifecycle controls (two forms side by side, one card hairline split, drop nested card chrome)
- header: eyebrow 13 pebble, urbanist title + badges inline, secondary actions + ONE ink primary
- key facts boxless dl flex-wrap gap-x-10 gap-y-3: Supplier, Approved Ordered Base Qty, Valued Accepted, Remaining Open Commitment, Gross Commitment Total, Receiving Progress badge; label 12 pebble over value 14/500 tnum; hairline after
- stepper: ONLY if states derivable from existing DTO fields; else log gap

## New i18n keys (section 10)
shell.search.trigger/label/tooltip/groupPages/groupEntities/empty/hints; assistant.contextLabel/suggestionsHeading/sourcesHeading/emptyTitleRecord/emptyTitleEntity/copyAnswer/copied/followUp/draftAwaiting — ID+EN text in handover lines 341-356

## Verification commands
apps/web: npm run typecheck / lint / test / build; e2e s00-auth s01-workspace s05-procurement-po s43-ask-athera then full npm run e2e. New focused tests: entity switcher/palette/tanya/shell/PO detail. Screenshots light+dark ID+EN at 1440(tanya open/closed)/1280/1024/800/390(page/drawer/tanya)+palette+entity menu+signin. contrast table. final greps: no hover:bg-canvas, no Balance assets, no star trails on working screens

## Final session update (2026-12-06)

All phases complete. Full Chromium suite running as final gate in background (shell log `/tmp/e2e-full.log`, must be copied into this directory with its exit line before PO review). If the run passes, update: README.md gate table, WORKSTREAM-STATE.md Shell-RL row engineering column, and commit. Dev stack was stopped for the run — restart with `scripts/dev/up.sh --no-seed` afterwards.

Commits: 1167339 (tokens/assets), 4d73941 (shell), fd1baf6 (assistant), 6695f9a (recipes codemod), 4a0d708 (sign-in split), 3b0ce85 (focused tests), 6e0c3b9 (s43 breakpoints + design record), 6eccbf6 (docs/state/crumb), d971140 (evidence packet).

## CLOSE-OUT STATUS (2026-12-06, final)

Full Chromium suite ran: **59 passed, 2 failed** (`/tmp/e2e-full.log`, copy into this dir). Both failures assert REMOVED presentation, not behavior — fix instructions:

1. `account-profile.spec.ts` line ~145: expects `banner` link "Athera" + `img[src$="athera-mark-small.svg"]` — the mobile top bar mark changed with the trail brand assets (§4). Inspect new markup in AppShell mobile header, update assertions (testid or new asset path), NEVER weaken behavior checks.
2. `s02-admin-approvals.spec.ts` line ~160: expects `complementary` text `Pilih Entitas (1)|Select Entity (1)` — the entity switcher moved from the sidebar to the TOP BAR per §5. Update to target the topbar switcher (`scope-switcher-panel-desktop`).

After fixing: `npm run build` in apps/web, rerun both specs via `e2e:fresh`, then rerun full `npm run e2e:fresh` as the final gate. Copy logs here, update README gate table + WORKSTREAM-STATE Shell-RL row, commit. Then restart dev: `scripts/dev/up.sh --no-seed`.
