---
version: 1
slug: "apps-web-src-app-shell-profile-page-tsx"
primary_target: "apps/web/src/app/(shell)/profile/page.tsx"
related_targets: ["apps/web/src/components/AppShell.tsx", "apps/web/src/components/LocaleToggle.tsx", "apps/web/src/components/ConfirmDialog.tsx"]
---

# Surface Brief: Account Profile & Language Preference

- **Visitor mode:** Operate
- **Scope:** `apps/web/src/app/(shell)/profile/page.tsx`, the account entry in `AppShell.tsx`, `LocaleToggle.tsx`, `ConfirmDialog.tsx`
- **Audience & job:** Signed-in operational SME staff verifying their account identity and choosing one browser-scoped display language, with explicit confirmation before language change and before sign-out.
- **Unresolved decisions:** Product Owner acceptance pending.

## Direction contract

THESIS: Account identity and one browser preference, not an administration dashboard.

OWN-WORLD: Stone canvas, Card sheets, Silt rules, Urbanist page title, Manrope data.

STORY: Open the account from the rail, verify the signed-in name and email, choose a display language.

FIRST VIEWPORT: A compact account sheet followed by the language row. Both confirmations name the action; Cancel is the initial focus.

FORM: Account settings in the existing shell; seed: none (pinned), “moves the languages settings there”.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance

## Account security extension

Keep the profile and language pane as the default. Under its existing title,
the user can also choose Authentication, Sessions & Devices, or Security
Activity. The active tab uses the established cobalt underline; content uses
the same Stone, Card and Silt language. Credential actions open only the form
needed for that task. The devices pane names this session separately from
others; the activity pane is a chronological record, not a control panel.
Never capture passwords, authenticator keys, email proofs or recovery codes
in design evidence.
