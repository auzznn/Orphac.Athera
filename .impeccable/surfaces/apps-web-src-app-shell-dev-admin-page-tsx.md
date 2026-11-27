---
version: 1
slug: "apps-web-src-app-shell-dev-admin-page-tsx"
primary_target: "apps/web/src/app/(shell)/dev-admin/page.tsx"
related_targets: ["apps/web/src/app/(shell)/workspaces/page.tsx", "apps/web/src/components/ConfirmDialog.tsx", "apps/web/src/lib/i18n/devConsoleMessages.ts"]
---

# Surface Brief: Local Development Operator Console

- **Visitor mode:** Operate
- **Scope:** `apps/web/src/app/(shell)/dev-admin/page.tsx`, the operator-only link on `/workspaces`, and its scoped bilingual copy.
- **Audience & job:** A local developer/operator using the dedicated synthetic operator sign-in to pause/resume one pinned demo workspace subscription and create one disposable test login for a selected demo legal entity.
- **Unresolved decisions:** Product Owner acceptance pending.

## Direction contract

THESIS: A controlled development utility, not an admin dashboard or billing console.

OWN-WORLD: Existing Stone workspace section, Card sheets, Silt rules, Urbanist page title, Manrope form and data text; Cobalt only where the established shell already uses it. No new visual world.

STORY: Confirm the selected workspace, understand subscription access impact before toggling, then create a narrow test account for one entity and transfer it to a second browser/session.

FIRST VIEWPORT: Active workspace selector with explicit subscription state, followed by the create-test-login form. The password field stays in the form only; receipts never repeat it.

FORM: Existing app's Operating mode pinned arrangement (seed none pinned): clear active workspace selector + subscription status with explicit confirmed toggle, distinct create test login form with entity/base role and credentials, receipt + second-browser instructions. No dashboard chrome, metrics, cards-for-decoration, impersonation, grant editor, reset controls, or production-style billing language.

STATES: No capability, loading, unavailable backend, no eligible workspace, paused workspace, validation failure, duplicate account, step-up/permission failure, busy/in-flight, created receipt. Desktop and narrow mobile layouts must not overflow.

SAFETY COPY: Pause/resume confirmation names the exact workspace and states that existing sign-ins lose workspace access while grants remain intact and access returns on resume. Creation copy says synthetic `@demo.athera.local` logins are disposable local fixtures.

FINISH: capture sanitized desktop and mobile evidence before entering credentials; never capture passwords or secret values.
