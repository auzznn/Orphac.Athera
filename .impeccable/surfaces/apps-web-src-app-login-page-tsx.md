---
version: 1
slug: "apps-web-src-app-login-page-tsx"
primary_target: "apps/web/src/app/login/page.tsx"
related_targets: ["apps/web/src/components/AppShell.tsx","apps/web/src/components/StarTrail.tsx","apps/web/src/app/globals.css"]
---

# Surface Brief: Sign-in & Application Shell (Star Trail)

- **Visitor mode:** Operate
- **Scope:** `apps/web/src/app/login/page.tsx` (password + MFA steps), `apps/web/src/components/AppShell.tsx` (rail, top bar, session loading and load-error screens), shared tokens in `apps/web/src/app/globals.css`, the light-on-night mark in `apps/web/src/components/StarTrail.tsx`.
- **Audience & job:** Operational SME staff signing in through ASP.NET Core Identity, then moving between modules inside one verified tenant/legal-entity scope.
- **Constraints:** unchanged auth flow, copy, i18n keys, ARIA and focus behaviour; module pages keep Stone/Card; no motion around posting/approval/payment; everything still under `prefers-reduced-motion`.
- **Unresolved decisions:** Product Owner acceptance pending.

## Direction contract

THESIS: Athera's own night sky frames the working day: sign-in happens under the star-trail exposure from orphac.com/products/athera, and the shell keeps that night as its rail. Refuses the grey SaaS login card and the white admin sidebar.

OWN-WORLD: Night (Ink #17171A) with a Cobalt exposure glow, drifting star dots, a braided bundle of Stone hairline trails with every fifth trail in Trail Cobalt (#5A7CFB, Cobalt mixed into Stone); Stone/Card sheets, Silt rules, Urbanist display, Manrope data. On Night, text is Stone and Faint-Stone, focus Stone.

STORY: The operator lands under the sky, reads the wordmark and the three access notes, signs in on a Stone sheet; inside, the night rail carries navigation and scope while records stay on Stone.

FIRST VIEWPORT: Login: full-bleed Night sky, trails sweeping left to right behind everything; left column lockup, large Urbanist "athera" and access notes in Stone; right a 400px Stone sheet with the form and primary Ink button. Mobile: sky band on top, sheet overlapping its bottom edge. Shell: 240px Night rail with a mini trail exposure behind the lockup, Trail-Cobalt star on the active item; Stone top bar and work area.

FORM: pinned direction, seed: none (pinned) — "overhaul our app shell into a design directed like the one on https://orphac.com/products/athera … making the star trails visible on the log in screens and go with main color with a bit of accent that in style with the star trails".

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
