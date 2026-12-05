# Ask Athera: chat behaviour modelled on Claude (claude.ai)

Owner direction 2026-12-06: "make the agentic UX copy the Claude chat behaviour/UX".
Method: REA (`reverse-engineer-anything`) against the Owner's own signed-in claude.ai page over a loopback Chrome DevTools connection. Passive capture with `list_browser_targets`, `inspect_web_page` (accessibility text only, no storage, no script sources) and `capture_web_screenshot`. Two test messages were sent and the Edit/thinking controls opened and cancelled with Playwright over the same connection, because REA's `capture_browser_scenario` failed with an unclassified provider error. Evidence: `docs/evidence/ask-athera-claude-ux/` (the Owner's chat titles and account name are redacted).

We copy **behaviour, structure and interaction**, not Anthropic's code, assets, fonts or exact styling. Athera keeps its own tokens (Manrope, Ink/Stone, the accent fill). Invariant 13 still applies: the assistant changes no record.

## Observed (Claude)

| Area | Observed behaviour | Evidence |
|---|---|---|
| Transcript semantics | `feed "Chat messages"` with a hint paragraph "Use the up and down arrow keys to move between messages."; each turn is `article "Message n of N"` with a visually hidden level-3 heading "You said: …" / "Claude responded: <first sentence>" | `12-followup-complete.aria.yml` |
| User message | Right-aligned soft neutral bubble (5% ink tint), 12px radius, 12px/16px padding, sans 15/21, max ≈ 65% of the column | `13-measurements.json`, `09-complete-hover.png` |
| Answer | No bubble, no avatar or name label; full column width; paragraphs, lists, bold headings and tables rendered inline | `12-followup-complete.png` |
| Waiting | Three small animated dots where the answer will appear; the composer's send button becomes a round dark Stop button | `11-stream-400ms.png`, `11-stream-2500ms.png` |
| Streaming | Text appears progressively; newest words fade in from light grey | `11-stream-4000ms.png` |
| Scroll | On send, the new user message is pinned near the top of the viewport and the answer grows beneath it (no jump to bottom); a round "Scroll to bottom" arrow button floats centred above the composer when the view is not at the end | `11-stream-*.png`, `12-followup-complete.png` |
| Message actions | User message toolbar "Message actions": time ("just now"), Retry, Edit, Copy, revealed on hover/focus (resting state exposes "Show message actions"). Answer toolbar: Copy, Read aloud, Good response, Bad response, Retry; hidden (opacity 0) on earlier answers until hover/focus | `13-measurements.json`, `12-followup-complete.aria.yml` |
| Edit | Clicking Edit turns the user bubble into an outlined, focused editable box with an info icon, Cancel and Save (Save disabled until the text changes) | `15-edit-inline.png` |
| Thinking | A one-line grey disclosure above the answer with the latest step ("Checking how the table and list should be laid out ›"); expanding shows a bordered box "Thought for 4s" plus the step list | `16-thinking-expanded.png` |
| Composer | One rounded bordered box: "+" (attach) left, placeholder, mic/voice right; send/stop button inside; a disclaimer line under the box ("Claude is AI and can make mistakes…") with the model name at the right | `02-new-chat.png`, `12-followup-complete.png` |
| Empty state | Large centred greeting with the composer directly under it, vertically centred; after the first message the composer docks to the bottom | `02-new-chat.png` |

## What Athera builds now (presentation only, existing API)

1. **Transcript semantics** exactly as observed: `role="feed"` with `aria-label` "Chat messages"/"Pesan obrolan", the arrow-key hint (sr-only), one `article` per message labelled "Message n of N", sr-only `h3` "You said: <question>" / "Athera responded: <first sentence of answer>". Up/Down arrow keys move focus between articles when focus is on an article.
2. **User message**: right-aligned bubble `bg-hover` (neutral tint, not Ink), `rounded-lg` (12px), `px-4 py-3`, 13.5px Manrope, max-width 85% of the panel column, `whitespace-pre-wrap`.
3. **Answer**: unboxed, full column width, 14px/1.6 Manrope Ink. Remove the "Athera" label and the Athera point above answers. Sources list, draft card and follow-up pills stay below the answer text, unchanged in behaviour.
4. **Waiting**: replace the breathing point with three 5px dots (`bg-pebble`) pulsing in sequence (1.2s, staggered 0.15s), static under reduced motion; keep the polite live region text ("Athera is working…"). The send button stays disabled while working (no Stop, see Owner decisions).
5. **Scroll**: after sending, scroll so the new user message's top sits 16px below the top of the message viewport, and give the last turn `min-height` equal to the viewport height so the answer grows beneath it. Show a 32px round "Scroll to latest"/"Gulir ke terbaru" button (arrow-down icon, `bg-surface`, line border, shadow-sm) centred 12px above the composer whenever the viewport is more than 80px from the bottom; clicking smooth-scrolls to the end (instant under reduced motion).
6. **Message actions** (`role="toolbar"`, `aria-label` "Message actions"/"Tindakan pesan"):
   - user message: Copy, Edit; revealed on hover or `focus-within` of the article, always visible on touch devices (`@media (hover: none)`).
   - answer: Copy, Ask again (re-asks the same question as a new turn using the existing submit path); visible on the last answer, revealed on hover/focus-within for earlier ones.
   - 28px icon buttons with `aria-label` and `title`; Copy uses the existing guarded clipboard helper and shows "Copied" for 2s.
7. **Edit**: Edit turns the bubble into an outlined (2px accent-fill ring), auto-growing textarea with the text selected, plus Cancel and Save (Save disabled until the text differs and is non-empty; Escape cancels; Ctrl/Cmd+Enter saves). Save **sends the edited text as a new question at the end of the conversation**; the earlier turn stays, because Athera threads are append-only evidence. An info icon with a tooltip says so: "Sends as a new question. The earlier answer stays in the history." / "Dikirim sebagai pertanyaan baru. Jawaban sebelumnya tetap ada di riwayat."
8. **Composer**: one rounded (`rounded-lg`) bordered box (Control border, `shadow-sm`, `bg-surface`) holding the auto-growing textarea (1 to 8 lines), the attach button bottom-left (unchanged `sales.manage` rule) and the round accent send button bottom-right; the scope pill stays above the textarea inside the box. The existing footnote moves under the box, left-aligned, 12px Pebble.
9. **Empty state**: greeting and lead vertically centred in the panel with the composer directly beneath them and the suggestions under the composer; after the first message the layout switches to the docked transcript with the composer at the bottom.

Unchanged: every API call, error kind and retry path, thread storage, attachment rule, draft confirm flow, focus return, ⌘J, the panel frame and breakpoints.

## Owner decisions (need API or policy, not built)

| # | Claude behaviour | Why not built | Needs |
|---|---|---|---|
| D1 | Streaming text | `POST …/assistant/runs` returns the complete answer in one response | A streaming endpoint (SSE) through API and assistant service |
| D2 | Stop button | No cancel endpoint; a run continues server-side and is recorded as evidence | A cancel endpoint and an evidence status for cancelled runs |
| D3 | Thinking disclosure ("Thought for 4s", steps) | The run response carries no steps or timing; showing invented steps would be fake | Return the run's tool steps (already recorded as evidence) in the run/thread DTO |
| D4 | Good/Bad response feedback | No feedback storage; a button that saves nothing is fake success | A feedback endpoint stored with the run evidence |
| D5 | Edit that replaces the turn and branches the conversation | Threads are append-only evidence | A ruling that branching is acceptable for evidence, plus API support |
| D6 | Rich formatting (lists, bold, tables) in answers | Answers are plain text today; rendering Markdown needs a sanitising renderer dependency and a check of what the model emits | Approval for a Markdown renderer (e.g. `react-markdown` + sanitising) |
| D7 | Read aloud, voice input, model picker | Browser speech would work without the backend, but voice is not in product scope | Product decision |
| D8 | Serif answer typeface | Brand fixes Manrope for UI and data | Brand decision |
