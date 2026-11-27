# S02 Extension Design — Local Development Operator Console

**Status:** engineering design only; Product Owner acceptance pending.
**Scope:** local-only development operator console for synthetic demo workspaces. Not billing, not production administration, not an ERP privilege escalation path.

## Purpose and boundaries

A dedicated development operator can pause or resume the synthetic subscription state of the two pinned demo workspaces and create disposable test sign-ins for a selected demo legal entity. The console exists only while **both** `Development` environment and `DevConsole:Enabled=true` are active. It never exists in Testing or Production unless the test factory explicitly supplies the same development-only arrangement for a focused test.

The operator is a dedicated Identity user (`11111111-1111-1111-1111-1111111111d0`, `operator@demo.athera.local`) with tenant memberships but **zero ERP entity grants**. It is not Budi, is not an organization administrator, and receives no `admin.manage` permission. Its authority is recognized only by exact server-side user id plus the static capability check. Browser claims, email strings, ordinary admin grants, and global impersonation play no part.

The console does not reset passwords, alter ordinary tenant lifecycle status, edit grants, bypass tenant selection checks, expose migrator credentials, or settle any business/payment state. Follow-on grant administration remains in the existing entity-admin invitation and approval flow under a properly authorized account.

## Data and ownership

- Platform `Tenant` gains `dev_subscription_paused boolean NOT NULL DEFAULT false`, independent of `Tenant.Status`.
- Normal business access uses one shared predicate: active tenant **and** not development-paused. Workspace discovery, tenant execution, and invitation acceptance use that predicate. Pausing therefore affects already signed-in users on the next server-resolved operation, without touching sessions, grants, or other tenants.
- Runtime PostgreSQL receives only `UPDATE (dev_subscription_paused)` on `platform.tenants`. A narrowly scoped `FOR UPDATE` RLS policy additionally requires the exact operator actor id, transaction-local target tenant, and one of the pinned NUSA/SMDR tenants. No other tenant columns are writable by runtime.

## Seed and secrets

`DemoDataSeeder` creates the operator only in Development when the console is enabled. `ATHERA_DEV_OPERATOR_PASSWORD` is mandatory, separate from `ATHERA_DEMO_PASSWORD`, and validated by ASP.NET Core Identity. The password is supplied only to the seed process, never inherited by the runtime API or web server. It is generated once into `~/.athera/dev-console-password` with restrictive permissions.

Seeding fails closed if the fixed email or user id belongs to conflicting preexisting data. Reseeding does not reset the password, reactivate a disabled account, replace a profile, or take over another user's row.

## API contract

Routes are registered only when the capability is enabled, or during offline `--export-openapi` schema generation where they are never served. All routes require authentication and no-store. Mutations also require CSRF and recent step-up proof.

- `GET /api/dev-admin/workspaces` — returns pinned demo workspaces visible through active operator memberships, active tenants/entities, including paused state, plus non-sensitive base role templates.
- `POST /api/dev-admin/workspaces/{tenantId}/subscription` body `{active:boolean}` — pause/resume one server-validated pinned demo workspace. Conditional update is idempotent; only real transitions write audit/outbox anchored at an authorized demo entity and workspace-wide subject.
- `POST /api/dev-admin/workspaces/{tenantId}/entities/{entityId}/users` body `{alias,displayName,password,roleTemplateCode}` — creates exactly one new synthetic user for the selected pinned active entity. Server derives `qa.{tenant-code-lower}.{alias}@demo.athera.local`; alias is `[a-z][a-z0-9-]{0,31}`; display name 1–160; password 12–128 plus Identity validation; role templates exclude sensitive permission bundles. The same transaction creates Identity user, active profile, tenant membership, pre-approved entity grants, audit and outbox, or rolls everything back. Duplicate email conflicts including concurrent unique violations; existing accounts are never reused. Creation is blocked while subscription is paused.

Every target is validated before the first write. Responses contain ids/email/role but never passwords. No arbitrary email, arbitrary user id, privilege editor, network or email integration exists.

## UX surface

`/dev-admin` is a focused Stone operate surface inside the existing shell, not dashboard chrome. It offers:

1. a clear active workspace selector and subscription status;
2. an explicit confirmed pause/resume dialog explaining loss and restoration of access;
3. a distinct create-test-login form scoped to workspace/entity/base role;
4. a receipt containing email and role plus instructions to open a second browser/session, never the password.

The page uses server GET state on every load, resets entity/form/messages/password when workspace changes and after creation, blocks duplicate submission while in flight, and prevents stale tenant responses from being applied. Direct navigation by a user without `canUseDevConsole` renders no sensitive console data; backend authorization remains authoritative. `/workspaces` shows an operator-only console link from the optional `canUseDevConsole` field in `/me` without changing the app shell.

## Verification plan

Focused real PostgreSQL integration coverage proves: route absent when capability/environment off; ordinary admin denied even stepped up; missing session/CSRF/recent proof denied; wrong tenant/entity/inactive membership cannot write; sensitive/invalid/duplicate inputs fail without touching other accounts; created user can really sign into exactly the selected entity; pause hides workspace and blocks direct entity access plus pending invitation acceptance for signed-in testers while other tenants remain unaffected; resume restores access with grants unchanged; missing/wrong actor or tenant RLS context cannot update the subscription column. Playwright uses two independent browser contexts for operator and test user, provisions, signs in, pauses/resumes, captures desktop/mobile screenshots without passwords, and uses only a fresh uniquely named disposable sandbox database.
