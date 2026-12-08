# S47 design — Partner onboarding and lifecycle

Version 0.1 | 2026-12-07 | Status: engineering design, Owner acceptance pending. Authority: `docs/product/ATH-OPERATOR-SLICES-004.md`, `docs/decisions/ATH-CR-019-operator-console.md` (unsigned), ATH-ADR-OPERATOR-001.

## Module ownership and business flow
The operator plane (ATH-ADR-OPERATOR-001) gains writes for exactly one purpose: provisioning and lifecycle of partner workspaces. One partner = one tenant = one client company. The runtime plane gains one anonymous credential endpoint, `/api/auth/account-setup`, which redeems single-use setup tokens.

Flow: an operator completes step-up, submits the new-partner form with a written reason; one transaction on the operator connection creates the tenant (ACTIVE), the first legal entity (`CUTOVER`, IDR/ID/Asia/Jakarta), the shared non-tax entity baseline, the commercial workspace profile, a password-less first admin account, membership, ENTITY_ADMIN grants, a 72-hour SETUP token, an operator audit row `PARTNER_CREATED` and a tenant audit row (OD-33: customers see operator actions). The API returns the setup link once; it is never retrievable again. The admin opens the public `/setup-account` page, sets a password through Identity validators, then signs in at `/login`. Suspend/resume flips tenant status with a reason; existing `TenantAccessRules.AccessibleForBusiness` blocks members on the next request. Profile edit is version-checked. An operator may add an admin to an entity only while no active `admin.manage` grant exists on it (OD-31 bootstrap/recovery bypass of four-eyes, recorded in ATH-CR-019).

## Schema (M58)
- `operator.workspace_profiles(tenant_id PK FK, legal_name, contact_name, contact_email, contact_phone NULL, account_owner_user_id NULL FK operator.operators, notes NULL (max 4000), updated_at_utc, updated_by_user_id, version)`. FORCE RLS; operator policies via `operator.current_operator_is_active()`; nothing for `athera_app`.
- `identity.account_setup_tokens(token_id, user_id FK, purpose SETUP|RESET, token_hash UNIQUE (SHA-256 hex), expires_at_utc, used_at_utc NULL, revoked_at_utc NULL, issued_by_operator_user_id NULL, created_at_utc)`. FORCE RLS. Operator: INSERT, SELECT except token_hash, UPDATE(revoked_at_utc). `athera_app`: SELECT + UPDATE(used_at_utc) only where `token_hash = platform.current_setup_token_hash()` (SECURITY INVOKER, transaction-local `app.setup_token_hash`), mirroring the invitation pattern. SETUP tokens live 72h, RESET 24h (RESET consumed in S49). Issuing a token revokes the user's other live tokens in the same transaction.
- New `athera_operator` grants: INSERT on platform.tenants, UPDATE(status, name, updated_at_utc, version) on platform.tenants, INSERT on platform.legal_entities, column-level INSERT on identity.asp_net_users (never PasswordHash on write — it stays NULL), INSERT on identity.user_accounts / tenant_memberships / entity_access_grants, INSERT on audit.audit_events, INSERT on the baseline tables (approval.approval_policies, procurement.delivery_tolerance_policies, ap.invoice_match_policies, inventory.warehouses, inventory.locations). Every policy `WITH CHECK (operator.current_operator_is_active())`. The S46 privilege sweep test is updated to this exact list.

## Entity baseline (shared, non-tax)
`Orphac.Athera.Modules/Platform/Provisioning/EntityBaseline.cs` adds, without queries, the rows a new entity gets from the seeder today: the five approval policies (SENSITIVE_ACCESS_CHANGE, HighRiskPrivilegeEscalation, PO approval, supplier bill approval, supplier return approval), the EXACT_QTY_OD01_SAFE tolerance policy, the default match policy and the default warehouse with four locations — all through the existing entity factories/constants. `DemoDataSeeder` keeps its idempotent existence checks but builds rows through the same constants so content cannot drift. NO chart of accounts, periods, account mappings, finance configuration or tax codes (invariant 11); the cutover gap findings are recorded in `docs/evidence/S47/README.md`.

## API
Operator plane (all mutations: authorization + operator gate + step-up + CSRF + reason 1–500):
- `POST /api/operator/partners` — one transaction; 409 `partner_code_taken`, 409 `admin_account_exists`; 201 includes `setupLink` = `{OperatorConsole:CustomerAppBaseUrl}/setup-account#token=<raw>` (fragment stays out of server logs). `CustomerAppBaseUrl` required when the console is enabled: absolute https, http only for loopback in Development/Testing; startup fails otherwise.
- `POST /api/operator/partners/{tenantId}/suspend` / `/resume` — conditional UPDATE ACTIVE↔SUSPENDED; ARCHIVED → 409 `partner_archived`; no-op → 200 `changed:false` and writes nothing. Operator audit + tenant audit on the lowest-code entity.
- `PUT /api/operator/partners/{tenantId}/profile` — upsert with `expectedVersion`, 409 `concurrency_conflict`; accountOwner must be an active operator. `GET /api/operator/operators` feeds the picker.
- `POST /api/operator/partners/{tenantId}/entities/{entityId}/admins` — `pg_advisory_xact_lock` on the entity, 409 `entity_has_admin` when any active `admin.manage` grant exists; same password-less account + setup link as create.

Runtime plane:
- `POST /api/auth/account-setup` `{token, newPassword}` — anonymous, CSRF middleware as everywhere, 409 `session_conflict` when signed in, rate-limited through `LoginAttemptLimiter` keyed on IP plus a fixed bucket (never the raw token). One actor transaction with `app.setup_token_hash` set: live token + active account, password through Identity validators, EmailConfirmed, security stamp rotation, live sessions revoked, token marked used, account security event (`ACCOUNT_SETUP_COMPLETED` / `PASSWORD_RESET_COMPLETED`). Unknown/used/revoked/expired → uniform 400 `setup_link_invalid`; password failures → 400 `invalid_password` with Identity descriptions. No automatic sign-in.

## CLI
`--create-operator` drops the password env entirely: it creates a password-less account, issues a SETUP token and prints the setup link once. `ATHERA_OPERATOR_PASSWORD` is removed everywhere; scripts and tests redeem through the API.

## Web
`/operator/partners/new` sectioned form with one-time receipt panel (copy button, expiry warning; navigating away discards it). Partner detail gains the profile section with edit, Suspend/Resume through ConfirmDialog with mandatory reason, and per-entity "Add admin" only when no admin exists. Step-up uses the existing StepUpDialog pattern. Public `/setup-account` page styled like login reads the token from `location.hash`, clears it with `history.replaceState` immediately, two password fields, EN+ID copy.

## Permission rules and tests
Per the S47 handoff: real-PostgreSQL tests cover happy path, atomic rollback, conflicts, denial matrix (non-operator, no MFA, no CSRF, no step-up, no reason), token lifecycle (single use, expired, revoked by re-issue, uniform invalid), suspension effects and isolation, concurrency conflict, advisory-locked add-admin race, the membership trigger, M58 down/up/up, the updated exact grant sweep and the `athera_app` setup-token GUC. Vitest covers the pages; Playwright covers create → redeem in a second context → suspend block → resume. Evidence in `docs/evidence/S47/`.

## Owner-only decisions
None new; OD-31/OD-33 from ATH-CR-019 are exercised for the first time here. Setup-link onboarding replaces the temporary CLI password from S46 as planned.
